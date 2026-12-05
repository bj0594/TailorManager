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

    [Fact]
    public void SendInvoice_MoreThanIsLeftToInvoice_ThrowsAndChangesNothing()
    {
        // Arrange: 450 kr, and an invoice for 300 is sent, so 150 is left to invoice
        var order = _app.AddOrder();
        SendInvoice(order);

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() => SendInvoice(order, 200m));
        Assert.Equal("The amount is more than what is left to invoice.", error.Message);
        Assert.Single(_service.GetOrder(order.Id).Invoices);
    }

    [Theory]
    [InlineData("", 100, 14)]
    [InlineData(Examples.InvoiceDescription, 0, 14)]
    [InlineData(Examples.InvoiceDescription, -100, 14)]
    [InlineData(Examples.InvoiceDescription, 100, -1)]
    public void SendInvoice_InvalidInput_ThrowsAndChangesNothing(string description, int amount, int dueInDays)
    {
        // Arrange
        var order = _app.AddOrder();

        // Act + Assert
        Assert.Throws<ArgumentException>(() =>
            _service.SendInvoice(order.Id, description, amount, Today().AddDays(dueInDays), Examples.InvoiceAccountNumber, _app.Employee));
        var found = _service.GetOrder(order.Id);
        Assert.Empty(found.Invoices);
        Assert.Empty(found.Communications);
    }

    [Fact]
    public void RegisterInvoicePayment_SentInvoice_AddsThePaymentAndMarksItPaid()
    {
        // Arrange: the deposit is paid while the work goes on
        var order = _app.AddOrderInProgress();
        var invoice = SendInvoice(order);

        // Act
        var result = _service.RegisterInvoicePayment(order.Id, invoice.Id, Examples.InvoiceTransactionReference, _app.Employee);

        // Assert
        var payment = Assert.Single(result.Payments);
        Assert.Equal(Examples.InvoiceAmount, payment.Amount);
        Assert.Equal(invoice.Id, payment.InvoiceId);
        Assert.Equal(_app.Clock.GetUtcNow(), payment.PaidAt);
        Assert.Equal(InvoiceStatus.Paid, result.Invoices.Single().Status);
        Assert.Equal(Examples.AgreedPrice - Examples.InvoiceAmount, result.OutstandingBalance);
        Assert.Equal(OrderStatus.InProgress, result.Status);
    }

    [Fact]
    public void RegisterInvoicePayment_AlreadyPaid_ThrowsAndChangesNothing()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var invoice = SendInvoice(order);
        _service.RegisterInvoicePayment(order.Id, invoice.Id, Examples.InvoiceTransactionReference, _app.Employee);

        // Act + Assert: the same invoice again, with another transaction
        var error = Assert.Throws<InvalidOperationException>(() =>
            _service.RegisterInvoicePayment(order.Id, invoice.Id, "TX-2002", _app.Employee));
        Assert.Equal("The invoice is already paid.", error.Message);
        Assert.Single(_service.GetOrder(order.Id).Payments);
    }

    [Fact]
    public void RegisterInvoicePayment_UnknownInvoice_ThrowsInvoiceNotFoundException()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act + Assert
        Assert.Throws<InvoiceNotFoundException>(() =>
            _service.RegisterInvoicePayment(order.Id, Guid.NewGuid(), Examples.InvoiceTransactionReference, _app.Employee));
    }

    [Fact]
    public void RegisterInvoicePayment_TransactionAlreadyRegistered_ThrowsDuplicatePaymentException()
    {
        // Arrange: the transaction is already registered, for another order's invoice
        var paid = _app.AddOrderInProgress();
        _service.RegisterInvoicePayment(paid.Id, SendInvoice(paid).Id, Examples.InvoiceTransactionReference, _app.Employee);
        var order = _app.AddOrderInProgress();
        var invoice = SendInvoice(order);

        // Act + Assert
        Assert.Throws<DuplicatePaymentException>(() =>
            _service.RegisterInvoicePayment(order.Id, invoice.Id, Examples.InvoiceTransactionReference, _app.Employee));
        Assert.Equal(InvoiceStatus.Sent, _service.GetOrder(order.Id).Invoices.Single().Status);
    }

    [Fact]
    public void SendInvoice_CustomerWithoutEmail_ThrowsAndAddsNoInvoice()
    {
        // Arrange: the invoice is sent by email, and the customer has none
        var customer = _app.Customers.AddCustomer(Examples.CustomerName, Examples.CustomerPhone, "", "");
        var order = _app.AddOrder(customer.Id);

        // Act + Assert
        Assert.Throws<ArgumentException>(() => SendInvoice(order));
        Assert.Empty(_service.GetOrder(order.Id).Invoices);
    }
    // Today's date on the test clock, for the due dates.
    private DateOnly Today() => DateOnly.FromDateTime(_app.Clock.GetUtcNow().UtcDateTime);

    // A deposit invoice on the order, due in 14 days. Returns the invoice.
    private Invoice SendInvoice(Order order, decimal amount = Examples.InvoiceAmount) =>
        _service.SendInvoice(order.Id, Examples.InvoiceDescription, amount, Today().AddDays(14), Examples.InvoiceAccountNumber, _app.Employee).Invoices.Last();
}
