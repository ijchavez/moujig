namespace MouJig.Infrastructure.Windows;

internal interface IMouseInput
{
    bool IsInteractiveDesktop(CancellationToken cancellationToken);
    bool IsForegroundPointerAvailable(CancellationToken cancellationToken);
    bool TryGetActivity(out InputActivity activity, CancellationToken cancellationToken);
    bool TryGetPosition(out CursorPoint position, CancellationToken cancellationToken);
    bool TryGetClipBounds(out ScreenRectangle bounds, CancellationToken cancellationToken);
    nint GetMonitorAt(CursorPoint position, CancellationToken cancellationToken);
    (uint Inserted, int Error) InsertHorizontalMove(int delta, CancellationToken cancellationToken);
}

internal readonly record struct InputActivity(uint LastInputTick, uint CurrentTick)
{
    public bool IsIdle
    {
        get
        {
            // Modular subtraction handles one tick wrap. A future tick gives an ambiguous age.
            uint age = unchecked(CurrentTick - LastInputTick);
            return LastInputTick != 0 && age is >= 10_000 and <= int.MaxValue;
        }
    }
}
