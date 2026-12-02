using MouJig.Application;
using MouJig.Infrastructure.Windows;

namespace MouJig.Desktop;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            string name = SingleInstance.NameForCurrentSession();
            using SingleInstance instance = new(name);
            if (!instance.IsPrimary)
            {
                // This process has no form or message loop. Wait only for the bounded IPC reply.
                return RestoreChannel.RequestRestoreAsync(name).GetAwaiter().GetResult()
                    ? 0
                    : ShowLaunchError("MouJig is already open, but Windows could not confirm that its window was restored. Open it from the notification area.");
            }

            return RunPrimary(name);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
            WaitHandleCannotBeOpenedException or InvalidOperationException)
        {
            return ShowLaunchError($"MouJig could not initialize its desktop instance.\n\n{exception.Message}");
        }
    }

    private static int RunPrimary(string name)
    {
        string? localData = Environment.GetEnvironmentVariable("LOCALAPPDATA");
        if (string.IsNullOrEmpty(localData) || !Path.IsPathFullyQualified(localData))
        {
            localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        }

        PreferencesStore store = new(Path.Combine(localData, "MouJig", "settings.json"));
        LoadedPreferences loaded = store.Load();
        System.Windows.Forms.Application.SetColorMode(loaded.Value.Appearance switch
        {
            Appearance.Light => SystemColorMode.Classic,
            Appearance.Dark => SystemColorMode.Dark,
            _ => SystemColorMode.System
        });
        PreferencesCoordinator preferences = new(store, loaded,
            new StartupRegistration(System.Windows.Forms.Application.ExecutablePath));
        DesktopSession session = new(
            new SessionEngine(),
            options => new MouseJigglerStrategy(options),
            options => new KeepAwakeStrategy(options));
        using Icon icon = DesktopIcons.Load("app-obsidian");
        using MainForm window = new(session, preferences) { Icon = icon };
        _ = window.Handle;
        using SessionTray tray = new(window);
        using RestoreChannel restore = new(name, token => window.InvokeAsync(window.RestoreWindow, token));
        System.Windows.Forms.Application.Run(window);
        return window.ExitedWithUnconfirmedCleanup ? 2 : 0;
    }

    private static int ShowLaunchError(string message)
    {
        MessageBox.Show(message, "MouJig", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return 1;
    }
}
