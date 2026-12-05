namespace TailorManager.Core;

// Invoices for part of the price, sent to the customer by email, and their payments (milestone 3).
// An invoice does not change the agreed price: it splits what is left to pay (§6).
public partial class OrderService
{
    // The invoice, and the email with it, queued like every message to the customer. accountNumber is the shop's,
    // from the settings (Invoice:AccountNumber).
    public Order SendInvoice(Guid id, string description, decimal amount, DateOnly dueDate, string accountNumber, User employee)
    {
        var order = GetOrder(id);
        RequireText(CustomerOf(order).Email, "The customer has no email address.");
        RequireText(description, "The invoice needs a description.");
        if (amount <= 0)
        {
            throw new ArgumentException("The amount must be more than 0.");
        }
        if (dueDate < Today())
        {
            throw new ArgumentException("The due date has passed.");
        }
        if (amount > order.AmountNotInvoiced)
        {
            throw new ArgumentException("The amount is more than what is left to invoice.");
        }
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = $"{order.OrderNumber}-{order.Invoices.Count + 1}",
            Description = description.Trim(),
            Amount = amount,
            IssuedAt = _clock.GetUtcNow(),
            DueDate = dueDate,
            Status = InvoiceStatus.Sent
        };
        order.Invoices.Add(invoice);
        AddHistory(order, employee, ActivityType.InvoiceSent, invoice.InvoiceNumber, invoice.Id);
        Queue(order, CommunicationChannel.Email, CommunicationSource.Automated,
            MessageTexts.Invoice(CustomerOf(order), order, invoice, accountNumber), employee, MessageTexts.InvoiceSubject(invoice));
        return Save(order);
    }

    // The invoice's payment, in any status but Delivered (§6). The status does not change: the order is delivered
    // at the counter, when the rest is paid (OrderService.Payments.cs).
    public Order RegisterInvoicePayment(Guid id, Guid invoiceId, string transactionReference, User employee)
    {
        var order = GetOrder(id);
        RequireText(transactionReference, "The transaction reference is required.");
        var invoice = order.Invoices.FirstOrDefault(i => i.Id == invoiceId) ?? throw new InvoiceNotFoundException(invoiceId);
        if (invoice.Status == InvoiceStatus.Paid)
        {
            throw new InvalidOperationException("The invoice is already paid.");
        }
        if (_repository.HasPayment(transactionReference))
        {
            throw new DuplicatePaymentException("The transaction is already registered.");
        }
        var now = _clock.GetUtcNow();
        invoice.Status = InvoiceStatus.Paid;
        invoice.PaidAt = now;
        order.Payments.Add(new Payment { Id = Guid.NewGuid(), Amount = invoice.Amount, TransactionReference = transactionReference, InvoiceId = invoice.Id, PaidAt = now });
        AddHistory(order, employee, ActivityType.PaymentReceived, invoice.InvoiceNumber, invoice.Id);
        return Save(order);
    }
}
