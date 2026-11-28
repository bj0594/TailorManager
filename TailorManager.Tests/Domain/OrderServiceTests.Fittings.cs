using TailorManager.Core;

namespace TailorManager.Tests;

// Fittings with the customer (OrderService.Fittings.cs). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void ScheduleFitting_OrderInProgress_SetsWaitingForFitting()
    {
        // Arrange: the fitting is two days from now, like the example in §4
        var order = _app.AddOrderInProgress();
        var scheduledAt = _app.Clock.Now.AddDays(2);

        // Act
        var changed = _service.ScheduleFitting(order.Id, scheduledAt, _app.Employee);

        // Assert
        Assert.Equal(OrderStatus.WaitingForFitting, changed.Status);
        var fitting = Assert.Single(changed.Fittings);
        Assert.Equal(scheduledAt, fitting.ScheduledAt);
        Assert.Null(fitting.CompletedAt);
        Assert.Contains(changed.History, h => h.Type == ActivityType.FittingScheduled && h.RelatedEntityId == fitting.Id);
    }

    [Fact]
    public void CompleteFitting_ScheduledFitting_RecordsTheOutcome()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var fitting = _service.ScheduleFitting(order.Id, _app.Clock.Now.AddDays(2), _app.Employee).Fittings.Single();
        _app.Clock.Advance(TimeSpan.FromDays(2));

        // Act
        var changed = _service.CompleteFitting(order.Id, fitting.Id, Examples.FittingOutcome, _app.Employee);

        // Assert
        var completed = Assert.Single(changed.Fittings);
        Assert.Equal(Examples.FittingOutcome, completed.Outcome);
        Assert.Equal(_app.Clock.Now, completed.CompletedAt);
        Assert.Contains(changed.History, h => h.Type == ActivityType.FittingCompleted && h.RelatedEntityId == fitting.Id);
    }

    [Fact]
    public void CompleteFitting_AnotherFittingOpen_KeepsWaitingForFitting()
    {
        // Arrange: two fittings
        var order = _app.AddOrderInProgress();
        _service.ScheduleFitting(order.Id, _app.Clock.Now.AddDays(2), _app.Employee);
        var fittings = _service.ScheduleFitting(order.Id, _app.Clock.Now.AddDays(4), _app.Employee).Fittings;

        // Act
        var afterFirst = _service.CompleteFitting(order.Id, fittings[0].Id, Examples.FittingOutcome, _app.Employee).Status;
        var afterSecond = _service.CompleteFitting(order.Id, fittings[1].Id, Examples.FittingOutcome, _app.Employee).Status;

        // Assert
        Assert.Equal(OrderStatus.WaitingForFitting, afterFirst);
        Assert.Equal(OrderStatus.InProgress, afterSecond);
    }

    [Fact]
    public void ScheduleFitting_NotInProgress_ThrowsInvalidOrderStatusException()
    {
        // Arrange: a Submitted order
        var order = _app.AddOrder();

        // Act + Assert
        Assert.Throws<InvalidOrderStatusException>(() => _service.ScheduleFitting(order.Id, _app.Clock.Now.AddDays(2), _app.Employee));
        Assert.Empty(_service.GetOrder(order.Id).Fittings);
    }

    [Fact]
    public void CompleteFitting_OrderNotWaiting_ThrowsInvalidOrderStatusException()
    {
        // Arrange: an order in progress, with no fitting
        var order = _app.AddOrderInProgress();

        // Act + Assert
        Assert.Throws<InvalidOrderStatusException>(() => _service.CompleteFitting(order.Id, Guid.NewGuid(), Examples.FittingOutcome, _app.Employee));
    }

    [Fact]
    public void CompleteFitting_AlreadyCompleted_ThrowsAndKeepsTheFirstOutcome()
    {
        // Arrange: two fittings, so the order still waits after the first is completed
        var order = _app.AddOrderInProgress();
        _service.ScheduleFitting(order.Id, _app.Clock.Now.AddDays(2), _app.Employee);
        var fittings = _service.ScheduleFitting(order.Id, _app.Clock.Now.AddDays(4), _app.Employee).Fittings;
        _service.CompleteFitting(order.Id, fittings[0].Id, Examples.FittingOutcome, _app.Employee);

        // Act + Assert
        Assert.Throws<InvalidOperationException>(() => _service.CompleteFitting(order.Id, fittings[0].Id, "Another outcome", _app.Employee));
        Assert.Equal(Examples.FittingOutcome, _service.GetOrder(order.Id).Fittings[0].Outcome);
    }

    [Fact]
    public void ScheduleFitting_DateHasPassed_ThrowsArgumentException()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() => _service.ScheduleFitting(order.Id, _app.Clock.Now.AddHours(-1), _app.Employee));
        Assert.Equal("The date has passed.", error.Message);
        Assert.Empty(_service.GetOrder(order.Id).Fittings);
    }

    [Fact]
    public void CompleteFitting_UnknownFitting_ThrowsKeyNotFoundException()
    {
        // Arrange: an order that waits for a fitting
        var order = _app.AddOrderInProgress();
        _service.ScheduleFitting(order.Id, _app.Clock.Now.AddDays(2), _app.Employee);

        // Act + Assert
        Assert.Throws<KeyNotFoundException>(() => _service.CompleteFitting(order.Id, Guid.NewGuid(), Examples.FittingOutcome, _app.Employee));
    }
}
