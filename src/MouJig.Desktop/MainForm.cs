using System.Globalization;
using MouJig.Core;

namespace MouJig.Desktop;

public partial class MainForm : Form
{
    private const string MouseDescription = "Small cursor movements during eligible idle intervals.";
    private const string KeepAwakeDescription = "Requests prevention of automatic system sleep.";
    private readonly DesktopSession? _session;
    private readonly PreferencesCoordinator? _preferences;
    private readonly WindowPlacement _placement = new();
    private DesktopTheme? _theme;
    private ReadOnlyOption[] _options = [];
    private ReadOnlyOption? _displayOption;
    private bool? _configurationEditable;
    private bool? _elapsedVisible;
    private SessionState _state;
    private SessionCommand? _displayedCommand;
    private Bitmap? _actionImage;
    private (SessionCommand Command, Color Color, int Dpi)? _actionImageKey;
    private Exception? _commandFailure;
    private Exception? _displayedFailure;
    private bool _allowClose;
    private bool _restoringWindow;
    private bool _applyingPreferences;
    private bool _closing;
    private SettingsForm? _settingsForm;
    private AboutForm? _aboutForm;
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
        versionLabel.Text = $"v{ProductInformation.Version} · MIT";
        _displayOption = new(KeepDisplayOnCheckBox, modeOptions);
        _options =
        [
            new(ModeSelector, content),
            new(IntervalSelector, mouseOptions),
            new(DisplacementSelector, mouseOptions),
            new(DurationSelector, content),
            _displayOption
        ];
        foreach (Button button in new[] { SessionActionButton, SettingsButton, AboutButton })
        {
            DesktopTheme.AddButtonFocusIndicator(button);
        }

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
        if ((_settingsForm as Form ?? _aboutForm) is { Visible: true } dialog)
        {
            dialog.Activate();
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

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        UpdateActionIcon();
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

        if (_aboutForm is { } about)
        {
            about.Activate();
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

    internal void OpenAbout()
    {
        if ((_settingsForm as Form ?? _aboutForm) is { } existing)
        {
            existing.Activate();
            return;
        }

        if (_closing || !RestoreWindow())
        {
            return;
        }

        using AboutForm about = new();
        _aboutForm = about;
        try
        {
            about.ShowDialog(this);
        }
        finally
        {
            _aboutForm = null;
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
            PreferencesStatusLabel.AccessibleName = message;
            PreferencesStatusLabel.Visible = message.Length != 0;
            if (message.Length != 0 && PreferencesStatusLabel.IsHandleCreated)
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
            if (_displayOption is { } option)
            {
                option.Slot.Visible = !mouseMode;
            }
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

    private void SettingsButton_Click(object? sender, EventArgs e) => OpenSettings();

    private void AboutButton_Click(object? sender, EventArgs e) => OpenAbout();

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
        if ((_settingsForm as Form ?? _aboutForm) is { } dialog)
        {
            dialog.Activate();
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
        if (_displayedCommand != display.Command)
        {
            _displayedCommand = display.Command;
            theme.StyleButton(SessionActionButton, display.Command);
            UpdateActionIcon();
        }
        if (_state != display.State)
        {
            _state = display.State;
            SessionStatusLabel.Text = _state.ToString();
            SessionStatusLabel.AccessibleName = $"Session status: {_state}";
            SessionStatusLabel.ForeColor = theme.StatusColor(_state);
            statusIcon.Invalidate();
            if (SessionStatusLabel.IsHandleCreated)
            {
                SessionStatusLabel.AccessibilityObject.RaiseLiveRegionChanged();
            }
        }

        // The control's effective visibility also depends on the main window.
        bool showElapsed = display.Elapsed is not null;
        if (_elapsedVisible != showElapsed)
        {
            ElapsedTimeLabel.Visible = showElapsed;
            _elapsedVisible = showElapsed;
        }

        if (display.Elapsed is { } elapsed && ElapsedTimeLabel.Text != elapsed)
        {
            ElapsedTimeLabel.Text = elapsed;
            ElapsedTimeLabel.AccessibleName = $"Elapsed time: {elapsed}";
        }

        if (_configurationEditable != display.CanConfigure)
        {
            _configurationEditable = display.CanConfigure;
            RenderConfiguration(display.CanConfigure);
        }
        SessionActionButton.Enabled = display.Command is not null;
        SettingsButton.Enabled = display.CanConfigure;
        if (SessionActionButton.Text != display.Action)
        {
            SessionActionButton.Text = display.Action;
            SessionActionButton.AccessibleName = display.Action;
        }

        Exception? failure = display.Failure ?? _commandFailure;
        string error = display.Error ?? "MouJig could not complete the command.";
        if (_displayedFailure != failure || (failure is not null && SessionErrorLabel.Text != error))
        {
            _displayedFailure = failure;
            SessionErrorLabel.Text = failure is null ? "" : error;
            errorPanel.Visible = failure is not null;
            if (failure is not null && SessionErrorLabel.IsHandleCreated)
            {
                SessionErrorLabel.AccessibilityObject.RaiseLiveRegionChanged();
            }
        }

        TrayDisplayChanged?.Invoke(TrayDisplay.From(display, SelectedValue<SessionMode>(ModeSelector)));
    }

    private void RenderConfiguration(bool editable)
    {
        content.SuspendLayout();
        try
        {
            _options[0].Render(editable, ModeSelector.Text);
            _options[1].Render(editable, IntervalSelector.Text);
            _options[2].Render(editable, DisplacementSelector.Text);
            _options[3].Render(editable, DurationSelector.Text);
            _options[4].Render(editable, KeepDisplayOnCheckBox.Checked ? "Keep display on: Yes" : "Keep display on: No");
        }
        finally
        {
            content.ResumeLayout(true);
        }
    }

    private void ApplyTheme(DesktopTheme theme)
    {
        _theme = theme;
        BackColor = theme.Background;
        ForeColor = theme.Text;
        statusPanel.BackColor = theme.Surface;
        ElapsedTimeLabel.ForeColor = theme.Text;
        SessionStatusLabel.ForeColor = theme.StatusColor(_state);
        SessionErrorLabel.ForeColor = theme.Faulted;
        PreferencesStatusLabel.ForeColor = theme.Faulted;
        foreach (ComboBox selector in new[] { ModeSelector, IntervalSelector, DisplacementSelector, DurationSelector })
        {
            theme.StyleSelector(selector);
        }

        foreach (ReadOnlyOption option in _options)
        {
            option.ApplyTheme(theme);
        }

        theme.StyleLink(repositoryLink);
        theme.StyleLink(errorDetails);
        theme.StyleButton(SessionActionButton, _displayedCommand);
        theme.StyleButton(SettingsButton);
        theme.StyleButton(AboutButton);
        UpdateActionIcon();
        logo.Invalidate();
        statusIcon.Invalidate();
    }

    private void UpdateActionIcon()
    {
        (SessionCommand Command, Color Color, int Dpi)? key = _displayedCommand is { } command
            ? (command, SessionActionButton.ForeColor, DeviceDpi)
            : null;
        if (key == _actionImageKey)
        {
            return;
        }

        Bitmap? previous = _actionImage;
        _actionImage = key is { } glyph ? DesktopGlyphs.CreateAction(glyph.Command, glyph.Color, glyph.Dpi) : null;
        _actionImageKey = key;
        SessionActionButton.Image = _actionImage;
        previous?.Dispose();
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
            AutoScaleDimensions = new SizeF(96, 96),
            AutoScaleMode = AutoScaleMode.Dpi,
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
        Button close = new()
        {
            Text = "Close",
            DialogResult = DialogResult.Cancel,
            Dock = DockStyle.Bottom,
            Height = 8 * Unit,
            TabIndex = 1
        };
        DesktopTheme.AddButtonFocusIndicator(close);
        DesktopTheme.ApplyToDialog(dialog, theme =>
        {
            details.BackColor = theme.ReadOnlySurface;
            details.ForeColor = theme.Text;
            theme.StyleButton(close);
        });
        dialog.CancelButton = close;
        dialog.Controls.Add(details);
        dialog.Controls.Add(close);
        dialog.ShowDialog(this);
    }

    private void RepositoryLink_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e) =>
        ProductInformation.OpenRepository(this);

    private sealed record Choice<T>(string Label, T Value)
    {
        public override string ToString() => Label;
    }
}
