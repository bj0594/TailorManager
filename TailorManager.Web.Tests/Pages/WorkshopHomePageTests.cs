using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Pages.Workshop;

namespace TailorManager.Web.Tests;

// Renders WorkshopHomePage with the fake clients from PageTestContext (§5, The Workshop start page).
public class WorkshopHomePageTests : PageTestContext
{
    [Fact]
    public void WorkshopHomePage_Always_ShowsTheNewestMyAndTheMostUrgentOrders()
    {
        // Arrange: Ola's order is due in two days and was made yesterday. The other one is new, without a due date.
        _orders.MyEmployeeId = Guid.NewGuid();
        _orders.Items.Add(TestDtos.NewOrder() with
        {
            CreatedAt = DateTimeOffset.Now.AddDays(-1),
            DueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            AssignedEmployeeId = _orders.MyEmployeeId
        });
        _orders.Items.Add(TestDtos.NewOrder(workDescription: Examples.OtherWorkDescription));

        // Act
        var page = Render<WorkshopHomePage>();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains(Examples.OtherWorkDescription, page.FindAll(".newest li")[0].TextContent);
            Assert.Contains(Examples.WorkDescription, Assert.Single(page.FindAll(".mine li")).TextContent);
            Assert.Contains(Examples.WorkDescription, page.FindAll(".urgent li")[0].TextContent);
        });
    }

    [Fact]
    public void WorkshopHomePage_Always_ShowsMyNotifications()
    {
        // Arrange: the customer replied on order 1001
        _notifications.Items.Add(TestDtos.NewNotification(Guid.NewGuid()));

        // Act
        var page = Render<WorkshopHomePage>();

        // Assert
        page.WaitForAssertion(() =>
        {
            var notification = Assert.Single(page.FindAll(".notifications li")).TextContent;
            Assert.Contains("1001", notification);
            Assert.Contains("The customer replied", notification);
        });
    }

    [Fact]
    public void WorkshopHomePage_Always_ShowsTheQueuesPayableAndCovered()
    {
        // Arrange: two payable and one covered order in progress
        _orders.Summary.Add(new StatusCountDto("InProgress", 2, 1));

        // Act
        var page = Render<WorkshopHomePage>();

        // Assert
        page.WaitForAssertion(() =>
        {
            var row = page.Find(".queues tr.queue");
            Assert.Contains("In progress", row.TextContent);
            Assert.Equal("2", row.QuerySelector(".payable")!.TextContent);
            Assert.Equal("1", row.QuerySelector(".covered")!.TextContent);
        });
    }

    [Fact]
    public void WorkshopHomePage_ClickNotification_MarksItReadAndOpensTheOrder()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var notification = TestDtos.NewNotification(orderId);
        _notifications.Items.Add(notification);
        var page = Render<WorkshopHomePage>();

        // Act
        page.Find(".notifications li button.open").Click();

        // Assert
        var navigation = Services.GetRequiredService<NavigationManager>();
        page.WaitForAssertion(() =>
        {
            Assert.Contains(notification.Id, _notifications.ReadIds);
            Assert.EndsWith($"/orders/{orderId}", navigation.Uri);
        });
    }

    [Fact]
    public void WorkshopHomePage_Layout_NewestLeftMineAndUrgentRightAndTheQueuesBelow()
    {
        // Act
        var page = Render<WorkshopHomePage>();

        // Assert: like the mockup (workshop-home.png)
        Assert.NotNull(page.Find(".home-main .newest.card"));
        Assert.NotNull(page.Find(".home-side .mine.card"));
        Assert.NotNull(page.Find(".home-side .notifications.card"));
        Assert.NotNull(page.Find(".home-side .urgent.card"));
        Assert.NotNull(page.Find(".home-wide .queues.card"));
    }

    [Fact]
    public void WorkshopHomePage_OrderLists_ShowTheNumberTheDescriptionTheDueDateAndTheStatus()
    {
        // Arrange
        _orders.Items.Add(TestDtos.NewOrder() with { OrderNumber = Examples.FirstOrderNumber, DueDate = new DateOnly(2026, 12, 11) });

        // Act
        var page = Render<WorkshopHomePage>();

        // Assert: each order is a row that opens it, with its parts in their own places
        page.WaitForAssertion(() =>
        {
            var row = page.Find(".newest a.order-row");
            Assert.Equal("1001", row.QuerySelector(".number")!.TextContent);
            Assert.Equal(Examples.WorkDescription, row.QuerySelector(".description")!.TextContent);
            Assert.Contains("11.12.2026", row.QuerySelector(".due")!.TextContent);
            Assert.Contains("Submitted", row.QuerySelector(".status")!.TextContent);
        });
    }

    [Fact]
    public void WorkshopHomePage_NoNotifications_SaysSo()
    {
        // Act
        var page = Render<WorkshopHomePage>();

        // Assert: like the order lists, which say "No orders"
        page.WaitForAssertion(() => Assert.Equal("No notifications", page.Find(".notifications .list-empty").TextContent));
    }
}
