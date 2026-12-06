using TailorManager.Core;

namespace TailorManager.Tests;

// Emails and SMS to and from the customer (OrderService.Communications.cs). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Theory]
    [InlineData(CommunicationChannel.Email, CommunicationDirection.Incoming)]
    [InlineData(CommunicationChannel.SMS, CommunicationDirection.Outgoing)]
    public void RecordCommunication_Message_AddsItToTheHistory(CommunicationChannel channel, CommunicationDirection direction)
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var communication = TestData.NewCommunication(channel, direction);

        // Act
        var changed = _service.RecordCommunication(order.Id, communication, _app.Employee);

        // Assert
        var recorded = Assert.Single(changed.Communications);
        Assert.Equal(channel, recorded.Channel);
        Assert.Equal(direction, recorded.Direction);
        Assert.Contains(changed.History, h => h.Type == ActivityType.CommunicationRecorded && h.RelatedEntityId == recorded.Id);
    }

    [Fact]
    public void RecordCommunication_Failed_KeepsTheStatus()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var failed = TestData.NewCommunication(CommunicationChannel.SMS, CommunicationDirection.Outgoing, CommunicationOutcome.Failed);

        // Act
        var changed = _service.RecordCommunication(order.Id, failed, _app.Employee);

        // Assert
        Assert.Equal(OrderStatus.InProgress, changed.Status);
        Assert.Equal(CommunicationOutcome.Failed, Assert.Single(changed.Communications).Outcome);
    }

    [Fact]
    public void RecordCommunication_EmptyContent_ThrowsArgumentException()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var empty = TestData.NewCommunication();
        empty.Content = "";

        // Act + Assert
        Assert.Throws<ArgumentException>(() => _service.RecordCommunication(order.Id, empty, _app.Employee));
        Assert.Empty(_service.GetOrder(order.Id).Communications);
    }
}
