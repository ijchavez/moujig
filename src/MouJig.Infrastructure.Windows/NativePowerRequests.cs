using System.ComponentModel;
using System.Runtime.InteropServices;

namespace MouJig.Infrastructure.Windows;

internal sealed partial class NativePowerRequests : IPowerRequests
{
    private const uint PowerRequestContextVersion = 0;
    private const uint PowerRequestContextSimpleString = 1;
    private const string Reason = "MouJig Keep Awake session";

    public unsafe SafePowerRequestHandle Create()
    {
        fixed (char* reason = Reason)
        {
            var context = new ReasonContext
            {
                Version = PowerRequestContextVersion,
                Flags = PowerRequestContextSimpleString,
                Reason = new ReasonData { SimpleReasonString = (nint)reason }
            };

            SafePowerRequestHandle request = PowerCreateRequest(in context);
            if (request.IsInvalid)
            {
                int error = Marshal.GetLastPInvokeError();
                request.Dispose();
                throw new Win32Exception(error, "PowerCreateRequest failed for the MouJig power request.");
            }

            return request;
        }
    }

    public void Set(SafePowerRequestHandle request, PowerRequestType type)
    {
        if (!PowerSetRequest(request, type))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), $"PowerSetRequest failed for {type}.");
        }
    }

    public void Clear(SafePowerRequestHandle request, PowerRequestType type)
    {
        if (!PowerClearRequest(request, type))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), $"PowerClearRequest failed for {type}.");
        }
    }

    internal static int? Close(nint request) => CloseHandle(request) ? null : Marshal.GetLastPInvokeError();

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial SafePowerRequestHandle PowerCreateRequest(in ReasonContext context);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PowerSetRequest(SafePowerRequestHandle request, PowerRequestType type);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PowerClearRequest(SafePowerRequestHandle request, PowerRequestType type);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint request);

    [StructLayout(LayoutKind.Sequential)]
    internal struct ReasonContext
    {
        public uint Version;
        public uint Flags;
        public ReasonData Reason;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct ReasonData
    {
        [FieldOffset(0)] public nint SimpleReasonString;
        [FieldOffset(0)] public DetailedReason Detailed;
    }

    // The unused detailed member sets the full union size and alignment on each architecture.
    [StructLayout(LayoutKind.Sequential)]
    internal struct DetailedReason
    {
        public nint LocalizedReasonModule;
        public uint LocalizedReasonId;
        public uint ReasonStringCount;
        public nint ReasonStrings;
    }
}
