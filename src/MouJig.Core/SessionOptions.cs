namespace MouJig.Core;

public sealed record SessionOptions
{
    private static readonly TimeSpan MaximumTimerDuration = TimeSpan.FromMilliseconds(uint.MaxValue - 1U);

    public SessionOptions(SessionMode mode, TimeSpan? maximumDuration = null)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        if (maximumDuration is { } duration && (duration <= TimeSpan.Zero || duration > MaximumTimerDuration))
        {
            throw new ArgumentOutOfRangeException(nameof(maximumDuration), "Duration must be positive and fit the .NET delay timer.");
        }

        Mode = mode;
        MaximumDuration = maximumDuration;
    }

    public SessionMode Mode { get; }
    public TimeSpan? MaximumDuration { get; }
}
