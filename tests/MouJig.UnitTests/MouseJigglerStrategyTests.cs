using System.ComponentModel;
using System.Threading.Channels;
using Microsoft.Extensions.Time.Testing;
using MouJig.Application;
using MouJig.Core;
using MouJig.Infrastructure.Windows;
using Xunit;

namespace MouJig.UnitTests;

public sealed class MouseJigglerStrategyTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan TestLimit = TimeSpan.FromSeconds(10);
    private static readonly SessionOptions MouseSession = new(SessionMode.MouseJiggler);
    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public void OptionsProvideDefaultsAndAcceptInclusiveBounds()
    {
        var defaults = new MouseJigglerOptions();
        Assert.Equal(TimeSpan.FromSeconds(30), defaults.Interval);
        Assert.Equal(2, defaults.DisplacementPixels);
        Assert.Equal(1, new MouseJigglerOptions(Interval, 1).DisplacementPixels);
        Assert.Equal(TimeSpan.FromMinutes(5), new MouseJigglerOptions(TimeSpan.FromMinutes(5), 4).Interval);
    }

    [Theory]
    [InlineData(-1, 2, "interval")]
    [InlineData(4_999, 2, "interval")]
    [InlineData(300_001, 2, "interval")]
    [InlineData(30_000, 0, "displacementPixels")]
    [InlineData(30_000, 5, "displacementPixels")]
    public void OptionsRejectInvalidValues(int milliseconds, int pixels, string parameter)
    {
        TimeSpan interval = TimeSpan.FromMilliseconds(milliseconds);
        Assert.Throws<ArgumentOutOfRangeException>(parameter, () => new MouseJigglerOptions(interval, pixels));
    }

    [Fact]
    public async Task InvalidActivationAndCancellationDoNotReachWindows()
    {
        var mouse = new MouseDouble();
        MouseJigglerStrategy strategy = CreateStrategy(mouse);
        Assert.Throws<ArgumentNullException>(() => new MouseJigglerStrategy(null!));
        Assert.Throws<ArgumentNullException>(() => { _ = strategy.StartAsync(null!, TestToken); });
        Assert.Throws<ArgumentException>(() => { _ = strategy.StartAsync(new SessionOptions(SessionMode.KeepAwake), TestToken); });
        var canceled = new CancellationToken(true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => strategy.StartAsync(MouseSession, canceled));
        await Assert.ThrowsAsync<InvalidOperationException>(() => strategy.RunAsync(TestToken));
        await strategy.StopAsync();
        Assert.Empty(mouse.Calls);
    }

    [Fact]
    public async Task WaitsForFullIntervalsAndConsecutiveSessionsStartFresh()
    {
        var mouse = new MouseDouble();
        var clock = new SchedulingClock();
        SessionEngine engine = CreateEngine(CreateStrategy(mouse, clock), clock);

        Assert.True(await Within(engine.StartAsync(MouseSession)));
        Assert.Equal(Interval, await clock.NextDelay());
        clock.Advance(Interval - TimeSpan.FromMilliseconds(1));
        Assert.Empty(mouse.Calls);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(Interval, await clock.NextDelay());
        Assert.Equal([2], mouse.Moves);

        clock.Advance(Interval);
        Assert.Equal(Interval, await clock.NextDelay());
        Assert.Equal([2, -2], mouse.Moves);
        await Within(engine.StopAsync());
        int callsAtStop = mouse.Calls.Count;
        clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(callsAtStop, mouse.Calls.Count);

        Assert.True(await Within(engine.StartAsync(MouseSession)));
        Assert.Equal(Interval, await clock.NextDelay());
        clock.Advance(Interval);
        Assert.Equal(Interval, await clock.NextDelay());
        await Within(engine.StopAsync());
        Assert.Equal([2, -2, 2], mouse.Moves);
        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
    }

    [Fact]
    public async Task CancellationBeforeFirstAttemptLeavesNoNativeWork()
    {
        var mouse = new MouseDouble();
        var clock = new SchedulingClock();
        SessionEngine engine = CreateEngine(CreateStrategy(mouse, clock), clock);
        Assert.True(await Within(engine.StartAsync(MouseSession)));
        Assert.Equal(Interval, await clock.NextDelay());

        await Within(engine.StopAsync());
        clock.Advance(Interval);

        Assert.Empty(mouse.Calls);
        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
    }

    [Theory]
    [InlineData("Position", false)]
    [InlineData("Send", true)]
    public async Task StopDrainsInFlightCallsAndCancelsTheRest(string blockedCall, bool movementStarted)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var canceled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        var mouse = new MouseDouble
        {
            OnCall = (call, token) =>
            {
                if (call == blockedCall)
                {
                    using CancellationTokenRegistration registration = token.Register(canceled.SetResult);
                    entered.SetResult();
                    if (!release.Wait(TestLimit))
                    {
                        throw new TimeoutException("The native call double was never released.");
                    }
                }
            }
        };
        var clock = new SchedulingClock();
        SessionEngine engine = CreateEngine(CreateStrategy(mouse, clock), clock);
        Assert.True(await Within(engine.StartAsync(MouseSession)));
        Assert.Equal(Interval, await clock.NextDelay());
        clock.Advance(Interval);

        Task stop;
        try
        {
            await Within(entered.Task);
            clock.Advance(Interval * 3);
            Assert.Equal(blockedCall, mouse.Calls[^1]);
            stop = engine.StopAsync();
            await Within(canceled.Task);
            Assert.False(stop.IsCompleted);
            Assert.Equal(SessionState.Stopping, engine.Snapshot.State);
        }
        finally
        {
            release.Set();
        }

        await Within(stop);
        Assert.Equal(blockedCall, mouse.Calls[^1]);
        int callsAtStop = mouse.Calls.Count;
        clock.Advance(Interval);
        Assert.Equal(callsAtStop, mouse.Calls.Count);
        Assert.Equal(movementStarted ? [2] : Array.Empty<int>(), mouse.Moves);
        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
    }

    [Theory]
    [InlineData("Noninteractive")]
    [InlineData("Desktop changed")]
    [InlineData("Foreground unavailable")]
    [InlineData("Recent activity")]
    [InlineData("Failed activity read")]
    [InlineData("Failed final activity read")]
    [InlineData("Future activity")]
    [InlineData("Missing timestamp")]
    [InlineData("Changed activity")]
    [InlineData("Regressed activity")]
    [InlineData("Failed position read")]
    [InlineData("Changed position")]
    [InlineData("Failed clip read")]
    public async Task UnsafeOrUnknownSamplesSkipTheAttempt(string scenario)
    {
        var mouse = new MouseDouble();
        switch (scenario)
        {
            case "Noninteractive":
                mouse.Desktops.Enqueue(false);
                break;
            case "Desktop changed":
                mouse.Desktops = new Queue<bool>([true, false]);
                break;
            case "Foreground unavailable":
                mouse.PointerAvailable = false;
                break;
            case "Recent activity":
                mouse.Activity.Enqueue(new InputActivity(19_999, 20_000));
                break;
            case "Failed activity read":
                mouse.Activity.Enqueue(null);
                break;
            case "Failed final activity read":
                mouse.Activity = new Queue<InputActivity?>([MouseDouble.Idle, null]);
                break;
            case "Future activity":
                mouse.Activity.Enqueue(new InputActivity(20_001, 20_000));
                break;
            case "Missing timestamp":
                mouse.Activity.Enqueue(new InputActivity(0, 20_000));
                break;
            case "Changed activity":
                mouse.Activity = new Queue<InputActivity?>([MouseDouble.Idle, new InputActivity(2_000, 20_000)]);
                break;
            case "Regressed activity":
                mouse.Activity = new Queue<InputActivity?>([MouseDouble.Idle, new InputActivity(999, 20_000)]);
                break;
            case "Failed position read":
                mouse.Positions.Enqueue(null);
                break;
            case "Changed position":
                mouse.Positions = new Queue<CursorPoint?>([mouse.Position, new CursorPoint(1, 0)]);
                break;
            case "Failed clip read":
                mouse.Clip = null;
                break;
        }

        await RunOneAttempt(mouse);

        Assert.NotEmpty(mouse.Calls);
        Assert.DoesNotContain("Send", mouse.Calls);
    }

    [Fact]
    public async Task RecentTickRolloverCanYieldAnUnambiguousIdleSample()
    {
        var mouse = new MouseDouble
        {
            Activity = new Queue<InputActivity?>([
                new InputActivity(uint.MaxValue - 10_000, 0),
                new InputActivity(uint.MaxValue - 10_000, 1)])
        };

        await RunOneAttempt(mouse);

        Assert.Equal([2], mouse.Moves);
    }

    [Theory]
    [InlineData(-50, -50, 2)]
    [InlineData(-1, -50, -2)] // Right margin is on the adjacent monitor.
    [InlineData(-100, -50, 2)] // The left edge is inclusive.
    [InlineData(-101, -50, 0)] // A gap in the layout.
    [InlineData(-50, 0, 0)] // The bottom edge is exclusive.
    public async Task MotionStaysInsideTheSampledMonitor(int x, int y, int expectedDelta)
    {
        var leftMonitor = new ScreenRectangle(-100, -100, 0, 0);
        var rightMonitor = new ScreenRectangle(0, -100, 100, 100);
        var mouse = new MouseDouble
        {
            Position = new CursorPoint(x, y),
            MonitorAt = point => leftMonitor.Contains(point) ? 1 : rightMonitor.Contains(point) ? 2 : 0
        };

        await RunOneAttempt(mouse);

        Assert.Equal(expectedDelta == 0 ? Array.Empty<int>() : [expectedDelta], mouse.Moves);
    }

    [Theory]
    [InlineData(0, -10, 10, 0)]
    [InlineData(0, -16, 16, -2)]
    [InlineData(0, 1, 100, 0)]
    [InlineData(int.MaxValue - 1, int.MaxValue - 32, int.MaxValue, -2)]
    public async Task ConfinedCursorUsesOnlyAFittingDirection(int x, int left, int right, int expectedDelta)
    {
        var mouse = new MouseDouble
        {
            Position = new CursorPoint(x, 0),
            Clip = new ScreenRectangle(left, -1, right, 1)
        };

        await RunOneAttempt(mouse);

        Assert.Equal(expectedDelta == 0 ? Array.Empty<int>() : [expectedDelta], mouse.Moves);
    }

    [Theory]
    [InlineData(0u, 5)]
    [InlineData(0u, 0)]
    [InlineData(2u, 0)]
    public async Task ShortOrInvalidInsertionFaultsWithoutRetryOrRestoration(uint inserted, int error)
    {
        var mouse = new MouseDouble { SendResult = (inserted, error) };
        var clock = new SchedulingClock();
        var strategy = new ObserveCleanup(CreateStrategy(mouse, clock));
        SessionEngine engine = CreateEngine(strategy, clock);
        Assert.True(await Within(engine.StartAsync(MouseSession)));
        Assert.Equal(Interval, await clock.NextDelay());
        clock.Advance(Interval);

        await Within(strategy.CleanedUp.Task);
        await Within(engine.StopAsync());
        Assert.Equal(SessionState.Faulted, engine.Snapshot.State);
        if (inserted == 0)
        {
            Assert.Equal(error, Assert.IsType<Win32Exception>(engine.Snapshot.Failure).NativeErrorCode);
        }
        else
        {
            Assert.IsType<InvalidOperationException>(engine.Snapshot.Failure);
        }

        Assert.Equal([2], mouse.Moves);
        Assert.Equal("Send", mouse.Calls[^1]);
        clock.Advance(Interval);
        Assert.Equal([2], mouse.Moves);

        mouse.SendResult = (1, 0);
        Assert.True(await Within(engine.StartAsync(MouseSession)));
        await Within(engine.StopAsync());
        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DeadlineStopsTheSessionAtEitherSideOfItsFirstMovement(bool moveBeforeDeadline)
    {
        var mouse = new MouseDouble();
        var clock = new SchedulingClock();
        var strategy = new ObserveCleanup(CreateStrategy(mouse, clock));
        SessionEngine engine = CreateEngine(strategy, clock);
        TimeSpan duration = moveBeforeDeadline ? Interval * 1.5 : Interval / 2;
        Assert.True(await Within(engine.StartAsync(new SessionOptions(SessionMode.MouseJiggler, duration))));
        Assert.Equal(duration, await clock.NextDelay());
        Assert.Equal(Interval, await clock.NextDelay());

        if (moveBeforeDeadline)
        {
            clock.Advance(Interval);
            Assert.Equal(Interval, await clock.NextDelay());
            Assert.Equal([2], mouse.Moves);
        }

        clock.Advance(Interval / 2);
        await Within(strategy.CleanedUp.Task);
        await Within(engine.StopAsync());
        int callsAtStop = mouse.Calls.Count;
        clock.Advance(Interval);

        Assert.Equal(callsAtStop, mouse.Calls.Count);
        Assert.Equal(moveBeforeDeadline ? [2] : Array.Empty<int>(), mouse.Moves);
        Assert.Equal(duration, engine.Snapshot.Elapsed);
        Assert.Equal(SessionState.Stopped, engine.Snapshot.State);
    }

    [Fact]
    public async Task PowerAndMouseOperationsBelongToSeparateSessions()
    {
        var mouse = new MouseDouble();
        var power = new PowerDouble();
        var clock = new SchedulingClock();
        var engine = new SessionEngine(new Dictionary<SessionMode, ISessionStrategy>
        {
            [SessionMode.MouseJiggler] = CreateStrategy(mouse, clock),
            [SessionMode.KeepAwake] = new KeepAwakeStrategy(new KeepAwakeOptions(), power)
        }, clock);

        Assert.True(await Within(engine.StartAsync(new SessionOptions(SessionMode.KeepAwake))));
        Assert.False(await Within(engine.StartAsync(MouseSession)));
        clock.Advance(Interval);
        await Within(engine.StopAsync());
        Assert.Empty(mouse.Calls);
        Assert.Equal(["Create", "Set SystemRequired", "Clear SystemRequired", "Close"], power.Calls);

        Assert.True(await Within(engine.StartAsync(MouseSession)));
        Assert.Equal(Interval, await clock.NextDelay());
        clock.Advance(Interval);
        Assert.Equal(Interval, await clock.NextDelay());
        await Within(engine.StopAsync());
        Assert.Equal([2], mouse.Moves);
        Assert.Equal(["Create", "Set SystemRequired", "Clear SystemRequired", "Close"], power.Calls);
    }

    private static async Task RunOneAttempt(MouseDouble mouse)
    {
        var clock = new SchedulingClock();
        SessionEngine engine = CreateEngine(CreateStrategy(mouse, clock), clock);
        Assert.True(await Within(engine.StartAsync(MouseSession)));
        Assert.Equal(Interval, await clock.NextDelay());
        clock.Advance(Interval);
        Assert.Equal(Interval, await clock.NextDelay());
        await Within(engine.StopAsync());
    }

    private static Task Within(Task task) => task.WaitAsync(TestLimit, TestToken);
    private static Task<T> Within<T>(Task<T> task) => task.WaitAsync(TestLimit, TestToken);

    private static MouseJigglerStrategy CreateStrategy(MouseDouble mouse, TimeProvider? time = null) =>
        new(new MouseJigglerOptions(Interval, 2), mouse, time);

    private static SessionEngine CreateEngine(ISessionStrategy strategy, TimeProvider time) =>
        new(new Dictionary<SessionMode, ISessionStrategy> { [SessionMode.MouseJiggler] = strategy }, time);

    private sealed class SchedulingClock : TimeProvider
    {
        private readonly FakeTimeProvider _time = new();
        private readonly Channel<TimeSpan> _scheduled = Channel.CreateUnbounded<TimeSpan>();

        public override long TimestampFrequency => _time.TimestampFrequency;
        public override long GetTimestamp() => _time.GetTimestamp();
        public void Advance(TimeSpan duration) => _time.Advance(duration);
        public Task<TimeSpan> NextDelay() => Within(_scheduled.Reader.ReadAsync(TestToken).AsTask());

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            ITimer timer = _time.CreateTimer(callback, state, dueTime, period);
            _scheduled.Writer.TryWrite(dueTime);
            return timer;
        }
    }

    private sealed class ObserveCleanup(ISessionStrategy inner) : ISessionStrategy
    {
        public TaskCompletionSource CleanedUp { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task StartAsync(SessionOptions options, CancellationToken token) => inner.StartAsync(options, token);
        public Task RunAsync(CancellationToken token) => inner.RunAsync(token);

        public async Task StopAsync()
        {
            await inner.StopAsync();
            CleanedUp.TrySetResult();
        }
    }

    private sealed class MouseDouble : IMouseInput
    {
        public static readonly InputActivity Idle = new(1_000, 20_000);
        public List<string> Calls { get; } = [];
        public List<int> Moves { get; } = [];
        public Queue<bool> Desktops { get; set; } = new();
        public Queue<InputActivity?> Activity { get; set; } = new();
        public Queue<CursorPoint?> Positions { get; set; } = new();
        public bool PointerAvailable { get; set; } = true;
        public CursorPoint Position { get; set; }
        public ScreenRectangle? Clip { get; set; } = new(-200, -200, 200, 200);
        public Func<CursorPoint, nint> MonitorAt { get; init; } = _ => 1;
        public (uint Inserted, int Error) SendResult { get; set; } = (1, 0);
        public Action<string, CancellationToken>? OnCall { get; init; }

        public bool IsInteractiveDesktop(CancellationToken token)
        {
            Record("Desktop", token);
            return !Desktops.TryDequeue(out bool interactive) || interactive;
        }

        public bool IsForegroundPointerAvailable(CancellationToken token)
        {
            Record("Foreground", token);
            return PointerAvailable;
        }

        public bool TryGetActivity(out InputActivity activity, CancellationToken token)
        {
            Record("Activity", token);
            InputActivity? sample = Activity.TryDequeue(out InputActivity? next) ? next : Idle;
            activity = sample.GetValueOrDefault();
            return sample.HasValue;
        }

        public bool TryGetPosition(out CursorPoint position, CancellationToken token)
        {
            Record("Position", token);
            CursorPoint? sample = Positions.TryDequeue(out CursorPoint? next) ? next : Position;
            position = sample.GetValueOrDefault();
            return sample.HasValue;
        }

        public bool TryGetClipBounds(out ScreenRectangle bounds, CancellationToken token)
        {
            Record("Clip", token);
            bounds = Clip.GetValueOrDefault();
            return Clip.HasValue;
        }

        public nint GetMonitorAt(CursorPoint position, CancellationToken token)
        {
            Record("Monitor", token);
            return MonitorAt(position);
        }

        public (uint Inserted, int Error) InsertHorizontalMove(int delta, CancellationToken token)
        {
            Record("Send", token);
            Moves.Add(delta);
            return SendResult;
        }

        private void Record(string call, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Calls.Add(call);
            OnCall?.Invoke(call, token);
        }
    }

    private sealed class PowerDouble : IPowerRequests
    {
        public List<string> Calls { get; } = [];

        public SafePowerRequestHandle Create()
        {
            Calls.Add("Create");
            return new SafePowerRequestHandle(1, _ =>
            {
                Calls.Add("Close");
                return null;
            });
        }

        public void Set(SafePowerRequestHandle request, PowerRequestType type) => Calls.Add($"Set {type}");
        public void Clear(SafePowerRequestHandle request, PowerRequestType type) => Calls.Add($"Clear {type}");
    }
}
