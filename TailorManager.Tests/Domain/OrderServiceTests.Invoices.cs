using TailorManager.Core;

namespace TailorManager.Tests;

// Partial invoices and their payments (OrderService.Invoices.cs). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void SendInvoice_ValidInput_AddsTheInvoiceAndQueuesAnEmail()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act: a deposit for the fabric, due in 14 days
        var result = _service.SendInvoice(order.Id, Examples.InvoiceDescription, Examples.InvoiceAmount, Today().AddDays(14), Examples.InvoiceAccountNumber, _app.Employee);

        // Assert: the invoice, the email to the customer, and the price is the same
        var invoice = Assert.Single(result.Invoices);
        Assert.Equal("1001-1", invoice.InvoiceNumber);
        Assert.Equal(Examples.InvoiceAmount, invoice.Amount);
        Assert.Equal(InvoiceStatus.Sent, invoice.Status);
        var email = Assert.Single(result.Communications);
        Assert.Equal(CommunicationChannel.Email, email.Channel);
        Assert.Equal(CommunicationOutcome.Queued, email.Outcome);
        Assert.Equal(Examples.CustomerEmail, email.Address);
        Assert.Equal("Faktura 1001-1", email.Subject);
        Assert.Contains(Examples.InvoiceAccountNumber, email.Content);
        Assert.Single(result.History, h => h.Type == ActivityType.InvoiceSent && h.RelatedEntityId == invoice.Id);
        Assert.Equal(Examples.AgreedPrice, result.CurrentAgreedPrice);
        Assert.Equal(Examples.AgreedPrice - Examples.InvoiceAmount, result.AmountNotInvoiced);
    }

    // Today's date on the test clock, for the due dates.
    private DateOnly Today() => DateOnly.FromDateTime(_app.Clock.GetUtcNow().UtcDateTime);

    // A deposit invoice on the order, due in 14 days. Returns the invoice.
    private Invoice SendInvoice(Order order, decimal amount = Examples.InvoiceAmount) =>
        _service.SendInvoice(order.Id, Examples.InvoiceDescription, amount, Today().AddDays(14), Examples.InvoiceAccountNumber, _app.Employee).Invoices.Last();
}
