namespace TailorManager.Core;

// An invoice is Sent until its payment is registered, at the counter or from the bank (milestone 3).
public enum InvoiceStatus
{
    Sent,
    Paid
}
