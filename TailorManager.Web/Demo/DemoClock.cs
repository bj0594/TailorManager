namespace TailorManager.Web.Demo;

// The clock in the live demo: the real time, moved by Offset. DemoData sets it back while it fills the shop, so the
// history has real times in the working day (the tracking page and the timer), and sets it to zero when it is done.
public class DemoClock : TimeProvider
{
    public TimeSpan Offset { get; set; }

    // Sets the clock to a time, and it goes on from there.
    public void MoveTo(DateTimeOffset time) => Offset = time - base.GetUtcNow();

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;
}
