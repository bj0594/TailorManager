using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// DecisionRequestForm and DecisionRequestList on the order page. RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_SubmitDecisionRequest_ShowsWaitingForCustomer()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);

        // Act
        page.Find("form.decisionrequest input.workchange").Change(Examples.ProposedWorkChange);
        page.Find("form.decisionrequest input.priceadjustment").Change(Examples.ProposedPriceAdjustment.ToString());
        page.Find("form.decisionrequest").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, Examples.ProposedWorkChange, (decimal?)Examples.ProposedPriceAdjustment), _orders.DecisionRequests);
            Assert.Contains("WaitingForCustomer", page.Find(".status").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_ApproveChange_ShowsTheNewPrice()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var request = TestDtos.NewDecisionRequest();
        var order = TestDtos.NewOrder() with { Status = "WaitingForCustomer", CustomerDecisionRequests = [request] };
        var page = RenderOrder(order);

        // Act
        page.Find("button.approve").Click();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains(_orders.Decisions, d => d.Id == order.Id && d.RequestId == request.Id && d.Approved);
            Assert.Contains((Examples.AgreedPrice + Examples.ProposedPriceAdjustment).ToString(), page.Find(".current-price").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_RejectChange_KeepsThePrice()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var request = TestDtos.NewDecisionRequest();
        var order = TestDtos.NewOrder() with { Status = "WaitingForCustomer", CustomerDecisionRequests = [request] };
        var page = RenderOrder(order);

        // Act
        page.Find("button.reject").Click();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains(_orders.Decisions, d => d.Id == order.Id && d.RequestId == request.Id && !d.Approved);
            Assert.Contains(Examples.AgreedPrice.ToString(), page.Find(".current-price").TextContent);
            Assert.Contains("Rejected", page.Find(".decisionrequests").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_Approve_SendsTheCustomersLatestMessage()
    {
        // Arrange: the customer has answered by email
        _tokens.Role = Roles.Workshop;
        var request = TestDtos.NewDecisionRequest();
        var answer = new CommunicationDto(Guid.NewGuid(), "Email", "Incoming", "Customer", Examples.CommunicationContent, "Received", DateTimeOffset.Now);
        var order = TestDtos.NewOrder() with { Status = "WaitingForCustomer", CustomerDecisionRequests = [request], Communications = [answer] };
        var page = RenderOrder(order);

        // Act
        page.Find("button.approve").Click();

        // Assert
        page.WaitForAssertion(() => Assert.Equal(answer.Id, Assert.Single(_orders.Decisions).CommunicationId));
    }

    [Fact]
    public void OrderDetailsPage_ApproveWithoutResponse_ShowsTheMessage()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "WaitingForCustomer", CustomerDecisionRequests = [TestDtos.NewDecisionRequest()] };
        _orders.Fail = new HttpRequestException("Record the customer's written response first.");
        var page = RenderOrder(order);

        // Act
        page.Find("button.approve").Click();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains("Record the customer's written response first", page.Find(".error").TextContent));
    }
}
