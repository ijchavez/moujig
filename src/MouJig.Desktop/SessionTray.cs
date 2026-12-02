namespace MouJig.Desktop;

internal sealed class SessionTray : IDisposable
{
    private readonly MainForm _window;
    private readonly NotifyIcon _notification = new();
    private readonly ContextMenuStrip _menu = new();
    private readonly ToolStripLabel _status = new() { Name = "TraySessionStatus" };
    private readonly ToolStripMenuItem _action = new() { Name = "TraySessionAction" };
    private readonly ToolStripMenuItem _settings = new("Settings") { Name = "TraySettings" };
    private readonly Dictionary<TrayIconKind, Icon> _icons = new();
    private readonly string _palette = DesktopIcons.TrayPalette();
    private TrayDisplay? _display;

    public SessionTray(MainForm window)
    {
        _window = window;
        try
        {
            ToolStripMenuItem open = new("Open MouJig") { Name = "TrayOpen" };
            ToolStripMenuItem exit = new("Exit") { Name = "TrayExit" };
            open.Click += (_, _) => _window.RestoreWindow();
            _settings.Click += (_, _) => _window.OpenSettings();
            exit.Click += (_, _) => _window.Close();
            _action.Click += async (_, _) =>
            {
                if (_display?.Command is { } command)
                {
                    await _window.ExecuteSessionActionAsync(command);
                }
            };

            _menu.Items.AddRange([_status, new ToolStripSeparator(), open, _action, _settings, new ToolStripSeparator(), exit]);
            _notification.ContextMenuStrip = _menu;
            _notification.MouseDoubleClick += (_, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    _window.RestoreWindow();
                }
            };
            _window.TrayDisplayChanged += Render;
            _window.RenderSession();
            _notification.Visible = true;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private void Render(TrayDisplay display)
    {
        if (_display == display)
        {
            return;
        }

        if (!_icons.TryGetValue(display.Icon, out Icon? icon))
        {
            string name = $"tray-{_palette}-{display.Icon.ToString().ToLowerInvariant()}";
            icon = DesktopIcons.Load(name, SystemInformation.SmallIconSize);
            _icons.Add(display.Icon, icon);
        }

        _display = display;
        _notification.Icon = icon;
        _notification.Text = $"MouJig · {display.Status}";
        _status.Text = display.Status;
        _action.Text = display.Action;
        _action.Enabled = display.Command is not null;
        _settings.Enabled = display.CanOpenSettings;
    }

    public void Dispose()
    {
        _window.TrayDisplayChanged -= Render;
        _notification.Visible = false;
        _notification.Dispose();
        _menu.Dispose();
        foreach (Icon icon in _icons.Values)
        {
            icon.Dispose();
        }
    }
}
