using Microsoft.Win32;

namespace MouJig.Desktop;

internal static class DesktopIcons
{
    public static Icon Load(string name, Size? size = null)
    {
        string resource = $"MouJig.Desktop.Assets.{name}.ico";
        using Stream stream = typeof(DesktopIcons).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Missing icon resource {name}.");
        return size is { } dimensions ? new Icon(stream, dimensions) : new Icon(stream);
    }

    public static string TrayPalette()
    {
        // Windows can set the shell and app appearances independently.
        if (SystemInformation.HighContrast)
        {
            return SystemColors.Control.GetBrightness() >= 0.5F ? "light" : "dark";
        }

        const string personalization = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        try
        {
            return Registry.GetValue(personalization, "SystemUsesLightTheme", 0) is 1 ? "light" : "dark";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return "dark";
        }
    }
}
