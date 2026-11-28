using Bunit;
using TailorManager.Web.Components.Pages.FrontDesk;

namespace TailorManager.Web.Tests;

// Renders FrontDeskOrdersPage with the fake clients from PageTestContext, so the tests need no API.
public class FrontDeskOrdersPageTests : PageTestContext
{
    [Fact]
    public void FrontDeskOrdersPage_Always_ShowsOnlyReadyForPickup()
    {
        // Arrange: one order ready for pickup, and one still in the workshop
        _orders.Items.Add(TestDtos.NewOrder() with { Status = "ReadyForPickup" });
        _orders.Items.Add(TestDtos.NewOrder(workDescription: Examples.OtherWorkDescription) with { Status = "InProgress" });

        // Act
        var page = Render<FrontDeskOrdersPage>();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains(Examples.WorkDescription, Assert.Single(page.FindAll("li")).TextContent));
    }

    [Fact]
    public void FrontDeskOrdersPage_ApiDoesNotAnswer_ShowsCouldNotLoadOrders()
    {
        // Arrange
        _orders.LoadFail = new HttpRequestException("No connection could be made.");

        // Act
        var page = Render<FrontDeskOrdersPage>();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("Could not load orders", page.Find(".error").TextContent));
    }
}
