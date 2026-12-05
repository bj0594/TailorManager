using TailorManager.Core;

namespace TailorManager.Tests;

// The export and the anonymization of a customer (OrderService.Privacy.cs). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void ExportCustomer_WithOrders_ReturnsTheCustomerAndOnlyTheirOrders()
    {
        // Arrange: Anna's order, and another customer's
        var customer = _app.AddCustomer();
        var order = _app.AddOrder(customer.Id);
        _app.AddOrder();

        // Act
        var export = _service.ExportCustomer(customer.Id);

        // Assert
        Assert.Equal(customer.Id, export.Customer.Id);
        Assert.Equal(order.Id, Assert.Single(export.Orders).Id);
        Assert.Equal(_app.Clock.GetUtcNow(), export.ExportedAt);
    }

    [Fact]
    public void AnonymizeCustomer_AllDelivered_RemovesThePersonalDataAndKeepsTheAmounts()
    {
        // Arrange: Anna's delivered order, with a measurement, a signature and messages
        var customer = _app.AddCustomer();
        var order = _app.AddOrder(customer.Id);
        _service.RecordMeasurement(order.Id, Examples.MeasurementName, Examples.MeasurementValue, _app.Employee);
        _service.RecordSignature(order.Id, Examples.CustomerName, Examples.SignaturePng, null, _app.Employee);
        _service.SendMessage(order.Id, CommunicationChannel.SMS, Examples.MessageContent, _app.Employee);
        _service.StartOrder(order.Id, _app.Employee);
        _service.MarkReadyForPickup(order.Id, _app.Employee);
        _service.RegisterPayment(order.Id, Examples.PaymentAmount, Examples.TransactionReference, _app.Employee);

        // Act
        _service.AnonymizeCustomer(customer.Id, _app.Employee);

        // Assert: nothing that points to Anna, and the amounts are still there
        var anonymous = _app.Customers.GetCustomer(customer.Id);
        Assert.Equal("Anonymized customer", anonymous.Name);
        Assert.Equal("", anonymous.Phone);
        Assert.Equal("", anonymous.Email);
        Assert.Equal("", anonymous.Address);
        var found = _service.GetOrder(order.Id);
        Assert.Empty(found.Measurements);
        Assert.Empty(found.Signatures);
        Assert.All(found.Communications, c =>
        {
            Assert.Equal("", c.Content);
            Assert.Null(c.Address);
            Assert.NotEqual(CommunicationOutcome.Queued, c.Outcome);
        });
        Assert.DoesNotContain(found.History, h => h.Type == ActivityType.MeasurementRecorded && h.Note is not null);
        Assert.Equal(Examples.PaymentAmount, Assert.Single(found.Payments).Amount);
        Assert.Equal(Examples.AgreedPrice, found.CurrentAgreedPrice);
        Assert.Single(found.History, h => h.Type == ActivityType.CustomerAnonymized);
    }

    [Fact]
    public void AnonymizeCustomer_OrderNotDelivered_ThrowsAndChangesNothing()
    {
        // Arrange: one order is delivered, and one is still in the workshop
        var customer = _app.AddCustomer();
        _app.AddDeliveredOrder(customer.Id);
        _app.AddOrder(customer.Id);

        // Act + Assert: the shop still needs to reach Anna
        var error = Assert.Throws<InvalidOperationException>(() => _service.AnonymizeCustomer(customer.Id, _app.Employee));
        Assert.Equal("The customer has orders that are not delivered.", error.Message);
        Assert.Equal(Examples.CustomerName, _app.Customers.GetCustomer(customer.Id).Name);
    }

    [Fact]
    public void AnonymizeCustomer_DeliveredAndCancelled_Anonymizes()
    {
        // Arrange: one order delivered, and one cancelled
        var customer = _app.AddCustomer();
        _app.AddDeliveredOrder(customer.Id);
        _service.CancelOrder(_app.AddOrder(customer.Id).Id, Examples.CancelReason, _app.Employee);

        // Act
        var anonymous = _service.AnonymizeCustomer(customer.Id, _app.Employee);

        // Assert
        Assert.Equal("Anonymized customer", anonymous.Name);
    }
}
