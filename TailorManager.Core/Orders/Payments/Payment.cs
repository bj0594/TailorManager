namespace TailorManager.Core;

// A payment at the front desk, or of an invoice. The transaction reference is unique across all orders (§6):
// it is what a payment terminal or the bank reports, so the same payment is never registered twice.
public class Payment
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public string TransactionReference { get; set; } = "";

    // Milestone 3: the invoice the payment is for, or null for a payment at the counter, and when it was paid.
    public Guid? InvoiceId { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
}
