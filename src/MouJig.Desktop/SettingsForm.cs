using System.Windows.Forms.Automation;
using MouJig.Infrastructure.Windows;

namespace MouJig.Desktop;

internal sealed class SettingsForm : Form
{
    private readonly ComboBox _appearance = new() { Name = "ThemeSelector", AccessibleName = "Appearance" };
    private readonly CheckBox _minimize = new() { Name = "MinimizeToTrayCheckBox", Text = "Minimize to system tray" };
    private readonly CheckBox _startup = new() { Name = "LaunchWithWindowsCheckBox", Text = "Launch MouJig with Windows" };
    private readonly CheckBox _applyStartup = new() { Text = "Apply Windows startup preference", AutoSize = true };
    private readonly CheckBox _enableHotkey = new() { Name = "EnableHotkeyCheckBox", Text = "Enable Start / Stop shortcut" };
    private readonly ComboBox _modifiers = new() { Name = "HotkeyModifiersSelector", AccessibleName = "Shortcut modifiers" };
    private readonly ComboBox _key = new() { Name = "HotkeyKeySelector", AccessibleName = "Shortcut key" };
    private readonly Button _save = new() { Name = "SaveSettingsButton", Text = "Save settings" };
    private readonly Button _cancel = new() { Name = "CancelSettingsButton", Text = "Cancel", DialogResult = DialogResult.Cancel };
    private readonly Button _restore = new() { Name = "RestoreDefaultsButton", Text = "Restore defaults" };
    private readonly Label _error = new()
    {
        Name = "SettingsErrorLabel",
        AccessibleName = "Settings status",
        AutoSize = true,
        MaximumSize = new Size(410, 0),
        LiveSetting = AutomationLiveSetting.Polite
    };
    private readonly Label _restoring = new()
    {
        Text = "Saving will also restore the session options shown in the main window.",
        AutoSize = true,
        Visible = false
    };
    private readonly Preferences _initial;
    private readonly Func<Preferences, bool, bool, Task<string?>> _trySave;
    private readonly TableLayoutPanel _layout;
    private bool _restoreSession;
    private bool _saving;

    public SettingsForm(Preferences initial, string message, Func<Preferences, bool, bool, Task<string?>> trySave)
    {
        _initial = initial;
        _trySave = trySave;
        Name = "SettingsForm";
        AccessibleName = "MouJig settings";
        Text = "MouJig Settings";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(478, 520);
        MinimumSize = new Size(425, 370);
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        Font = new Font(DesktopTheme.Typeface, 9F);
        AcceptButton = _save;
        CancelButton = _cancel;

        DesktopTheme theme = DesktopTheme.FromWindows();
        BackColor = theme.Background;
        ForeColor = theme.Text;
        _error.ForeColor = theme.Faulted;
        _layout = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            ColumnCount = 1,
            GrowStyle = TableLayoutPanelGrowStyle.AddRows,
            Padding = new Padding(20, 12, 20, 12)
        };
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        Label title = new() { Text = "Settings", AutoSize = true, Margin = new Padding(0, 4, 0, 8) };
        title.Font = new Font(Font.FontFamily, 16F, FontStyle.Bold);
        AddRow(title);
        _appearance.Items.AddRange([new AppearanceChoice(Appearance.System, "Follow Windows"),
            new AppearanceChoice(Appearance.Light, "Light"), new AppearanceChoice(Appearance.Dark, "Dark")]);
        ConfigureSelector(_appearance, 160, theme);
        AddRow(BuildGroup("Appearance", _appearance, Help("Applies the next time MouJig opens.")));

        AddRow(BuildGroup("Behavior", _minimize, _startup, _applyStartup,
            Help("MouJig always opens in Stopped, including at Windows sign-in.")));

        _modifiers.Items.AddRange([
            new ModifierChoice(HotkeyModifiers.Control, "Ctrl"), new ModifierChoice(HotkeyModifiers.Alt, "Alt"),
            new ModifierChoice(HotkeyModifiers.Shift, "Shift"),
            new ModifierChoice(HotkeyModifiers.Control | HotkeyModifiers.Alt, "Ctrl + Alt"),
            new ModifierChoice(HotkeyModifiers.Control | HotkeyModifiers.Shift, "Ctrl + Shift"),
            new ModifierChoice(HotkeyModifiers.Alt | HotkeyModifiers.Shift, "Alt + Shift"),
            new ModifierChoice(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, "Ctrl + Alt + Shift")]);
        _key.Items.AddRange("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Select(key => (object)key).ToArray());
        ConfigureSelector(_modifiers, 160, theme);
        ConfigureSelector(_key, 64, theme);
        FlowLayoutPanel chord = BuildFlow(_modifiers, _key);
        AddRow(BuildGroup("Keyboard shortcut", _enableHotkey, chord));
        AddRow(BuildGroup("Privacy", Help("Preferences are stored locally. No telemetry. No accounts.")));
        AddRow(_restoring);
        AddRow(_error);

        foreach (Button button in new[] { _restore, _save, _cancel })
        {
            button.AutoSize = true;
            button.Padding = new Padding(7, 2, 7, 2);
        }

        if (!theme.HighContrast)
        {
            _save.FlatStyle = FlatStyle.Flat;
            _save.FlatAppearance.BorderSize = 0;
            _save.BackColor = theme.Accent;
            _save.ForeColor = theme.ActionText;
        }

        AddRow(BuildFlow(_restore, _save, _cancel));
        Panel viewport = new() { Dock = DockStyle.Fill, AutoScroll = true, TabStop = false };
        viewport.Controls.Add(_layout);
        Controls.Add(viewport);

        _enableHotkey.CheckedChanged += (_, _) => RefreshHotkeyFields();
        _restore.Click += (_, _) => PreviewDefaults();
        _save.Click += Save_Click;
        ReadIntoControls(initial);
        SetError(message);
        ActiveControl = _appearance;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        e.Cancel |= _saving;
    }

    private void PreviewDefaults()
    {
        if (MessageBox.Show(this, "Review the default appearance, behavior, shortcut and session options before saving?",
            "Restore MouJig defaults", MessageBoxButtons.OKCancel, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) != DialogResult.OK)
        {
            return;
        }

        _restoreSession = true;
        ReadIntoControls(Preferences.Default);
        _applyStartup.Checked = _initial.LaunchWithWindows;
        _restoring.Visible = true;
    }

    private async void Save_Click(object? sender, EventArgs e)
    {
        if (_saving)
        {
            return;
        }

        Preferences draft = new(_restoreSession ? SessionSettings.Default : _initial.Session,
            ((AppearanceChoice)_appearance.SelectedItem!).Value, _minimize.Checked, _startup.Checked,
            _enableHotkey.Checked, new HotkeyChord(((ModifierChoice)_modifiers.SelectedItem!).Value, (char)_key.SelectedItem!));
        _saving = true;
        _layout.Enabled = false;
        string? error;
        try
        {
            error = await _trySave(draft, _restoreSession, _applyStartup.Checked);
        }
        finally
        {
            _saving = false;
            _layout.Enabled = true;
        }

        if (error is null)
        {
            DialogResult = DialogResult.OK;
        }
        else
        {
            SetError(error);
            _save.Focus();
        }
    }

    private void ReadIntoControls(Preferences preferences)
    {
        _appearance.SelectedItem = _appearance.Items.OfType<AppearanceChoice>().Single(option => option.Value == preferences.Appearance);
        _minimize.Checked = preferences.MinimizeToTray;
        _startup.Checked = preferences.LaunchWithWindows;
        _enableHotkey.Checked = preferences.EnableHotkey;
        _modifiers.SelectedItem = _modifiers.Items.OfType<ModifierChoice>().Single(option => option.Value == preferences.Hotkey.Modifiers);
        _key.SelectedItem = preferences.Hotkey.Key;
        RefreshHotkeyFields();
    }

    private void RefreshHotkeyFields() => _modifiers.Enabled = _key.Enabled = _enableHotkey.Checked;

    private void SetError(string message)
    {
        _error.Text = message;
        _error.Visible = !string.IsNullOrEmpty(message);
        if (_error.Visible)
        {
            _error.AccessibilityObject.RaiseLiveRegionChanged();
        }
    }

    private void AddRow(Control row)
    {
        row.TabIndex = _layout.RowCount;
        _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _layout.Controls.Add(row, 0, _layout.RowCount++);
    }

    private static GroupBox BuildGroup(string name, params Control[] controls)
    {
        GroupBox box = new()
        {
            Text = name,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            Padding = new Padding(10, 6, 10, 6),
            Margin = new Padding(0, 4, 0, 4)
        };
        FlowLayoutPanel rows = BuildFlow(controls);
        rows.FlowDirection = FlowDirection.TopDown;
        rows.Dock = DockStyle.Top;
        box.Controls.Add(rows);
        return box;
    }

    private static FlowLayoutPanel BuildFlow(params Control[] controls)
    {
        FlowLayoutPanel row = new()
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = Padding.Empty
        };
        for (int index = 0; index < controls.Length; index++)
        {
            Control control = controls[index];
            control.TabIndex = index;
            if (control is CheckBox)
            {
                control.AutoSize = true;
            }

            row.Controls.Add(control);
        }

        return row;
    }

    private static void ConfigureSelector(ComboBox selector, int width, DesktopTheme theme)
    {
        selector.DropDownStyle = ComboBoxStyle.DropDownList;
        selector.Width = width;
        selector.BackColor = theme.HighContrast ? SystemColors.Window : theme.Surface;
        selector.ForeColor = theme.Text;
    }

    private static Label Help(string text) => new() { Text = text, AutoSize = true };

    private sealed record AppearanceChoice(Appearance Value, string Label)
    {
        public override string ToString() => Label;
    }

    private sealed record ModifierChoice(HotkeyModifiers Value, string Label)
    {
        public override string ToString() => Label;
    }
}
