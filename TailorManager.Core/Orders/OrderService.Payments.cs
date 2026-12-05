namespace TailorManager.Core;

// Payment and delivery at the front desk (§2). The invoices for part of the price are in OrderService.Invoices.cs.
// A payment terminal (Later, §6) would call RegisterPayment with the amount and the transaction reference it reports,
// and the time it was paid: the reference stops the same payment from being registered twice.
public partial class OrderService
{
    // A full payment delivers the order. With invoices, the full payment is what is left after the paid ones.
    public Order RegisterPayment(Guid id, decimal amount, string transactionReference, User employee)
    {
        var order = GetOrder(id);

        // Without the reference, a payment registered twice cannot be found (§6).
        RequireText(transactionReference, "The transaction reference is required.");
        RequireStatus(order, "The order is not ready for pickup.", OrderStatus.ReadyForPickup);

        // One full payment per order in the first version (§6).
        if (amount != order.OutstandingBalance)
        {
            throw new PaymentAmountMismatchException("The amount is not the outstanding balance.");
        }

        // The same transaction twice would be a double payment (§6).
        if (_repository.HasPayment(transactionReference))
        {
            throw new DuplicatePaymentException("The transaction is already registered.");
        }

        var now = _clock.GetUtcNow();
        order.Payments.Add(new Payment { Id = Guid.NewGuid(), Amount = amount, TransactionReference = transactionReference, PaidAt = now });

        // The full payment pays the invoices that are not paid yet too (milestone 3).
        foreach (var invoice in order.Invoices.Where(i => i.Status == InvoiceStatus.Sent))
        {
            invoice.Status = InvoiceStatus.Paid;
            invoice.PaidAt = now;
        }
        AddHistory(order, employee, ActivityType.PaymentReceived);
        MoveTo(order, OrderStatus.Delivered, employee);
        return Save(order);
    }

    // Delivery without a payment, for an order with nothing left to pay (like a free order).
    public Order MarkDelivered(Guid id, User employee)
    {
        var order = GetOrder(id);
        RequireStatus(order, "The order is not ready for pickup.", OrderStatus.ReadyForPickup);
        if (order.OutstandingBalance != 0)
        {
            throw new PaymentRequiredException("Register the payment first.");
        }
        MoveTo(order, OrderStatus.Delivered, employee);
        return Save(order);
    }
}
