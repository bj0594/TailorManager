using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// The order page's layout in milestone 2 (§5, The order page): the top, the column to the right, and the action menu.
// RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_Top_ShowsTheNumberTheDescriptionTheBalanceAndTheLines()
    {
        // Arrange: order 1001 with a service and a manual line
        var order = TestDtos.NewOrder() with
        {
            OrderNumber = Examples.FirstOrderNumber,
            Lines =
            [
                new OrderLineDto(Guid.NewGuid(), Guid.NewGuid(), "Shorten trousers", 1, 450m, 450m),
                new OrderLineDto(Guid.NewGuid(), null, Examples.ManualLineDescription, 1, Examples.ManualLinePrice, Examples.ManualLinePrice)
            ]
        };

        // Act
        var page = RenderOrder(order);

        // Assert
        Assert.Contains("1001", page.Find(".order-number").TextContent);
        Assert.Contains(Examples.WorkDescription, page.Find("h1").TextContent);
        Assert.Contains("450", page.Find(".outstanding-balance").TextContent);
        var lines = page.FindAll(".lines tr.line");
        Assert.Equal(2, lines.Count);
        Assert.Contains("Shorten trousers", lines[0].TextContent);
        Assert.Contains("450", lines[0].TextContent);
    }

    [Fact]
    public void OrderDetailsPage_DetailsColumn_ShowsTheStatusTheEmployeeTheDatesTheCustomerAndPayable()
    {
        // Arrange: a reclamation Ola has, due 7 December, with a fitting 3 December at 10:00
        var earlierId = Guid.NewGuid();
        var fittingAt = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
        var order = TestDtos.NewOrder() with
        {
            Status = "WaitingForFitting",
            AssignedEmployeeName = "Ola N.",
            DueDate = new DateOnly(2026, 12, 7),
            RelatedOrderId = earlierId,
            Fittings = [new FittingDto(Guid.NewGuid(), fittingAt, null, null)],
            IsCovered = true
        };

        // Act
        var page = RenderOrder(order);

        // Assert
        var details = page.Find("aside.details");
        Assert.Contains("Waiting for fitting", details.QuerySelector(".status")!.TextContent);
        Assert.Contains("Ola N.", details.QuerySelector(".assigned")!.TextContent);
        Assert.Contains("07.12.2026", details.QuerySelector(".due-date")!.TextContent);
        var customer = details.QuerySelector(".customer")!.TextContent;
        Assert.Contains(Examples.CustomerName, customer);
        Assert.Contains(Examples.CustomerPhone, customer);
        Assert.Contains(Examples.CustomerEmail, customer);
        Assert.Equal($"orders/{earlierId}", details.QuerySelector(".earlier-order a")!.GetAttribute("href"));
        Assert.Contains(fittingAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"), details.QuerySelector(".next-fitting")!.TextContent);
        Assert.Contains("Covered", details.QuerySelector(".payment")!.TextContent);
    }

    [Fact]
    public void OrderDetailsPage_ActionMenu_ShowsOnlyWhatTheStatusAllows()
    {
        // Act and assert: Workshop, on an order in progress
        _tokens.Role = Roles.Workshop;
        var inProgress = RenderOrder(TestDtos.NewOrder() with { Status = "InProgress" });
        Assert.NotEmpty(inProgress.FindAll(".order-info button.readyforpickup"));
        Assert.NotEmpty(inProgress.FindAll(".products form.decisionrequest"));
        Assert.NotEmpty(inProgress.FindAll(".order-info form.fitting"));
        Assert.Empty(inProgress.FindAll("button.start"));

        // Act and assert: FrontDesk, on a submitted order
        _tokens.Role = Roles.FrontDesk;
        var submitted = RenderOrder(TestDtos.NewOrder());
        Assert.NotEmpty(submitted.FindAll("details.paper-form form.initialapproval"));
        Assert.Empty(submitted.FindAll("form.payment"));
        Assert.Empty(submitted.FindAll("button.deliver"));
    }

    [Fact]
    public void OrderDetailsPage_TakeOrder_AssignsItToMe()
    {
        // Arrange: Kari's order, or nobody's
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);

        // Act
        page.Find(".order-info button.take").Click();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains(order.Id, _orders.AssignedIds);
            Assert.Contains("Ola N.", page.Find(".assigned").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_Layout_CardsLikeTheMockup()
    {
        // Arrange: order 1001 with one line
        var order = TestDtos.NewOrder() with
        {
            OrderNumber = Examples.FirstOrderNumber,
            Lines = [new OrderLineDto(Guid.NewGuid(), Guid.NewGuid(), "Shorten trousers", 1, 450m, 450m)]
        };

        // Act
        var page = RenderOrder(order);

        // Assert: like the mockup (order-page.png): the number and the description in a card at the top, the products and
        // services as a table with headings and the order total, the outstanding payment in its own card to the right,
        // then a card with the order's details, and a card with the customer and the measurements
        Assert.NotNull(page.Find(".order-top.card .order-number"));
        Assert.Equal(4, page.FindAll(".products.card table.lines thead th").Count);
        Assert.Contains("450", page.Find(".products.card table.lines tfoot").TextContent);
        Assert.NotNull(page.Find("aside.details .balance.card .outstanding-balance"));
        Assert.NotNull(page.Find("aside.details .order-info.card .status"));
        Assert.NotNull(page.Find("aside.details .customer-card.card .customer"));
        Assert.NotNull(page.Find("aside.details .customer-card.card .measurements"));
    }

    [Fact]
    public void OrderDetailsPage_Layout_TwoColumnsWithEachActionWhereItBelongs()
    {
        // Act and assert: Workshop, on an order in progress. No menu of its own: each action is with what it changes
        _tokens.Role = Roles.Workshop;
        var inProgress = RenderOrder(TestDtos.NewOrder() with { Status = "InProgress" });
        Assert.Empty(inProgress.FindAll("nav.actions"));
        Assert.NotNull(inProgress.Find(".order-info button.readyforpickup"));
        Assert.NotNull(inProgress.Find(".order-info button.take"));
        Assert.NotNull(inProgress.Find(".order-info details.change-status form.status-change"));
        Assert.NotNull(inProgress.Find(".order-info details.schedule-fitting form.fitting"));
        Assert.NotNull(inProgress.Find(".products details.propose-change form.decisionrequest"));
        Assert.NotNull(inProgress.Find("details.record-answer form.communication"));

        // Act and assert: FrontDesk, on an order ready for pickup. The payment is with the balance
        _tokens.Role = Roles.FrontDesk;
        var ready = RenderOrder(TestDtos.NewOrder() with { Status = "ReadyForPickup" });
        Assert.NotNull(ready.Find(".balance form.payment"));
        Assert.NotNull(ready.Find(".balance button.deliver"));
        Assert.NotNull(ready.Find(".balance details.send-invoice form.invoice"));
        Assert.NotNull(ready.Find(".order-info details.cancel-order form.cancel"));
        Assert.NotNull(ready.Find("details.paper-form form.initialapproval"));
    }

    [Fact]
    public void OrderDetailsPage_Status_IsShownInWords()
    {
        // Act
        var page = RenderOrder(TestDtos.NewOrder() with { Status = "WaitingForCustomer" });

        // Assert
        Assert.Contains("Waiting for customer", page.Find(".status").TextContent);
    }

    [Fact]
    public void OrderDetailsPage_Type_IsShownInWords()
    {
        // Act
        var page = RenderOrder(TestDtos.NewOrder() with { Type = "NewGarment" });

        // Assert
        Assert.Contains("New garment", page.Find(".order-number").TextContent);
    }

    [Fact]
    public void OrderDetailsPage_NoApprovalsOrMessages_HidesTheirHeadings()
    {
        // Act: a new order without approvals or messages
        var page = RenderOrder(TestDtos.NewOrder() with { CustomerApprovals = [], Communications = [] });

        // Assert
        Assert.Empty(page.FindAll("ul.approvals"));
        Assert.Empty(page.FindAll("ul.communications"));
        Assert.DoesNotContain(page.FindAll("h2"), heading => heading.TextContent is "Approvals" or "Communication");
    }

    [Fact]
    public void OrderDetailsPage_MyOrder_HasNoTakeButton()
    {
        // Arrange: Ola has the order already
        _tokens.Role = Roles.Workshop;
        var ola = Guid.NewGuid();
        _tokens.UserId = ola;
        var order = TestDtos.NewOrder() with { Status = "InProgress", AssignedEmployeeId = ola, AssignedEmployeeName = "Ola N." };

        // Act
        var page = RenderOrder(order);

        // Assert
        Assert.Contains("Ola N.", page.Find(".assigned").TextContent);
        Assert.Empty(page.FindAll(".order-info button.take"));
    }

    [Theory]
    [InlineData("Delivered")]
    [InlineData("Cancelled")]
    public void OrderDetailsPage_Closed_HasNoPaperForm(string status)
    {
        // Arrange: the front desk, on a closed order
        _tokens.Role = Roles.FrontDesk;

        // Act
        var page = RenderOrder(TestDtos.NewOrder() with { Status = status });

        // Assert: no action changes a closed order (milestone 3)
        Assert.Empty(page.FindAll("details.paper-form"));
    }
}
