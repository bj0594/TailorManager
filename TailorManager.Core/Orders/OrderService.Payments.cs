namespace TailorManager.Core;

// Payment and delivery at the front desk (§2).
public partial class OrderService
{
    // A full payment delivers the order.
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

        order.Payments.Add(new Payment { Id = Guid.NewGuid(), Amount = amount, TransactionReference = transactionReference });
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
