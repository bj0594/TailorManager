using System.Net;
using System.Net.Http.Json;
using TailorManager.Core;

namespace TailorManager.Tests;

// POST /orders/{orderId}/payments and PATCH …/delivered (api.md). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PostOrdersPayments_FullPayment_ReturnsOk()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderReadyForPickupAsync(workshop);

        // Act
        var response = await frontDesk.RegisterPaymentAsync(order.Id, Examples.PaymentAmount);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal(0m, body!.OutstandingBalance);
        Assert.Equal("Delivered", body.Status);
        Assert.Equal(Examples.TransactionReference, Assert.Single(body.Payments).TransactionReference);
    }

    [Fact]
    public async Task PatchOrdersDelivered_FreeOrderReadyForPickup_ReturnsOk()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderReadyForPickupAsync(workshop, agreedPrice: 0m);

        // Act
        var response = await frontDesk.MarkDeliveredAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal("Delivered", body!.Status);
    }

    [Fact]
    public async Task PostOrdersPayments_NotReadyForPickup_ReturnsConflict()
    {
        // Arrange: an order in progress
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await frontDesk.RegisterPaymentAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The order is not ready for pickup.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task PostOrdersPayments_WrongAmount_ReturnsConflict()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderReadyForPickupAsync(workshop);

        // Act
        var response = await frontDesk.RegisterPaymentAsync(order.Id, Examples.PaymentAmount - 1);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The amount is not the outstanding balance.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task PostOrdersPayments_TransactionAlreadyRegistered_ReturnsConflict()
    {
        // Arrange: the transaction is already registered on another order
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var paid = await frontDesk.CreateOrderReadyForPickupAsync(workshop);
        (await frontDesk.RegisterPaymentAsync(paid.Id)).EnsureSuccessStatusCode();
        var order = await frontDesk.CreateOrderReadyForPickupAsync(workshop);

        // Act
        var response = await frontDesk.RegisterPaymentAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PatchOrdersDelivered_NotReadyForPickup_ReturnsConflict()
    {
        // Arrange: a free order in progress
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderAsync(agreedPrice: 0m);
        (await workshop.StartWorkAsync(order.Id)).EnsureSuccessStatusCode();

        // Act
        var response = await frontDesk.MarkDeliveredAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PatchOrdersDelivered_OutstandingBalance_ReturnsConflict()
    {
        // Arrange: ready for pickup, and nothing paid
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderReadyForPickupAsync(workshop);

        // Act
        var response = await frontDesk.MarkDeliveredAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Register the payment first.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task PostOrdersPayments_EmptyTransactionReference_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderReadyForPickupAsync(workshop);

        // Act
        var response = await frontDesk.PostAsJsonAsync($"/orders/{order.Id}/payments", new { amount = Examples.PaymentAmount, transactionReference = "" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
