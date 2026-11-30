namespace MouJig.Infrastructure.Windows;

/// <summary>Configures the delay and nominal horizontal displacement of Mouse Jiggler.</summary>
public sealed class MouseJigglerOptions
{
    public MouseJigglerOptions()
        : this(TimeSpan.FromSeconds(30), 2)
    {
    }

    public MouseJigglerOptions(TimeSpan interval, int displacementPixels)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(interval, TimeSpan.FromSeconds(5));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(interval, TimeSpan.FromMinutes(5));
        ArgumentOutOfRangeException.ThrowIfLessThan(displacementPixels, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(displacementPixels, 4);

        Interval = interval;
        DisplacementPixels = displacementPixels;
    }

    public TimeSpan Interval { get; }
    public int DisplacementPixels { get; }
}
