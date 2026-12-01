using MouJig.Core;
using MouJig.Infrastructure.Windows;

namespace MouJig.Desktop;

internal sealed record SessionSettings(
    SessionMode Mode,
    TimeSpan Interval,
    int Displacement,
    TimeSpan? MaximumDuration,
    bool KeepDisplayOn)
{
    public static SessionSettings Default { get; } =
        new(SessionMode.MouseJiggler, TimeSpan.FromSeconds(30), 2, TimeSpan.FromMinutes(30), false);

    public SessionOptions CreateSessionOptions() => new(Mode, MaximumDuration);

    public MouseJigglerOptions CreateMouseOptions() => new(Interval, Displacement);

    public KeepAwakeOptions CreateKeepAwakeOptions() => new(KeepDisplayOn);
}
