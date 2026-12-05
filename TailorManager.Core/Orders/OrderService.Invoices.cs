namespace TailorManager.Core;

// Invoices for part of the price, sent to the customer by email, and their payments (milestone 3).
public partial class OrderService
{
    public Order SendInvoice(Guid id, string description, decimal amount, DateOnly dueDate, string accountNumber, User employee) =>
        throw new NotImplementedException();
}
