using System.Diagnostics;
using MouJig.Core;

namespace MouJig.Desktop;

public partial class MainForm : Form
{
    private const string MouseDescription = "Small cursor movements during eligible idle intervals.";
    private const string KeepAwakeDescription = "Requests prevention of automatic system sleep.";
    private const string RepositoryUrl = "https://github.com/ijchavez/moujig";

    private readonly DesktopSession? _session;
    private readonly WindowPlacement _placement = new();
    private DesktopTheme? _theme;
    private SessionState _state;
    private SessionCommand? _displayedCommand;
    private Exception? _commandFailure;
    private Exception? _displayedFailure;
    private bool _allowClose;
    private bool _restoringWindow;

    internal event Action<TrayDisplay>? TrayDisplayChanged;
    internal bool ExitedWithUnconfirmedCleanup { get; private set; }

    public MainForm()
    {
        InitializeComponent();
    }

    internal MainForm(DesktopSession session) : this()
    {
        _session = session;
        string version = System.Windows.Forms.Application.ProductVersion.Split('+', 2)[0];
        versionLabel.Text = $"v{version} · MIT";

        SessionSettings defaults = SessionSettings.Default;
        SetChoices(IntervalSelector, defaults.Interval,
            new Choice<TimeSpan>("5 seconds", TimeSpan.FromSeconds(5)),
            new Choice<TimeSpan>("10 seconds", TimeSpan.FromSeconds(10)),
            new Choice<TimeSpan>("15 seconds", TimeSpan.FromSeconds(15)),
            new Choice<TimeSpan>("30 seconds", TimeSpan.FromSeconds(30)),
            new Choice<TimeSpan>("60 seconds", TimeSpan.FromSeconds(60)),
            new Choice<TimeSpan>("2 minutes", TimeSpan.FromMinutes(2)),
            new Choice<TimeSpan>("5 minutes", TimeSpan.FromMinutes(5)));
        SetChoices(DisplacementSelector, defaults.Displacement,
            new Choice<int>("1 px", 1), new Choice<int>("2 px", 2),
            new Choice<int>("3 px", 3), new Choice<int>("4 px", 4));
        SetChoices(DurationSelector, defaults.MaximumDuration,
            new Choice<TimeSpan?>("15 minutes", TimeSpan.FromMinutes(15)),
            new Choice<TimeSpan?>("30 minutes", TimeSpan.FromMinutes(30)),
            new Choice<TimeSpan?>("1 hour", TimeSpan.FromHours(1)),
            new Choice<TimeSpan?>("2 hours", TimeSpan.FromHours(2)),
            new Choice<TimeSpan?>("4 hours", TimeSpan.FromHours(4)),
            new Choice<TimeSpan?>("8 hours", TimeSpan.FromHours(8)),
            new Choice<TimeSpan?>("Until manually stopped", null));
        KeepDisplayOnCheckBox.Checked = defaults.KeepDisplayOn;
        SetChoices(ModeSelector, defaults.Mode,
            new Choice<SessionMode>("Mouse Jiggler", SessionMode.MouseJiggler),
            new Choice<SessionMode>("Keep Awake", SessionMode.KeepAwake));

        ApplyTheme(DesktopTheme.FromWindows());
        RenderSession();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_session is not null)
        {
            refreshTimer.Start();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_session is not null && !_restoringWindow && _placement.HideOnResize(WindowState))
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
        Activate();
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
        selector.SelectedItem = choices.Single(choice => EqualityComparer<T>.Default.Equals(choice.Value, initial));
    }

    private static T SelectedValue<T>(ComboBox selector) => ((Choice<T>)selector.SelectedItem!).Value;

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
        if (_session is not { } session)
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

    private async void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (e.Cancel || _allowClose || _session is not { } session)
        {
            return;
        }

        e.Cancel = true;
        if (session.IsClosing)
        {
            return;
        }

        Task<bool> pending = session.CloseAsync(ConfirmStopAndExit, ConfirmExitWithFailedCleanup);
        RenderSession();
        // Allow the original FormClosing event to finish before issuing a second Close.
        await Task.Yield();
        if (await pending)
        {
            _allowClose = true;
            Close();
        }
        else
        {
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

        SessionDisplay display = session.GetDisplay();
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
