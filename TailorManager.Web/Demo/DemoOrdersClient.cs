using TailorManager.Core;
using TailorManager.Web.Api;

namespace TailorManager.Web.Demo;

// The orders without the API, for the live demo. Each method calls OrderService like the action in OrdersController
// (or FittingsController) does, with the logged-in employee, and DemoApi gives the answer and the errors as the API would.
// The texts from the website (a status, a type, a channel) become the enums, like the API reads them from the JSON.
// The sort comes in the address, like "newest", and the API reads it without caring about capital letters, so the demo does too.
public class DemoOrdersClient : IOrdersClient
{
    private readonly DemoShop _shop;
    private readonly TokenStore _tokens;

    public DemoOrdersClient(DemoShop shop, TokenStore tokens)
    {
        _shop = shop;
        _tokens = tokens;
    }

    // The logged-in employee, who the history shows.
    private User Employee => _shop.Employee(_tokens);

    public Task<List<OrderDto>> ListOrdersAsync(string? status = null, Guid? customerId = null, string? sort = null, DateTimeOffset? readyBefore = null, bool assignedToMe = false) =>
        DemoApi.Answer<List<OrderDto>>(() => _shop.Orders.ListOrders(new OrderFilter(
            status is null ? null : Enum.Parse<OrderStatus>(status), customerId,
            sort is null ? OrderSort.Oldest : Enum.Parse<OrderSort>(sort, ignoreCase: true), readyBefore?.ToUniversalTime(),
            assignedToMe ? Employee.Id : null)));

    public Task<List<FittingOverviewDto>> ListFittingsAsync(DateTimeOffset from, DateTimeOffset to) =>
        DemoApi.Answer<List<FittingOverviewDto>>(() => _shop.Orders.ListFittings(from.ToUniversalTime(), to.ToUniversalTime()));

    public Task<List<StatusCountDto>> GetQueueSummaryAsync() =>
        DemoApi.Answer<List<StatusCountDto>>(() => _shop.Orders.GetQueueSummary());

    public Task<OrderDto> GetOrderByNumberAsync(int orderNumber) =>
        DemoApi.Answer<OrderDto>(() => _shop.Orders.GetOrderByNumber(orderNumber));

    public Task<OrderDto> GetOrderAsync(Guid id) =>
        DemoApi.Answer<OrderDto>(() => _shop.Orders.GetOrder(id));

    public Task<OrderDto> CreateOrderAsync(Guid customerId, string type, string workDescription, IReadOnlyList<NewOrderLineInput> lines, Guid? relatedOrderId = null, DateOnly? dueDate = null) =>
        DemoApi.Answer<OrderDto>(() => _shop.Orders.AddOrder(customerId, Enum.Parse<OrderType>(type), workDescription,
            lines.Select(l => new NewOrderLine(l.ProductId, l.Description, l.Quantity, l.UnitPrice)).ToList(), relatedOrderId, dueDate, Employee));

    public Task StartWorkAsync(Guid id) =>
        DemoApi.Run(() => _shop.Orders.StartOrder(id, Employee));

    public Task AddWorkNoteAsync(Guid id, string note) =>
        DemoApi.Run(() => _shop.Orders.AddWorkNote(id, note, Employee));

    public Task MarkReadyForPickupAsync(Guid id) =>
        DemoApi.Run(() => _shop.Orders.MarkReadyForPickup(id, Employee));

    public Task RequestCustomerDecisionAsync(Guid id, string proposedWorkChange, decimal? proposedPriceAdjustment, Guid? productId = null) =>
        DemoApi.Run(() => _shop.Orders.RequestCustomerDecision(id, proposedWorkChange, proposedPriceAdjustment, productId, Employee));

    public Task RecordCustomerDecisionAsync(Guid id, Guid requestId, Guid communicationId, bool approved) =>
        DemoApi.Run(() => _shop.Orders.RecordCustomerDecision(id, requestId, communicationId, approved, Employee));

    public Task ScheduleFittingAsync(Guid id, DateTimeOffset scheduledAt) =>
        DemoApi.Run(() => _shop.Orders.ScheduleFitting(id, scheduledAt, Employee));

    public Task CompleteFittingAsync(Guid id, Guid fittingId, string outcome) =>
        DemoApi.Run(() => _shop.Orders.CompleteFitting(id, fittingId, outcome, Employee));

    public Task RecordCommunicationAsync(Guid id, CommunicationInput communication) =>
        DemoApi.Run(() => _shop.Orders.RecordCommunication(id, new CommunicationEntry
        {
            Channel = Enum.Parse<CommunicationChannel>(communication.Channel),
            Direction = Enum.Parse<CommunicationDirection>(communication.Direction),
            Source = Enum.Parse<CommunicationSource>(communication.Source),
            Content = communication.Content,
            Outcome = Enum.Parse<CommunicationOutcome>(communication.Outcome),
            OccurredAt = communication.OccurredAt
        }, Employee));

    public Task RecordInitialApprovalAsync(Guid id, string method, string? documentReference) =>
        DemoApi.Run(() => _shop.Orders.RecordInitialApproval(id, Enum.Parse<ApprovalMethod>(method), documentReference, Employee));

    public Task RecordInspectionFeeAgreementAsync(Guid id, decimal amount, string documentReference) =>
        DemoApi.Run(() => _shop.Orders.RecordInspectionFeeAgreement(id, amount, documentReference, Employee));

    public Task RegisterPaymentAsync(Guid id, decimal amount, string transactionReference) =>
        DemoApi.Run(() => _shop.Orders.RegisterPayment(id, amount, transactionReference, Employee));

    public Task MarkDeliveredAsync(Guid id) =>
        DemoApi.Run(() => _shop.Orders.MarkDelivered(id, Employee));

    public Task AssignToMeAsync(Guid id) =>
        DemoApi.Run(() => _shop.Orders.AssignToMe(id, Employee));

    public Task SendMessageAsync(Guid id, string channel, string content) =>
        DemoApi.Run(() => _shop.Orders.SendMessage(id, Enum.Parse<CommunicationChannel>(channel), content, Employee));

    public Task RecordMeasurementAsync(Guid id, string name, decimal valueCm) =>
        DemoApi.Run(() => _shop.Orders.RecordMeasurement(id, name, valueCm, Employee));

    public Task SignAsync(Guid id, string signerName, string imagePngBase64, decimal? inspectionFee) =>
        DemoApi.Run(() => _shop.Orders.RecordSignature(id, signerName, imagePngBase64, inspectionFee, Employee));

    public Task<string> GetSignatureImageAsync(Guid id, Guid signatureId) =>
        DemoApi.Value(() => Convert.ToBase64String(
            (_shop.Orders.GetOrder(id).Signatures.FirstOrDefault(s => s.Id == signatureId)
                ?? throw new KeyNotFoundException("The signature was not found.")).Image));

    public Task SendInvoiceAsync(Guid id, string description, decimal amount, DateOnly dueDate) =>
        DemoApi.Run(() => _shop.Orders.SendInvoice(id, description, amount, dueDate, DemoShop.AccountNumber, Employee));

    public Task RegisterInvoicePaymentAsync(Guid id, Guid invoiceId, string transactionReference) =>
        DemoApi.Run(() => _shop.Orders.RegisterInvoicePayment(id, invoiceId, transactionReference, Employee));

    public Task CancelOrderAsync(Guid id, string reason) =>
        DemoApi.Run(() => _shop.Orders.CancelOrder(id, reason, Employee));

    public Task ChangeDueDateAsync(Guid id, DateOnly? dueDate) =>
        DemoApi.Run(() => _shop.Orders.ChangeDueDate(id, dueDate, Employee));

    public Task ChangeStatusAsync(Guid id, string status) =>
        DemoApi.Run(() => _shop.Orders.ChangeStatus(id, Enum.Parse<OrderStatus>(status), Employee));

    public Task StartTimerAsync(Guid id, Guid productId) =>
        DemoApi.Run(() => _shop.Orders.StartTimer(id, productId, Employee));

    public Task StopTimerAsync(Guid id, Guid timerId) =>
        DemoApi.Run(() => _shop.Orders.StopTimer(id, timerId, Employee));
}
