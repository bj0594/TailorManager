using Bunit;
using TailorManager.Web.Components.Pages.Workshop;

namespace TailorManager.Web.Tests;

// Renders WorkshopOrdersPage with the fake clients from PageTestContext, so the tests need no API.
public class WorkshopOrdersPageTests : PageTestContext
{
    [Fact]
    public void WorkshopOrdersPage_FilterByStatus_ShowsOnlyMatching()
    {
        // Arrange
        _orders.Items.Add(TestDtos.NewOrder() with { Status = "InProgress" });
        _orders.Items.Add(TestDtos.NewOrder(workDescription: Examples.OtherWorkDescription));
        var page = Render<WorkshopOrdersPage>();

        // Act
        page.Find(".status-tabs button[data-status='InProgress']").Click();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains(Examples.WorkDescription, Assert.Single(page.FindAll("tbody tr")).TextContent));
    }

    [Fact]
    public void WorkshopOrdersPage_StatusFromTheMenu_HasTheStatusInWordsAsTheHeading()
    {
        // Act: the menu item opens /workshop/orders/WaitingForCustomer
        var page = Render<WorkshopOrdersPage>(p => p.Add(x => x.Status, "WaitingForCustomer"));

        // Assert
        Assert.Equal("Waiting for customer", page.Find("h1").TextContent);
    }

    [Fact]
    public void WorkshopOrdersPage_StatusFromTheMenu_ShowsThoseOrders()
    {
        // Arrange
        _orders.Items.Add(TestDtos.NewOrder() with { Status = "InProgress" });
        _orders.Items.Add(TestDtos.NewOrder(workDescription: Examples.OtherWorkDescription));

        // Act: the menu item opens /workshop/orders/InProgress
        var page = Render<WorkshopOrdersPage>(p => p.Add(x => x.Status, "InProgress"));

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains(Examples.WorkDescription, Assert.Single(page.FindAll("tbody tr")).TextContent));
    }

    [Fact]
    public void WorkshopOrdersPage_NoOrders_ShowsNoOrdersYet()
    {
        // Act
        var page = Render<WorkshopOrdersPage>();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("No orders yet", page.Find(".empty").TextContent));
    }

    [Fact]
    public void WorkshopOrdersPage_ApiDoesNotAnswer_ShowsCouldNotLoadOrders()
    {
        // Arrange
        _orders.LoadFail = new HttpRequestException("No connection could be made.");

        // Act
        var page = Render<WorkshopOrdersPage>();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("Could not load orders", page.Find(".error").TextContent));
    }

    [Fact]
    public void WorkshopOrdersPage_Always_ShowsATableWithATabPerStatus()
    {
        // Arrange
        _orders.Items.Add(TestDtos.NewOrder() with { Status = "InProgress", AssignedEmployeeName = "Ola N.", DueDate = new DateOnly(2026, 12, 11) });

        // Act
        var page = Render<WorkshopOrdersPage>();

        // Assert: a tab for every order and one per status, and a row per order with its columns
        page.WaitForAssertion(() =>
        {
            Assert.Equal(8, page.FindAll(".status-tabs button").Count);
            Assert.Equal(5, page.FindAll("table.orders-table thead th").Count);
            var row = Assert.Single(page.FindAll("table.orders-table tbody tr")).TextContent;
            Assert.Contains(Examples.WorkDescription, row);
            Assert.Contains("Ola N.", row);
            Assert.Contains("11.12.2026", row);
        });
    }
}
