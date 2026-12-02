using Microsoft.Win32;

namespace MouJig.Desktop;

internal sealed class SessionTray : IDisposable
{
    private readonly MainForm _window;
    private readonly NotifyIcon _notification = new();
    private readonly ContextMenuStrip _menu = new();
    private readonly ToolStripLabel _status = new() { Name = "TraySessionStatus" };
    private readonly ToolStripMenuItem _action = new() { Name = "TraySessionAction" };
    private readonly ToolStripMenuItem _settings = new("Settings") { Name = "TraySettings" };
    private readonly Dictionary<(string Palette, TrayIconKind Kind, Size Size), Icon> _icons = new();
    private string _palette = DesktopIcons.TrayPalette();
    private TrayDisplay? _display;
    private bool _disposed;

    public SessionTray(MainForm window)
    {
        _window = window;
        try
        {
            ToolStripMenuItem open = new("Open MouJig") { Name = "TrayOpen" };
            ToolStripMenuItem about = new("About MouJig") { Name = "TrayAbout" };
            ToolStripMenuItem exit = new("Exit") { Name = "TrayExit" };
            open.Click += (_, _) => _window.RestoreWindow();
            _settings.Click += (_, _) => _window.OpenSettings();
            about.Click += (_, _) => _window.OpenAbout();
            exit.Click += (_, _) => _window.Close();
            _action.Click += async (_, _) =>
            {
                if (_display?.Command is { } command)
                {
                    await _window.ExecuteSessionActionAsync(command);
                }
            };

            _menu.Items.AddRange([_status, new ToolStripSeparator(), open, _action, _settings, about, new ToolStripSeparator(), exit]);
            _menu.Opening += (_, _) => RefreshPalette();
            _notification.ContextMenuStrip = _menu;
            _notification.MouseDoubleClick += (_, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    _window.RestoreWindow();
                }
            };
            _window.TrayDisplayChanged += Render;
            SystemEvents.UserPreferenceChanged += UserPreferenceChanged;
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

        bool iconChanged = _display?.Icon != display.Icon;
        _display = display;
        if (iconChanged)
        {
            UpdateIcon(display.Icon);
        }

        _notification.Text = $"MouJig · {display.Status}";
        _status.Text = display.Status;
        _action.Text = display.Action;
        _action.Enabled = display.Command is not null;
        _settings.Enabled = display.CanOpenSettings;
    }

    private void UpdateIcon(TrayIconKind kind)
    {
        Size size = SystemInformation.SmallIconSize;
        var key = (_palette, kind, size);
        if (!_icons.TryGetValue(key, out Icon? icon))
        {
            icon = DesktopIcons.Load($"tray-{_palette}-{kind.ToString().ToLowerInvariant()}", size);
            _icons.Add(key, icon);
        }

        _notification.Icon = icon;
    }

    private void UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        try
        {
            _window.BeginInvoke(RefreshPalette);
        }
        catch (InvalidOperationException)
        {
            // A notification can be in flight while the window handle is being destroyed.
        }
    }

    private void RefreshPalette()
    {
        if (!_disposed && _display is { } display)
        {
            _palette = DesktopIcons.TrayPalette();
            UpdateIcon(display.Icon);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SystemEvents.UserPreferenceChanged -= UserPreferenceChanged;
        _window.TrayDisplayChanged -= Render;
        _notification.Visible = false;
        _notification.Dispose();
        _menu.Dispose();
        foreach (Icon icon in _icons.Values)
        {
            icon.Dispose();
        }
        _icons.Clear();
    }
}
