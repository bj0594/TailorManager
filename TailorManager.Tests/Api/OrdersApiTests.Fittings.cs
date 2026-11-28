using System.Net;
using TailorManager.Core;

namespace TailorManager.Tests;

// POST /orders/{orderId}/fittings and PATCH …/fittings/{fittingId}/complete (api.md). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PostOrdersFittings_OrderInProgress_ReturnsOk()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.ScheduleFittingAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadOrderAsync();
        Assert.Equal("WaitingForFitting", body.Status);
        Assert.Single(body.Fittings);
    }

    [Fact]
    public async Task PatchOrdersFittingsComplete_ScheduledFitting_ReturnsOk()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderWaitingForFittingAsync(workshop);

        // Act
        var response = await workshop.CompleteFittingAsync(order.Id, order.Fittings.Single().Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadOrderAsync();
        Assert.Equal(Examples.FittingOutcome, body.Fittings.Single().Outcome);
    }

    [Fact]
    public async Task PatchOrdersFittingsComplete_LastOpenFitting_ReturnsOkInProgress()
    {
        // Arrange: two fittings, and the first is completed
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderWaitingForFittingAsync(workshop);
        var fittings = (await (await workshop.ScheduleFittingAsync(order.Id)).ReadOrderAsync()).Fittings;
        var afterFirst = await (await workshop.CompleteFittingAsync(order.Id, fittings[0].Id)).ReadOrderAsync();

        // Act
        var response = await workshop.CompleteFittingAsync(order.Id, fittings[1].Id);

        // Assert
        Assert.Equal("WaitingForFitting", afterFirst.Status);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("InProgress", (await response.ReadOrderAsync()).Status);
    }

    [Fact]
    public async Task PostOrdersFittings_NotInProgress_ReturnsConflict()
    {
        // Arrange: a Submitted order
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await workshop.ScheduleFittingAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PatchOrdersFittingsComplete_OrderNotWaiting_ReturnsConflict()
    {
        // Arrange: an order in progress, with no fitting
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.CompleteFittingAsync(order.Id, Guid.NewGuid());

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The order is not waiting for a fitting.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task PatchOrdersFittingsComplete_AlreadyCompleted_ReturnsConflict()
    {
        // Arrange: two fittings, and the first is completed
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderWaitingForFittingAsync(workshop);
        var fittings = (await (await workshop.ScheduleFittingAsync(order.Id)).ReadOrderAsync()).Fittings;
        (await workshop.CompleteFittingAsync(order.Id, fittings[0].Id)).EnsureSuccessStatusCode();

        // Act
        var response = await workshop.CompleteFittingAsync(order.Id, fittings[0].Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersFittings_DateHasPassed_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.ScheduleFittingAsync(order.Id, DateTimeOffset.UtcNow.AddDays(-1));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("The date has passed.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task PatchOrdersFittingsComplete_UnknownFitting_ReturnsNotFound()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderWaitingForFittingAsync(workshop);

        // Act
        var response = await workshop.CompleteFittingAsync(order.Id, Guid.NewGuid());

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
