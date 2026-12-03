using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace MouJig.Diagnostics;

public static class WindowMetrics
{
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsWindowVisible(nint window);

    [DllImport("user32.dll")]
    public static extern int GetDpiForWindow(nint window);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint process);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessageW(nint window, uint message, nint parameter, nint data);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint SendMessageTimeoutW(nint window, uint message, nint parameter, nint data,
        uint flags, uint timeout, out nint result);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetGuiResources(nint process, int flags);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

    public static int GetGuiObjects(nint process, int flags) => GetGuiResources(process, flags);

    public static uint Owner(nint window)
    {
        GetWindowThreadProcessId(window, out uint process);
        return process;
    }

    public static void Minimize(nint window, int expectedProcess) => Post(window, expectedProcess, 0x0112, 0xF020);
    public static void Close(nint window, int expectedProcess) => Post(window, expectedProcess, 0x0010, 0);
    public static void EndManagedProbe(nint window, int expectedProcess) => Post(window, expectedProcess, 0x8001, 0);

    private static void Post(nint window, int expectedProcess, uint message, nint parameter)
    {
        if (Owner(window) != expectedProcess)
        {
            throw new InvalidOperationException("The window does not belong to the launched target.");
        }

        if (!PostMessageW(window, message, parameter, 0))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public static bool Ping(nint window, int expectedProcess, uint timeout) =>
        Owner(window) == expectedProcess && SendMessageTimeoutW(window, 0, 0, 0, 2, timeout, out _) != 0;

    public static (long Idle, long Total) GetMachineTimes()
    {
        if (!GetSystemTimes(out long idle, out long kernel, out long user))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        return (idle, kernel + user);
    }
}
