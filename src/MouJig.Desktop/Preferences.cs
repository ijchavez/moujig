using System.Text.Json.Serialization;
using MouJig.Infrastructure.Windows;

namespace MouJig.Desktop;

internal enum Appearance
{
    System,
    Light,
    Dark
}

internal sealed record Preferences(
    SessionSettings Session,
    Appearance Appearance,
    bool MinimizeToTray,
    bool LaunchWithWindows,
    bool EnableHotkey,
    HotkeyChord Hotkey)
{
    public static Preferences Default { get; } = new(SessionSettings.Default, Appearance.System,
        MinimizeToTray: true, LaunchWithWindows: false, EnableHotkey: false, HotkeyChord.Default);

    [JsonIgnore]
    public bool IsValid => Session is { IsValid: true } && Enum.IsDefined(Appearance) && Hotkey.IsValid();
}
