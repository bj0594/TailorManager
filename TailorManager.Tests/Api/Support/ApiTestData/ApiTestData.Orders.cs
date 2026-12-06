using System.Net.Http.Json;

namespace TailorManager.Tests;

// Making an order in the status a test needs, and the order actions in api.md, as extension methods on a logged-in client.
//   var order = await frontDesk.CreateOrderReadyForPickupAsync(workshop);
//   var response = await frontDesk.RegisterPaymentAsync(order.Id);
public static partial class ApiTestData
{
    // A new customer and an order for them, and the order from the answer. The client must be logged in as FrontDesk.
    public static async Task<OrderResponse> CreateOrderAsync(this HttpClient client, string workDescription = Examples.WorkDescription, decimal agreedPrice = Examples.AgreedPrice)
    {
        var customer = await client.CreateCustomerAsync();
        var response = await client.PostOrderAsync(customer.Id, workDescription, agreedPrice);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrderResponse>())!;
    }

    // An order that is InProgress: Kari (frontDesk) makes it, and Ola (workshop) starts it.
    public static async Task<OrderResponse> CreateOrderInProgressAsync(this HttpClient frontDesk, HttpClient workshop)
    {
        var order = await frontDesk.CreateOrderAsync();
        (await workshop.StartWorkAsync(order.Id)).EnsureSuccessStatusCode();
        return order;
    }

    // An order that is ReadyForPickup: Kari (frontDesk) makes it, and Ola (workshop) starts it and marks it.
    public static async Task<OrderResponse> CreateOrderReadyForPickupAsync(this HttpClient frontDesk, HttpClient workshop, decimal agreedPrice = Examples.AgreedPrice)
    {
        var order = await frontDesk.CreateOrderAsync(agreedPrice: agreedPrice);
        (await workshop.StartWorkAsync(order.Id)).EnsureSuccessStatusCode();
        (await workshop.MarkReadyForPickupAsync(order.Id)).EnsureSuccessStatusCode();
        return order;
    }

    // The order actions in api.md. Each one gives the whole answer, so a test can check the status code.
    public static Task<HttpResponseMessage> StartWorkAsync(this HttpClient client, Guid orderId) =>
        client.PatchAsync($"/orders/{orderId}/start", null);

    public static Task<HttpResponseMessage> AddWorkNoteAsync(this HttpClient client, Guid orderId, string note = Examples.WorkNote) =>
        client.PostAsJsonAsync($"/orders/{orderId}/notes", new { note });

    public static Task<HttpResponseMessage> MarkReadyForPickupAsync(this HttpClient client, Guid orderId) =>
        client.PatchAsync($"/orders/{orderId}/ready-for-pickup", null);

    public static Task<HttpResponseMessage> MarkDeliveredAsync(this HttpClient client, Guid orderId) =>
        client.PatchAsync($"/orders/{orderId}/delivered", null);

    public static Task<HttpResponseMessage> RegisterPaymentAsync(this HttpClient client, Guid orderId, decimal amount = Examples.PaymentAmount) =>
        client.PostAsJsonAsync($"/orders/{orderId}/payments", NewPaymentRequest(amount));

    public static Task<HttpResponseMessage> RequestCustomerDecisionAsync(this HttpClient client, Guid orderId, decimal? proposedPriceAdjustment = Examples.ProposedPriceAdjustment, string proposedWorkChange = Examples.ProposedWorkChange) =>
        client.PostAsJsonAsync($"/orders/{orderId}/decision-requests", new { proposedWorkChange, proposedPriceAdjustment });

    // Records the customer's written answer first (an incoming email), and sends its id with the decision.
    public static async Task<HttpResponseMessage> RecordCustomerDecisionAsync(this HttpClient client, Guid orderId, Guid requestId, bool approved = true)
    {
        var withResponse = await (await client.RecordCommunicationAsync(orderId)).ReadOrderAsync();
        var communicationId = withResponse.Communications.Last().Id;
        return await client.PostAsJsonAsync($"/orders/{orderId}/decision-requests/{requestId}/decision", new { communicationId, approved });
    }

    // An order that waits for the customer: Kari makes it, and Ola starts it and asks about the change. The pending request is the last in the list.
    public static async Task<OrderResponse> CreateOrderWaitingForCustomerAsync(this HttpClient frontDesk, HttpClient workshop, decimal? proposedPriceAdjustment = Examples.ProposedPriceAdjustment)
    {
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);
        return await (await workshop.RequestCustomerDecisionAsync(order.Id, proposedPriceAdjustment)).ReadOrderAsync();
    }

    // A fitting two days from now, so it is never in the past.
    public static Task<HttpResponseMessage> ScheduleFittingAsync(this HttpClient client, Guid orderId, DateTimeOffset? scheduledAt = null) =>
        client.PostAsJsonAsync($"/orders/{orderId}/fittings", new { scheduledAt = scheduledAt ?? DateTimeOffset.UtcNow.AddDays(2) });

    public static Task<HttpResponseMessage> CompleteFittingAsync(this HttpClient client, Guid orderId, Guid fittingId) =>
        client.PatchAsJsonAsync($"/orders/{orderId}/fittings/{fittingId}/complete", new { outcome = Examples.FittingOutcome });

    // An order that waits for a fitting: Kari makes it, and Ola starts it and schedules the fitting. The fitting is the last in the list.
    public static async Task<OrderResponse> CreateOrderWaitingForFittingAsync(this HttpClient frontDesk, HttpClient workshop)
    {
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);
        return await (await workshop.ScheduleFittingAsync(order.Id)).ReadOrderAsync();
    }

    // The communication in §4: an email from the customer. outcome: "Received", "Sent" or "Failed".
    public static Task<HttpResponseMessage> RecordCommunicationAsync(this HttpClient client, Guid orderId, string direction = "Incoming", string outcome = "Received", string content = Examples.CommunicationContent) =>
        client.PostAsJsonAsync($"/orders/{orderId}/communications", new
        {
            channel = "Email",
            direction,
            source = direction == "Incoming" ? "Customer" : "Manual",
            content,
            outcome,
            occurredAt = DateTimeOffset.UtcNow
        });

    public static Task<HttpResponseMessage> RecordInitialApprovalAsync(this HttpClient client, Guid orderId, string? documentReference = Examples.ApprovalDocumentReference) =>
        client.PostAsJsonAsync($"/orders/{orderId}/approvals", new { method = "SignedForm", documentReference });

    public static Task<HttpResponseMessage> RecordInspectionFeeAgreementAsync(this HttpClient client, Guid orderId, decimal amount = Examples.InspectionFeeAmount, string? documentReference = Examples.InspectionFeeDocumentReference) =>
        client.PostAsJsonAsync($"/orders/{orderId}/inspection-fee-agreements", new { amount, documentReference });

    // A message to the customer from the order (milestone 2). The client must be logged in as Workshop.
    public static Task<HttpResponseMessage> SendMessageAsync(this HttpClient client, Guid orderId, string channel = "SMS", string content = Examples.MessageContent) =>
        client.PostAsJsonAsync($"/orders/{orderId}/messages", new { channel, content });

    // The customer's measurement (milestone 3). Both parts can record it.
    public static Task<HttpResponseMessage> RecordMeasurementAsync(this HttpClient client, Guid orderId, string name = Examples.MeasurementName, decimal valueCm = Examples.MeasurementValue) =>
        client.PostAsJsonAsync($"/orders/{orderId}/measurements", new { name, valueCm });

    // Anna signs the order confirmation on the tablet (milestone 3). The client must be logged in as FrontDesk.
    public static Task<HttpResponseMessage> SignAsync(this HttpClient client, Guid orderId, decimal? inspectionFee = null) =>
        client.PostAsJsonAsync($"/orders/{orderId}/signatures", new { signerName = Examples.CustomerName, imagePngBase64 = Examples.SignaturePng, inspectionFee });

    // A deposit invoice by email, due in 14 days (milestone 3). The client must be logged in as FrontDesk.
    public static Task<HttpResponseMessage> SendInvoiceAsync(this HttpClient client, Guid orderId, decimal amount = Examples.InvoiceAmount) =>
        client.PostAsJsonAsync($"/orders/{orderId}/invoices",
            new { description = Examples.InvoiceDescription, amount, dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(14) });

    public static Task<HttpResponseMessage> RegisterInvoicePaymentAsync(this HttpClient client, Guid orderId, Guid invoiceId) =>
        client.PostAsJsonAsync($"/orders/{orderId}/invoices/{invoiceId}/payments", new { transactionReference = Examples.InvoiceTransactionReference });

    // The customer cancels (milestone 3). The client must be logged in as FrontDesk.
    public static Task<HttpResponseMessage> CancelOrderAsync(this HttpClient client, Guid orderId, string reason = Examples.CancelReason) =>
        client.PostAsJsonAsync($"/orders/{orderId}/cancel", new { reason });

    // A new due date, or null for none (milestone 3). Both parts can change it.
    public static Task<HttpResponseMessage> ChangeDueDateAsync(this HttpClient client, Guid orderId, DateOnly? dueDate) =>
        client.PatchAsJsonAsync($"/orders/{orderId}/due-date", new { dueDate });

    // The status set by hand (milestone 3). Both parts can.
    public static Task<HttpResponseMessage> ChangeStatusAsync(this HttpClient client, Guid orderId, string status) =>
        client.PatchAsJsonAsync($"/orders/{orderId}/status", new { status });

    // The answer as an OrderResponse, after checking it is 200 OK: var body = await response.ReadOrderAsync();
    public static async Task<OrderResponse> ReadOrderAsync(this HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrderResponse>())!;
    }
}
