using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The live demo's clock, which DemoData moves while it fills the shop.
public class DemoClockTests
{
    [Fact]
    public void MoveTo_ATime_TheClockShowsIt()
    {
        // Arrange
        var clock = new DemoClock();
        var time = new DateTimeOffset(2026, 12, 23, 9, 30, 0, TimeSpan.FromHours(1));

        // Act
        clock.MoveTo(time);

        // Assert: the clock goes on from there
        Assert.InRange(clock.GetUtcNow() - time, TimeSpan.Zero, TimeSpan.FromSeconds(1));
    }
}
