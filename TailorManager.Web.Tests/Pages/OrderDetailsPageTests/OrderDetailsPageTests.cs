using Bunit;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Pages.Orders;

namespace TailorManager.Web.Tests;

// OrderDetailsPage with the fake clients from PageTestContext, so the tests need no API.
// The tests are split like the components in Components/Orders: the other parts are in OrderDetailsPageTests.<Feature>.cs.
public partial class OrderDetailsPageTests : PageTestContext
{
    [Fact]
    public void OrderDetailsPage_ExistingId_ShowsIt()
    {
        // Arrange
        var order = TestDtos.NewOrder();
        var page = RenderOrder(order);

        // Assert
        Assert.Contains(Examples.WorkDescription, page.Find("h1").TextContent);
    }

    [Fact]
    public void OrderDetailsPage_ExistingId_ShowsTheStatus()
    {
        // Arrange
        var page = RenderOrder(TestDtos.NewOrder());

        // Assert
        Assert.Contains("Submitted", page.Find(".status").TextContent);
    }

    [Fact]
    public void OrderDetailsPage_ExistingId_ShowsTheCustomer()
    {
        // Arrange
        var page = RenderOrder(TestDtos.NewOrder());

        // Assert
        var customer = page.Find(".customer").TextContent;
        Assert.Contains(Examples.CustomerName, customer);
        Assert.Contains(Examples.CustomerPhone, customer);
    }

    [Fact]
    public void OrderDetailsPage_CustomerWithAddress_ShowsTheAddress()
    {
        // Act
        var page = RenderOrder(TestDtos.NewOrder());

        // Assert
        Assert.Contains(Examples.CustomerAddress, page.Find(".customer").TextContent);
    }

    [Fact]
    public void OrderDetailsPage_ClickStart_SendsItToTheApi()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder();
        var page = RenderOrder(order);

        // Act
        page.Find("button.start").Click();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains(order.Id, _orders.StartIds);
            Assert.Contains("In progress", page.Find(".status").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_ClickStart_TellsTheMenuThatTheOrderChanged()
    {
        // Arrange: the menu listens (MainLayout), so it can read the numbers in the queues again
        _tokens.Role = Roles.Workshop;
        var changes = 0;
        _orderChanges.Changed += () => changes++;
        var page = RenderOrder(TestDtos.NewOrder());

        // Act
        page.Find("button.start").Click();

        // Assert
        page.WaitForAssertion(() => Assert.Equal(1, changes));
    }

    // Each action is shown only to the role that may do it (§4). The test checks both roles,
    // so a selector the page does not have cannot make it green. A new action is one more line here.
    // Milestone 2: the menu only shows what the status allows, so each row has a status where the action is allowed.
    [Theory]
    [InlineData(Roles.Workshop, Roles.FrontDesk, "Submitted", "button.start")]
    [InlineData(Roles.Workshop, Roles.FrontDesk, "InProgress", "button.readyforpickup")]
    [InlineData(Roles.Workshop, Roles.FrontDesk, "InProgress", "form.decisionrequest")]
    [InlineData(Roles.Workshop, Roles.FrontDesk, "WaitingForCustomer", "button.approve")]
    [InlineData(Roles.Workshop, Roles.FrontDesk, "WaitingForCustomer", "button.reject")]
    [InlineData(Roles.Workshop, Roles.FrontDesk, "InProgress", "form.fitting")]
    [InlineData(Roles.Workshop, Roles.FrontDesk, "WaitingForFitting", "button.completefitting")]
    [InlineData(Roles.Workshop, Roles.FrontDesk, "InProgress", "button.take")]
    [InlineData(Roles.FrontDesk, Roles.Workshop, "ReadyForPickup", "form.payment")]
    [InlineData(Roles.FrontDesk, Roles.Workshop, "ReadyForPickup", "button.deliver")]
    [InlineData(Roles.FrontDesk, Roles.Workshop, "Submitted", "form.initialapproval")]
    [InlineData(Roles.FrontDesk, Roles.Workshop, "Submitted", "form.inspectionfee")]
    public void OrderDetailsPage_OtherRole_HidesTheAction(string role, string otherRole, string status, string action)
    {
        // Arrange: with a pending request and an open fitting in the timeline, so their buttons are there too
        var order = (TestDtos.NewOrder() with { Status = status }).WithRequest(TestDtos.NewDecisionRequest()).WithFitting(TestDtos.NewFitting());

        // Act and assert: the role sees it
        _tokens.Role = role;
        Assert.NotEmpty(RenderOrder(order).FindAll(action));

        // Act and assert: the other role does not
        _tokens.Role = otherRole;
        Assert.Empty(Render<OrderDetailsPage>(p => p.Add(x => x.Id, order.Id)).FindAll(action));
    }

    [Fact]
    public void OrderDetailsPage_StartRejected_ShowsMessage()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder();
        _orders.Fail = new HttpRequestException("The order is not Submitted.");
        var page = RenderOrder(order);

        // Act
        page.Find("button.start").Click();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains("The order is not Submitted.", page.Find(".error").TextContent));
    }

    [Fact]
    public void OrderDetailsPage_SubmitWorkNote_SendsItToTheApi()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);

        // Act
        page.Find("form.note input").Change(Examples.WorkNote);
        page.Find("form.note").Submit();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains((order.Id, Examples.WorkNote), _orders.AddedWorkNotes));
    }

    [Fact]
    public void OrderDetailsPage_ClickReadyForPickup_SendsItToTheApi()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);

        // Act
        page.Find("button.readyforpickup").Click();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains(order.Id, _orders.ReadyForPickupIds);
            Assert.Contains("Ready for pickup", page.Find(".status").TextContent);
        });
    }

    [Fact]
    // Milestone 2: the timeline replaces the history list. It was oldest first, and is now newest first,
    // with a line for each date and an icon for each kind of entry (§4, Web pages).
    public void OrderDetailsPage_WithHistory_ShowsItNewestFirstWithDateLinesAndIcons()
    {
        // Arrange: the API's list oldest first, a day apart
        var createdAt = new DateTimeOffset(2026, 11, 2, 9, 0, 0, TimeSpan.Zero);
        var order = TestDtos.NewOrder() with
        {
            History =
            [
                new("OrderCreated", createdAt, Examples.EmployeeDisplayName, null),
                new("StatusChanged", createdAt.AddDays(1), "Ola N.", null)
            ]
        };

        // Act
        var page = RenderOrder(order);

        // Assert
        var entries = page.FindAll(".timeline li.entry");
        Assert.Equal(2, entries.Count);
        Assert.Contains("StatusChanged", entries[0].ClassList);
        Assert.Contains("OrderCreated", entries[1].ClassList);
        Assert.Contains(Examples.EmployeeDisplayName, entries[1].TextContent);
        Assert.All(entries, entry => Assert.NotNull(entry.QuerySelector(".icon")));
        Assert.Equal(2, page.FindAll(".timeline .date").Count);
    }

    [Fact]
    public void OrderDetailsPage_NoteRejected_ShowsNotInProgress()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder();
        _orders.Fail = new HttpRequestException("The order is not in progress.");
        var page = RenderOrder(order);

        // Act
        page.Find("form.note input").Change(Examples.WorkNote);
        page.Find("form.note").Submit();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains("The order is not in progress.", page.Find(".error").TextContent));
    }

    [Fact]
    public void OrderDetailsPage_ReadyForPickupRejected_ShowsNotInProgress()
    {
        // Arrange: the menu only shows the button in progress, so the API is the one that says no
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        _orders.Fail = new HttpRequestException("The order is not in progress.");
        var page = RenderOrder(order);

        // Act
        page.Find("button.readyforpickup").Click();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains("The order is not in progress.", page.Find(".error").TextContent));
    }

    [Fact]
    public void OrderDetailsPage_EmptyNote_ShowsTheNoteIsRequired()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);

        // Act: no text in the note
        page.Find("form.note").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("The note is required.", page.Find(".error").TextContent));
        Assert.Empty(_orders.AddedWorkNotes);
    }

    [Fact]
    public void OrderDetailsPage_UnknownOrder_ShowsOrderNotFound()
    {
        // Act: an id the API does not know
        var page = Render<OrderDetailsPage>(p => p.Add(x => x.Id, Guid.NewGuid()));

        // Assert
        page.WaitForAssertion(() => Assert.Contains("Order not found", page.Find(".error").TextContent));
    }

    // The order, and its customer, as the fake clients give them to the page.
    private IRenderedComponent<OrderDetailsPage> RenderOrder(OrderDto order)
    {
        _orders.Items.Add(order);
        _customers.Items.Add(TestDtos.NewCustomer() with { Id = order.CustomerId });
        return Render<OrderDetailsPage>(p => p.Add(x => x.Id, order.Id));
    }
}
