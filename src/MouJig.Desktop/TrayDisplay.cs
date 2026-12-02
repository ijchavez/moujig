using MouJig.Core;

namespace MouJig.Desktop;

internal sealed record TrayDisplay(string Status, string Action, SessionCommand? Command, TrayIconKind Icon,
    bool CanOpenSettings)
{
    public static TrayDisplay From(SessionDisplay display, SessionMode selectedMode)
    {
        SessionMode mode = display.State == SessionState.Stopped ? selectedMode : display.Mode ?? selectedMode;
        string modeName = mode == SessionMode.KeepAwake ? "Keep Awake" : "Mouse Jiggler";
        TrayIconKind icon = display.State switch
        {
            SessionState.Starting or SessionState.Stopping => TrayIconKind.Transition,
            SessionState.Running when mode == SessionMode.KeepAwake => TrayIconKind.Awake,
            SessionState.Running => TrayIconKind.Mouse,
            SessionState.Faulted => TrayIconKind.Faulted,
            _ => TrayIconKind.Stopped
        };
        return new TrayDisplay($"{display.State} · {modeName}", display.Action, display.Command, icon, display.CanConfigure);
    }
}

internal enum TrayIconKind
{
    Stopped,
    Transition,
    Mouse,
    Awake,
    Faulted
}
