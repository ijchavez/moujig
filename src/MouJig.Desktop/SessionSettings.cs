using System.Text.Json.Serialization;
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

    public static IReadOnlyList<TimeSpan> Intervals { get; } =
        Array.AsReadOnly(new[] { TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(15),
            TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(5) });

    public static IReadOnlyList<TimeSpan?> Durations { get; } =
        Array.AsReadOnly<TimeSpan?>([TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(30), TimeSpan.FromHours(1),
            TimeSpan.FromHours(2), TimeSpan.FromHours(4), TimeSpan.FromHours(8), null]);

    public static IReadOnlyList<int> Displacements { get; } = Array.AsReadOnly<int>([1, 2, 3, 4]);

    [JsonIgnore]
    public bool IsValid => Enum.IsDefined(Mode) && Intervals.Contains(Interval) &&
        Displacements.Contains(Displacement) && Durations.Contains(MaximumDuration);

    public SessionOptions CreateSessionOptions() => new(Mode, MaximumDuration);

    public MouseJigglerOptions CreateMouseOptions() => new(Interval, Displacement);

    public KeepAwakeOptions CreateKeepAwakeOptions() => new(KeepDisplayOn);
}
