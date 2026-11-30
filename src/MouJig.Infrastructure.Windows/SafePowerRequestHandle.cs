using System.ComponentModel;
using Microsoft.Win32.SafeHandles;

namespace MouJig.Infrastructure.Windows;

internal sealed class SafePowerRequestHandle : SafeHandleMinusOneIsInvalid
{
    private readonly Func<nint, int?> _close = NativePowerRequests.Close;
    private int? _closeError;

    public SafePowerRequestHandle()
        : base(ownsHandle: true)
    {
    }

    internal SafePowerRequestHandle(nint handle, Func<nint, int?> close)
        : this()
    {
        _close = close;
        SetHandle(handle);
    }

    internal void CloseChecked()
    {
        // SessionEngine has drained all work, so no P/Invoke still borrows the handle.
        Dispose();
        if (_closeError is { } error)
        {
            throw new Win32Exception(error, "CloseHandle failed for the MouJig power request.");
        }
    }

    protected override bool ReleaseHandle()
    {
        _closeError = _close(handle);
        return _closeError is null;
    }
}
