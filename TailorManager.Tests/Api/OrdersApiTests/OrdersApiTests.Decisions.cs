using System.Net;
using System.Net.Http.Json;
using TailorManager.Core;

namespace TailorManager.Tests;

// POST /orders/{orderId}/decision-requests and …/decision (api.md). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PostOrdersDecisionRequests_OrderInProgress_ReturnsOk()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.RequestCustomerDecisionAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadOrderAsync();
        Assert.Equal("WaitingForCustomer", body.Status);
        var request = Assert.Single(body.CustomerDecisionRequests);
        Assert.Equal("Pending", request.Status);
        Assert.Equal(Examples.ProposedPriceAdjustment, request.ProposedPriceAdjustment);
    }

    [Fact]
    public async Task PostOrdersDecisionRequests_AlreadyWaiting_ReturnsOkStillWaiting()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);
        (await workshop.RequestCustomerDecisionAsync(order.Id)).EnsureSuccessStatusCode();

        // Act
        var response = await workshop.RequestCustomerDecisionAsync(order.Id, null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadOrderAsync();
        Assert.Equal("WaitingForCustomer", body.Status);
        Assert.Equal(2, body.CustomerDecisionRequests.Count);
    }

    [Fact]
    public async Task PostOrdersDecision_Approved_ReturnsOkWithTheNewPrice()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderWaitingForCustomerAsync(workshop);
        var request = order.CustomerDecisionRequests.Single();

        // Act
        var response = await workshop.RecordCustomerDecisionAsync(order.Id, request.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadOrderAsync();
        Assert.Equal(Examples.AgreedPrice + Examples.ProposedPriceAdjustment, body.CurrentAgreedPrice);
        Assert.Equal("Approved", body.CustomerDecisionRequests.Single().Status);
        Assert.Equal("InProgress", body.Status);
    }

    [Fact]
    public async Task PostOrdersDecision_ApprovedWithoutPrice_ReturnsOkWithThePriceUnchanged()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderWaitingForCustomerAsync(workshop, proposedPriceAdjustment: null);

        // Act
        var response = await workshop.RecordCustomerDecisionAsync(order.Id, order.CustomerDecisionRequests.Single().Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadOrderAsync();
        Assert.Equal("Approved", body.CustomerDecisionRequests.Single().Status);
        Assert.Equal(Examples.AgreedPrice, body.CurrentAgreedPrice);
    }

    [Fact]
    public async Task PostOrdersDecision_Rejected_ReturnsOkWithThePriceUnchanged()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderWaitingForCustomerAsync(workshop);

        // Act
        var response = await workshop.RecordCustomerDecisionAsync(order.Id, order.CustomerDecisionRequests.Single().Id, approved: false);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadOrderAsync();
        Assert.Equal("Rejected", body.CustomerDecisionRequests.Single().Status);
        Assert.Equal(Examples.AgreedPrice, body.CurrentAgreedPrice);
    }

    [Fact]
    public async Task PostOrdersDecision_LastPendingRequest_ReturnsOkInProgress()
    {
        // Arrange: two requests, and the first is answered
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderWaitingForCustomerAsync(workshop);
        var requests = (await (await workshop.RequestCustomerDecisionAsync(order.Id, null)).ReadOrderAsync()).CustomerDecisionRequests;
        var afterFirst = await (await workshop.RecordCustomerDecisionAsync(order.Id, requests[0].Id)).ReadOrderAsync();

        // Act
        var response = await workshop.RecordCustomerDecisionAsync(order.Id, requests[1].Id);

        // Assert
        Assert.Equal("WaitingForCustomer", afterFirst.Status);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("InProgress", (await response.ReadOrderAsync()).Status);
    }

    [Fact]
    public async Task PostOrdersDecisionRequests_NotInProgress_ReturnsConflict()
    {
        // Arrange: a Submitted order
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await workshop.RequestCustomerDecisionAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersDecision_NoWrittenResponse_ReturnsConflict()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderWaitingForCustomerAsync(workshop);
        var requestId = order.CustomerDecisionRequests.Single().Id;

        // Act: an id that is not a message on the order
        var response = await workshop.PostAsJsonAsync($"/orders/{order.Id}/decision-requests/{requestId}/decision", new { communicationId = Guid.NewGuid(), approved = true });

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Record the customer's written response first.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task PostOrdersDecision_AlreadyAnswered_ReturnsConflict()
    {
        // Arrange: a request the customer has approved
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderWaitingForCustomerAsync(workshop);
        var requestId = order.CustomerDecisionRequests.Single().Id;
        (await workshop.RecordCustomerDecisionAsync(order.Id, requestId)).EnsureSuccessStatusCode();

        // Act
        var response = await workshop.RecordCustomerDecisionAsync(order.Id, requestId, approved: false);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersDecisionRequests_EmptyChange_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.RequestCustomerDecisionAsync(order.Id, proposedWorkChange: "");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersDecision_UnknownRequest_ReturnsNotFound()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.RecordCustomerDecisionAsync(order.Id, Guid.NewGuid());

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersDecisionRequests_WithProduct_ProposesTheProductsPrice()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.PostAsJsonAsync($"/orders/{order.Id}/decision-requests",
            new { proposedWorkChange = Examples.ProposedWorkChange, productId = ProductCatalog.SewOnSilverButtons.Id });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var request = Assert.Single((await response.ReadOrderAsync()).CustomerDecisionRequests);
        Assert.Equal(ProductCatalog.SewOnSilverButtons.Price, request.ProposedPriceAdjustment);
    }

    [Fact]
    public async Task PostOrdersDecisionRequests_ProductAndPrice_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.PostAsJsonAsync($"/orders/{order.Id}/decision-requests",
            new { proposedWorkChange = Examples.ProposedWorkChange, proposedPriceAdjustment = Examples.ProposedPriceAdjustment, productId = ProductCatalog.SewOnSilverButtons.Id });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersDecisionRequests_UnknownProduct_ReturnsNotFound()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.PostAsJsonAsync($"/orders/{order.Id}/decision-requests",
            new { proposedWorkChange = Examples.ProposedWorkChange, productId = Guid.NewGuid() });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
