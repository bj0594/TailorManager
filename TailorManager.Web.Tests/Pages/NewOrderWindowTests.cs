using Bunit;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Orders;

namespace TailorManager.Web.Tests;

// The window that creates an order one step at a time (§3, Create an order; §5, The new order window).
// The helpers at the bottom fill in a step and click Next, so a test goes straight to the step it checks.
public class NewOrderWindowTests : PageTestContext
{
    [Fact]
    public void NewOrderWindow_TypeNotChosen_ShowsTheSevenStepsAndNextIsDisabled()
    {
        // Act
        var window = Render<NewOrderWindow>();

        // Assert: the steps, and Next only when the type is chosen
        Assert.Equal(7, window.FindAll(".steps li").Count);
        Assert.True(window.Find("button.next").HasAttribute("disabled"));
        window.Find("#type").Change("Repair");
        Assert.False(window.Find("button.next").HasAttribute("disabled"));
    }
}
