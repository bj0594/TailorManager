namespace TailorManager.Core;

// A payment at the front desk. The transaction reference is unique across all orders (§6).
public class Payment
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public string TransactionReference { get; set; } = "";
}
