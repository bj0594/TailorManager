using TailorManager.Core;

namespace TailorManager.Tests;

// Payment and delivery (OrderService.Payments.cs). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void RegisterPayment_FullPayment_RecordsThePaymentAndDelivers()
    {
        // Arrange
        var order = _app.AddOrderReadyForPickup();

        // Act
        var result = _service.RegisterPayment(order.Id, Examples.PaymentAmount, Examples.TransactionReference, _app.Employee);

        // Assert
        var payment = Assert.Single(result.Payments);
        Assert.Equal(Examples.TransactionReference, payment.TransactionReference);
        Assert.Equal(0m, result.OutstandingBalance);
        Assert.Equal(OrderStatus.Delivered, result.Status);
        Assert.Single(result.History, h => h.Type == ActivityType.PaymentReceived);
    }

    [Fact]
    public void MarkDelivered_FreeOrderReadyForPickup_SetsDelivered()
    {
        // Arrange
        var order = _app.AddOrderReadyForPickup(agreedPrice: 0m);

        // Act
        var result = _service.MarkDelivered(order.Id, _app.Employee);

        // Assert
        Assert.Equal(OrderStatus.Delivered, result.Status);
        Assert.Equal(3, result.History.Count(h => h.Type == ActivityType.StatusChanged));
    }

    [Fact]
    public void RegisterPayment_NotReadyForPickup_ThrowsInvalidOrderStatusException()
    {
        // Arrange: an order in progress
        var order = _app.AddOrderInProgress();

        // Act + Assert
        var error = Assert.Throws<InvalidOrderStatusException>(() =>
            _service.RegisterPayment(order.Id, Examples.PaymentAmount, Examples.TransactionReference, _app.Employee));
        Assert.Equal("The order is not ready for pickup.", error.Message);
        Assert.Empty(_service.GetOrder(order.Id).Payments);
    }

    [Fact]
    public void RegisterPayment_WrongAmount_ThrowsAndChangesNothing()
    {
        // Arrange
        var order = _app.AddOrderReadyForPickup();

        // Act + Assert
        var error = Assert.Throws<PaymentAmountMismatchException>(() =>
            _service.RegisterPayment(order.Id, Examples.PaymentAmount - 1, Examples.TransactionReference, _app.Employee));
        Assert.Equal("The amount is not the outstanding balance.", error.Message);
        var found = _service.GetOrder(order.Id);
        Assert.Empty(found.Payments);
        Assert.Equal(OrderStatus.ReadyForPickup, found.Status);
    }

    [Fact]
    public void RegisterPayment_TransactionAlreadyRegistered_ThrowsAndChangesNothing()
    {
        // Arrange: the transaction is already registered on another order
        var paid = _app.AddOrderReadyForPickup();
        _service.RegisterPayment(paid.Id, Examples.PaymentAmount, Examples.TransactionReference, _app.Employee);
        var order = _app.AddOrderReadyForPickup();

        // Act + Assert
        Assert.Throws<DuplicatePaymentException>(() =>
            _service.RegisterPayment(order.Id, Examples.PaymentAmount, Examples.TransactionReference, _app.Employee));
        var found = _service.GetOrder(order.Id);
        Assert.Empty(found.Payments);
        Assert.Equal(OrderStatus.ReadyForPickup, found.Status);
    }

    [Fact]
    public void MarkDelivered_NotReadyForPickup_ThrowsInvalidOrderStatusException()
    {
        // Arrange: a free order in progress
        var order = _app.AddOrderInProgress(agreedPrice: 0m);

        // Act + Assert
        Assert.Throws<InvalidOrderStatusException>(() => _service.MarkDelivered(order.Id, _app.Employee));
    }

    [Fact]
    public void MarkDelivered_OutstandingBalance_ThrowsPaymentRequiredException()
    {
        // Arrange: ready for pickup, and nothing paid
        var order = _app.AddOrderReadyForPickup();

        // Act + Assert
        var error = Assert.Throws<PaymentRequiredException>(() => _service.MarkDelivered(order.Id, _app.Employee));
        Assert.Equal("Register the payment first.", error.Message);
        Assert.Equal(OrderStatus.ReadyForPickup, _service.GetOrder(order.Id).Status);
    }

    [Fact]
    public void RegisterPayment_EmptyTransactionReference_ThrowsAndChangesNothing()
    {
        // Arrange
        var order = _app.AddOrderReadyForPickup();

        // Act + Assert
        Assert.Throws<ArgumentException>(() => _service.RegisterPayment(order.Id, Examples.PaymentAmount, "", _app.Employee));
        var found = _service.GetOrder(order.Id);
        Assert.Empty(found.Payments);
        Assert.Equal(OrderStatus.ReadyForPickup, found.Status);
    }

    [Fact]
    public void RegisterPayment_AfterAPaidInvoice_TakesWhatIsLeft()
    {
        // Arrange: 300 of 450 is paid by invoice, so 150 is left at pickup
        var order = _app.AddOrderInProgress();
        var invoice = _service.SendInvoice(order.Id, Examples.InvoiceDescription, Examples.InvoiceAmount, new DateOnly(2026, 12, 31), Examples.InvoiceAccountNumber, _app.Employee).Invoices.Single();
        _service.RegisterInvoicePayment(order.Id, invoice.Id, Examples.InvoiceTransactionReference, _app.Employee);
        _service.MarkReadyForPickup(order.Id, _app.Employee);

        // Act
        var result = _service.RegisterPayment(order.Id, Examples.AgreedPrice - Examples.InvoiceAmount, Examples.TransactionReference, _app.Employee);

        // Assert
        Assert.Equal(0m, result.OutstandingBalance);
        Assert.Equal(OrderStatus.Delivered, result.Status);
    }

    [Fact]
    public void RegisterPayment_WithAnOpenInvoice_MarksTheInvoicePaid()
    {
        // Arrange: the invoice is not paid yet when the customer picks up the order and pays everything
        var order = _app.AddOrderInProgress();
        _service.SendInvoice(order.Id, Examples.InvoiceDescription, Examples.InvoiceAmount, new DateOnly(2026, 12, 31), Examples.InvoiceAccountNumber, _app.Employee);
        _service.MarkReadyForPickup(order.Id, _app.Employee);

        // Act
        var result = _service.RegisterPayment(order.Id, Examples.AgreedPrice, Examples.TransactionReference, _app.Employee);

        // Assert
        var invoice = Assert.Single(result.Invoices);
        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
        Assert.Equal(_app.Clock.GetUtcNow(), invoice.PaidAt);
    }

    [Fact]
    public void RegisterPayment_Always_StoresWhenItWasPaid()
    {
        // Arrange
        var order = _app.AddOrderReadyForPickup();

        // Act
        var result = _service.RegisterPayment(order.Id, Examples.PaymentAmount, Examples.TransactionReference, _app.Employee);

        // Assert: the time, like a payment terminal reports it
        Assert.Equal(_app.Clock.GetUtcNow(), Assert.Single(result.Payments).PaidAt);
    }
}
