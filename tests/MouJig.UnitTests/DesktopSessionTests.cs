using System.Windows.Forms;
using Microsoft.Extensions.Time.Testing;
using MouJig.Application;
using MouJig.Core;
using MouJig.Desktop;
using MouJig.Infrastructure.Windows;
using Xunit;

namespace MouJig.UnitTests;

public sealed class DesktopSessionTests
{
    private static readonly SessionSettings Defaults = SessionSettings.Default;
    private static readonly SessionSettings Awake = Defaults with
    {
        Mode = SessionMode.KeepAwake,
        KeepDisplayOn = true,
        MaximumDuration = null
    };

    [Fact]
    public void DefaultsMatchR1AndPresentationDoesNotActivateEitherMode()
    {
        Assert.Equal(SessionMode.MouseJiggler, Defaults.Mode);
        Assert.Equal(TimeSpan.FromSeconds(30), Defaults.Interval);
        Assert.Equal(2, Defaults.Displacement);
        Assert.Equal(TimeSpan.FromMinutes(30), Defaults.MaximumDuration);
        Assert.False(Defaults.KeepDisplayOn);

        Desk desk = new();
        SessionDisplay display = desk.Desktop.GetDisplay();
        Assert.Equal(SessionState.Stopped, display.State);
        Assert.True(display.CanConfigure);
        Assert.Equal(SessionCommand.Start, display.Command);
        Assert.Equal("Start session", display.Action);
        Assert.Null(display.Elapsed);
        Assert.Null(display.Error);
        Assert.Empty(desk.MouseOptions);
        Assert.Empty(desk.AwakeOptions);
    }

    [Fact]
    public async Task MinimizingAndRestoringKeepsTheCurrentSessionAndItsClock()
    {
        Desk desk = new();
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Defaults));
        WindowPlacement placement = new();
        Assert.False(placement.HideOnResize(FormWindowState.Maximized));
        Assert.True(placement.HideOnResize(FormWindowState.Minimized));
        desk.Clock.Advance(TimeSpan.FromSeconds(17));
        Assert.Equal(FormWindowState.Maximized, placement.RestoreState);
        Assert.False(placement.HideOnResize(placement.RestoreState));

        SessionDisplay display = desk.Desktop.GetDisplay();
        Assert.Equal(SessionState.Running, display.State);
        Assert.Equal("00:00:17", display.Elapsed);
        Assert.Single(desk.MouseOptions);
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Stop, Defaults));
    }

    [Fact]
    public async Task TrayAndWindowUseTheLatestSettingsAndOneSessionSlot()
    {
        Desk desk = new();
        SessionSettings selection = Awake with { MaximumDuration = TimeSpan.FromHours(2) };
        TrayDisplay tray = TrayDisplay.From(desk.Desktop.GetDisplay(), selection.Mode);
        Assert.Equal("Stopped · Keep Awake", tray.Status);
        await Within(desk.Desktop.ExecuteActionAsync(tray.Command!.Value, selection));
        Assert.True(Assert.Single(desk.AwakeOptions).KeepDisplayOn);
        Assert.Equal(selection.MaximumDuration, desk.Engine.Snapshot.Options?.MaximumDuration);

        // A Start displayed by another surface before admission cannot supersede the session.
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Defaults));
        Assert.Empty(desk.MouseOptions);
        SessionDisplay window = desk.Desktop.GetDisplay();
        tray = TrayDisplay.From(window, Defaults.Mode);
        Assert.Equal("Running · Keep Awake", tray.Status);
        Assert.Equal(TrayIconKind.Awake, tray.Icon);
        Assert.Equal(window.Command, tray.Command);
        Assert.Equal(window.Action, tray.Action);
        await Within(desk.Desktop.ExecuteActionAsync(tray.Command!.Value, selection));
        Assert.Equal("Stopped · Keep Awake", TrayDisplay.From(desk.Desktop.GetDisplay(), selection.Mode).Status);
    }

    [Theory]
    [InlineData(SessionState.Stopped, null, "Start", "Start session", "Stopped", "Stopped · Mouse Jiggler")]
    [InlineData(SessionState.Starting, SessionMode.KeepAwake, "Stop", "Cancel startup", "Transition", "Starting · Keep Awake")]
    [InlineData(SessionState.Running, SessionMode.MouseJiggler, "Stop", "Stop session", "Mouse", "Running · Mouse Jiggler")]
    [InlineData(SessionState.Stopping, SessionMode.KeepAwake, null, "Stopping…", "Transition", "Stopping · Keep Awake")]
    [InlineData(SessionState.Faulted, SessionMode.KeepAwake, null, "Session unavailable", "Faulted", "Faulted · Keep Awake")]
    [InlineData(SessionState.Faulted, SessionMode.KeepAwake, "Start", "Start session", "Faulted", "Faulted · Keep Awake")]
    public void TrayStatusUsesTheEngineStateAndSharedCommand(SessionState state, SessionMode? mode, string? command,
        string action, string icon, string status)
    {
        SessionCommand? intent = command is null ? null : Enum.Parse<SessionCommand>(command);
        SessionDisplay display = new(state, null, action, false, intent, null, null, mode);
        TrayDisplay tray = TrayDisplay.From(display, SessionMode.MouseJiggler);
        Assert.Equal(status, tray.Status);
        Assert.Equal(action, tray.Action);
        Assert.Equal(intent, tray.Command);
        Assert.Equal(icon, tray.Icon.ToString());
        Assert.True($"MouJig · {tray.Status}".Length <= 63);
    }

    [Fact]
    public async Task ConsecutiveSessionsUseIndependentModesAndCurrentOptions()
    {
        Desk desk = new();
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Defaults));
        Assert.Equal(SessionState.Running, desk.Desktop.GetDisplay().State);
        Assert.Equal("Stop session", desk.Desktop.GetDisplay().Action);
        Assert.False(desk.Desktop.GetDisplay().CanConfigure);
        Assert.Equal(TimeSpan.FromMinutes(30), desk.Engine.Snapshot.Options?.MaximumDuration);
        Assert.Empty(desk.AwakeOptions);

        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Awake));
        Assert.Empty(desk.AwakeOptions);
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Stop, Defaults));
        Assert.Equal(SessionState.Stopped, desk.Desktop.GetDisplay().State);
        Assert.True(desk.Desktop.GetDisplay().CanConfigure);

        SessionSettings changed = Defaults with { Interval = TimeSpan.FromMinutes(5), Displacement = 4 };
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, changed));
        Assert.Equal(TimeSpan.FromSeconds(30), desk.MouseOptions[0].Interval);
        Assert.Equal(2, desk.MouseOptions[0].DisplacementPixels);
        Assert.Equal(TimeSpan.FromMinutes(5), desk.MouseOptions[1].Interval);
        Assert.Equal(4, desk.MouseOptions[1].DisplacementPixels);
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Stop, changed));

        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Awake));
        Assert.True(Assert.Single(desk.AwakeOptions).KeepDisplayOn);
        Assert.Equal(SessionMode.KeepAwake, desk.Engine.Snapshot.Options?.Mode);
        Assert.Null(desk.Engine.Snapshot.Options?.MaximumDuration);
        Assert.Equal(2, desk.MouseOptions.Count);
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Stop, Awake));
    }

    [Fact]
    public async Task PreparedStrategiesStillCompeteForOneSessionSlot()
    {
        SessionEngine engine = new();
        TaskCompletionSource begin = Gate();
        TaskCompletionSource startupEntered = Gate();
        TaskCompletionSource releaseStartup = Gate();

        Task HoldStartup(CancellationToken _)
        {
            startupEntered.SetResult();
            return releaseStartup.Task;
        }

        Strategy mouse = new() { Start = HoldStartup };
        Strategy awake = new() { Start = HoldStartup };

        async Task<bool> StartTogetherAsync(SessionSettings settings, Strategy strategy)
        {
            await begin.Task;
            return await engine.StartAsync(settings.CreateSessionOptions(), strategy);
        }

        Task<bool> first = StartTogetherAsync(Defaults, mouse);
        Task<bool> second = StartTogetherAsync(Awake, awake);
        begin.SetResult();
        Task<bool> rejected = await Within(Task.WhenAny(first, second));
        Assert.False(await Within(rejected));
        await Within(startupEntered.Task);
        Assert.Equal(1, mouse.Starts + awake.Starts);
        Assert.False(engine.GetStatus().CanStart);
        releaseStartup.SetResult();
        Assert.Single(await Within(Task.WhenAll(first, second)), accepted => accepted);
        await Within(engine.StopAsync());
        Assert.Equal(1, mouse.Stops + awake.Stops);
    }

    [Fact]
    public async Task CancelStartupAndStoppingRemainLockedUntilCleanupEnds()
    {
        TaskCompletionSource cleanupStarted = Gate();
        TaskCompletionSource releaseCleanup = Gate();
        Desk desk = new(new Strategy
        {
            Start = WaitForCancellation,
            Stop = () =>
            {
                cleanupStarted.SetResult();
                return releaseCleanup.Task;
            }
        });

        Task starting = desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Defaults);
        SessionDisplay display = desk.Desktop.GetDisplay();
        Assert.Equal("Cancel startup", display.Action);
        Assert.Equal(SessionCommand.Stop, display.Command);
        Assert.Equal(SessionState.Starting, display.State);
        Assert.False(display.CanConfigure);

        Task stopping = desk.Desktop.ExecuteActionAsync(SessionCommand.Stop, Defaults);
        await Within(cleanupStarted.Task);
        display = desk.Desktop.GetDisplay();
        Assert.Equal(SessionState.Stopping, display.State);
        Assert.Equal("Stopping…", display.Action);
        Assert.Null(display.Command);
        Assert.False(display.CanConfigure);
        Assert.False(stopping.IsCompleted);
        releaseCleanup.SetResult();
        await Within(Task.WhenAll(starting, stopping));
        Assert.Equal(SessionState.Stopped, desk.Desktop.GetDisplay().State);
    }

    [Fact]
    public async Task ExpirationDisablesStaleStopAndAnIndefiniteSessionDisplaysTotalHours()
    {
        TaskCompletionSource cleanupStarted = Gate();
        TaskCompletionSource releaseCleanup = Gate();
        Desk desk = new(new Strategy
        {
            Stop = () =>
            {
                cleanupStarted.SetResult();
                return releaseCleanup.Task;
            }
        });
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Defaults));
        desk.Clock.Advance(TimeSpan.FromMinutes(30));
        await Within(cleanupStarted.Task);
        Assert.Equal("00:30:00", desk.Desktop.GetDisplay().Elapsed);
        Task completion = desk.Engine.StopAsync();
        releaseCleanup.SetResult();
        await Within(completion);
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Stop, Defaults));
        Assert.Single(desk.MouseOptions);
        Assert.Equal(SessionState.Stopped, desk.Desktop.GetDisplay().State);

        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Awake));
        desk.Clock.Advance(new TimeSpan(27, 3, 4));
        Assert.Equal(SessionState.Running, desk.Desktop.GetDisplay().State);
        Assert.Equal("27:03:04", desk.Desktop.GetDisplay().Elapsed);
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Stop, Awake));
    }

    [Fact]
    public async Task StartupErrorWithSuccessfulCleanupIsPresentedAndAllowsRecovery()
    {
        InvalidOperationException fault = new("Startup detail");
        Desk desk = new(new Strategy { Start = _ => Task.FromException(fault) });

        Exception observed = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Defaults)));
        Assert.Same(fault, observed);
        SessionDisplay display = desk.Desktop.GetDisplay();
        Assert.Equal(SessionState.Faulted, display.State);
        Assert.Equal("The session ended with an error.", display.Error);
        Assert.Same(fault, display.Failure);
        Assert.True(display.CanConfigure);
        Assert.Equal(SessionCommand.Start, display.Command);

        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Awake));
        Assert.Null(desk.Desktop.GetDisplay().Failure);
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Stop, Awake));
    }

    [Fact]
    public async Task CloseCanBeCanceledAndWaitsForCleanupWithoutReentrancy()
    {
        TaskCompletionSource releaseCleanup = Gate();
        Strategy strategy = new() { Stop = () => releaseCleanup.Task };
        Desk desk = new(strategy);
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Defaults));

        Assert.False(await Within(desk.Desktop.CloseAsync(() => false, UnexpectedPrompt)));
        Assert.Equal(SessionState.Running, desk.Desktop.GetDisplay().State);
        Assert.Equal(0, strategy.Stops);

        Task<bool> closing = desk.Desktop.CloseAsync(() => true, UnexpectedPrompt);
        Assert.True(desk.Desktop.IsClosing);
        Assert.False(closing.IsCompleted);
        Assert.Equal(SessionState.Stopping, desk.Desktop.GetDisplay().State);
        Assert.False(await Within(desk.Desktop.CloseAsync(UnexpectedPrompt, UnexpectedPrompt)));
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Awake));
        Assert.Empty(desk.AwakeOptions);
        releaseCleanup.SetResult();
        Assert.True(await Within(closing));
        Assert.Equal(1, strategy.Stops);
        Assert.Equal(SessionState.Stopped, desk.Desktop.GetDisplay().State);
        Assert.False(desk.Desktop.GetDisplay().CanConfigure);
    }

    [Fact]
    public async Task CloseDuringStartupCancelsStartupAndWaitsForRelease()
    {
        Strategy strategy = new() { Start = WaitForCancellation };
        Desk desk = new(strategy);
        Task starting = desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Defaults);

        Assert.True(await Within(desk.Desktop.CloseAsync(() => true, UnexpectedPrompt)));
        await Within(starting);
        Assert.Equal(1, strategy.Stops);
        Assert.Equal(SessionState.Stopped, desk.Desktop.GetDisplay().State);
    }

    [Fact]
    public async Task FailedCleanupLocksAllModesAndRequiresExplicitExitDecision()
    {
        InvalidOperationException fault = new("Cleanup detail");
        Strategy mouse = new() { Stop = () => Task.FromException(fault) };
        Desk desk = new(mouse);
        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Defaults));

        bool warned = false;
        Assert.False(await Within(desk.Desktop.CloseAsync(() => true, () =>
        {
            warned = true;
            Assert.Same(fault, desk.Desktop.GetDisplay().Failure);
            return false;
        })));
        Assert.True(warned);
        SessionDisplay display = desk.Desktop.GetDisplay();
        Assert.Equal(SessionState.Faulted, display.State);
        Assert.Equal("Resource cleanup could not be confirmed.", display.Error);
        Assert.Equal("Session unavailable", display.Action);
        Assert.Null(display.Command);
        Assert.False(display.CanConfigure);
        Assert.False(desk.Desktop.IsClosing);

        await Within(desk.Desktop.ExecuteActionAsync(SessionCommand.Start, Awake));
        Assert.Empty(desk.AwakeOptions);
        Strategy rejected = new();
        Assert.False(await Within(desk.Engine.StartAsync(Awake.CreateSessionOptions(), rejected)));
        Assert.Equal(0, rejected.Starts);
        Assert.True(await Within(desk.Desktop.CloseAsync(UnexpectedPrompt, () => true)));
        Assert.Equal(1, mouse.Stops);
        Assert.Same(fault, desk.Desktop.GetDisplay().Failure);
    }

    private static bool UnexpectedPrompt() => throw new InvalidOperationException("Unexpected exit prompt.");

    private static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static Task Within(Task task) =>
        task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

    private static Task<T> Within<T>(Task<T> task) =>
        task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

    private static Task WaitForCancellation(CancellationToken token) => Task.Delay(Timeout.InfiniteTimeSpan, token);

    private sealed class Desk
    {
        public Desk(Strategy? mouse = null)
        {
            Engine = new SessionEngine(new Dictionary<SessionMode, ISessionStrategy>(), Clock);
            Desktop = new DesktopSession(Engine, options =>
            {
                MouseOptions.Add(options);
                return mouse ?? new Strategy();
            }, options =>
            {
                AwakeOptions.Add(options);
                return new Strategy();
            });
        }

        public FakeTimeProvider Clock { get; } = new();
        public SessionEngine Engine { get; }
        public DesktopSession Desktop { get; }
        public List<MouseJigglerOptions> MouseOptions { get; } = [];
        public List<KeepAwakeOptions> AwakeOptions { get; } = [];
    }

    private sealed class Strategy : ISessionStrategy
    {
        public int Starts { get; private set; }
        public int Stops { get; private set; }
        public Func<CancellationToken, Task> Start { get; init; } = _ => Task.CompletedTask;
        public Func<Task> Stop { get; init; } = () => Task.CompletedTask;

        public Task StartAsync(SessionOptions options, CancellationToken cancellationToken)
        {
            Starts++;
            return Start(cancellationToken);
        }

        public Task RunAsync(CancellationToken cancellationToken) => WaitForCancellation(cancellationToken);

        public Task StopAsync()
        {
            Stops++;
            return Stop();
        }
    }
}
