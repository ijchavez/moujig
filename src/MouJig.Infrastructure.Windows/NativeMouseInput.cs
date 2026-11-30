using System.Runtime.InteropServices;

namespace MouJig.Infrastructure.Windows;

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct CursorPoint(int X, int Y);

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct ScreenRectangle(int Left, int Top, int Right, int Bottom)
{
    public bool Contains(CursorPoint point) =>
        point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;
}

internal sealed partial class NativeMouseInput : IMouseInput
{
    private const int UserObjectName = 2;
    private const int UserObjectReceivesInput = 6;
    private const uint ForegroundInteractionFlags = 0x001E; // Move/size, menu, system menu, popup menu.

    public unsafe bool IsInteractiveDesktop(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!ProcessIdToSessionId((uint)Environment.ProcessId, out uint processSession) || processSession == 0)
        {
            return false;
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (WTSGetActiveConsoleSessionId() != processSession)
        {
            return false;
        }

        cancellationToken.ThrowIfCancellationRequested();
        uint threadId = GetCurrentThreadId();
        cancellationToken.ThrowIfCancellationRequested();
        nint desktop = GetThreadDesktop(threadId);
        if (desktop == 0)
        {
            return false;
        }

        const string defaultDesktop = "Default";
        Span<char> name = stackalloc char[defaultDesktop.Length + 1];
        name.Clear();
        fixed (char* buffer = name)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!GetUserObjectInformation(desktop, UserObjectName, buffer, (uint)(name.Length * sizeof(char)), out _)
                || name[^1] != '\0'
                || !name[..^1].Equals(defaultDesktop, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        int receivesInput = 0;
        return GetUserObjectInformation(desktop, UserObjectReceivesInput, &receivesInput, sizeof(int), out _)
            && receivesInput == 1;
    }

    public bool IsForegroundPointerAvailable(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var gui = new GuiThreadInfo { Size = (uint)Marshal.SizeOf<GuiThreadInfo>() };
        return GetGUIThreadInfo(0, ref gui)
            && gui.Active != 0
            && gui.Capture == 0
            && (gui.Flags & ForegroundInteractionFlags) == 0;
    }

    public bool TryGetActivity(out InputActivity activity, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref info))
        {
            activity = default;
            return false;
        }

        cancellationToken.ThrowIfCancellationRequested();
        activity = new InputActivity(info.Tick, GetTickCount());
        return true;
    }

    public bool TryGetPosition(out CursorPoint position, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return GetCursorPos(out position);
    }

    public bool TryGetClipBounds(out ScreenRectangle bounds, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return GetClipCursor(out bounds);
    }

    public nint GetMonitorAt(CursorPoint position, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return MonitorFromPoint(position, flags: 0); // MONITOR_DEFAULTTONULL, including gaps in the layout.
    }

    public (uint Inserted, int Error) InsertHorizontalMove(int delta, CancellationToken cancellationToken)
    {
        Input input = CreateHorizontalMove(delta);
        cancellationToken.ThrowIfCancellationRequested();
        uint inserted = SendInput(1, in input, Marshal.SizeOf<Input>());
        return (inserted, inserted == 1 ? 0 : Marshal.GetLastPInvokeError());
    }

    internal static Input CreateHorizontalMove(int delta) => new()
    {
        Type = 0, // INPUT_MOUSE
        Data = new InputData { Mouse = new MouseInput { X = delta, Flags = 0x0001 } } // MOUSEEVENTF_MOVE
    };

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ProcessIdToSessionId(uint processId, out uint sessionId);

    [LibraryImport("kernel32.dll")]
    private static partial uint WTSGetActiveConsoleSessionId();

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();

    [LibraryImport("kernel32.dll")]
    private static partial uint GetTickCount();

    [LibraryImport("user32.dll")]
    private static partial nint GetThreadDesktop(uint threadId);

    [LibraryImport("user32.dll", EntryPoint = "GetUserObjectInformationW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetUserObjectInformation(nint handle, int index, void* buffer, uint bytes, out uint needed);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetGUIThreadInfo(uint threadId, ref GuiThreadInfo info);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetLastInputInfo(ref LastInputInfo info);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorPos(out CursorPoint point);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetClipCursor(out ScreenRectangle bounds);

    [LibraryImport("user32.dll")]
    private static partial nint MonitorFromPoint(CursorPoint point, uint flags);

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial uint SendInput(uint count, in Input input, int size);

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Tick;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThreadInfo
    {
        public uint Size;
        public uint Flags;
        public nint Active;
        public nint Focus;
        public nint Capture;
        public nint MenuOwner;
        public nint MoveSize;
        public nint Caret;
        public ScreenRectangle CaretRectangle;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Input
    {
        public uint Type;
        public InputData Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct InputData
    {
        // MOUSEINPUT is the largest native union member and supplies its size and alignment.
        [FieldOffset(0)] public MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseInput
    {
        public int X;
        public int Y;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public nuint ExtraInfo;
    }
}
