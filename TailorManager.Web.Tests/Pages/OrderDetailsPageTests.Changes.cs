using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Cancelling an order, and a new due date, on the order page (milestone 3). RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_FrontDeskCancels_SendsTheReasonAndClosesTheOrder()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);

        // Act
        page.Find("form.cancel input.reason").Change(Examples.CancelReason);
        page.Find("form.cancel").Submit();

        // Assert: the status, and the forms for an open order are gone
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, Examples.CancelReason), _orders.Cancellations);
            Assert.Contains("Cancelled", page.Find(".status").TextContent);
            Assert.Empty(page.FindAll("form.cancel"));
            Assert.Empty(page.FindAll("form.invoice"));
        });
    }

    [Fact]
    public void OrderDetailsPage_ChangeDueDate_SendsItAndShowsIt()
    {
        // Arrange: Ola sees that the fabric is late
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);

        // Act
        page.Find("form.due-date-change input").Change("2026-12-11");
        page.Find("form.due-date-change").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, (DateOnly?)new DateOnly(2026, 12, 11)), _orders.DueDateChanges);
            Assert.Contains("11.12.2026", page.Find(".due-date").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_ChangeStatusByHand_SendsItAndShowsIt()
    {
        // Arrange: the work waits for the customer, and Ola sets the status himself
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);

        // Act
        page.Find("form.status-change select").Change("WaitingForCustomer");
        page.Find("form.status-change").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, "WaitingForCustomer"), _orders.StatusChanges);
            Assert.Contains("Waiting for customer", page.Find(".status").TextContent);
        });
    }
}
