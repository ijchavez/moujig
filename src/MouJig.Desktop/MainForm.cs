using System.Diagnostics;
using System.Globalization;
using MouJig.Core;

namespace MouJig.Desktop;

public partial class MainForm : Form
{
    private const string MouseDescription = "Small cursor movements during eligible idle intervals.";
    private const string KeepAwakeDescription = "Requests prevention of automatic system sleep.";
    private const string RepositoryUrl = "https://github.com/ijchavez/moujig";

    private readonly DesktopSession? _session;
    private readonly PreferencesCoordinator? _preferences;
    private readonly WindowPlacement _placement = new();
    private DesktopTheme? _theme;
    private SessionState _state;
    private SessionCommand? _displayedCommand;
    private Exception? _commandFailure;
    private Exception? _displayedFailure;
    private bool _allowClose;
    private bool _restoringWindow;
    private bool _applyingPreferences;
    private bool _closing;
    private SettingsForm? _settingsForm;
    private HotkeyWindow? _hotkeyWindow;
    private System.Windows.Forms.Timer? _saveTimer;
    private Task _operationalSave = Task.CompletedTask;

    internal event Action<TrayDisplay>? TrayDisplayChanged;
    internal bool ExitedWithUnconfirmedCleanup { get; private set; }

    public MainForm()
    {
        InitializeComponent();
    }

    internal MainForm(DesktopSession session, PreferencesCoordinator preferences) : this()
    {
        _session = session;
        _preferences = preferences;
        string version = System.Windows.Forms.Application.ProductVersion.Split('+', 2)[0];
        versionLabel.Text = $"v{version} · MIT";

        SessionSettings saved = preferences.Current.Session;
        SetChoices(IntervalSelector, saved.Interval, SessionSettings.Intervals.Select(interval =>
            new Choice<TimeSpan>(interval.TotalSeconds <= 60
                ? FormattableString.Invariant($"{interval.TotalSeconds} seconds")
                : FormattableString.Invariant($"{interval.TotalMinutes} minutes"), interval)).ToArray());
        SetChoices(DisplacementSelector, saved.Displacement, SessionSettings.Displacements.Select(displacement =>
            new Choice<int>(FormattableString.Invariant($"{displacement} px"), displacement)).ToArray());
        SetChoices(DurationSelector, saved.MaximumDuration, SessionSettings.Durations.Select(duration =>
            new Choice<TimeSpan?>(DurationLabel(duration), duration)).ToArray());
        KeepDisplayOnCheckBox.Checked = saved.KeepDisplayOn;
        SetChoices(ModeSelector, saved.Mode,
            new Choice<SessionMode>("Mouse Jiggler", SessionMode.MouseJiggler),
            new Choice<SessionMode>("Keep Awake", SessionMode.KeepAwake));

        _saveTimer = new System.Windows.Forms.Timer(components) { Interval = 450 };
        _saveTimer.Tick += SaveTimer_Tick;
        foreach (ComboBox selector in new[] { ModeSelector, IntervalSelector, DisplacementSelector, DurationSelector })
        {
            selector.SelectedIndexChanged += OperationalSettingsChanged;
        }

        KeepDisplayOnCheckBox.CheckedChanged += OperationalSettingsChanged;
        ApplyTheme(DesktopTheme.FromWindows());
        RenderSession();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_preferences is { } preferences && _hotkeyWindow is null)
        {
            _hotkeyWindow = new HotkeyWindow(ExecuteHotkey);
            preferences.InitializeIntegrations(_hotkeyWindow.Registration);
            RenderPreferencesStatus();
            refreshTimer.Start();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_preferences is { } preferences && !_restoringWindow &&
            _placement.HideOnResize(WindowState, preferences.Current.MinimizeToTray))
        {
            // A hidden top-level window has no taskbar entry. Keep its handle for IPC.
            Hide();
        }
    }

    internal bool RestoreWindow()
    {
        if (IsDisposed || Disposing || _allowClose)
        {
            return false;
        }

        if (!Visible || WindowState == FormWindowState.Minimized)
        {
            _restoringWindow = true;
            try
            {
                // WinForms applies WindowState to the native window once the form is visible.
                Show();
                WindowState = _placement.RestoreState;
            }
            finally
            {
                _restoringWindow = false;
            }
        }

        // Windows may decline focus. A visible, restored form is enough to acknowledge delivery.
        if (_settingsForm is { Visible: true } settings)
        {
            settings.Activate();
        }
        else
        {
            Activate();
        }

        return Visible && WindowState != FormWindowState.Minimized;
    }

    protected override void OnSystemColorsChanged(EventArgs e)
    {
        base.OnSystemColorsChanged(e);
        if (_theme is { } theme && (theme.HighContrast || SystemInformation.HighContrast))
        {
            ApplyTheme(DesktopTheme.FromWindows());
            RenderSession();
        }
    }

    private SessionSettings ReadSettings() => new(
        SelectedValue<SessionMode>(ModeSelector),
        SelectedValue<TimeSpan>(IntervalSelector),
        SelectedValue<int>(DisplacementSelector),
        SelectedValue<TimeSpan?>(DurationSelector),
        KeepDisplayOnCheckBox.Checked);

    private static void SetChoices<T>(ComboBox selector, T initial, params Choice<T>[] choices)
    {
        selector.Items.AddRange(choices);
        SelectValue(selector, initial);
    }

    private static string DurationLabel(TimeSpan? duration) => duration switch
    {
        null => "Until manually stopped",
        { TotalMinutes: < 60 } value => value.TotalMinutes.ToString(CultureInfo.InvariantCulture) + " minutes",
        { TotalHours: 1 } => "1 hour",
        { } value => value.TotalHours.ToString(CultureInfo.InvariantCulture) + " hours"
    };

    private static void SelectValue<T>(ComboBox selector, T value) =>
        selector.SelectedItem = selector.Items.OfType<Choice<T>>()
            .Single(choice => EqualityComparer<T>.Default.Equals(choice.Value, value));

    private static T SelectedValue<T>(ComboBox selector) => ((Choice<T>)selector.SelectedItem!).Value;

    private void OperationalSettingsChanged(object? sender, EventArgs e)
    {
        if (_applyingPreferences || _preferences is not { } preferences || !CanOpenSettings())
        {
            return;
        }

        preferences.SetSession(ReadSettings());
        _saveTimer!.Stop();
        _saveTimer.Start();
    }

    private async void SaveTimer_Tick(object? sender, EventArgs e)
    {
        _saveTimer!.Stop();
        await FlushOperationalAsync();
    }

    private async Task FlushOperationalAsync()
    {
        if (_preferences is not { } preferences)
        {
            return;
        }

        Task previous = _operationalSave;
        _operationalSave = SaveAfterAsync(previous, preferences);
        await _operationalSave;
        if (!IsDisposed)
        {
            RenderPreferencesStatus();
        }
    }

    private static async Task SaveAfterAsync(Task previous, PreferencesCoordinator preferences)
    {
        await previous;
        await preferences.FlushOperationalAsync();
    }

    private bool CanOpenSettings() =>
        _session?.GetDisplay().WithSettingsGate(_settingsForm is not null, _closing).CanConfigure == true;

    internal void OpenSettings()
    {
        if (_settingsForm is { } existing)
        {
            existing.Activate();
            return;
        }

        if (_preferences is not { } preferences || _hotkeyWindow is not { } hotkey || !CanOpenSettings())
        {
            return;
        }

        RestoreWindow();
        _saveTimer!.Stop();
        using SettingsForm settings = new(preferences.Current, preferences.Message, async (draft, recover, startup) =>
        {
            await _operationalSave;
            return await preferences.SaveDraftAsync(draft, recover, startup, hotkey.Registration);
        });
        _settingsForm = settings;
        RenderSession();
        try
        {
            if (settings.ShowDialog(this) == DialogResult.OK)
            {
                ApplySessionSettings(preferences.Current.Session);
            }
        }
        finally
        {
            _settingsForm = null;
            RenderSession();
            RenderPreferencesStatus();
            if (settings.DialogResult != DialogResult.OK)
            {
                _saveTimer.Start();
            }
        }
    }

    private void ApplySessionSettings(SessionSettings settings)
    {
        _applyingPreferences = true;
        try
        {
            SelectValue(IntervalSelector, settings.Interval);
            SelectValue(DisplacementSelector, settings.Displacement);
            SelectValue(DurationSelector, settings.MaximumDuration);
            KeepDisplayOnCheckBox.Checked = settings.KeepDisplayOn;
            SelectValue(ModeSelector, settings.Mode);
        }
        finally
        {
            _applyingPreferences = false;
        }
    }

    private void RenderPreferencesStatus()
    {
        string message = _preferences?.Message ?? "";
        if (PreferencesStatusLabel.Text != message)
        {
            PreferencesStatusLabel.Text = message;
            PreferencesStatusLabel.Visible = message.Length != 0;
            if (PreferencesStatusLabel.Visible)
            {
                PreferencesStatusLabel.AccessibilityObject.RaiseLiveRegionChanged();
            }
        }
    }

    private void ModeSelector_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (ModeSelector.SelectedItem is Choice<SessionMode> choice)
        {
            bool mouseMode = choice.Value == SessionMode.MouseJiggler;
            modeOptions.SuspendLayout();
            modeDescription.Text = mouseMode ? MouseDescription : KeepAwakeDescription;
            mouseOptions.Visible = mouseMode;
            KeepDisplayOnCheckBox.Visible = !mouseMode;
            modeOptions.ResumeLayout(true);
            RenderSession();
        }
    }

    private async void SessionActionButton_Click(object? sender, EventArgs e)
    {
        if (_displayedCommand is { } command)
        {
            await ExecuteSessionActionAsync(command);
        }
    }

    internal async Task ExecuteSessionActionAsync(SessionCommand command)
    {
        if (_session is not { } session ||
            session.GetDisplay().WithSettingsGate(_settingsForm is not null, _closing).Command != command)
        {
            return;
        }

        _commandFailure = null;
        try
        {
            Task action = session.ExecuteActionAsync(command, ReadSettings());
            RenderSession();
            await action;
        }
        catch (Exception exception)
        {
            // The engine retains lifecycle failures. Keep unexpected command failures available too.
            _commandFailure = session.GetDisplay().Failure is null ? exception : null;
        }

        RenderSession();
    }

    private async void ExecuteHotkey()
    {
        if (_session?.GetDisplay().WithSettingsGate(_settingsForm is not null, _closing).Command is { } command)
        {
            await ExecuteSessionActionAsync(command);
        }
    }

    private async void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (e.Cancel || _allowClose || _session is not { } session)
        {
            return;
        }

        e.Cancel = true;
        if (_settingsForm is { } settings)
        {
            settings.Activate();
            return;
        }

        if (_closing || session.IsClosing)
        {
            return;
        }

        _closing = true;
        Task<bool> pending = session.CloseAsync(ConfirmStopAndExit, ConfirmExitWithFailedCleanup);
        RenderSession();
        // Allow the original FormClosing event to finish before issuing a second Close.
        await Task.Yield();
        if (await pending)
        {
            _saveTimer?.Stop();
            await FlushOperationalAsync();
            if (_preferences?.WriteError is { } error)
            {
                RestoreWindow();
                MessageBox.Show(this, error, "Preferences were not saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            _allowClose = true;
            Close();
        }
        else
        {
            _closing = false;
            RenderSession();
        }
    }

    private bool ConfirmStopAndExit()
    {
        RestoreWindow();
        return MessageBox.Show(this, "Stop the session and exit MouJig?", "Exit MouJig",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    private bool ConfirmExitWithFailedCleanup()
    {
        RestoreWindow();
        RenderSession();
        ExitedWithUnconfirmedCleanup = MessageBox.Show(this,
            "MouJig could not confirm that Windows resources were released. Exit anyway? Choose No to review error details.",
            "Session cleanup failed", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        return ExitedWithUnconfirmedCleanup;
    }

    private void RefreshTimer_Tick(object? sender, EventArgs e) => RenderSession();

    internal void RenderSession()
    {
        if (_session is not { } session || _theme is not { } theme || IsDisposed)
        {
            return;
        }

        SessionDisplay display = session.GetDisplay().WithSettingsGate(_settingsForm is not null, _closing);
        _displayedCommand = display.Command;
        if (_state != display.State)
        {
            _state = display.State;
            SessionStatusLabel.Text = _state.ToString();
            SessionStatusLabel.AccessibleName = $"Session status: {_state}";
            statusIcon.Invalidate();
        }

        SessionStatusLabel.ForeColor = theme.StatusColor(_state);
        ElapsedTimeLabel.Visible = display.Elapsed is not null;
        if (display.Elapsed is { } elapsed && ElapsedTimeLabel.Text != elapsed)
        {
            ElapsedTimeLabel.Text = elapsed;
            ElapsedTimeLabel.AccessibleName = $"Elapsed time: {elapsed}";
        }

        ModeSelector.Enabled = mouseOptions.Enabled = KeepDisplayOnCheckBox.Enabled =
            DurationSelector.Enabled = display.CanConfigure;
        SessionActionButton.Enabled = display.Command is not null;
        SettingsButton.Enabled = display.CanConfigure;
        if (SessionActionButton.Text != display.Action)
        {
            SessionActionButton.Text = display.Action;
            SessionActionButton.AccessibleName = display.Action;
        }

        if (!theme.HighContrast)
        {
            SessionActionButton.BackColor = SessionActionButton.Enabled ? theme.Accent : theme.Surface;
            SessionActionButton.ForeColor = SessionActionButton.Enabled ? theme.ActionText : theme.Text;
        }

        _displayedFailure = display.Failure ?? _commandFailure;
        SessionErrorLabel.Text = display.Error ?? "MouJig could not complete the command.";
        errorPanel.Visible = _displayedFailure is not null;
        TrayDisplayChanged?.Invoke(TrayDisplay.From(display, SelectedValue<SessionMode>(ModeSelector)));
    }

    private void ApplyTheme(DesktopTheme theme)
    {
        _theme = theme;
        BackColor = theme.Background;
        ForeColor = theme.Text;
        statusPanel.BackColor = theme.Surface;
        SessionStatusLabel.ForeColor = theme.StatusColor(_state);
        SessionErrorLabel.ForeColor = theme.Faulted;
        PreferencesStatusLabel.ForeColor = theme.Faulted;
        foreach (ComboBox selector in new[] { ModeSelector, IntervalSelector, DisplacementSelector, DurationSelector })
        {
            selector.BackColor = theme.HighContrast ? SystemColors.Window : theme.Surface;
            selector.ForeColor = theme.Text;
        }

        foreach (LinkLabel link in new[] { repositoryLink, errorDetails })
        {
            link.LinkColor = theme.HighContrast ? SystemColors.HotTrack : theme.Accent;
            link.ActiveLinkColor = theme.Text;
        }

        SessionActionButton.FlatStyle = theme.HighContrast ? FlatStyle.System : FlatStyle.Flat;
        SessionActionButton.FlatAppearance.BorderSize = 0;
        SessionActionButton.UseVisualStyleBackColor = theme.HighContrast;
        logo.Invalidate();
        statusIcon.Invalidate();
    }

    private void Logo_Paint(object? sender, PaintEventArgs e)
    {
        if (_theme is { } theme)
        {
            DesktopGlyphs.DrawLogo(e.Graphics, logo.ClientSize, theme);
        }
    }

    private void StatusIcon_Paint(object? sender, PaintEventArgs e)
    {
        if (_theme is { } theme)
        {
            DesktopGlyphs.DrawStatus(e.Graphics, statusIcon.ClientSize, _state, theme.StatusColor(_state));
        }
    }

    private void ErrorDetails_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
    {
        if (_displayedFailure is not { } failure)
        {
            return;
        }

        using Form dialog = new()
        {
            Text = "Session error details",
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(128 * Unit, 68 * Unit),
            MinimizeBox = false,
            ShowInTaskbar = false
        };
        TextBox details = new()
        {
            AccessibleName = "Technical error details",
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Text = failure.ToString()
        };
        dialog.Controls.Add(details);
        dialog.ShowDialog(this);
    }

    private void RepositoryLink_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
    {
        try
        {
            using Process? browser = Process.Start(new ProcessStartInfo(RepositoryUrl) { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, "Windows could not open the repository in a browser.", "Open repository",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private sealed record Choice<T>(string Label, T Value)
    {
        public override string ToString() => Label;
    }
}
