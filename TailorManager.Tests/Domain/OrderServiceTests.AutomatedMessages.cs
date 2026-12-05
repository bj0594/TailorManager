using TailorManager.Core;

namespace TailorManager.Tests;

// The automated SMS and email when an order enters WaitingForCustomer, WaitingForFitting or ReadyForPickup (§4, milestone 2).
// The order has number 1001 (the first in the fake repository), and the customer is Anna Hansen.
public partial class OrderServiceTests
{
    [Fact]
    public void RequestCustomerDecision_FromInProgress_QueuesTheChangeToTheCustomer()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        var result = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee);

        // Assert
        AssertQueuedToTheCustomer(result,
            "Hei Anna Hansen! Vi foreslår en endring på ordre 1001: Also take in the waist by 2 cm (150 kr). Svar på denne meldingen om det er greit.");
    }

    [Fact]
    public void ScheduleFitting_EachFitting_QueuesItsDateAndTimeInNorwegianTime()
    {
        // Arrange: one fitting already, so the order is WaitingForFitting. 09:00 UTC is 10:00 in Oslo in November.
        var order = _app.AddOrderInProgress();
        _service.ScheduleFitting(order.Id, new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero), _app.Employee);

        // Act
        var result = _service.ScheduleFitting(order.Id, new DateTimeOffset(2026, 11, 4, 9, 0, 0, TimeSpan.Zero), _app.Employee);

        // Assert: two messages for each fitting
        var second = result.Communications.Where(c => c.Content == "Hei Anna Hansen! Du har prøving for ordre 1001 04.11.2026 kl. 10:00.").ToList();
        Assert.Equal(2, second.Count);
        Assert.All(second, message => Assert.Equal(CommunicationSource.Automated, message.Source));
        Assert.Equal(4, result.Communications.Count(c => c.Source == CommunicationSource.Automated));
    }

    [Fact]
    public void MarkReadyForPickup_Always_QueuesTheOutstandingBalanceToTheCustomer()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        var result = _service.MarkReadyForPickup(order.Id, _app.Employee);

        // Assert
        AssertQueuedToTheCustomer(result, "Hei Anna Hansen! Ordre 1001 er klar til henting. Å betale: 450 kr.");
    }

    [Fact]
    public void RequestCustomerDecision_AlreadyWaiting_QueuesNoNewMessages()
    {
        // Arrange: the first request told the customer
        var order = _app.AddOrderInProgress();
        _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee);

        // Act
        var result = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, null, null, _app.Employee);

        // Assert
        Assert.Equal(2, result.Communications.Count(c => c.Source == CommunicationSource.Automated));
    }

    // One SMS to the phone and one email to the address, both Automated and Queued, with the text.
    private static void AssertQueuedToTheCustomer(Order order, string text)
    {
        var automated = order.Communications.Where(c => c.Source == CommunicationSource.Automated).ToList();
        Assert.Equal(2, automated.Count);
        Assert.All(automated, message =>
        {
            Assert.Equal(text, message.Content);
            Assert.Equal(CommunicationOutcome.Queued, message.Outcome);
            Assert.Equal(CommunicationDirection.Outgoing, message.Direction);
        });
        Assert.Equal(Examples.CustomerPhone, automated.Single(m => m.Channel == CommunicationChannel.SMS).Address);
        Assert.Equal(Examples.CustomerEmail, automated.Single(m => m.Channel == CommunicationChannel.Email).Address);
    }

    [Fact]
    public void MarkReadyForPickup_CustomerWithoutEmail_QueuesOnlyTheSms()
    {
        // Arrange: a customer with only a phone number
        var customer = _app.Customers.AddCustomer(Examples.CustomerName, Examples.CustomerPhone, "", "");
        var order = _service.StartOrder(_app.AddOrder(customer.Id).Id, _app.Employee);

        // Act
        var result = _service.MarkReadyForPickup(order.Id, _app.Employee);

        // Assert
        Assert.Equal(CommunicationChannel.SMS, Assert.Single(result.Communications).Channel);
    }
}
