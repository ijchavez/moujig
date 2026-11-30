using MouJig.Core;
using Xunit;

namespace MouJig.UnitTests;

public sealed class SessionOptionsTests
{
    [Theory]
    [InlineData(SessionMode.MouseJiggler)]
    [InlineData(SessionMode.KeepAwake)]
    public void AcceptsKnownModesAndOptionalDuration(SessionMode mode)
    {
        TimeSpan duration = TimeSpan.FromHours(24);

        Assert.Null(new SessionOptions(mode).MaximumDuration);

        SessionOptions options = new(mode, duration);
        Assert.Equal(mode, options.Mode);
        Assert.Equal(duration, options.MaximumDuration);
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(0L)]
    [InlineData(4294967295L)]
    public void RejectsDurationOutsideTimerRange(long milliseconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>("maximumDuration",
            () => new SessionOptions(SessionMode.KeepAwake, TimeSpan.FromMilliseconds(milliseconds)));
    }

    [Fact]
    public void RejectsAnUnknownMode()
    {
        Assert.Throws<ArgumentOutOfRangeException>("mode", () => new SessionOptions((SessionMode)99));
    }
}
