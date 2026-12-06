using System.Net;
using TailorManager.Core;

namespace TailorManager.Tests;

// POST /orders/{orderId}/communications (api.md). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PostOrdersCommunications_IncomingEmail_ReturnsOk()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.RecordCommunicationAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadOrderAsync();
        Assert.Equal(Examples.CommunicationContent, body.Communications.Single().Content);
        Assert.Contains(body.History, h => h.Type == "CommunicationRecorded");
    }

    [Fact]
    public async Task PostOrdersCommunications_Failed_ReturnsOkWithTheStatusUnchanged()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.RecordCommunicationAsync(order.Id, "Outgoing", "Failed");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadOrderAsync();
        Assert.Equal("InProgress", body.Status);
        Assert.Equal("Failed", body.Communications.Single().Outcome);
    }

    [Fact]
    public async Task PostOrdersCommunications_EmptyContent_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.RecordCommunicationAsync(order.Id, content: "");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersCommunications_FrontDesk_ReturnsOk()
    {
        // Arrange: the customer calls the counter (milestone 3: both parts record what the customer says)
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.RecordCommunicationAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
