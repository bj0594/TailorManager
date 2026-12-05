namespace TailorManager.Core;

// An invoice for part of the price, sent to the customer by email (milestone 3), like a deposit for the fabric.
// It does not change the agreed price: it splits what is left to pay. A Payment with its InvoiceId pays it.
public class Invoice
{
    public Guid Id { get; set; }

    // The order number and the invoice's number on the order, like 1001-1 (§6).
    public string InvoiceNumber { get; set; } = "";

    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTimeOffset IssuedAt { get; set; }
    public DateOnly DueDate { get; set; }
    public InvoiceStatus Status { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
}
