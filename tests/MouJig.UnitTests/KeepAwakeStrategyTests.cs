using System.ComponentModel;
using Microsoft.Extensions.Time.Testing;
using MouJig.Application;
using MouJig.Core;
using MouJig.Infrastructure.Windows;
using Xunit;

namespace MouJig.UnitTests;

public sealed class KeepAwakeStrategyTests
{
    private static readonly SessionOptions Session = new(SessionMode.KeepAwake);
    private static readonly TimeSpan TestLimit = TimeSpan.FromSeconds(10);
    private static readonly string[] DisplayLifecycle =
        ["Create", "Set SystemRequired", "Set DisplayRequired", "Clear DisplayRequired", "Clear SystemRequired", "Close"];

    [Fact]
    public async Task SystemRequestIsAlwaysSetAndDisplayIsOffByDefault()
    {
        var api = new PowerRequestsDouble();
        var strategy = new KeepAwakeStrategy(new KeepAwakeOptions(), api);

        await strategy.StartAsync(Session, TestToken);
        Assert.Equal(["Create", "Set SystemRequired"], api.Calls);
        await strategy.StopAsync();
        await strategy.StopAsync();

        Assert.Equal(["Create", "Set SystemRequired", "Clear SystemRequired", "Close"], api.Calls);
        Assert.True(Assert.Single(api.Handles).IsClosed);
        Assert.Equal([(nint)1], api.CloseAttempts);
    }

    [Fact]
    public async Task DisplayRequestIsOptionalAndBothCountsUseTheSameHandle()
    {
        var api = new PowerRequestsDouble();
        var strategy = new KeepAwakeStrategy(new KeepAwakeOptions(KeepDisplayOn: true), api);

        await strategy.StartAsync(Session, TestToken);
        Assert.Equal(DisplayLifecycle[..3], api.Calls);
        await strategy.StopAsync();

        Assert.Equal(DisplayLifecycle, api.Calls);
        SafePowerRequestHandle handle = Assert.Single(api.Handles);
        Assert.Equal(4, api.Uses.Count);
        Assert.All(api.Uses, usedHandle => Assert.Same(handle, usedHandle));
        Assert.Equal([(nint)1], api.CloseAttempts);
        Assert.True(handle.IsClosed);
    }

    [Fact]
    public void NullConfigurationAndOtherModesAreRejectedBeforeAcquisition()
    {
        var api = new PowerRequestsDouble();
        Assert.Throws<ArgumentNullException>(() => new KeepAwakeStrategy(null!));
        var strategy = new KeepAwakeStrategy(new KeepAwakeOptions(), api);

        Assert.Throws<ArgumentNullException>(() => { _ = strategy.StartAsync(null!, TestToken); });
        Assert.Throws<ArgumentException>(() => { _ = strategy.StartAsync(new SessionOptions(SessionMode.MouseJiggler), TestToken); });
        Assert.Empty(api.Calls);
    }

    [Theory]
    [InlineData("Create", new[] { "Create" })]
    [InlineData("Set SystemRequired", new[] { "Create", "Set SystemRequired", "Close" })]
    [InlineData("Set DisplayRequired", new[] { "Create", "Set SystemRequired", "Set DisplayRequired", "Clear SystemRequired", "Close" })]
    public async Task FailedStartupReleasesExactlyTheAcquiredResources(string failedOperation, string[] expected)
    {
        var api = new PowerRequestsDouble();
        var error = new Win32Exception(5);
        api.OnOperation = operation =>
        {
            if (operation == failedOperation)
            {
                throw error;
            }
        };
        SessionEngine engine = CreateEngine(new KeepAwakeStrategy(new KeepAwakeOptions(true), api));

        Assert.Same(error, await Assert.ThrowsAsync<Win32Exception>(() => Within(engine.StartAsync(Session))));

        Assert.Equal(expected, api.Calls);
        Assert.All(api.Handles, handle => Assert.True(handle.IsClosed));
        Assert.Equal(api.Handles.Count, api.CloseAttempts.Count);
        Assert.Equal(SessionState.Faulted, engine.Snapshot.State);

        api.OnOperation = null;
        Assert.True(await Within(engine.StartAsync(Session)));
        await Within(engine.StopAsync());
        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
    }

    [Fact]
    public async Task CanceledBeforeStartCreatesNothing()
    {
        var api = new PowerRequestsDouble();
        var strategy = new KeepAwakeStrategy(new KeepAwakeOptions(true), api);
        var canceled = new CancellationToken(true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => strategy.StartAsync(Session, canceled));
        await strategy.StopAsync();
        Assert.Empty(api.Calls);
    }

    [Theory]
    [InlineData("Create", new[] { "Create", "Close" })]
    [InlineData("Set SystemRequired", new[] { "Create", "Set SystemRequired", "Clear SystemRequired", "Close" })]
    [InlineData("Set DisplayRequired", new[] { "Create", "Set SystemRequired", "Set DisplayRequired", "Clear DisplayRequired", "Clear SystemRequired", "Close" })]
    public async Task CancellationBetweenNativeCallsStopsAcquisitionAndPreservesCleanup(string operationToCancel, string[] expected)
    {
        using var cancellation = new CancellationTokenSource();
        var api = new PowerRequestsDouble
        {
            OnOperation = operation =>
            {
                if (operation == operationToCancel)
                {
                    cancellation.Cancel();
                }
            }
        };
        var strategy = new KeepAwakeStrategy(new KeepAwakeOptions(true), api);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => strategy.StartAsync(Session, cancellation.Token));
        await strategy.StopAsync();

        Assert.Equal(expected, api.Calls);
        Assert.True(Assert.Single(api.Handles).IsClosed);
    }

    [Fact]
    public async Task StopDuringNativeStartupWaitsAndSkipsTheDisplayRequest()
    {
        var nativeEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancellationObserved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var finishNativeCall = new ManualResetEventSlim();
        var api = new PowerRequestsDouble
        {
            OnOperation = operation =>
            {
                if (operation == "Set SystemRequired")
                {
                    nativeEntered.SetResult();
                    if (!finishNativeCall.Wait(TestLimit))
                    {
                        throw new TimeoutException("The in-flight native call was never released.");
                    }
                }
            }
        };
        var observed = new ObservedStrategy(new KeepAwakeStrategy(new KeepAwakeOptions(true), api))
        {
            OnStart = token => token.Register(cancellationObserved.SetResult)
        };
        SessionEngine engine = CreateEngine(observed);

        Task<bool> start = engine.StartAsync(Session);
        Task stop;
        try
        {
            await Within(nativeEntered.Task);
            stop = engine.StopAsync();
            await Within(cancellationObserved.Task);
            Assert.False(stop.IsCompleted);
            Assert.Equal(SessionState.Stopping, engine.Snapshot.State);
        }
        finally
        {
            finishNativeCall.Set();
        }

        Assert.False(await Within(start));
        await Within(stop);
        Assert.Equal(["Create", "Set SystemRequired", "Clear SystemRequired", "Close"], api.Calls);
        Assert.False(observed.RunEntered.Task.IsCompleted);
        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
    }

    [Fact]
    public async Task RunWaitsForCancellationWithoutNativeWork()
    {
        using var cancellation = new CancellationTokenSource();
        var api = new PowerRequestsDouble();
        var strategy = new KeepAwakeStrategy(new KeepAwakeOptions(), api);
        await strategy.StartAsync(Session, TestToken);

        Task work = strategy.RunAsync(cancellation.Token);
        Assert.False(work.IsCompleted);
        await cancellation.CancelAsync();
        OperationCanceledException failure = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Within(work));
        Assert.Equal(cancellation.Token, failure.CancellationToken);
        Assert.True(strategy.RunAsync(cancellation.Token).IsCanceled);
        Assert.Equal(["Create", "Set SystemRequired"], api.Calls);
        await strategy.StopAsync();
    }

    [Fact]
    public async Task EveryCleanupOperationIsAttemptedAndAllFailuresAreReported()
    {
        var displayError = new Win32Exception(5);
        var systemError = new Win32Exception(87);
        var api = new PowerRequestsDouble
        {
            OnOperation = operation =>
            {
                if (operation == "Clear DisplayRequired")
                {
                    throw displayError;
                }

                if (operation == "Clear SystemRequired")
                {
                    throw systemError;
                }
            },
            CloseError = 6
        };
        var strategy = new KeepAwakeStrategy(new KeepAwakeOptions(true), api);
        await strategy.StartAsync(Session, TestToken);

        AggregateException failure = await Assert.ThrowsAsync<AggregateException>(() => Within(strategy.StopAsync()));
        Assert.Collection(failure.InnerExceptions,
            error => Assert.Same(displayError, error),
            error => Assert.Same(systemError, error),
            error => Assert.Equal(6, Assert.IsType<Win32Exception>(error).NativeErrorCode));
        Assert.Same(failure, await Assert.ThrowsAsync<AggregateException>(() => Within(strategy.StopAsync())));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Within(strategy.StartAsync(Session, TestToken)));
        Assert.Equal(DisplayLifecycle, api.Calls);
        Assert.Equal([(nint)1], api.CloseAttempts);
    }

    [Fact]
    public async Task FailedClearIsReportedEvenWhenTheHandleCloses()
    {
        var error = new Win32Exception(5);
        var api = new PowerRequestsDouble
        {
            OnOperation = operation =>
            {
                if (operation == "Clear DisplayRequired")
                {
                    throw error;
                }
            }
        };
        var strategy = new KeepAwakeStrategy(new KeepAwakeOptions(true), api);
        await strategy.StartAsync(Session, TestToken);

        Assert.Same(error, await Assert.ThrowsAsync<Win32Exception>(() => Within(strategy.StopAsync())));
        Assert.Equal(DisplayLifecycle, api.Calls);
        Assert.True(Assert.Single(api.Handles).IsClosed);
        Assert.Equal([(nint)1], api.CloseAttempts);
    }

    [Fact]
    public async Task EngineStopsOnDeadlineAndUsesAFreshHandleForTheNextSession()
    {
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var api = new PowerRequestsDouble { OnClose = () => closed.TrySetResult() };
        var clock = new FakeTimeProvider();
        var observed = new ObservedStrategy(new KeepAwakeStrategy(new KeepAwakeOptions(true), api));
        SessionEngine engine = CreateEngine(observed, clock);
        TimeSpan duration = TimeSpan.FromMinutes(1);

        Assert.True(await Within(engine.StartAsync(new SessionOptions(SessionMode.KeepAwake, duration))));
        await Within(observed.RunEntered.Task);
        Assert.Equal(SessionState.Running, engine.Snapshot.State);
        clock.Advance(duration);
        await Within(closed.Task);
        await Within(engine.StopAsync());
        Assert.Equal(duration, engine.Snapshot.Elapsed);
        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);

        Assert.True(await Within(engine.StartAsync(Session)));
        await Within(engine.StopAsync());
        Assert.Equal(DisplayLifecycle.Concat(DisplayLifecycle), api.Calls);
        Assert.Equal([(nint)1, (nint)2], api.CloseAttempts);
        Assert.All(api.Handles, handle => Assert.True(handle.IsClosed));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ThrowingCancellationCallbackStillAllowsCleanup(bool closeFails)
    {
        var api = new PowerRequestsDouble { CloseError = closeFails ? 6 : null };
        var callbackError = new InvalidOperationException("Cancellation callback failed.");
        var observed = new ObservedStrategy(new KeepAwakeStrategy(new KeepAwakeOptions(true), api))
        {
            OnRun = token => token.Register(() => throw callbackError)
        };
        SessionEngine engine = CreateEngine(observed);

        Assert.True(await Within(engine.StartAsync(Session)));
        await Within(observed.RunEntered.Task);
        if (closeFails)
        {
            Win32Exception closeFailure = await Assert.ThrowsAsync<Win32Exception>(() => Within(engine.StopAsync()));
            Assert.Equal(6, closeFailure.NativeErrorCode);
            Assert.False(await Within(engine.StartAsync(Session)));
            Assert.Same(closeFailure, await Assert.ThrowsAsync<Win32Exception>(() => Within(engine.StopAsync())));
        }
        else
        {
            await Within(engine.StopAsync());
            Assert.True(Assert.Single(api.Handles).IsClosed);
        }

        Assert.Equal(SessionState.Faulted, engine.Snapshot.State);
        Assert.Contains(callbackError, new AggregateException(engine.Snapshot.Failure!).Flatten().InnerExceptions);
        Assert.Equal(DisplayLifecycle, api.Calls);
        Assert.Equal([(nint)1], api.CloseAttempts);
    }

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    private static Task Within(Task task) => task.WaitAsync(TestLimit, TestToken);

    private static Task<T> Within<T>(Task<T> task) => task.WaitAsync(TestLimit, TestToken);

    private static SessionEngine CreateEngine(ISessionStrategy strategy, TimeProvider? time = null) =>
        new(new Dictionary<SessionMode, ISessionStrategy> { [SessionMode.KeepAwake] = strategy }, time);

    private sealed class ObservedStrategy(ISessionStrategy inner) : ISessionStrategy
    {
        public Action<CancellationToken>? OnStart { get; init; }
        public Action<CancellationToken>? OnRun { get; init; }
        public TaskCompletionSource RunEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task StartAsync(SessionOptions options, CancellationToken cancellationToken)
        {
            OnStart?.Invoke(cancellationToken);
            return inner.StartAsync(options, cancellationToken);
        }

        public Task RunAsync(CancellationToken cancellationToken)
        {
            OnRun?.Invoke(cancellationToken);
            Task work = inner.RunAsync(cancellationToken);
            RunEntered.TrySetResult();
            return work;
        }

        public Task StopAsync() => inner.StopAsync();
    }

    private sealed class PowerRequestsDouble : IPowerRequests
    {
        public List<string> Calls { get; } = [];
        public List<SafePowerRequestHandle> Handles { get; } = [];
        public List<SafePowerRequestHandle> Uses { get; } = [];
        public List<nint> CloseAttempts { get; } = [];
        public Action<string>? OnOperation { get; set; }
        public Action? OnClose { get; init; }
        public int? CloseError { get; init; }

        public SafePowerRequestHandle Create()
        {
            Record("Create");
            var handle = new SafePowerRequestHandle(Handles.Count + 1, Close);
            Handles.Add(handle);
            return handle;
        }

        public void Set(SafePowerRequestHandle request, PowerRequestType type)
        {
            Uses.Add(request);
            Record($"Set {type}");
        }

        public void Clear(SafePowerRequestHandle request, PowerRequestType type)
        {
            Uses.Add(request);
            Record($"Clear {type}");
        }

        private int? Close(nint handle)
        {
            Calls.Add("Close");
            CloseAttempts.Add(handle);
            OnClose?.Invoke();
            return CloseError;
        }

        private void Record(string operation)
        {
            Calls.Add(operation);
            OnOperation?.Invoke(operation);
        }
    }
}
