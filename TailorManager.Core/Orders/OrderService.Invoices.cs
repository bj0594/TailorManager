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

    public Order RegisterInvoicePayment(Guid id, Guid invoiceId, string transactionReference, User employee) =>
        throw new NotImplementedException();
}
