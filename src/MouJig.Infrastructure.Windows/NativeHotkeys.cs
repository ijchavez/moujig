using System.Runtime.InteropServices;

namespace MouJig.Infrastructure.Windows;

internal static partial class NativeHotkeys
{
    internal const uint NoRepeat = 0x4000;

    internal static int? Register(nint window, int id, HotkeyChord chord) =>
        RegisterHotKey(window, id, (uint)chord.Modifiers | NoRepeat, chord.Key)
            ? null : Marshal.GetLastPInvokeError();

    internal static int? Unregister(nint window, int id) =>
        UnregisterHotKey(window, id) ? null : Marshal.GetLastPInvokeError();

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKey(nint window, int id);
}
