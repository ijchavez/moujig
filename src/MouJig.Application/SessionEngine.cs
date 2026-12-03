using System.Runtime.ExceptionServices;
using MouJig.Core;

namespace MouJig.Application;

public sealed class SessionEngine
{
    private readonly Lock _gate = new();
    private readonly Dictionary<SessionMode, ISessionStrategy> _strategies;
    private readonly TimeProvider _timeProvider;
    private SessionSnapshot _snapshot = new(SessionState.Stopped, null, TimeSpan.Zero, null);
    private Session? _active;

    public SessionEngine() : this(new Dictionary<SessionMode, ISessionStrategy>())
    {
    }

    public SessionEngine(IReadOnlyDictionary<SessionMode, ISessionStrategy> strategies, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(strategies);
        _strategies = new Dictionary<SessionMode, ISessionStrategy>(strategies);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public SessionSnapshot Snapshot => GetStatus().Snapshot;

    /// <summary>Reads the snapshot and session-slot availability under the same lock.</summary>
    public (SessionSnapshot Snapshot, bool CanStart) GetStatus()
    {
        lock (_gate)
        {
            SessionSnapshot snapshot = _snapshot.State == SessionState.Running && _active?.StartedAt is { } startedAt
                ? _snapshot with { Elapsed = _timeProvider.GetElapsedTime(startedAt) }
                : _snapshot;
            return (snapshot, _active is null);
        }
    }

    public Task<bool> StartAsync(SessionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!_strategies.TryGetValue(options.Mode, out ISessionStrategy? strategy) || strategy is null)
        {
            throw new ArgumentException("No strategy is registered for this mode.", nameof(options));
        }

        return StartAsync(options, strategy);
    }

    /// <summary>
    /// Starts with a prepared strategy for the supplied mode. The caller must leave resource
    /// acquisition to the strategy's lifecycle methods and keep a strategy exclusive to its engine.
    /// </summary>
    public Task<bool> StartAsync(SessionOptions options, ISessionStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(strategy);

        Session session;
        lock (_gate)
        {
            if (_active is not null)
            {
                return Task.FromResult(false);
            }

            session = new Session(options, strategy);
            _active = session;
            _snapshot = new SessionSnapshot(SessionState.Starting, options, TimeSpan.Zero, null);
        }

        _ = ExecuteAsync(session);
        return session.StartResult.Task;
    }

    public Task StopAsync()
    {
        lock (_gate)
        {
            if (_active is null)
            {
                return Task.CompletedTask;
            }

            MoveToStopping(_active);
            _active.StopRequested.TrySetResult();
            return ObserveStopAsync(_active.StopResult.Task);
        }
    }

    private async Task ExecuteAsync(Session session)
    {
        Exception? failure = null;
        Exception? cleanupFailure = null;
        CancellationToken token = session.Cancellation.Token;

        try
        {
            Task startup = session.Strategy.StartAsync(session.Options, token);
            await SettlePhaseAsync(session, startup).ConfigureAwait(false);
            if (TryEnterRunning(session, out long startedAt))
            {
                Task? deadline = CreateDeadline(session, startedAt);
                session.StartResult.TrySetResult(true);

                if (!session.StopRequested.Task.IsCompleted && deadline?.IsCompleted != true)
                {
                    Task work = session.Strategy.RunAsync(token);
                    await SettlePhaseAsync(session, work, deadline).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException exception) when (token.IsCancellationRequested && exception.CancellationToken == token)
        {
            // A strategy observed the engine's cooperative stop request.
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        lock (_gate)
        {
            MoveToStopping(session);
        }

        try
        {
            await session.Cancellation.CancelAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure = CombineFailures(failure, exception);
        }

        try
        {
            await session.Strategy.StopAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            cleanupFailure = exception;
            failure = CombineFailures(failure, exception);
        }

        session.Cancellation.Dispose();

        lock (_gate)
        {
            if (session.ElapsedFailure is { } elapsedFailure)
            {
                failure = CombineFailures(failure, elapsedFailure);
            }

            _snapshot = _snapshot with
            {
                State = failure is null ? SessionState.Stopped : SessionState.Faulted,
                Failure = failure
            };

            // A failed release leaves resource ownership unresolved and blocks further starts.
            if (cleanupFailure is null)
            {
                _active = null;
            }

            if (failure is null)
            {
                session.StartResult.TrySetResult(false);
            }
            else
            {
                session.StartResult.TrySetException(failure);
            }

            session.StopResult.SetResult(cleanupFailure);
        }
    }

    private bool TryEnterRunning(Session session, out long startedAt)
    {
        lock (_gate)
        {
            if (_snapshot.State != SessionState.Starting)
            {
                startedAt = default;
                return false;
            }

            startedAt = _timeProvider.GetTimestamp();
            session.StartedAt = startedAt;
            _snapshot = _snapshot with { State = SessionState.Running };
            return true;
        }
    }

    private Task? CreateDeadline(Session session, long startedAt)
    {
        if (session.Options.MaximumDuration is not { } maximumDuration)
        {
            return null;
        }

        TimeSpan remaining = maximumDuration - _timeProvider.GetElapsedTime(startedAt);
        return remaining > TimeSpan.Zero
            ? Task.Delay(remaining, _timeProvider, session.Cancellation.Token)
            : Task.CompletedTask;
    }

    private async Task SettlePhaseAsync(Session session, Task operation, Task? deadline = null)
    {
        Task first = deadline is null
            ? await Task.WhenAny(operation, session.StopRequested.Task).ConfigureAwait(false)
            : await Task.WhenAny(operation, session.StopRequested.Task, deadline).ConfigureAwait(false);

        if (first == operation)
        {
            await operation.ConfigureAwait(false);
            return;
        }

        lock (_gate)
        {
            MoveToStopping(session);
        }

        Task settled = Task.WhenAll(operation, session.Cancellation.CancelAsync());
        try
        {
            await settled.ConfigureAwait(false);
        }
        catch when (settled.Exception is { InnerExceptions.Count: > 1 } failures)
        {
            throw failures;
        }
    }

    // The caller holds _gate.
    private void MoveToStopping(Session session)
    {
        if (_snapshot.State is SessionState.Starting or SessionState.Running)
        {
            _snapshot = _snapshot with { State = SessionState.Stopping };
            if (session.StartedAt is { } startedAt)
            {
                try
                {
                    _snapshot = _snapshot with { Elapsed = _timeProvider.GetElapsedTime(startedAt) };
                }
                catch (Exception exception)
                {
                    // A clock failure must leave cancellation and cleanup reachable.
                    session.ElapsedFailure = exception;
                }
            }
        }
    }

    private static Exception CombineFailures(Exception? previous, Exception next) =>
        previous is null ? next : new AggregateException(previous, next);

    private static async Task ObserveStopAsync(Task<Exception?> result)
    {
        Exception? failure = await result.ConfigureAwait(false);
        if (failure is not null)
        {
            ExceptionDispatchInfo.Throw(failure);
        }
    }

    private sealed class Session
    {
        public Session(SessionOptions options, ISessionStrategy strategy)
        {
            Options = options;
            Strategy = strategy;
        }

        public SessionOptions Options { get; }
        public ISessionStrategy Strategy { get; }
        public long? StartedAt { get; set; }
        public Exception? ElapsedFailure { get; set; }
        public CancellationTokenSource Cancellation { get; } = new();
        public TaskCompletionSource<bool> StartResult { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource StopRequested { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<Exception?> StopResult { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
