namespace TailorManager.Web.Api;

// What the pages can ask the API for. OrdersClient calls the API, and FakeOrdersClient is used in the tests.
// The actions have the names in §5, and throw HttpRequestException with the API's message when the API says no.
public interface IOrdersClient
{
    // readyBefore: ready for pickup before the time. assignedToMe: only the logged-in employee's orders (assignedTo=me).
    Task<List<OrderDto>> ListOrdersAsync(string? status = null, Guid? customerId = null, string? sort = null, DateTimeOffset? readyBefore = null, bool assignedToMe = false);
    Task<List<FittingOverviewDto>> ListFittingsAsync(DateTimeOffset from, DateTimeOffset to);
    Task<List<StatusCountDto>> GetQueueSummaryAsync();
    Task<OrderDto> GetOrderByNumberAsync(int orderNumber);
    Task<OrderDto> GetOrderAsync(Guid id);
    Task<OrderDto> CreateOrderAsync(Guid customerId, string type, string workDescription, IReadOnlyList<NewOrderLineInput> lines, Guid? relatedOrderId = null, DateOnly? dueDate = null);
    Task StartWorkAsync(Guid id);
    Task AddWorkNoteAsync(Guid id, string note);
    Task MarkReadyForPickupAsync(Guid id);
    Task RequestCustomerDecisionAsync(Guid id, string proposedWorkChange, decimal? proposedPriceAdjustment, Guid? productId = null);
    Task RecordCustomerDecisionAsync(Guid id, Guid requestId, Guid communicationId, bool approved);
    Task ScheduleFittingAsync(Guid id, DateTimeOffset scheduledAt);
    Task CompleteFittingAsync(Guid id, Guid fittingId, string outcome);
    Task RecordCommunicationAsync(Guid id, CommunicationInput communication);
    Task RecordInitialApprovalAsync(Guid id, string method, string? documentReference);
    Task RecordInspectionFeeAgreementAsync(Guid id, decimal amount, string documentReference);
    Task RegisterPaymentAsync(Guid id, decimal amount, string transactionReference);
    Task MarkDeliveredAsync(Guid id);
    Task AssignToMeAsync(Guid id);

    // channel is "SMS" or "Email".
    Task SendMessageAsync(Guid id, string channel, string content);

    // Milestone 3: a measurement in centimetres. A name the order has already gets the new value.
    Task RecordMeasurementAsync(Guid id, string name, decimal valueCm);

    // Milestone 3: the customer's signature from the tablet, as a PNG in base64, and the inspection fee if there is one.
    Task SignAsync(Guid id, string signerName, string imagePngBase64, decimal? inspectionFee);

    // The signature's picture, as a PNG in base64, for an <img> on the order page.
    Task<string> GetSignatureImageAsync(Guid id, Guid signatureId);

    // Milestone 3: an invoice for part of the price, by email to the customer, and its payment.
    Task SendInvoiceAsync(Guid id, string description, decimal amount, DateOnly dueDate);
    Task RegisterInvoicePaymentAsync(Guid id, Guid invoiceId, string transactionReference);

    // Milestone 3: the customer cancels (FrontDesk), and a new due date or none (both parts).
    Task CancelOrderAsync(Guid id, string reason);
    Task ChangeDueDateAsync(Guid id, DateOnly? dueDate);

    // Milestone 3: the status set by hand, like "WaitingForCustomer" (both parts).
    Task ChangeStatusAsync(Guid id, string status);

    // Milestone 4: the timer for work by the hour. Stopping it asks the customer about the whole quarters.
    Task StartTimerAsync(Guid id, Guid productId);
    Task StopTimerAsync(Guid id, Guid timerId);
}
