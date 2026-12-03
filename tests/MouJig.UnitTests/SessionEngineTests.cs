using Microsoft.Extensions.Time.Testing;
using MouJig.Application;
using MouJig.Core;
using Xunit;

namespace MouJig.UnitTests;

public sealed class SessionEngineTests
{
    private static readonly TimeSpan TestLimit = TimeSpan.FromSeconds(10);
    private static readonly SessionOptions Options = new(SessionMode.KeepAwake);

    [Fact]
    public void StartsStoppedWithoutActivatingARegisteredStrategy()
    {
        StrategyDouble strategy = new();
        SessionEngine engine = CreateEngine(strategy);

        Assert.Equal(new SessionSnapshot(SessionState.Stopped, null, TimeSpan.Zero, null), engine.Snapshot);
        Assert.Equal(0, strategy.Starts);
    }

    [Fact]
    public async Task StopWithoutASessionIsANoOp()
    {
        StrategyDouble strategy = new();
        SessionEngine engine = CreateEngine(strategy);

        await Within(engine.StopAsync());
        await Within(engine.StopAsync());

        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
        Assert.Equal(0, strategy.Stops);
    }

    [Fact]
    public async Task SuccessfulStartupActivatesOnlyTheSelectedMode()
    {
        StrategyDouble mouse = new();
        StrategyDouble awake = new();
        SessionEngine engine = new(new Dictionary<SessionMode, ISessionStrategy>
        {
            [SessionMode.MouseJiggler] = mouse,
            [SessionMode.KeepAwake] = awake
        });

        Assert.True(await Within(engine.StartAsync(Options)));
        Assert.Equal(SessionState.Running, engine.Snapshot.State);
        Assert.Same(Options, engine.Snapshot.Options);
        await Within(engine.StopAsync());

        Assert.Equal(0, mouse.Starts);
        Assert.Equal(0, mouse.Stops);
        Assert.Equal(1, awake.Starts);
        Assert.Equal(1, awake.Stops);
    }

    [Fact]
    public async Task UnregisteredModeLeavesTheEngineStopped()
    {
        StrategyDouble strategy = new();
        SessionEngine engine = CreateEngine(strategy);

        await Assert.ThrowsAsync<ArgumentException>("options",
            () => Within(engine.StartAsync(new SessionOptions(SessionMode.MouseJiggler))));

        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
        Assert.Equal(0, strategy.Starts);
    }

    [Fact]
    public async Task DuplicateStartsAreRejectedDuringStartupAndRunning()
    {
        TaskCompletionSource releaseStartup = Gate();
        StrategyDouble strategy = new() { OnStart = (_, _) => releaseStartup.Task };
        SessionEngine engine = CreateEngine(strategy);

        Task<bool> first = engine.StartAsync(Options);
        Assert.Equal(SessionState.Starting, engine.Snapshot.State);
        Assert.False(first.IsCompleted);
        Assert.False(await Within(engine.StartAsync(Options)));

        releaseStartup.SetResult();
        Assert.True(await Within(first));
        Assert.Equal(SessionState.Running, engine.Snapshot.State);
        Assert.False(await Within(engine.StartAsync(Options)));
        await Within(engine.StopAsync());

        Assert.Equal(1, strategy.Starts);
    }

    [Fact]
    public async Task ConcurrentStartsReserveOnlyOneSession()
    {
        TaskCompletionSource begin = Gate();
        TaskCompletionSource startupEntered = Gate();
        TaskCompletionSource releaseStartup = Gate();
        StrategyDouble strategy = new()
        {
            OnStart = (_, _) =>
            {
                startupEntered.SetResult();
                return releaseStartup.Task;
            }
        };
        SessionEngine engine = CreateEngine(strategy);

        async Task<bool> StartTogetherAsync()
        {
            await begin.Task;
            return await engine.StartAsync(Options);
        }

        Task<bool> first = StartTogetherAsync();
        Task<bool> second = StartTogetherAsync();
        begin.SetResult();

        Task<bool> rejected = await Within(Task.WhenAny(first, second));
        Assert.False(await Within(rejected));
        await Within(startupEntered.Task);
        Assert.Equal(1, strategy.Starts);
        releaseStartup.SetResult();

        bool[] results = await Within(Task.WhenAll(first, second));
        Assert.Single(results, accepted => accepted);
        await Within(engine.StopAsync());
    }

    [Fact]
    public async Task StartupFaultReleasesPartialResourcesBeforeReportingTheFault()
    {
        InvalidOperationException failure = new("Startup failed.");
        bool acquired = false;
        StrategyDouble strategy = new()
        {
            OnStart = (_, _) =>
            {
                acquired = true;
                throw failure;
            },
            OnStop = () =>
            {
                Assert.True(acquired);
                acquired = false;
                return Task.CompletedTask;
            }
        };
        SessionEngine engine = CreateEngine(strategy);

        Assert.Same(failure, await Assert.ThrowsAsync<InvalidOperationException>(() => Within(engine.StartAsync(Options))));

        Assert.False(acquired);
        Assert.Equal(SessionState.Faulted, engine.Snapshot.State);
        Assert.Same(failure, engine.Snapshot.Failure);
        Assert.Equal(1, strategy.Stops);
        Assert.Equal(0, strategy.Runs);
    }

    [Fact]
    public async Task StopDuringStartupCancelsWorkAndWaitsForPartialCleanup()
    {
        TaskCompletionSource cleanupEntered = Gate();
        TaskCompletionSource releaseCleanup = Gate();
        StrategyDouble strategy = new()
        {
            OnStart = (_, token) => WaitForCancellation(token),
            OnStop = async () =>
            {
                cleanupEntered.SetResult();
                await releaseCleanup.Task;
            }
        };
        SessionEngine engine = CreateEngine(strategy);

        Task<bool> start = engine.StartAsync(Options);
        Task stop = engine.StopAsync();
        await Within(cleanupEntered.Task);

        Assert.Equal(SessionState.Stopping, engine.Snapshot.State);
        Assert.False(start.IsCompleted);
        Assert.False(stop.IsCompleted);
        Assert.False(await Within(engine.StartAsync(Options)));

        releaseCleanup.SetResult();
        await Within(stop);
        Assert.False(await Within(start));
        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
        Assert.Equal(0, strategy.Runs);
        Assert.Equal(1, strategy.Stops);
    }

    [Fact]
    public async Task StopWonDuringStartupEvenWhenTheStrategyReturnsSuccessfullyAfterCancellation()
    {
        TaskCompletionSource cancelObserved = Gate();
        TaskCompletionSource releaseStartup = Gate();
        StrategyDouble strategy = new()
        {
            OnStart = async (_, token) =>
            {
                using CancellationTokenRegistration registration = token.Register(cancelObserved.SetResult);
                await releaseStartup.Task;
            }
        };
        SessionEngine engine = CreateEngine(strategy);

        Task<bool> start = engine.StartAsync(Options);
        Task stop = engine.StopAsync();
        await Within(cancelObserved.Task);
        Assert.False(stop.IsCompleted);

        releaseStartup.SetResult();
        await Within(stop);
        Assert.False(await Within(start));
        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
        Assert.Equal(0, strategy.Runs);
    }

    [Fact]
    public async Task StopCancelsARunningWaitThenRunsCleanup()
    {
        TaskCompletionSource workEntered = Gate();
        bool waitFinished = false;
        StrategyDouble strategy = new()
        {
            OnRun = async token =>
            {
                workEntered.SetResult();
                try
                {
                    await WaitForCancellation(token);
                }
                finally
                {
                    waitFinished = true;
                }
            },
            OnStop = () =>
            {
                Assert.True(waitFinished);
                return Task.CompletedTask;
            }
        };
        SessionEngine engine = CreateEngine(strategy);

        Assert.True(await Within(engine.StartAsync(Options)));
        await Within(workEntered.Task);
        await Within(engine.StopAsync());

        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
        Assert.Equal(1, strategy.Stops);
    }

    [Fact]
    public async Task ConcurrentStopsWaitForInFlightWorkAndShareOneCleanup()
    {
        TaskCompletionSource workEntered = Gate();
        TaskCompletionSource cancelObserved = Gate();
        TaskCompletionSource releaseWork = Gate();
        TaskCompletionSource cleanupEntered = Gate();
        TaskCompletionSource releaseCleanup = Gate();
        StrategyDouble strategy = new()
        {
            OnRun = async token =>
            {
                using CancellationTokenRegistration registration = token.Register(cancelObserved.SetResult);
                workEntered.SetResult();
                await releaseWork.Task;
                token.ThrowIfCancellationRequested();
            },
            OnStop = async () =>
            {
                cleanupEntered.SetResult();
                await releaseCleanup.Task;
            }
        };
        SessionEngine engine = CreateEngine(strategy);
        Assert.True(await Within(engine.StartAsync(Options)));
        await Within(workEntered.Task);

        Task first = engine.StopAsync();
        Task second = engine.StopAsync();
        await Within(cancelObserved.Task);

        Assert.Equal(SessionState.Stopping, engine.Snapshot.State);
        Assert.Equal(0, strategy.Stops);
        Assert.All(new[] { first, second }, stop => Assert.False(stop.IsCompleted));

        releaseWork.SetResult();
        await Within(cleanupEntered.Task);
        Assert.All(new[] { first, second }, stop => Assert.False(stop.IsCompleted));

        releaseCleanup.SetResult();
        await Within(Task.WhenAll(first, second));
        await Within(engine.StopAsync());

        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
        Assert.Equal(1, strategy.Stops);
    }

    [Fact]
    public async Task ExpirationUsesRunningTimeAndFreezesElapsedBeforeCleanup()
    {
        FakeTimeProvider time = new();
        TimeSpan limit = TimeSpan.FromSeconds(10);
        TaskCompletionSource releaseStartup = Gate();
        TaskCompletionSource cleanupEntered = Gate();
        TaskCompletionSource releaseCleanup = Gate();
        StrategyDouble strategy = new()
        {
            OnStart = (_, _) => releaseStartup.Task,
            OnStop = async () =>
            {
                cleanupEntered.SetResult();
                await releaseCleanup.Task;
            }
        };
        SessionEngine engine = CreateEngine(strategy, time);

        Task<bool> start = engine.StartAsync(new SessionOptions(Options.Mode, limit));
        time.Advance(TimeSpan.FromHours(1));
        Assert.Equal(TimeSpan.Zero, engine.Snapshot.Elapsed);
        releaseStartup.SetResult();
        Assert.True(await Within(start));

        time.Advance(TimeSpan.FromSeconds(4));
        Assert.Equal(TimeSpan.FromSeconds(4), engine.Snapshot.Elapsed);
        Assert.Equal(SessionState.Running, engine.Snapshot.State);

        time.Advance(TimeSpan.FromSeconds(6));
        await Within(cleanupEntered.Task);
        Assert.Equal(SessionState.Stopping, engine.Snapshot.State);
        time.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(limit, engine.Snapshot.Elapsed);

        Task stop = engine.StopAsync();
        releaseCleanup.SetResult();
        await Within(stop);
        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
        Assert.Equal(limit, engine.Snapshot.Elapsed);
    }

    [Fact]
    public async Task ASessionWithoutADurationKeepsRunningWhenTimeAdvances()
    {
        FakeTimeProvider time = new();
        StrategyDouble strategy = new();
        SessionEngine engine = CreateEngine(strategy, time);

        Assert.True(await Within(engine.StartAsync(Options)));
        time.Advance(TimeSpan.FromDays(2));

        Assert.Equal(SessionState.Running, engine.Snapshot.State);
        Assert.Equal(TimeSpan.FromDays(2), engine.Snapshot.Elapsed);
        Assert.Equal(0, strategy.Stops);
        await Within(engine.StopAsync());
    }

    [Fact]
    public async Task AStoppedSessionCannotPerformLaterWorkOrExpireTheNextSession()
    {
        FakeTimeProvider time = new();
        TaskCompletionSource workEntered = Gate();
        TaskCompletionSource tick = Gate();
        int operations = 0;
        StrategyDouble strategy = new()
        {
            OnRun = async token =>
            {
                Task nextTick = Task.Delay(TimeSpan.FromSeconds(1), time, token);
                workEntered.TrySetResult();
                while (true)
                {
                    await nextTick;
                    Interlocked.Increment(ref operations);
                    tick.TrySetResult();
                    nextTick = Task.Delay(TimeSpan.FromSeconds(1), time, token);
                }
            }
        };
        SessionEngine engine = CreateEngine(strategy, time);
        Assert.True(await Within(engine.StartAsync(new SessionOptions(Options.Mode, TimeSpan.FromSeconds(5)))));
        await Within(workEntered.Task);
        time.Advance(TimeSpan.FromSeconds(1));
        await Within(tick.Task);
        await Within(engine.StopAsync());

        time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(1, Volatile.Read(ref operations));

        strategy.OnRun = WaitForCancellation;
        Assert.True(await Within(engine.StartAsync(Options)));
        time.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal(SessionState.Running, engine.Snapshot.State);
        Assert.Equal(1, Volatile.Read(ref operations));
        await Within(engine.StopAsync());
        Assert.Equal(2, strategy.Starts);
        Assert.Equal(2, strategy.Stops);
    }

    [Fact]
    public async Task NaturalWorkCompletionAlsoReleasesResources()
    {
        TaskCompletionSource finishWork = Gate();
        TaskCompletionSource cleanupEntered = Gate();
        TaskCompletionSource releaseCleanup = Gate();
        StrategyDouble strategy = new()
        {
            OnRun = _ => finishWork.Task,
            OnStop = async () =>
            {
                cleanupEntered.SetResult();
                await releaseCleanup.Task;
            }
        };
        SessionEngine engine = CreateEngine(strategy);
        Assert.True(await Within(engine.StartAsync(Options)));

        finishWork.SetResult();
        await Within(cleanupEntered.Task);
        Assert.Equal(SessionState.Stopping, engine.Snapshot.State);
        Task stop = engine.StopAsync();
        releaseCleanup.SetResult();
        await Within(stop);

        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
        Assert.Equal(1, strategy.Stops);
    }

    [Fact]
    public async Task WorkFaultRemainsVisibleAndCanRecoverAfterSuccessfulCleanup()
    {
        TaskCompletionSource finishWork = Gate();
        TaskCompletionSource cleanupEntered = Gate();
        TaskCompletionSource releaseCleanup = Gate();
        InvalidOperationException fault = new("Work failed.");
        StrategyDouble strategy = new()
        {
            OnRun = _ => finishWork.Task,
            OnStop = async () =>
            {
                cleanupEntered.TrySetResult();
                await releaseCleanup.Task;
            }
        };
        SessionEngine engine = CreateEngine(strategy);
        Assert.True(await Within(engine.StartAsync(Options)));

        finishWork.SetException(fault);
        await Within(cleanupEntered.Task);
        Task stop = engine.StopAsync();
        releaseCleanup.SetResult();
        await Within(stop);

        Assert.Equal(SessionState.Faulted, engine.Snapshot.State);
        Assert.Same(fault, engine.Snapshot.Failure);

        strategy.OnRun = WaitForCancellation;
        Assert.True(await Within(engine.StartAsync(Options)));
        Assert.Equal(SessionState.Running, engine.Snapshot.State);
        Assert.Null(engine.Snapshot.Failure);
        await Within(engine.StopAsync());
    }

    [Fact]
    public async Task CleanupFaultRejectsRestartAndRepeatedStopsReportTheSameFailure()
    {
        InvalidOperationException fault = new("Release failed.");
        StrategyDouble strategy = new() { OnStop = () => Task.FromException(fault) };
        SessionEngine engine = CreateEngine(strategy);
        Assert.True(await Within(engine.StartAsync(Options)));

        Assert.Same(fault, await Assert.ThrowsAsync<InvalidOperationException>(() => Within(engine.StopAsync())));
        Assert.Same(fault, await Assert.ThrowsAsync<InvalidOperationException>(() => Within(engine.StopAsync())));
        Assert.Equal(SessionState.Faulted, engine.Snapshot.State);
        Assert.Same(fault, engine.Snapshot.Failure);
        Assert.False(await Within(engine.StartAsync(Options)));
        Assert.Equal(1, strategy.Stops);
        Assert.Equal(1, strategy.Starts);
    }

    [Fact]
    public async Task AnUnexpectedCancellationIsReportedAsAFault()
    {
        OperationCanceledException cancellation = new("A different operation was canceled.", new CancellationToken(true));
        StrategyDouble strategy = new() { OnStart = (_, _) => Task.FromException(cancellation) };
        SessionEngine engine = CreateEngine(strategy);

        Assert.Same(cancellation,
            await Assert.ThrowsAsync<OperationCanceledException>(() => Within(engine.StartAsync(Options))));
        Assert.Equal(SessionState.Faulted, engine.Snapshot.State);
        Assert.Equal(1, strategy.Stops);
    }

    [Fact]
    public async Task BothStartupAndCleanupFailuresRemainObservable()
    {
        InvalidOperationException startup = new("Startup failed.");
        InvalidOperationException cleanup = new("Cleanup failed.");
        StrategyDouble strategy = new()
        {
            OnStart = (_, _) => Task.FromException(startup),
            OnStop = () => Task.FromException(cleanup)
        };
        SessionEngine engine = CreateEngine(strategy);

        AggregateException failure = await Assert.ThrowsAsync<AggregateException>(() => Within(engine.StartAsync(Options)));
        Assert.Equal(new Exception[] { startup, cleanup }, failure.InnerExceptions);
        Assert.Same(failure, engine.Snapshot.Failure);
        Assert.Equal(SessionState.Faulted, engine.Snapshot.State);
        Assert.False(await Within(engine.StartAsync(Options)));
    }

    private static SessionEngine CreateEngine(StrategyDouble strategy, TimeProvider? timeProvider = null) =>
        new(new Dictionary<SessionMode, ISessionStrategy> { [SessionMode.KeepAwake] = strategy }, timeProvider);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ElapsedTimeFailureCannotPreventCleanup(bool explicitStop)
    {
        TaskCompletionSource finishWork = Gate();
        TaskCompletionSource cleanup = Gate();
        FailingClock clock = new();
        StrategyDouble strategy = new()
        {
            OnRun = token => finishWork.Task.WaitAsync(token),
            OnStop = () =>
            {
                cleanup.TrySetResult();
                return Task.CompletedTask;
            }
        };
        SessionEngine engine = CreateEngine(strategy, clock);
        Assert.True(await Within(engine.StartAsync(Options)));
        clock.Fail = true;

        if (explicitStop)
        {
            await Within(engine.StopAsync());
        }
        else
        {
            finishWork.SetResult();
            await Within(cleanup.Task);
            await Within(engine.StopAsync());
        }

        Assert.Equal(SessionState.Faulted, engine.Snapshot.State);
        Assert.Same(clock.Failure, engine.Snapshot.Failure);
        Assert.True(engine.GetStatus().CanStart);
        Assert.Equal(1, strategy.Stops);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExpirationAndExplicitStopShareCleanup(bool expireFirst)
    {
        FakeTimeProvider clock = new();
        TimeSpan duration = TimeSpan.FromSeconds(30);
        TaskCompletionSource runEntered = Gate();
        TaskCompletionSource canceled = Gate();
        TaskCompletionSource finishWork = Gate();
        StrategyDouble strategy = new()
        {
            OnRun = async token =>
            {
                using CancellationTokenRegistration registration = token.Register(canceled.SetResult);
                runEntered.SetResult();
                await finishWork.Task;
            }
        };
        SessionEngine engine = CreateEngine(strategy, clock);
        Assert.True(await Within(engine.StartAsync(new SessionOptions(Options.Mode, duration))));
        await Within(runEntered.Task);

        if (expireFirst)
        {
            clock.Advance(duration);
            await Within(canceled.Task);
        }

        Task stop = engine.StopAsync();
        await Within(canceled.Task);
        if (!expireFirst)
        {
            clock.Advance(duration);
        }

        Assert.Equal(SessionState.Stopping, engine.Snapshot.State);
        Assert.Equal(expireFirst ? duration : TimeSpan.Zero, engine.Snapshot.Elapsed);
        Assert.False(stop.IsCompleted);
        finishWork.SetResult();
        await Within(stop);

        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
        Assert.Equal(1, strategy.Stops);
    }

    private sealed class FailingClock : TimeProvider
    {
        private volatile bool _fail;

        public bool Fail { set => _fail = value; }
        public InvalidOperationException Failure { get; } = new("The timestamp is unavailable.");

        public override long GetTimestamp() => _fail ? throw Failure : base.GetTimestamp();
    }

    private static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static Task Within(Task task) => task.WaitAsync(TestLimit, TestContext.Current.CancellationToken);

    private static Task<T> Within<T>(Task<T> task) => task.WaitAsync(TestLimit, TestContext.Current.CancellationToken);

    private static Task WaitForCancellation(CancellationToken token) => Task.Delay(Timeout.InfiniteTimeSpan, token);

    private sealed class StrategyDouble : ISessionStrategy
    {
        private int _starts;
        private int _runs;
        private int _stops;

        public int Starts => Volatile.Read(ref _starts);
        public int Runs => Volatile.Read(ref _runs);
        public int Stops => Volatile.Read(ref _stops);

        public Func<SessionOptions, CancellationToken, Task> OnStart { get; init; } = (_, _) => Task.CompletedTask;
        public Func<CancellationToken, Task> OnRun { get; set; } = WaitForCancellation;
        public Func<Task> OnStop { get; init; } = () => Task.CompletedTask;

        public Task StartAsync(SessionOptions options, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _starts);
            return OnStart(options, cancellationToken);
        }

        public Task RunAsync(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _runs);
            return OnRun(cancellationToken);
        }

        public Task StopAsync()
        {
            Interlocked.Increment(ref _stops);
            return OnStop();
        }
    }
}
