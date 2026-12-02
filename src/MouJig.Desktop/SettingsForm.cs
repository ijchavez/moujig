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
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(0, 0, 0, 8),
        LiveSetting = AutomationLiveSetting.Polite
    };
    private readonly Label _restoring = new()
    {
        Text = "Saving also resets session options.",
        AutoSize = true,
        Visible = false
    };
    private readonly Preferences _initial;
    private readonly Func<Preferences, bool, bool, Task<string?>> _trySave;
    private readonly TableLayoutPanel _layout;
    private readonly TableLayoutPanel _actions;
    private readonly Panel _viewport;
    private readonly ReadOnlyOption _modifierValue;
    private readonly ReadOnlyOption _keyValue;
    private readonly Font _sectionFont = new(DesktopTheme.Typeface, 10F, FontStyle.Bold);
    private readonly List<Panel> _dividers = [];
    private bool _restoreSession;
    private bool _saving;

    public SettingsForm(Preferences initial, string message, Func<Preferences, bool, bool, Task<string?>> trySave)
    {
        SuspendLayout();
        _initial = initial;
        _trySave = trySave;
        Name = "SettingsForm";
        AccessibleName = "MouJig settings";
        Text = "MouJig Settings";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        AcceptButton = _save;
        CancelButton = _cancel;

        _layout = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            ColumnCount = 1,
            GrowStyle = TableLayoutPanelGrowStyle.AddRows,
            Padding = new Padding(16, 10, 16, 6)
        };
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        AddRow(_error);

        _appearance.Items.AddRange([new AppearanceChoice(Appearance.System, "Follow Windows"),
            new AppearanceChoice(Appearance.Light, "Light"), new AppearanceChoice(Appearance.Dark, "Dark")]);
        ConfigureSelector(_appearance, 160);
        AddRow(BuildSection("Appearance", _appearance, Help("Applies the next time MouJig opens.")));

        AddRow(BuildSection("Behavior", _minimize, _startup, _applyStartup,
            Help("MouJig starts stopped, even at sign-in.")));

        _modifiers.Items.AddRange([
            new ModifierChoice(HotkeyModifiers.Control | HotkeyModifiers.Alt, "Ctrl + Alt"),
            new ModifierChoice(HotkeyModifiers.Control | HotkeyModifiers.Shift, "Ctrl + Shift"),
            new ModifierChoice(HotkeyModifiers.Alt | HotkeyModifiers.Shift, "Alt + Shift"),
            new ModifierChoice(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, "Ctrl + Alt + Shift")]);
        _key.Items.AddRange("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Select(key => (object)key).ToArray());
        ConfigureSelector(_modifiers, 160);
        ConfigureSelector(_key, 64);
        TableLayoutPanel chord = new() { AutoSize = true, ColumnCount = 2, TabStop = false, Margin = Padding.Empty };
        chord.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        chord.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        chord.Controls.Add(_modifiers, 0, 0);
        chord.Controls.Add(_key, 1, 0);
        _modifiers.MinimumSize = new Size(_modifiers.Width, 0);
        _key.MinimumSize = new Size(_key.Width, 0);
        _key.TabIndex = 1;
        _modifierValue = new(_modifiers, chord);
        _keyValue = new(_key, chord);
        _modifierValue.Slot.MinimumSize = _modifiers.MinimumSize;
        _keyValue.Slot.MinimumSize = _key.MinimumSize;
        AddRow(BuildSection("Keyboard shortcut", _enableHotkey, chord));
        AddRow(BuildSection("Privacy", Help("Local preferences. No telemetry or accounts.")));
        AddRow(_restoring);

        foreach (Button button in new[] { _restore, _save, _cancel })
        {
            button.AutoSize = true;
            button.Padding = new Padding(7, 2, 7, 2);
            button.MinimumSize = new Size(0, 32);
            DesktopTheme.AddButtonFocusIndicator(button);
        }

        _actions = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 3,
            Dock = DockStyle.Bottom,
            Padding = new Padding(16, 6, 16, 12),
            TabIndex = 1,
            TabStop = false
        };
        _actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _restore.Anchor = AnchorStyles.Left;
        _restore.TabIndex = 0;
        _cancel.TabIndex = 1;
        _save.TabIndex = 2;
        _actions.Controls.Add(_restore, 0, 0);
        _actions.Controls.Add(_cancel, 1, 0);
        _actions.Controls.Add(_save, 2, 0);

        _viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true, TabStop = false, TabIndex = 0 };
        _viewport.Controls.Add(_layout);
        Controls.Add(_viewport);
        Controls.Add(_actions);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(454, 460);
        MinimumSize = new Size(425, 370);
        DesktopTheme.ApplyToDialog(this, ApplyTheme);

        _enableHotkey.CheckedChanged += (_, _) => RefreshHotkeyFields();
        _restore.Click += (_, _) => PreviewDefaults();
        _save.Click += Save_Click;
        ReadIntoControls(initial);
        SetError(message);
        Shown += (_, _) => AnnounceError();
        ActiveControl = _appearance;
        ResumeLayout(false);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        e.Cancel |= _saving;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _sectionFont.Dispose();
        }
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
        _layout.Enabled = _actions.Enabled = false;
        string? error;
        try
        {
            error = await _trySave(draft, _restoreSession, _applyStartup.Checked);
        }
        finally
        {
            _saving = false;
            _layout.Enabled = _actions.Enabled = true;
        }

        if (error is null)
        {
            DialogResult = DialogResult.OK;
        }
        else
        {
            SetError(error);
            _save.Focus();
            _viewport.ScrollControlIntoView(_error);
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

    private void RefreshHotkeyFields()
    {
        _modifierValue.Render(_enableHotkey.Checked, _modifiers.Text);
        _keyValue.Render(_enableHotkey.Checked, _key.Text);
    }

    private void SetError(string message)
    {
        _error.Text = message;
        _error.AccessibleName = message;
        _error.Visible = !string.IsNullOrEmpty(message);
        AnnounceError();
    }

    private void AnnounceError()
    {
        if (_error.Visible && _error.IsHandleCreated)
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

    private TableLayoutPanel BuildSection(string name, params Control[] controls)
    {
        TableLayoutPanel section = new()
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Margin = new Padding(0, 0, 0, 8),
            AccessibleRole = AccessibleRole.Grouping,
            AccessibleName = name,
            TabStop = false
        };
        section.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        Panel divider = new()
        {
            Height = 1,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 4),
            TabStop = false
        };
        _dividers.Add(divider);
        section.Controls.Add(divider, 0, 0);
        Label heading = new() { Text = name, AutoSize = true, Font = _sectionFont, Margin = new Padding(0, 0, 0, 3) };
        section.Controls.Add(heading, 0, 1);
        for (int index = 0; index < controls.Length; index++)
        {
            Control control = controls[index];
            control.TabIndex = index + 2;
            if (control is CheckBox)
            {
                control.AutoSize = true;
            }

            section.Controls.Add(control, 0, index + 2);
        }

        return section;
    }

    private void ApplyTheme(DesktopTheme theme)
    {
        theme.StyleSelector(_appearance);
        theme.StyleSelector(_modifiers);
        theme.StyleSelector(_key);
        _modifierValue.ApplyTheme(theme);
        _keyValue.ApplyTheme(theme);
        theme.StyleButton(_save, SessionCommand.Start);
        theme.StyleButton(_cancel);
        theme.StyleButton(_restore);
        _error.ForeColor = theme.Faulted;
        foreach (Panel divider in _dividers)
        {
            divider.BackColor = theme.Border;
        }
    }

    private static void ConfigureSelector(ComboBox selector, int width)
    {
        selector.DropDownStyle = ComboBoxStyle.DropDownList;
        selector.Width = width;
    }

    private static Label Help(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left | AnchorStyles.Right
    };

    private sealed record AppearanceChoice(Appearance Value, string Label)
    {
        public override string ToString() => Label;
    }

    private sealed record ModifierChoice(HotkeyModifiers Value, string Label)
    {
        public override string ToString() => Label;
    }
}
