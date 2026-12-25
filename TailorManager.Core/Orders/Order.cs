namespace TailorManager.Core;

// An order for a new garment, a repair or a reclamation (§4). The lists are tables of their own in the database (§3),
// and the history is append-only: OrderService adds lines, and never changes one.
public class Order
{
    public Guid Id { get; set; }

    // The number the shop and the customer use, like 1001. The repository gives it when the order is added (§6).
    public int OrderNumber { get; set; }

    public Guid CustomerId { get; set; }
    public OrderType Type { get; set; }
    public string WorkDescription { get; set; } = "";
    public decimal InitialAgreedPrice { get; set; }
    public OrderStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? RelatedOrderId { get; set; }

    // When the order should be ready, or null. Only a date (§6).
    public DateOnly? DueDate { get; set; }

    // The Workshop employee who has the order, or null. The name is shown like in the history, "Ola N." (§6).
    public Guid? AssignedEmployeeId { get; set; }
    public string? AssignedEmployeeName { get; set; }

    // When the order became ReadyForPickup, for "ready for a long time" (§6).
    public DateTimeOffset? ReadyForPickupAt { get; set; }
    public List<OrderLine> Lines { get; set; } = [];
    public List<OrderHistoryEntry> History { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
    public List<CustomerDecisionRequest> CustomerDecisionRequests { get; set; } = [];
    public List<CustomerApproval> CustomerApprovals { get; set; } = [];
    public List<FittingAppointment> Fittings { get; set; } = [];
    public List<CommunicationEntry> Communications { get; set; } = [];
    public List<PriceAdjustment> ApprovedPriceAdjustments { get; set; } = [];

    // Milestone 3: the customer's measurements, and the signed order confirmation.
    public List<Measurement> Measurements { get; set; } = [];
    public List<OrderSignature> Signatures { get; set; } = [];
    public List<Invoice> Invoices { get; set; } = [];

    // Milestone 4: the timers for work by the hour.
    public List<WorkTimer> Timers { get; set; } = [];

    // Calculated (§4): the agreed price with the approved adjustments. Not stored.
    // The lines added during the work (with a DecisionRequestId) count too (milestone 2).
    public decimal CurrentAgreedPrice =>
        InitialAgreedPrice
        + ApprovedPriceAdjustments.Sum(adjustment => adjustment.Amount)
        + Lines.Where(line => line.DecisionRequestId is not null).Sum(line => line.LineTotal);

    // Calculated (§4): a reclamation that nothing has been added to. Every other order is payable. Not stored.
    public bool IsCovered => Type == OrderType.Reclamation && CurrentAgreedPrice == 0;

    // Calculated (§4): the current agreed price minus what is paid. Not stored.
    public decimal OutstandingBalance => CurrentAgreedPrice - Payments.Sum(payment => payment.Amount);

    // Calculated (milestone 3): what is left to pay minus the invoices that are not paid yet. A new invoice can be at most this.
    public decimal AmountNotInvoiced => OutstandingBalance - Invoices.Where(invoice => invoice.Status == InvoiceStatus.Sent).Sum(invoice => invoice.Amount);
}
