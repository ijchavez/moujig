using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace MouJig.Infrastructure.Windows;

public static partial class NamedPipeSession
{
    public static bool IsClientInSession(SafePipeHandle pipe, int sessionId) =>
        GetNamedPipeClientSessionId(pipe, out uint clientSessionId) && clientSessionId == (uint)sessionId;

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetNamedPipeClientSessionId(SafePipeHandle pipe, out uint clientSessionId);
}
