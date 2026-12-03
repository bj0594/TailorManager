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
}
