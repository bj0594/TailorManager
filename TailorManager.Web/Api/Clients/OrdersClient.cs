using System.Net.Http.Json;

namespace TailorManager.Web.Api;

// Calls the API over HTTP, in the same order as IOrdersClient. The pages only know IOrdersClient.
// The actions that change an order throw with the API's message when it says no (EnsureSuccessAsync).
public class OrdersClient : IOrdersClient
{
    private readonly HttpClient _http;

    public OrdersClient(HttpClient http, TokenStore tokens)
    {
        _http = http;
        _http.UseToken(tokens);
    }

    // The filters go in the query, like orders?status=ReadyForPickup. Without them, every order.
    public async Task<List<OrderDto>> ListOrdersAsync(string? status = null, Guid? customerId = null, string? sort = null, DateTimeOffset? readyBefore = null, bool assignedToMe = false)
    {
        var filters = new List<string>();
        if (status is not null)
        {
            filters.Add($"status={status}");
        }
        if (customerId is not null)
        {
            filters.Add($"customerId={customerId}");
        }
        if (sort is not null)
        {
            filters.Add($"sort={sort}");
        }
        if (readyBefore is not null)
        {
            filters.Add($"readyBefore={Uri.EscapeDataString(readyBefore.Value.ToString("O"))}");
        }
        if (assignedToMe)
        {
            filters.Add("assignedTo=me");
        }
        var url = filters.Count == 0 ? "orders" : $"orders?{string.Join("&", filters)}";
        return await _http.GetFromJsonAsync<List<OrderDto>>(url) ?? [];
    }

    // The times go in ISO 8601 with their offset, escaped, because "+01:00" has a plus.
    public async Task<List<FittingOverviewDto>> ListFittingsAsync(DateTimeOffset from, DateTimeOffset to)
    {
        var url = $"fittings?from={Uri.EscapeDataString(from.ToString("O"))}&to={Uri.EscapeDataString(to.ToString("O"))}";
        return await _http.GetFromJsonAsync<List<FittingOverviewDto>>(url) ?? [];
    }

    public async Task<List<StatusCountDto>> GetQueueSummaryAsync() =>
        await _http.GetFromJsonAsync<List<StatusCountDto>>("orders/summary") ?? [];

    public async Task<OrderDto> GetOrderByNumberAsync(int orderNumber) =>
        (await _http.GetFromJsonAsync<OrderDto>($"orders/number/{orderNumber}"))!;

    public async Task<OrderDto> GetOrderAsync(Guid id) =>
        (await _http.GetFromJsonAsync<OrderDto>($"orders/{id}"))!;

    public async Task<OrderDto> CreateOrderAsync(Guid customerId, string type, string workDescription, IReadOnlyList<NewOrderLineInput> lines, Guid? relatedOrderId = null, DateOnly? dueDate = null)
    {
        var response = await _http.PostAsJsonAsync("orders", new { customerId, type, workDescription, lines, relatedOrderId, dueDate }).EnsureSuccessAsync();
        return (await response.Content.ReadFromJsonAsync<OrderDto>())!;
    }

    public Task AssignToMeAsync(Guid id) =>
        _http.PatchAsync($"orders/{id}/assign", null).EnsureSuccessAsync();

    public Task StartWorkAsync(Guid id) =>
        _http.PatchAsync($"orders/{id}/start", null).EnsureSuccessAsync();

    public Task AddWorkNoteAsync(Guid id, string note) =>
        _http.PostAsJsonAsync($"orders/{id}/notes", new { note }).EnsureSuccessAsync();

    public Task MarkReadyForPickupAsync(Guid id) =>
        _http.PatchAsync($"orders/{id}/ready-for-pickup", null).EnsureSuccessAsync();

    public Task RequestCustomerDecisionAsync(Guid id, string proposedWorkChange, decimal? proposedPriceAdjustment, Guid? productId = null) =>
        _http.PostAsJsonAsync($"orders/{id}/decision-requests", new { proposedWorkChange, proposedPriceAdjustment, productId }).EnsureSuccessAsync();

    public Task RecordCustomerDecisionAsync(Guid id, Guid requestId, Guid communicationId, bool approved) =>
        _http.PostAsJsonAsync($"orders/{id}/decision-requests/{requestId}/decision", new { communicationId, approved }).EnsureSuccessAsync();

    public Task ScheduleFittingAsync(Guid id, DateTimeOffset scheduledAt) =>
        _http.PostAsJsonAsync($"orders/{id}/fittings", new { scheduledAt }).EnsureSuccessAsync();

    public Task CompleteFittingAsync(Guid id, Guid fittingId, string outcome) =>
        _http.PatchAsJsonAsync($"orders/{id}/fittings/{fittingId}/complete", new { outcome }).EnsureSuccessAsync();

    // PostAsJsonAsync writes the fields in camelCase, like "direction" in api.md.
    public Task RecordCommunicationAsync(Guid id, CommunicationInput communication) =>
        _http.PostAsJsonAsync($"orders/{id}/communications", communication).EnsureSuccessAsync();

    // An SMS or email to the customer, queued by the API (milestone 2). channel is "SMS" or "Email".
    public Task SendMessageAsync(Guid id, string channel, string content) =>
        _http.PostAsJsonAsync($"orders/{id}/messages", new { channel, content }).EnsureSuccessAsync();

    public Task RecordInitialApprovalAsync(Guid id, string method, string? documentReference) =>
        _http.PostAsJsonAsync($"orders/{id}/approvals", new { method, documentReference }).EnsureSuccessAsync();

    public Task RecordInspectionFeeAgreementAsync(Guid id, decimal amount, string documentReference) =>
        _http.PostAsJsonAsync($"orders/{id}/inspection-fee-agreements", new { amount, documentReference }).EnsureSuccessAsync();

    public Task RegisterPaymentAsync(Guid id, decimal amount, string transactionReference) =>
        _http.PostAsJsonAsync($"orders/{id}/payments", new { amount, transactionReference }).EnsureSuccessAsync();

    public Task MarkDeliveredAsync(Guid id) =>
        _http.PatchAsync($"orders/{id}/delivered", null).EnsureSuccessAsync();

    // A measurement on the order (milestone 3). Both parts can record it.
    public Task RecordMeasurementAsync(Guid id, string name, decimal valueCm) =>
        _http.PostAsJsonAsync($"orders/{id}/measurements", new { name, valueCm }).EnsureSuccessAsync();

    // The signature from the tablet, the last step in the new order window (milestone 3).
    public Task SignAsync(Guid id, string signerName, string imagePngBase64, decimal? inspectionFee) =>
        _http.PostAsJsonAsync($"orders/{id}/signatures", new { signerName, imagePngBase64, inspectionFee }).EnsureSuccessAsync();

    // The picture is sent as base64, so the page can show it in an <img> without a request of its own
    // (an <img> address would not carry the token).
    public async Task<string> GetSignatureImageAsync(Guid id, Guid signatureId) =>
        Convert.ToBase64String(await _http.GetByteArrayAsync($"orders/{id}/signatures/{signatureId}"));

    // An invoice for part of the price, by email to the customer (milestone 3).
    public Task SendInvoiceAsync(Guid id, string description, decimal amount, DateOnly dueDate) =>
        _http.PostAsJsonAsync($"orders/{id}/invoices", new { description, amount, dueDate }).EnsureSuccessAsync();

    // Milestone 3: the customer cancels, and a new due date.
    public Task CancelOrderAsync(Guid id, string reason) =>
        _http.PostAsJsonAsync($"orders/{id}/cancel", new { reason }).EnsureSuccessAsync();

    public Task ChangeDueDateAsync(Guid id, DateOnly? dueDate) =>
        _http.PatchAsJsonAsync($"orders/{id}/due-date", new { dueDate }).EnsureSuccessAsync();

    // The status set by hand (milestone 3).
    public Task ChangeStatusAsync(Guid id, string status) =>
        _http.PatchAsJsonAsync($"orders/{id}/status", new { status }).EnsureSuccessAsync();

    public Task RegisterInvoicePaymentAsync(Guid id, Guid invoiceId, string transactionReference) =>
        _http.PostAsJsonAsync($"orders/{id}/invoices/{invoiceId}/payments", new { transactionReference }).EnsureSuccessAsync();
}
