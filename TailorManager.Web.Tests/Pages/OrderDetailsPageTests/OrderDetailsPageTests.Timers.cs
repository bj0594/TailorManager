using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// The timer for work by the hour on the order page (milestone 4). RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_WorkshopStartsTheTimer_SendsTheHourlyProduct()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var hourly = TestDtos.TailoringByTheHour();
        _products.Items.Add(hourly);
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);

        // Act
        page.WaitForElement("form.start-timer").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains((order.Id, hourly.Id), _orders.StartedTimers));
    }

    [Fact]
    public void OrderDetailsPage_StopTheTimer_SendsIt()
    {
        // Arrange: the timer has run for 20 minutes
        _tokens.Role = Roles.Workshop;
        var timer = TestDtos.NewTimer(running: true);
        var order = TestDtos.NewOrder() with { Status = "InProgress", Timers = [timer] };
        var page = RenderOrder(order);

        // Act
        page.Find(".work-timers button.stop").Click();

        // Assert
        page.WaitForAssertion(() => Assert.Contains((order.Id, timer.Id), _orders.StoppedTimers));
    }

    [Fact]
    public void OrderDetailsPage_FrontDesk_SeesTheTimeWithoutButtons()
    {
        // Arrange: 50 minutes, stopped: three quarters, 600 kr
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder() with { Status = "WaitingForCustomer", Timers = [TestDtos.NewTimer(running: false)] };

        // Act
        var page = RenderOrder(order);

        // Assert
        Assert.Contains("0.75 h · 600 kr", page.Find(".work-timers li.stopped").TextContent);
        Assert.Empty(page.FindAll(".work-timers button"));
    }
}
