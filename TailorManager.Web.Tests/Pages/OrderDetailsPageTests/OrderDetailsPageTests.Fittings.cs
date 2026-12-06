using System.Globalization;
using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// FittingForm, and the fittings in the timeline (milestone 2), on the order page. RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_ScheduleFitting_ShowsTheAppointment()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);
        var scheduledAt = DateTimeOffset.Parse("2026-11-26T10:00", CultureInfo.InvariantCulture);

        // Act
        page.Find("form.fitting input.scheduledat").Change("2026-11-26T10:00");
        page.Find("form.fitting").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, scheduledAt), _orders.ScheduledFittings);
            Assert.Contains("Waiting for fitting", page.Find(".status").TextContent);
            Assert.Single(page.FindAll(".timeline li.FittingScheduled"));
        });
    }

    [Fact]
    public void OrderDetailsPage_CompleteFitting_ShowsTheOutcome()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var fitting = TestDtos.NewFitting();
        var order = (TestDtos.NewOrder() with { Status = "WaitingForFitting" }).WithFitting(fitting);
        var page = RenderOrder(order);

        // Act
        page.Find(".timeline input.outcome").Change(Examples.FittingOutcome);
        page.Find(".timeline button.completefitting").Click();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, fitting.Id, Examples.FittingOutcome), _orders.CompletedFittings);
            Assert.Contains(Examples.FittingOutcome, page.Find(".timeline li.FittingScheduled").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_FittingInThePast_ShowsTheDateHasPassed()
    {
        // Arrange: the API says no, with its message
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        _orders.Fail = new HttpRequestException("The date has passed.");
        var page = RenderOrder(order);

        // Act
        page.Find("form.fitting input.scheduledat").Change("2020-01-01T10:00");
        page.Find("form.fitting").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("The date has passed.", page.Find(".error").TextContent));
    }

    [Fact]
    public void OrderDetailsPage_NoFittingDate_ShowsChooseADate()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);

        // Act: no date in the field
        page.Find("form.fitting").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("Choose a date and time.", page.Find(".error").TextContent));
        Assert.Empty(_orders.ScheduledFittings);
    }
}
