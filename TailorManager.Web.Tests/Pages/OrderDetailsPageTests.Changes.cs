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
}
