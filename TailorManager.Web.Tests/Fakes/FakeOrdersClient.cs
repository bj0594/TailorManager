using System.Net;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Answers like the API, without HTTP. The tests fill Items with what the page should get.
// Each action remembers the call, and gives the order the status the API would, so the page shows it after a reload.
// Set Fail to make the next action throw, like the API answering 409.
public class FakeOrdersClient : IOrdersClient
{
    public Exception? Fail { get; set; }

    // Set LoadFail to make the list throw, like an API that does not answer.
    public Exception? LoadFail { get; set; }

    public List<OrderDto> Items { get; } = [];

    public List<Guid> StartIds { get; } = [];
    public List<(Guid Id, string Note)> AddedWorkNotes { get; } = [];
    public List<Guid> ReadyForPickupIds { get; } = [];
    public List<(Guid Id, decimal Amount, string TransactionReference)> Payments { get; } = [];
    public List<Guid> DeliveredIds { get; } = [];
    public List<(Guid Id, string ProposedWorkChange, decimal? ProposedPriceAdjustment)> DecisionRequests { get; } = [];
    public List<(Guid Id, Guid RequestId, Guid CommunicationId, bool Approved)> Decisions { get; } = [];
    public List<(Guid Id, DateTimeOffset ScheduledAt)> ScheduledFittings { get; } = [];
    public List<(Guid Id, Guid FittingId, string Outcome)> CompletedFittings { get; } = [];
    public List<(Guid Id, CommunicationInput Communication)> RecordedCommunications { get; } = [];
    public List<(Guid Id, string Method, string? DocumentReference)> InitialApprovals { get; } = [];
    public List<(Guid Id, decimal Amount, string DocumentReference)> InspectionFeeAgreements { get; } = [];
    public List<Guid> AssignedIds { get; } = [];
    public List<(Guid Id, string Channel, string Content)> SentMessages { get; } = [];
    public List<(Guid Id, string Name, decimal ValueCm)> RecordedMeasurements { get; } = [];
    public List<(Guid Id, string SignerName, string ImagePngBase64, decimal? InspectionFee)> Signatures { get; } = [];
    public List<(Guid Id, string Description, decimal Amount, DateOnly DueDate)> SentInvoices { get; } = [];
    public List<(Guid Id, Guid InvoiceId, string TransactionReference)> InvoicePayments { get; } = [];
    public List<(Guid Id, string Reason)> Cancellations { get; } = [];
    public List<(Guid Id, DateOnly? DueDate)> DueDateChanges { get; } = [];
    public List<(Guid Id, string Status)> StatusChanges { get; } = [];
    public List<(Guid Id, Guid ProductId)> StartedTimers { get; } = [];
    public List<(Guid Id, Guid TimerId)> StoppedTimers { get; } = [];

    // What GET /fittings and GET /orders/summary answer. The tests fill them.
    public List<FittingOverviewDto> Fittings { get; } = [];
    public List<StatusCountDto> Summary { get; } = [];

    // The logged-in employee, for assignedToMe. The tests that list "my orders" set it.
    public Guid MyEmployeeId { get; set; }

    // The filters and the sort like the API: newest first, or by due date without the delivered ones.
    public Task<List<OrderDto>> ListOrdersAsync(string? status = null, Guid? customerId = null, string? sort = null, DateTimeOffset? readyBefore = null, bool assignedToMe = false)
    {
        if (LoadFail is not null)
        {
            return Task.FromException<List<OrderDto>>(LoadFail);
        }
        var orders = Items
            .Where(o => status is null || o.Status == status)
            .Where(o => customerId is null || o.CustomerId == customerId)
            .Where(o => readyBefore is null || o.ReadyForPickupAt < readyBefore)
            .Where(o => !assignedToMe || o.AssignedEmployeeId == MyEmployeeId);
        orders = sort switch
        {
            "newest" => orders.OrderByDescending(o => o.CreatedAt),
            "dueDate" => orders.Where(o => o.Status != "Delivered").OrderBy(o => o.DueDate == null).ThenBy(o => o.DueDate),
            _ => orders
        };
        return Task.FromResult(orders.ToList());
    }

    public Task<List<FittingOverviewDto>> ListFittingsAsync(DateTimeOffset from, DateTimeOffset to) =>
        Task.FromResult(Fittings.Where(f => f.ScheduledAt >= from && f.ScheduledAt < to).ToList());

    public Task<List<StatusCountDto>> GetQueueSummaryAsync() => Task.FromResult(Summary.ToList());

    public Task<OrderDto> GetOrderByNumberAsync(int orderNumber) =>
        Items.SingleOrDefault(i => i.OrderNumber == orderNumber) is { } order
            ? Task.FromResult(order)
            : Task.FromException<OrderDto>(new HttpRequestException($"Order {orderNumber} was not found.", null, HttpStatusCode.NotFound));

    // An unknown id gets 404, like GetFromJsonAsync throws when the API says Not Found.
    public Task<OrderDto> GetOrderAsync(Guid id) =>
        Items.SingleOrDefault(i => i.Id == id) is { } order
            ? Task.FromResult(order)
            : Task.FromException<OrderDto>(new HttpRequestException($"Order {id} was not found.", null, HttpStatusCode.NotFound));

    // A new order is Submitted, with the agreed price as the current price and the balance, like the API answers.
    public Task<OrderDto> CreateOrderAsync(Guid customerId, string type, string workDescription, IReadOnlyList<NewOrderLineInput> lines, Guid? relatedOrderId = null, DateOnly? dueDate = null)
    {
        if (Fail is not null)
        {
            throw Fail;
        }
        var agreedPrice = lines.Sum(l => l.Quantity * (l.UnitPrice ?? 0));
        var order = new OrderDto(Guid.NewGuid(), customerId, type, workDescription, agreedPrice, agreedPrice, agreedPrice, "Submitted", DateTimeOffset.Now, relatedOrderId);
        Items.Add(order);
        return Task.FromResult(order);
    }

    public Task StartWorkAsync(Guid id) => Record(() => StartIds.Add(id), id, "InProgress");

    public Task AddWorkNoteAsync(Guid id, string note) => Record(() => AddedWorkNotes.Add((id, note)), id);

    public Task MarkReadyForPickupAsync(Guid id) => Record(() => ReadyForPickupIds.Add(id), id, "ReadyForPickup");

    public Task RequestCustomerDecisionAsync(Guid id, string proposedWorkChange, decimal? proposedPriceAdjustment, Guid? productId = null) =>
        Record(() => DecisionRequests.Add((id, proposedWorkChange, proposedPriceAdjustment)), id, "WaitingForCustomer");

    // Answers the request, like the API (Decide).
    public Task RecordCustomerDecisionAsync(Guid id, Guid requestId, Guid communicationId, bool approved) =>
        Record(() => Decisions.Add((id, requestId, communicationId, approved)), id, "InProgress", order => Decide(order, requestId, approved));

    public Task ScheduleFittingAsync(Guid id, DateTimeOffset scheduledAt) =>
        Record(() => ScheduledFittings.Add((id, scheduledAt)), id, "WaitingForFitting",
            order => order.WithFitting(new FittingDto(Guid.NewGuid(), scheduledAt, null, null)));

    // Writes the outcome on the fitting. The status stays, like the API until every fitting is completed.
    public Task CompleteFittingAsync(Guid id, Guid fittingId, string outcome) =>
        Record(() => CompletedFittings.Add((id, fittingId, outcome)), id, null,
            order => order with
            {
                Fittings = (order.Fittings ?? []).Select(f => f.Id == fittingId ? f with { Outcome = outcome, CompletedAt = DateTimeOffset.Now } : f).ToList()
            });

    public Task RecordCommunicationAsync(Guid id, CommunicationInput communication) =>
        Record(() => RecordedCommunications.Add((id, communication)), id, null,
            order => order with
            {
                Communications = (order.Communications ?? []).Append(new CommunicationDto(Guid.NewGuid(), communication.Channel, communication.Direction,
                    communication.Source, communication.Content, communication.Outcome, communication.OccurredAt)).ToList()
            });

    public Task RecordInitialApprovalAsync(Guid id, string method, string? documentReference) =>
        Record(() => InitialApprovals.Add((id, method, documentReference)), id, null,
            order => order with
            {
                CustomerApprovals = (order.CustomerApprovals ?? []).Append(new CustomerApprovalDto(Guid.NewGuid(), "InitialOrder", method, documentReference, order.CurrentAgreedPrice)).ToList()
            });

    public Task RecordInspectionFeeAgreementAsync(Guid id, decimal amount, string documentReference) =>
        Record(() => InspectionFeeAgreements.Add((id, amount, documentReference)), id, null,
            order => order with
            {
                CustomerApprovals = (order.CustomerApprovals ?? []).Append(new CustomerApprovalDto(Guid.NewGuid(), "InspectionFee", "SignedForm", documentReference, amount)).ToList()
            });

    public Task RegisterPaymentAsync(Guid id, decimal amount, string transactionReference) =>
        Record(() => Payments.Add((id, amount, transactionReference)), id, "Delivered");

    public Task MarkDeliveredAsync(Guid id) => Record(() => DeliveredIds.Add(id), id, "Delivered");

    // The order is the logged-in employee's, shown as "Ola N." like the API.
    public Task AssignToMeAsync(Guid id) =>
        Record(() => AssignedIds.Add(id), id, null, order => order with { AssignedEmployeeId = MyEmployeeId, AssignedEmployeeName = "Ola N." });

    // A queued message, with its line in the history, like the API.
    public Task SendMessageAsync(Guid id, string channel, string content)
    {
        var message = new CommunicationDto(Guid.NewGuid(), channel, "Outgoing", "Manual", content, "Queued", DateTimeOffset.Now);
        return Record(() => SentMessages.Add((id, channel, content)), id, null, order => order with
        {
            Communications = (order.Communications ?? []).Append(message).ToList(),
            History = (order.History ?? []).Append(new OrderHistoryDto("CommunicationRecorded", message.OccurredAt, "Ola N.", null, message.Id)).ToList()
        });
    }

    // The measurement on the order, replacing one with the same name, like the API.
    public Task RecordMeasurementAsync(Guid id, string name, decimal valueCm) =>
        Record(() => RecordedMeasurements.Add((id, name, valueCm)), id, null, order => order with
        {
            Measurements = (order.Measurements ?? []).Where(m => m.Name != name)
                .Append(new MeasurementDto(Guid.NewGuid(), name, valueCm, DateTimeOffset.Now, "Kari N.")).ToList()
        });

    // The signature on the order, like the API: it becomes the initial approval.
    public Task SignAsync(Guid id, string signerName, string imagePngBase64, decimal? inspectionFee)
    {
        var signature = new SignatureDto(Guid.NewGuid(), signerName, DateTimeOffset.Now, "Ordrebekreftelse");
        return Record(() => Signatures.Add((id, signerName, imagePngBase64, inspectionFee)), id, null, order => order with
        {
            Signatures = (order.Signatures ?? []).Append(signature).ToList(),
            CustomerApprovals = (order.CustomerApprovals ?? []).Append(new CustomerApprovalDto(Guid.NewGuid(), "InitialOrder", "SignedForm", signature.Id.ToString(), order.CurrentAgreedPrice)).ToList()
        });
    }

    // Every signature has the same picture in the tests: the smallest PNG.
    public Task<string> GetSignatureImageAsync(Guid id, Guid signatureId) => Task.FromResult(Examples.SignaturePng);

    // The invoice on the order, numbered like the API (1001-1), Sent.
    public Task SendInvoiceAsync(Guid id, string description, decimal amount, DateOnly dueDate) =>
        Record(() => SentInvoices.Add((id, description, amount, dueDate)), id, null, order => order with
        {
            Invoices = (order.Invoices ?? []).Append(new InvoiceDto(Guid.NewGuid(), $"{order.OrderNumber}-{(order.Invoices ?? []).Count + 1}",
                description, amount, dueDate, "Sent", null)).ToList()
        });

    // The invoice is Paid, and the balance goes down, like the API.
    public Task RegisterInvoicePaymentAsync(Guid id, Guid invoiceId, string transactionReference) =>
        Record(() => InvoicePayments.Add((id, invoiceId, transactionReference)), id, null, order => order with
        {
            Invoices = (order.Invoices ?? []).Select(i => i.Id == invoiceId ? i with { Status = "Paid", PaidAt = DateTimeOffset.Now } : i).ToList(),
            OutstandingBalance = order.OutstandingBalance - (order.Invoices ?? []).Single(i => i.Id == invoiceId).Amount
        });

    public Task ChangeStatusAsync(Guid id, string status) => Record(() => StatusChanges.Add((id, status)), id, status);

    public Task CancelOrderAsync(Guid id, string reason) => Record(() => Cancellations.Add((id, reason)), id, "Cancelled");

    public Task ChangeDueDateAsync(Guid id, DateOnly? dueDate) =>
        Record(() => DueDateChanges.Add((id, dueDate)), id, null, order => order with { DueDate = dueDate });

    // The request gets Approved or Rejected. An approved price adjustment is added to the price and the balance.
    private static OrderDto Decide(OrderDto order, Guid requestId, bool approved)
    {
        var requests = order.CustomerDecisionRequests ?? [];
        var request = requests.Single(r => r.Id == requestId);
        var adjustment = approved ? request.ProposedPriceAdjustment ?? 0m : 0m;
        return order with
        {
            CustomerDecisionRequests = requests.Select(r => r.Id == requestId ? r with { Status = approved ? "Approved" : "Rejected" } : r).ToList(),
            CurrentAgreedPrice = order.CurrentAgreedPrice + adjustment,
            OutstandingBalance = order.OutstandingBalance + adjustment
        };
    }

    // A running timer on the order, like the API, so the page shows Stop after it reads the order again.
    public Task StartTimerAsync(Guid id, Guid productId) =>
        Record(() => StartedTimers.Add((id, productId)), id, null, order => order with
        {
            Timers = [.. order.Timers ?? [], new WorkTimerDto(Guid.NewGuid(), productId, "Tailoring work, per hour", 800m, "Ola N.", DateTimeOffset.Now, null, true, 0m, 0m)]
        });

    public Task StopTimerAsync(Guid id, Guid timerId) => Record(() => StoppedTimers.Add((id, timerId)), id);

    // Remembers the call, and changes the order in Items like the API would.
    // newStatus: the status after the action, or null when it stays. change: what else the action does, like a new price.
    private Task Record(Action remember, Guid id, string? newStatus = null, Func<OrderDto, OrderDto>? change = null)
    {
        if (Fail is not null)
        {
            throw Fail;
        }
        remember();
        var index = Items.FindIndex(i => i.Id == id);
        if (index >= 0)
        {
            var order = change is null ? Items[index] : change(Items[index]);
            Items[index] = newStatus is null ? order : order with { Status = newStatus };
        }
        return Task.CompletedTask;
    }
}
