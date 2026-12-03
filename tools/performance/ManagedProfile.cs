using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using MouJig.Application;
using MouJig.Core;
using MouJig.Desktop;
using MouJig.Infrastructure.Windows;
using App = System.Windows.Forms.Application;

namespace MouJig.Diagnostics;

internal sealed class ManagedProfile(string directory, string scenario, int dialogCycles, bool secondaryDisplay)
{
    private static readonly TimeSpan Guard = TimeSpan.FromSeconds(8);
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly List<string> _renders = ["Scenario,Phase,MonotonicSeconds,RenderMs,TrayEvents,ElapsedChanges,IconChanges,MenuChanges"];
    private readonly List<string> _latencies = ["Phase,Iteration,Milliseconds"];
    private readonly List<string> _observations = ["Case,Iteration,Observed"];
    private readonly List<string> _collections = ["Checkpoint,Gen0,Gen1,Gen2,DisposedDialogs,ReachableDisposedDialogs"];
    private readonly List<WeakReference<Form>> _disposedDialogs = [];
    private readonly SessionEngine _engine = new();
    private readonly PreferencesStore _store = new(Path.Combine(directory, "local", "settings.json"));
    private string _phase = "Setup";
    private int _checkpoint;
    private int _starts;
    private int _stops;
    private bool _pendingWrite;
    private ExperimentForm _window = null!;
    private Strategy _strategy = null!;
    private bool _gateTransitions;

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length != 4 || !Directory.Exists(args[0]) ||
            !int.TryParse(args[2], out int dialogCycles) || dialogCycles is < 1 or > 30 ||
            !bool.TryParse(args[3], out bool secondaryDisplay))
        {
            return 2;
        }

        App.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        App.EnableVisualStyles();
        App.SetCompatibleTextRenderingDefault(false);
        App.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        return new ManagedProfile(args[0], args[1], dialogCycles, secondaryDisplay).Run();
    }

    private int Run()
    {
        SessionMode mode = scenario.StartsWith("PERF-05", StringComparison.Ordinal) ||
            scenario.StartsWith("PERF-06", StringComparison.Ordinal) ? SessionMode.KeepAwake : SessionMode.MouseJiggler;
        Preferences settings = Preferences.Default with { Session = SessionSettings.Default with { Mode = mode } };
        Directory.CreateDirectory(Path.Combine(directory, "local"));
        using (PreferencesStore.PendingWrite initial = _store.Prepare(_store.Load(), settings))
        {
            initial.Commit();
        }

        App.SetColorMode(DesktopTheme.ColorMode(settings.Appearance));
        StartupRegistration startup = new(App.ExecutablePath, () => new StartupRegistration.Entry(null),
            (_, _) => throw new InvalidOperationException("The profile must not change the Run key."));
        PreferencesCoordinator preferences = new(_store, _store.Load(), startup);
        DesktopSession session = new(_engine, _ => NewStrategy(), _ => NewStrategy());
        using Icon icon = DesktopIcons.Load("app-obsidian");
        using ExperimentForm window = new(session, preferences) { Icon = icon };
        if (secondaryDisplay)
        {
            Rectangle display = Screen.AllScreens.First(screen => !screen.Primary).WorkingArea;
            window.StartPosition = FormStartPosition.Manual;
            window.Location = new Point(display.Left + 50, display.Top + 50);
        }

        _window = window;
        _ = window.Handle;
        using SessionTray tray = new(window);
        ObservePresentation(tray);
        Exception? failure = null;
        window.Shown += (_, _) => window.BeginInvoke(async () =>
        {
            try
            {
                if (scenario == "functional")
                {
                    WriteReady();
                    await RunFunctionalAsync();
                }
                else if (scenario.StartsWith("resources-", StringComparison.Ordinal))
                {
                    WriteReady();
                    await RunResourceIsolationAsync();
                }
                else
                {
                    await StartAsync();
                    if (scenario.StartsWith("PERF-04", StringComparison.Ordinal) ||
                        scenario.StartsWith("PERF-06", StringComparison.Ordinal))
                    {
                        window.WindowState = FormWindowState.Minimized;
                        Check(!window.Visible, "Minimize to tray did not hide the window.");
                    }

                    _phase = window.Visible ? "RunningVisible" : "RunningHidden";
                    WriteReady();
                    await window.StopSignal.Task.WaitAsync(TimeSpan.FromSeconds(150));
                    await StopAsync();
                    _phase = "PostStop";
                    Check(window.RestoreWindow(), "Restore after Stop failed.");
                    Label elapsed = Find<Label>(window, "ElapsedTimeLabel");
                    Check(elapsed.Visible && elapsed.Text == session.GetDisplay().Elapsed,
                        "Restore did not display the elapsed value.");
                    await CheckpointAsync(scenario, 1, "PostStop");
                }
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                _strategy?.ReleaseStart();
                _strategy?.ReleaseStop();
                await _engine.StopAsync();
                window.Close();
            }
        });
        App.Run(window);
        if (_pendingWrite)
        {
            bool saved = _store.Load().Value.Session.Interval == TimeSpan.FromSeconds(10);
            _observations.Add($"ExitPendingWrite,1,{saved}");
            Check(saved, "Normal Exit did not persist the pending edit.");
        }

        File.WriteAllLines(Path.Combine(directory, "renders.csv"), _renders);
        File.WriteAllLines(Path.Combine(directory, "latency.csv"), _latencies);
        File.WriteAllLines(Path.Combine(directory, "observations.csv"), _observations);
        File.WriteAllLines(Path.Combine(directory, "collections.csv"), _collections);
        WriteJson("finished.json", new { Starts = _starts, Stops = _stops, State = _engine.Snapshot.State.ToString() });
        if (failure is not null)
        {
            File.WriteAllText(Path.Combine(directory, "failure.txt"), failure.ToString());
        }

        return failure is null && _starts == _stops ? 0 : 1;
    }

    private Strategy NewStrategy() => _strategy = new Strategy(_gateTransitions,
        () => _starts++, () => _stops++);

    private void ObservePresentation(SessionTray tray)
    {
        var timer = Field<System.Windows.Forms.Timer>(_window, typeof(MainForm), "refreshTimer");
        var notification = Field<NotifyIcon>(tray, typeof(SessionTray), "_notification");
        var menu = notification.ContextMenuStrip!;
        var elapsed = Find<Label>(_window, "ElapsedTimeLabel");
        MethodInfo method = typeof(MainForm).GetMethod("RefreshTimer_Tick", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var render = method.CreateDelegate<EventHandler>(_window);
        int trayEvents = 0;
        int elapsedEvents = 0;
        _window.TrayDisplayChanged += _ => trayEvents++;
        elapsed.TextChanged += (_, _) => elapsedEvents++;
        timer.Tick -= render;
        timer.Tick += (sender, args) =>
        {
            Icon? oldIcon = notification.Icon;
            var previousMenu = MenuState();
            int previousTrayEvents = trayEvents;
            int previousElapsedEvents = elapsedEvents;
            long started = Stopwatch.GetTimestamp();
            render(sender, args);
            double cost = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            bool iconChanged = !ReferenceEquals(oldIcon, notification.Icon);
            bool menuChanged = previousMenu != MenuState();
            _renders.Add(FormattableString.Invariant(
                $"{scenario},{_phase},{_clock.Elapsed.TotalSeconds:F6},{cost:F6},{trayEvents - previousTrayEvents},{elapsedEvents - previousElapsedEvents},{(iconChanged ? 1 : 0)},{(menuChanged ? 1 : 0)}"));
        };

        (string? Action, bool StartStop, bool Settings) MenuState() =>
            (menu.Items["TraySessionAction"]!.Text, menu.Items["TraySessionAction"]!.Enabled,
                menu.Items["TraySettings"]!.Enabled);
    }

    private async Task RunFunctionalAsync()
    {
        _phase = "StoppedVisible";
        await Task.Delay(7000);
        _window.WindowState = FormWindowState.Minimized;
        Check(!_window.Visible, "The functional window remained visible.");
        _phase = "StoppedHidden";
        await Task.Delay(7000);
        Check(_window.RestoreWindow(), "Restore failed.");

        _phase = "RepeatedSessions";
        await RunSessionsAsync();

        _phase = "Dialogs";
        await CheckpointAsync("Dialogs", 0, "Initial");
        for (int cycle = 1; cycle <= 6; cycle++)
        {
            await DialogAsync<SettingsForm>("SettingsButton", "CancelSettingsButton", cycle, "SettingsCancel");
            await DialogAsync<AboutForm>("AboutButton", "AboutCloseButton", cycle, "AboutStopped");
            await StartAsync();
            await DialogAsync<AboutForm>("AboutButton", "AboutCloseButton", cycle, "AboutRunning");
            await StopAsync();
            await CheckpointAsync("Dialogs", cycle, "PostStop");
        }

        _phase = "Responsiveness";
        await DispatchAsync("Stopped", 30);
        _gateTransitions = true;
        for (int cycle = 1; cycle <= 10; cycle++)
        {
            long request = Stopwatch.GetTimestamp();
            Task start = _window.ExecuteSessionActionAsync(SessionCommand.Start);
            await _strategy.StartEntered.Task.WaitAsync(Guard);
            Record("StartDispatchToAcquisition", cycle, request);
            Check(_engine.Snapshot.State == SessionState.Starting, "Start gate failed.");
            await DispatchAsync("Starting", 3);
            long release = Stopwatch.GetTimestamp();
            _strategy.ReleaseStart();
            await start.WaitAsync(Guard);
            Record("AcquisitionReleasedToRunning", cycle, release);
            Check(_engine.Snapshot.State == SessionState.Running, "Running was not reached.");
            await DispatchAsync("Running", 3);

            request = Stopwatch.GetTimestamp();
            Task stop = _window.ExecuteSessionActionAsync(SessionCommand.Stop);
            await _strategy.StopEntered.Task.WaitAsync(Guard);
            Record("StopDispatchToCleanup", cycle, request);
            Check(!stop.IsCompleted && _engine.Snapshot.State == SessionState.Stopping, "Cleanup gate failed.");
            await DispatchAsync("Stopping", 3);
            release = Stopwatch.GetTimestamp();
            _strategy.ReleaseStop();
            await stop.WaitAsync(Guard);
            Record("CleanupReleasedToStopped", cycle, release);
            Check(_engine.Snapshot.State == SessionState.Stopped, "Stop confirmation was not reached.");
        }

        _phase = "Exit";
        Find<ComboBox>(_window, "IntervalSelector").SelectedIndex = 1;
        _pendingWrite = true;
        WriteJson("closing.json", new { Utc = DateTimeOffset.UtcNow, Timestamp = Stopwatch.GetTimestamp() });
    }

    private async Task RunSessionsAsync()
    {
        await CheckpointAsync("RepeatedSessions", 0, "Initial");
        for (int cycle = 1; cycle <= 30; cycle++)
        {
            Find<ComboBox>(_window, "ModeSelector").SelectedIndex = (cycle - 1) % 2;
            await StartAsync();
            await _window.ExecuteSessionActionAsync(SessionCommand.Start);
            Check(_starts == cycle, "Duplicate Start admitted another session.");
            await StopAsync();
            Check(_stops == cycle && Find<ComboBox>(_window, "ModeSelector").Enabled,
                "Cleanup count or editor state did not recover.");
            await CheckpointAsync("RepeatedSessions", cycle, "PostStop");
        }
    }

    private async Task RunResourceIsolationAsync()
    {
        _phase = "Warmup";
        await Task.Delay(5000);
        _phase = "ResourceIsolation";
        if (scenario == "resources-sessions")
        {
            await RunSessionsAsync();
        }
        else
        {
            if (scenario == "resources-about-running")
            {
                await StartAsync();
            }

            await CheckpointAsync(scenario, 0, "Initial");
            for (int cycle = 1; cycle <= dialogCycles; cycle++)
            {
                if (scenario == "resources-settings")
                {
                    await DialogAsync<SettingsForm>("SettingsButton", "CancelSettingsButton", cycle, scenario);
                }
                else
                {
                    await DialogAsync<AboutForm>("AboutButton", "AboutCloseButton", cycle, scenario);
                }

                await Task.Delay(750);
                await CheckpointAsync(scenario, cycle, "Settled");
            }

            if (_engine.Snapshot.State == SessionState.Running)
            {
                await StopAsync();
            }
        }

        _phase = "ResourceIdle";
        await Task.Delay(2000);
        await CheckpointAsync(scenario, 0, "Idle2s");
        await Task.Delay(3000);
        await CheckpointAsync(scenario, 0, "Idle5s");
        await Task.Delay(10000);
        await CheckpointAsync(scenario, 0, "Idle15s");
    }

    private async Task StartAsync()
    {
        await _window.ExecuteSessionActionAsync(SessionCommand.Start).WaitAsync(Guard);
        Check(_engine.Snapshot.State == SessionState.Running, "The test strategy did not enter Running.");
    }

    private async Task StopAsync()
    {
        await _window.ExecuteSessionActionAsync(SessionCommand.Stop).WaitAsync(Guard);
        Check(_engine.Snapshot.State == SessionState.Stopped && _starts == _stops, "The test strategy did not clean up.");
    }

    private async Task DispatchAsync(string phase, int samples)
    {
        for (int index = 0; index < samples; index++)
        {
            int iteration = _latencies.Count;
            await Task.Run(async () =>
            {
                long sent = Stopwatch.GetTimestamp();
                double latency = await _window.InvokeAsync(() => Stopwatch.GetElapsedTime(sent).TotalMilliseconds);
                _latencies.Add(FormattableString.Invariant($"{phase},{iteration},{latency:F6}"));
            }).WaitAsync(Guard);
            await Task.Delay(25);
        }
    }

    private async Task DialogAsync<T>(string opener, string closer, int iteration, string name) where T : Form
    {
        Button button = Find<Button>(_window, opener);
        button.Focus();
        WeakReference<Form>? closedDialog = null;
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _window.BeginInvoke(async () =>
        {
            T? dialog = _window.OwnedForms.OfType<T>().SingleOrDefault();
            try
            {
                Check(dialog is { Visible: true }, "The expected modal dialog did not open.");
                await CheckpointAsync(name, iteration, "Open");
                Find<Button>(dialog!, closer).PerformClick();
                closedDialog = new WeakReference<Form>(dialog!);
                closed.SetResult();
            }
            catch (Exception error)
            {
                dialog?.Close();
                closed.SetException(error);
            }
        });
        button.PerformClick();
        await closed.Task.WaitAsync(Guard);
        if (closedDialog is not null)
        {
            Check(!closedDialog.TryGetTarget(out Form? disposed) || disposed.IsDisposed,
                "The modal dialog was not disposed after returning.");
            _disposedDialogs.Add(closedDialog);
        }

        _observations.Add($"{name}FocusReturn,{iteration},{ReferenceEquals(_window.ActiveControl, button) || button.Focused}");
        _observations.Add($"{name}OwnerFocus,{iteration},{_window.ContainsFocus}");
        await CheckpointAsync(name, iteration, "Closed");
    }

    private async Task CheckpointAsync(string name, int iteration, string phase)
    {
        string signal = $"sample-{++_checkpoint:D3}";
        int reachable = _disposedDialogs.Count(dialog => dialog.TryGetTarget(out _));
        _collections.Add($"{_checkpoint},{GC.CollectionCount(0)},{GC.CollectionCount(1)},{GC.CollectionCount(2)},{_disposedDialogs.Count},{reachable}");
        WriteJson(signal + ".json", new { Name = name, Iteration = iteration, Phase = phase, State = _engine.Snapshot.State.ToString() });
        using CancellationTokenSource deadline = new(Guard);
        while (!File.Exists(Path.Combine(directory, signal + ".ack")))
        {
            await Task.Delay(15, deadline.Token);
        }
    }

    private void WriteReady() => WriteJson("ready.json", new
    {
        Pid = Environment.ProcessId,
        Window = _window.Handle.ToInt64(),
        Dpi = _window.DeviceDpi,
        Dark = App.IsDarkModeEnabled,
        HighContrast = SystemInformation.HighContrast,
        TrayPalette = DesktopIcons.TrayPalette(),
        Power = SystemInformation.PowerStatus.PowerLineStatus.ToString(),
        Mode = _engine.Snapshot.Options?.Mode.ToString(),
        State = _engine.Snapshot.State.ToString(),
        Visible = _window.Visible,
        Displays = Screen.AllScreens.Select(screen => new { screen.Bounds.Width, screen.Bounds.Height, screen.Primary })
    });

    private void WriteJson(string name, object data)
    {
        string path = Path.Combine(directory, name);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(data));
        File.Move(path + ".tmp", path);
    }

    private void Record(string name, int iteration, long started) => _latencies.Add(FormattableString.Invariant(
        $"{name},{iteration},{Stopwatch.GetElapsedTime(started).TotalMilliseconds:F6}"));

    private static T Find<T>(Form owner, string name) where T : Control => (T)owner.Controls.Find(name, true).Single();

    private static T Field<T>(object owner, Type type, string name) =>
        (T)type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner)!;

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class ExperimentForm(DesktopSession session, PreferencesCoordinator preferences) : MainForm(session, preferences)
    {
        private const int StopProfile = 0x8001;
        public TaskCompletionSource StopSignal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == StopProfile)
            {
                StopSignal.TrySetResult();
                return;
            }

            base.WndProc(ref message);
        }
    }

    private sealed class Strategy(bool gated, Action started, Action stopped) : ISessionStrategy
    {
        public TaskCompletionSource StartEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource StopEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private TaskCompletionSource StartGate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private TaskCompletionSource StopGate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task StartAsync(SessionOptions options, CancellationToken token)
        {
            started();
            StartEntered.TrySetResult();
            return gated ? StartGate.Task.WaitAsync(token) : Task.CompletedTask;
        }

        public Task RunAsync(CancellationToken token) => Task.Delay(Timeout.InfiniteTimeSpan, token);

        public async Task StopAsync()
        {
            StopEntered.TrySetResult();
            if (gated)
            {
                await StopGate.Task.ConfigureAwait(false);
            }

            stopped();
        }

        public void ReleaseStart() => StartGate.TrySetResult();
        public void ReleaseStop() => StopGate.TrySetResult();
    }
}
