using System.Net;
using System.Net.Http.Json;
using TailorManager.Core;

namespace TailorManager.Tests;

// Starts the API in memory with the fake repository, so the tests need no database.
// The tests are split like OrderService: the other parts are in OrdersApiTests.<Feature>.cs.
public partial class OrdersApiTests : ApiTestBase
{
    [Fact]
    public async Task PostOrders_ValidOrder_ReturnsCreated()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();

        // Act
        var response = await client.PostOrderAsync(customer.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal(customer.Id, body!.CustomerId);
    }

    [Fact]
    public async Task PostOrders_FreeOrder_ReturnsZeroOutstandingBalance()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();

        // Act
        var response = await client.PostAsJsonAsync(
            "/orders",
            new
            {
                customerId = customer.Id,
                type = "NewGarment",
                workDescription = Examples.WorkDescription,
                agreedPrice = 0m,
                relatedOrderId = (Guid?)null
            });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();

        Assert.NotNull(body);
        Assert.Equal(0m, body.OutstandingBalance);
    }

    [Fact]
    public async Task PostOrders_WithoutToken_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/orders", new { });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_NotFrontDesk_ReturnsForbidden()
    {
        // Arrange: a logged-in user without the role
        var user = await _factory.LogInAsWorkshopAsync();

        // Act
        var response = await user.PostAsJsonAsync("/orders", new { });

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_LoggedIn_StoresTheEmployeeInTheHistory()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();

        // Act
        var response = await client.PostOrderAsync(customer.Id);

        // Assert
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal(Examples.EmployeeDisplayName, body!.History[0].ActorDisplayName);
    }

    [Fact]
    public async Task GetOrder_ExistingId_ReturnsOk()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var order = await client.CreateOrderAsync();

        // Act
        var response = await client.GetAsync($"/orders/{order.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal(order.Id, body!.Id);
    }

    [Fact]
    public async Task PatchOrdersStart_ExistingOrder_ReturnsOk()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var order = await client.CreateOrderAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();

        // Act
        var response = await workshop.StartWorkAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal("InProgress", body!.Status);
        Assert.Contains(body.History, h => h.Type == "StatusChanged" && h.ActorDisplayName == "Ola N.");
    }

    // Each order action is for one role only (§4). The other role gets 403 before the order is looked up,
    // so a random id is enough. A new 403 cycle is one more line here (RED), and the [Authorize] on the action (GREEN).
    [Theory]
    [InlineData(Roles.FrontDesk, "PATCH", "start")]
    [InlineData(Roles.FrontDesk, "POST", "notes")]
    [InlineData(Roles.FrontDesk, "PATCH", "ready-for-pickup")]
    [InlineData(Roles.FrontDesk, "POST", "decision-requests")]
    [InlineData(Roles.FrontDesk, "POST", "decision-requests/5f8d2c1e-3a4b-4c6d-8e9f-0a1b2c3d4e5f/decision")]
    [InlineData(Roles.FrontDesk, "POST", "fittings")]
    [InlineData(Roles.FrontDesk, "PATCH", "fittings/5f8d2c1e-3a4b-4c6d-8e9f-0a1b2c3d4e5f/complete")]
    [InlineData(Roles.FrontDesk, "POST", "communications")]
    [InlineData(Roles.Workshop, "POST", "approvals")]
    [InlineData(Roles.Workshop, "POST", "inspection-fee-agreements")]
    [InlineData(Roles.Workshop, "POST", "payments")]
    [InlineData(Roles.Workshop, "PATCH", "delivered")]
    public async Task OrderActions_OtherRole_ReturnsForbidden(string role, string method, string action)
    {
        // Arrange
        var client = await _factory.LogInAsAsync(role);
        var request = new HttpRequestMessage(new HttpMethod(method), $"/orders/{Guid.NewGuid()}/{action}") { Content = JsonContent.Create(new { }) };

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PatchOrdersStart_NotSubmitted_ReturnsConflict()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var order = await client.CreateOrderAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        await workshop.StartWorkAsync(order.Id);

        // Act
        var response = await workshop.StartWorkAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The order is not Submitted.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task PostOrdersNotes_OrderInProgress_ReturnsOk()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await client.CreateOrderAsync();
        await workshop.StartWorkAsync(order.Id);

        // Act
        var response = await workshop.AddWorkNoteAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Contains(body!.History, h => h.Type == "WorkNoteAdded" && h.Note == Examples.WorkNote);
    }

    [Fact]
    public async Task PatchOrdersReadyForPickup_OrderInProgress_ReturnsOk()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        await workshop.StartWorkAsync(order.Id);

        // Act
        var response = await workshop.MarkReadyForPickupAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal("ReadyForPickup", body!.Status);
        Assert.Contains(body.History, h => h.Type == "NotificationRequested");
    }

    [Fact]
    public async Task GetOrders_WithStatusAndCustomer_ReturnsOnlyMatching()
    {
        // Arrange: the match, an order for the same customer that is still Submitted, and an InProgress order for another customer
        var client = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var customer = await client.CreateCustomerAsync();
        var match = await (await client.PostOrderAsync(customer.Id)).ReadOrderAsync();
        await workshop.StartWorkAsync(match.Id);
        await client.PostOrderAsync(customer.Id);
        var other = await client.CreateOrderAsync();
        await workshop.StartWorkAsync(other.Id);

        // Act
        var response = await client.GetAsync($"/orders?status=InProgress&customerId={customer.Id}");

        // Assert
        var body = await response.Content.ReadFromJsonAsync<List<OrderResponse>>();
        Assert.Equal(match.Id, Assert.Single(body!).Id);
    }

    [Fact]
    public async Task GetOrder_AfterStart_ReturnsTheHistoryOldestFirst()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderAsync();
        (await workshop.StartWorkAsync(order.Id)).EnsureSuccessStatusCode();

        // Act
        var response = await workshop.GetAsync($"/orders/{order.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal(new[] { "OrderCreated", "StatusChanged" }, body!.History.Select(h => h.Type));
        Assert.NotEqual(default, body.History[0].OccurredAt);
        Assert.True(body.History[0].OccurredAt <= body.History[1].OccurredAt);
    }

    [Fact]
    public async Task PostOrders_WithRelatedOrder_ReturnsCreatedWithTheLink()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var earlier = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.PostOrderAsync(earlier.CustomerId, Examples.OtherWorkDescription, relatedOrderId: earlier.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal(earlier.Id, body!.RelatedOrderId);
    }

    [Fact]
    public async Task PostOrdersNotes_NotInProgress_ReturnsConflict()
    {
        // Arrange: a Submitted order
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await workshop.AddWorkNoteAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The order is not in progress.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task PatchOrdersReadyForPickup_NotInProgress_ReturnsConflict()
    {
        // Arrange: a Submitted order
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await workshop.MarkReadyForPickupAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The order is not in progress.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task PatchOrdersStart_DeliveredOrder_ReturnsConflict()
    {
        // Arrange: a free order that is delivered
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderReadyForPickupAsync(workshop, agreedPrice: 0m);
        (await frontDesk.MarkDeliveredAsync(order.Id)).EnsureSuccessStatusCode();

        // Act
        var response = await workshop.StartWorkAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_EarlierOrderFromAnotherCustomer_ReturnsConflict()
    {
        // Arrange: an order for another customer
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var otherCustomersOrder = await frontDesk.CreateOrderAsync();
        var customer = await frontDesk.CreateCustomerAsync(Examples.OtherCustomerName);

        // Act
        var response = await frontDesk.PostOrderAsync(customer.Id, Examples.OtherWorkDescription, relatedOrderId: otherCustomersOrder.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_NegativePrice_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var customer = await frontDesk.CreateCustomerAsync();

        // Act
        var response = await frontDesk.PostOrderAsync(customer.Id, agreedPrice: -1m);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("The price cannot be negative.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task PostOrders_EmptyWorkDescription_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var customer = await frontDesk.CreateCustomerAsync();

        // Act
        var response = await frontDesk.PostOrderAsync(customer.Id, workDescription: "");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersNotes_EmptyNote_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.AddWorkNoteAsync(order.Id, "");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_UnknownCustomer_ReturnsNotFound()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();

        // Act
        var response = await frontDesk.PostOrderAsync(Guid.NewGuid());

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_UnknownEarlierOrder_ReturnsNotFound()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var customer = await frontDesk.CreateCustomerAsync();

        // Act
        var response = await frontDesk.PostOrderAsync(customer.Id, relatedOrderId: Guid.NewGuid());

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetOrder_UnknownId_ReturnsNotFound()
    {
        // Arrange
        var workshop = await _factory.LogInAsWorkshopAsync();

        // Act
        var response = await workshop.GetAsync($"/orders/{Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Each endpoint under /orders/{orderId}, with a body that passes the validation, so only the unknown id is wrong.
    [Theory]
    [InlineData(Roles.Workshop, "GET", "", null)]
    [InlineData(Roles.Workshop, "PATCH", "/start", null)]
    [InlineData(Roles.Workshop, "POST", "/notes", """{ "note": "Hem pinned, ready to sew" }""")]
    [InlineData(Roles.Workshop, "PATCH", "/ready-for-pickup", null)]
    [InlineData(Roles.Workshop, "POST", "/decision-requests", """{ "proposedWorkChange": "Also take in the waist by 2 cm", "proposedPriceAdjustment": 150 }""")]
    [InlineData(Roles.Workshop, "POST", "/decision-requests/5f8d2c1e-3a4b-4c6d-8e9f-0a1b2c3d4e5f/decision", """{ "communicationId": "5f8d2c1e-3a4b-4c6d-8e9f-0a1b2c3d4e5f", "approved": true }""")]
    [InlineData(Roles.Workshop, "POST", "/fittings", """{ "scheduledAt": "2099-01-03T10:00:00+00:00" }""")]
    [InlineData(Roles.Workshop, "PATCH", "/fittings/5f8d2c1e-3a4b-4c6d-8e9f-0a1b2c3d4e5f/complete", """{ "outcome": "The length is right" }""")]
    [InlineData(Roles.Workshop, "POST", "/communications", """{ "channel": "Email", "direction": "Incoming", "source": "Customer", "content": "Yes, please take in the waist as well.", "outcome": "Received", "occurredAt": "2026-01-02T14:00:00+00:00" }""")]
    [InlineData(Roles.FrontDesk, "POST", "/approvals", """{ "method": "SignedForm", "documentReference": "FORM-1001" }""")]
    [InlineData(Roles.FrontDesk, "POST", "/inspection-fee-agreements", """{ "amount": 150, "documentReference": "FORM-1002" }""")]
    [InlineData(Roles.FrontDesk, "POST", "/payments", """{ "amount": 450, "transactionReference": "TX-1001" }""")]
    [InlineData(Roles.FrontDesk, "PATCH", "/delivered", null)]
    public async Task OrderEndpoints_UnknownOrder_ReturnNotFound(string role, string method, string action, string? body)
    {
        // Arrange
        var client = await _factory.LogInAsAsync(role);
        var request = new HttpRequestMessage(new HttpMethod(method), $"/orders/{Guid.NewGuid()}{action}");
        if (body is not null)
        {
            request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        }

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetOrders_StorageUnavailable_ReturnsServiceUnavailable()
    {
        // Arrange
        var client = await _factory.WithBrokenStorage().LogInAsWorkshopAsync();

        // Act
        var response = await client.GetAsync("/orders");

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
