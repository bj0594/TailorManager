using System.Net;
using System.Text.Json;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Tests the real client against answers the test gives it, so no API has to run.
public class OrdersClientTests
{
    private readonly StubHttpMessageHandler _handler = new();
    private readonly OrdersClient _client;

    public OrdersClientTests()
    {
        _client = new OrdersClient(_handler.CreateHttpClient(), new TokenStore());
    }

    [Fact]
    public async Task ListOrdersAsync_ApiReturnsTwo_ReturnsBoth()
    {
        // Arrange
        _handler.Respond("/orders", TestDtos.ToJson(new[] { TestDtos.NewOrder(), TestDtos.NewOrder(workDescription: Examples.OtherWorkDescription) }));

        // Act
        var result = await _client.ListOrdersAsync();

        // Assert
        Assert.Equal(2, result.Count);
        _handler.AssertSent(HttpMethod.Get, "/orders");
    }

    [Fact]
    public async Task ListOrdersAsync_LoggedIn_SendsTheToken()
    {
        // Arrange
        var client = new OrdersClient(_handler.CreateHttpClient(), new TokenStore { Token = "abc" });
        _handler.Respond("/orders", "[]");

        // Act
        await client.ListOrdersAsync();

        // Assert
        Assert.Equal("Bearer abc", _handler.Requests.Single().Headers.Authorization?.ToString());
    }

    [Fact]
    public async Task GetOrderAsync_ExistingId_ReadsIt()
    {
        // Arrange
        var order = TestDtos.NewOrder();
        _handler.Respond($"/orders/{order.Id}", TestDtos.ToJson(order));

        // Act
        var result = await _client.GetOrderAsync(order.Id);

        // Assert
        _handler.AssertSent(HttpMethod.Get, $"/orders/{order.Id}");
        Assert.Equal(Examples.WorkDescription, result.WorkDescription);
    }

    [Fact]
    public async Task StartWorkAsync_Always_SendsPatch()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/start", "", HttpStatusCode.NoContent);

        // Act
        await _client.StartWorkAsync(id);

        // Assert
        _handler.AssertSent(HttpMethod.Patch, $"/orders/{id}/start");
    }

    [Fact]
    public async Task StartWorkAsync_ApiAnswers409_ThrowsWithTheMessage()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/start", "The order is not Submitted.", HttpStatusCode.Conflict);

        // Act
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => _client.StartWorkAsync(id));

        // Assert
        Assert.Equal("The order is not Submitted.", ex.Message);
    }

    [Fact]
    public async Task AddWorkNoteAsync_Always_PostsTheWorkNote()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/notes", "{}");

        // Act
        await _client.AddWorkNoteAsync(id, Examples.WorkNote);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/notes");
        Assert.Contains(Examples.WorkNote, _handler.Bodies.Single());
    }

    [Fact]
    public async Task MarkReadyForPickupAsync_Always_SendsPatch()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/ready-for-pickup", "{}");

        // Act
        await _client.MarkReadyForPickupAsync(id);

        // Assert
        _handler.AssertSent(HttpMethod.Patch, $"/orders/{id}/ready-for-pickup");
    }

    [Fact]
    public async Task RegisterPaymentAsync_Always_PostsThePayment()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/payments", "{}");

        // Act
        await _client.RegisterPaymentAsync(id, Examples.PaymentAmount, Examples.TransactionReference);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/payments");
        var body = _handler.Bodies.Single();
        Assert.Contains(Examples.PaymentAmount.ToString(), body);
        Assert.Contains(Examples.TransactionReference, body);
    }

    [Fact]
    public async Task MarkDeliveredAsync_Always_SendsPatch()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/delivered", "{}");

        // Act
        await _client.MarkDeliveredAsync(id);

        // Assert
        _handler.AssertSent(HttpMethod.Patch, $"/orders/{id}/delivered");
    }

    [Fact]
    public async Task ListOrdersAsync_WithStatusAndCustomer_SendsThemInTheQuery()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        _handler.Respond("/orders", "[]");

        // Act
        await _client.ListOrdersAsync("InProgress", customerId);

        // Assert
        Assert.Equal($"?status=InProgress&customerId={customerId}", _handler.Requests[0].RequestUri!.Query);
    }

    [Fact]
    public async Task CreateOrderAsync_Valid_PostsTheOrder()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        _handler.Respond("/orders", TestDtos.ToJson(TestDtos.NewOrder(customerId)), HttpStatusCode.Created);

        // Act
        var result = await _client.CreateOrderAsync(customerId, "NewGarment", Examples.WorkDescription, [new NewOrderLineInput(null, Examples.WorkDescription, 1, Examples.AgreedPrice)]);

        // Assert
        _handler.AssertSent(HttpMethod.Post, "/orders");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal(customerId, body.GetProperty("customerId").GetGuid());
        Assert.Equal(Examples.WorkDescription, body.GetProperty("workDescription").GetString());
        Assert.Equal(Examples.AgreedPrice, body.GetProperty("lines")[0].GetProperty("unitPrice").GetDecimal());
        Assert.Equal(customerId, result.CustomerId);
    }

    [Fact]
    public async Task RequestCustomerDecisionAsync_Always_PostsTheRequest()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/decision-requests", "{}");

        // Act
        await _client.RequestCustomerDecisionAsync(id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/decision-requests");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal(Examples.ProposedWorkChange, body.GetProperty("proposedWorkChange").GetString());
        Assert.Equal(Examples.ProposedPriceAdjustment, body.GetProperty("proposedPriceAdjustment").GetDecimal());
    }

    [Fact]
    public async Task RecordCustomerDecisionAsync_Always_PostsTheDecision()
    {
        // Arrange
        var id = Guid.NewGuid();
        var requestId = Guid.NewGuid();
        var communicationId = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/decision-requests/{requestId}/decision", "{}");

        // Act
        await _client.RecordCustomerDecisionAsync(id, requestId, communicationId, true);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/decision-requests/{requestId}/decision");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal(communicationId, body.GetProperty("communicationId").GetGuid());
        Assert.True(body.GetProperty("approved").GetBoolean());
    }

    [Fact]
    public async Task ScheduleFittingAsync_Always_PostsTheDate()
    {
        // Arrange
        var id = Guid.NewGuid();
        var scheduledAt = new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.FromHours(1));
        _handler.Respond($"/orders/{id}/fittings", "{}");

        // Act
        await _client.ScheduleFittingAsync(id, scheduledAt);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/fittings");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal(scheduledAt, body.GetProperty("scheduledAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task CompleteFittingAsync_Always_PatchesTheOutcome()
    {
        // Arrange
        var id = Guid.NewGuid();
        var fittingId = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/fittings/{fittingId}/complete", "{}");

        // Act
        await _client.CompleteFittingAsync(id, fittingId, Examples.FittingOutcome);

        // Assert
        _handler.AssertSent(HttpMethod.Patch, $"/orders/{id}/fittings/{fittingId}/complete");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal(Examples.FittingOutcome, body.GetProperty("outcome").GetString());
    }

    [Fact]
    public async Task RecordCommunicationAsync_Always_PostsTheMessage()
    {
        // Arrange
        var id = Guid.NewGuid();
        var communication = new CommunicationInput("Email", "Incoming", "Customer", Examples.CommunicationContent, "Received", DateTimeOffset.Now);
        _handler.Respond($"/orders/{id}/communications", "{}");

        // Act
        await _client.RecordCommunicationAsync(id, communication);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/communications");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal("Incoming", body.GetProperty("direction").GetString());
        Assert.Equal(Examples.CommunicationContent, body.GetProperty("content").GetString());
    }

    [Fact]
    public async Task RecordInitialApprovalAsync_Always_PostsTheSignedForm()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/approvals", "{}", HttpStatusCode.Created);

        // Act
        await _client.RecordInitialApprovalAsync(id, "SignedForm", Examples.ApprovalDocumentReference);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/approvals");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal("SignedForm", body.GetProperty("method").GetString());
        Assert.Equal(Examples.ApprovalDocumentReference, body.GetProperty("documentReference").GetString());
    }

    [Fact]
    public async Task RecordInspectionFeeAgreementAsync_Always_PostsTheAgreement()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/inspection-fee-agreements", "{}", HttpStatusCode.Created);

        // Act
        await _client.RecordInspectionFeeAgreementAsync(id, Examples.InspectionFeeAmount, Examples.InspectionFeeDocumentReference);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/inspection-fee-agreements");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal(Examples.InspectionFeeAmount, body.GetProperty("amount").GetDecimal());
        Assert.Equal(Examples.InspectionFeeDocumentReference, body.GetProperty("documentReference").GetString());
    }

    [Fact]
    public async Task CreateOrderAsync_WithRelatedOrder_PostsTheLink()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var relatedOrderId = Guid.NewGuid();
        _handler.Respond("/orders", TestDtos.ToJson(TestDtos.NewOrder(customerId)), HttpStatusCode.Created);

        // Act
        await _client.CreateOrderAsync(customerId, "Repair", Examples.OtherWorkDescription, [new NewOrderLineInput(null, Examples.OtherWorkDescription, 1, Examples.AgreedPrice)], relatedOrderId);

        // Assert
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal(relatedOrderId, body.GetProperty("relatedOrderId").GetGuid());
    }

    [Fact]
    public async Task CreateOrderAsync_WithLines_PostsTheLines()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        _handler.Respond("/orders", TestDtos.ToJson(TestDtos.NewOrder(customerId)), HttpStatusCode.Created);

        // Act
        await _client.CreateOrderAsync(customerId, "Repair", Examples.WorkDescription, [new NewOrderLineInput(productId, null, 2, null)]);

        // Assert
        _handler.AssertSent(HttpMethod.Post, "/orders");
        var line = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement.GetProperty("lines")[0];
        Assert.Equal(productId, line.GetProperty("productId").GetGuid());
        Assert.Equal(2, line.GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task GetOrderByNumberAsync_ExistingNumber_ReadsIt()
    {
        // Arrange
        var order = TestDtos.NewOrder() with { OrderNumber = Examples.FirstOrderNumber };
        _handler.Respond($"/orders/number/{Examples.FirstOrderNumber}", TestDtos.ToJson(order));

        // Act
        var result = await _client.GetOrderByNumberAsync(Examples.FirstOrderNumber);

        // Assert
        _handler.AssertSent(HttpMethod.Get, $"/orders/number/{Examples.FirstOrderNumber}");
        Assert.Equal(order.Id, result.Id);
    }

    [Fact]
    public async Task ListOrdersAsync_WithSort_SendsTheSort()
    {
        // Arrange
        _handler.Respond("/orders", "[]");

        // Act
        await _client.ListOrdersAsync(status: "Submitted", sort: "newest");

        // Assert
        var request = _handler.AssertSent(HttpMethod.Get, "/orders");
        Assert.Equal("?status=Submitted&sort=newest", request.RequestUri!.Query);
    }

    [Fact]
    public async Task GetQueueSummaryAsync_Always_GetsTheSummary()
    {
        // Arrange
        _handler.Respond("/orders/summary", TestDtos.ToJson(new[] { new StatusCountDto("Submitted", 2, 1) }));

        // Act
        var result = await _client.GetQueueSummaryAsync();

        // Assert
        _handler.AssertSent(HttpMethod.Get, "/orders/summary");
        Assert.Equal(new StatusCountDto("Submitted", 2, 1), Assert.Single(result));
    }

    [Fact]
    public async Task ListFittingsAsync_ThePeriod_SendsFromAndTo()
    {
        // Arrange
        var from = new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.FromHours(1));
        _handler.Respond("/fittings", "[]");

        // Act
        await _client.ListFittingsAsync(from, from.AddDays(1));

        // Assert
        var request = _handler.AssertSent(HttpMethod.Get, "/fittings");
        Assert.Equal($"?from={Uri.EscapeDataString(from.ToString("O"))}&to={Uri.EscapeDataString(from.AddDays(1).ToString("O"))}", request.RequestUri!.Query);
    }

    [Fact]
    public async Task AssignToMeAsync_Always_PatchesTheOrder()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/assign", "{}");

        // Act
        await _client.AssignToMeAsync(id);

        // Assert
        _handler.AssertSent(HttpMethod.Patch, $"/orders/{id}/assign");
    }

    [Fact]
    public async Task RequestCustomerDecisionAsync_WithProduct_PostsTheProductId()
    {
        // Arrange
        var id = Guid.NewGuid();
        var productId = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/decision-requests", "{}");

        // Act
        await _client.RequestCustomerDecisionAsync(id, Examples.ProposedWorkChange, null, productId);

        // Assert
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal(productId, body.GetProperty("productId").GetGuid());
    }

    [Fact]
    public async Task SendMessageAsync_Sms_PostsTheChannelAndContent()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/messages", "{}");

        // Act
        await _client.SendMessageAsync(id, "SMS", Examples.MessageContent);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/messages");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal("SMS", body.GetProperty("channel").GetString());
        Assert.Equal(Examples.MessageContent, body.GetProperty("content").GetString());
    }

    [Fact]
    public async Task ListOrdersAsync_ReadyBeforeAndAssignedToMe_SendsThemInTheQuery()
    {
        // Arrange
        var readyBefore = new DateTimeOffset(2026, 11, 16, 0, 0, 0, TimeSpan.FromHours(1));
        _handler.Respond("/orders", "[]");

        // Act
        await _client.ListOrdersAsync(status: "ReadyForPickup", readyBefore: readyBefore, assignedToMe: true);

        // Assert
        var request = _handler.AssertSent(HttpMethod.Get, "/orders");
        Assert.Equal($"?status=ReadyForPickup&readyBefore={Uri.EscapeDataString(readyBefore.ToString("O"))}&assignedTo=me", request.RequestUri!.Query);
    }

    [Fact]
    public async Task RecordMeasurementAsync_Always_PostsTheNameAndTheValue()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/measurements", "{}");

        // Act
        await _client.RecordMeasurementAsync(id, Examples.MeasurementName, Examples.MeasurementValue);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/measurements");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal(Examples.MeasurementName, body.GetProperty("name").GetString());
        Assert.Equal(Examples.MeasurementValue, body.GetProperty("valueCm").GetDecimal());
    }

    [Fact]
    public async Task SignAsync_Always_PostsTheNameThePictureAndTheFee()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/signatures", "{}", HttpStatusCode.Created);

        // Act
        await _client.SignAsync(id, Examples.CustomerName, Examples.SignaturePng, Examples.InspectionFeeAmount);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/signatures");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal(Examples.CustomerName, body.GetProperty("signerName").GetString());
        Assert.Equal(Examples.SignaturePng, body.GetProperty("imagePngBase64").GetString());
        Assert.Equal(Examples.InspectionFeeAmount, body.GetProperty("inspectionFee").GetDecimal());
    }

    [Fact]
    public async Task GetSignatureImageAsync_Always_ReadsThePictureAsBase64()
    {
        // Arrange: the API answers with the picture's bytes (here the bytes of a short text)
        var id = Guid.NewGuid();
        var signatureId = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/signatures/{signatureId}", "PNG");

        // Act
        var picture = await _client.GetSignatureImageAsync(id, signatureId);

        // Assert
        _handler.AssertSent(HttpMethod.Get, $"/orders/{id}/signatures/{signatureId}");
        Assert.Equal(Convert.ToBase64String("PNG"u8.ToArray()), picture);
    }

    [Fact]
    public async Task SendInvoiceAsync_Always_PostsTheDescriptionTheAmountAndTheDueDate()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/invoices", "{}");

        // Act
        await _client.SendInvoiceAsync(id, Examples.InvoiceDescription, Examples.InvoiceAmount, new DateOnly(2026, 12, 18));

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/invoices");
        var body = JsonDocument.Parse(_handler.Bodies.Single()!).RootElement;
        Assert.Equal(Examples.InvoiceDescription, body.GetProperty("description").GetString());
        Assert.Equal(Examples.InvoiceAmount, body.GetProperty("amount").GetDecimal());
        Assert.Equal("2026-12-18", body.GetProperty("dueDate").GetString());
    }

    [Fact]
    public async Task RegisterInvoicePaymentAsync_Always_PostsTheReference()
    {
        // Arrange
        var id = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/invoices/{invoiceId}/payments", "{}");

        // Act
        await _client.RegisterInvoicePaymentAsync(id, invoiceId, Examples.InvoiceTransactionReference);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/invoices/{invoiceId}/payments");
        Assert.Equal(Examples.InvoiceTransactionReference, JsonDocument.Parse(_handler.Bodies.Single()!).RootElement.GetProperty("transactionReference").GetString());
    }

    [Fact]
    public async Task CancelOrderAsync_Always_PostsTheReason()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/cancel", "{}");

        // Act
        await _client.CancelOrderAsync(id, Examples.CancelReason);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/cancel");
        Assert.Equal(Examples.CancelReason, JsonDocument.Parse(_handler.Bodies.Single()!).RootElement.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task ChangeDueDateAsync_Always_PatchesTheDate()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/due-date", "{}");

        // Act
        await _client.ChangeDueDateAsync(id, new DateOnly(2026, 12, 11));

        // Assert
        _handler.AssertSent(HttpMethod.Patch, $"/orders/{id}/due-date");
        Assert.Equal("2026-12-11", JsonDocument.Parse(_handler.Bodies.Single()!).RootElement.GetProperty("dueDate").GetString());
    }

    [Fact]
    public async Task ChangeStatusAsync_Always_PatchesTheStatus()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/status", "{}");

        // Act
        await _client.ChangeStatusAsync(id, "WaitingForCustomer");

        // Assert
        _handler.AssertSent(HttpMethod.Patch, $"/orders/{id}/status");
        Assert.Equal("WaitingForCustomer", JsonDocument.Parse(_handler.Bodies.Single()!).RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task GetQueueSummaryAsync_LoggedInAfterTheClientWasMade_SendsTheToken()
    {
        // Arrange: the menu gets its client before the user logs in, and keeps it after
        var tokens = new TokenStore();
        var client = new OrdersClient(_handler.CreateHttpClient(), tokens);
        tokens.Token = "abc";
        _handler.Respond("/orders/summary", "[]");

        // Act
        await client.GetQueueSummaryAsync();

        // Assert
        Assert.Equal("Bearer abc", _handler.Requests.Single().Headers.Authorization?.ToString());
    }

    [Fact]
    public async Task StartTimerAsync_HourlyProduct_PostsTheProduct()
    {
        // Arrange
        var id = Guid.NewGuid();
        var productId = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/timers", "{}");

        // Act
        await _client.StartTimerAsync(id, productId);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/timers");
        Assert.Contains(productId.ToString(), _handler.Bodies.Single());
    }

    [Fact]
    public async Task StopTimerAsync_RunningTimer_PostsStop()
    {
        // Arrange
        var id = Guid.NewGuid();
        var timerId = Guid.NewGuid();
        _handler.Respond($"/orders/{id}/timers/{timerId}/stop", "{}");

        // Act
        await _client.StopTimerAsync(id, timerId);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/orders/{id}/timers/{timerId}/stop");
    }
}
