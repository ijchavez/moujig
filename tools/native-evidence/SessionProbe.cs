using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace MouJig.Diagnostics;

public static class SessionProbe
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInput { public uint Size; public uint Tick; }

    private delegate bool Enumerate(nint window, nint parameter);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(nint parent, Enumerate callback, nint parameter);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint SendMessageTimeoutW(nint window, uint message, nint length,
        StringBuilder text, uint flags, uint timeout, out nint result);

    [DllImport("user32.dll")]
    public static extern bool IsWindowEnabled(nint window);

    [DllImport("user32.dll")]
    private static extern bool GetPhysicalCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LastInput info);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    [DllImport("kernel32.dll")]
    public static extern uint WTSGetActiveConsoleSessionId();

    public static string ReadText(nint window)
    {
        var text = new StringBuilder(256);
        return SendMessageTimeoutW(window, 0x000D, text.Capacity, text, 2, 30, out _) == 0
            ? string.Empty : text.ToString().Replace("&", string.Empty);
    }

    public static nint FindChild(nint parent, string name)
    {
        nint found = 0;
        EnumChildWindows(parent, (child, _) =>
        {
            if (!ReadText(child).Equals(name, StringComparison.Ordinal))
            {
                return true;
            }

            found = child;
            return false;
        }, 0);
        return found;
    }

    public static string ReadCursor()
    {
        bool read = GetPhysicalCursorPos(out Point point);
        var input = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
        bool inputRead = GetLastInputInfo(ref input);
        nint foreground = GetForegroundWindow();
        int buttons = 0;
        foreach (int key in new[] { 1, 2, 4, 5, 6 })
        {
            if ((GetAsyncKeyState(key) & 0x8000) != 0)
            {
                buttons |= 1 << key;
            }
        }

        return FormattableString.Invariant($"{DateTimeOffset.UtcNow:o},{Stopwatch.GetTimestamp()},{read},{point.X},{point.Y},{inputRead},{input.Tick},{foreground},{WindowMetrics.Owner(foreground)},{buttons}");
    }

    public static long LastInputTick()
    {
        var input = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
        return GetLastInputInfo(ref input) ? input.Tick : -1;
    }
}
