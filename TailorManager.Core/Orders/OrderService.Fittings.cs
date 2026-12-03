namespace TailorManager.Core;

// Fittings (§2): the workshop schedules them, and writes the outcome after each one.
public partial class OrderService
{
    // A fitting with the customer. The order waits until every fitting is completed (§3, Order status).
    public Order ScheduleFitting(Guid id, DateTimeOffset scheduledAt, User employee)
    {
        var order = GetOrder(id);
        RequireStatus(order, "The order is not in progress or waiting for a fitting.", OrderStatus.InProgress, OrderStatus.WaitingForFitting);

        // Opening hours are a later question (§6): for now, only a time before now is invalid.
        if (scheduledAt < _clock.GetUtcNow())
        {
            throw new ArgumentException("The date has passed.");
        }

        var fitting = new FittingAppointment { Id = Guid.NewGuid(), ScheduledAt = scheduledAt.ToUniversalTime() };
        order.Fittings.Add(fitting);
        AddHistory(order, employee, ActivityType.FittingScheduled, relatedEntityId: fitting.Id);

        // The customer gets the date and time of every fitting (§4): an SMS and an email.
        QueueToCustomer(order, customer => MessageTexts.Fitting(customer, order, fitting), employee);

        // A second fitting while waiting adds the appointment, and the status stays (§4).
        if (order.Status != OrderStatus.WaitingForFitting)
        {
            MoveTo(order, OrderStatus.WaitingForFitting, employee);
        }
        return Save(order);
    }

    // The outcome of a fitting, written by the employee after it.
    public Order CompleteFitting(Guid id, Guid fittingId, string outcome, User employee)
    {
        var order = GetOrder(id);
        RequireStatus(order, "The order is not waiting for a fitting.", OrderStatus.WaitingForFitting);
        var fitting = order.Fittings.SingleOrDefault(f => f.Id == fittingId)
            ?? throw new KeyNotFoundException($"Fitting {fittingId} was not found.");

        // A completed fitting cannot be completed again: the history is append-only (§6).
        if (fitting.CompletedAt is not null)
        {
            throw new InvalidOperationException("The fitting is already completed.");
        }

        fitting.Outcome = outcome;
        fitting.CompletedAt = _clock.GetUtcNow();
        AddHistory(order, employee, ActivityType.FittingCompleted, outcome, fitting.Id);

        // The work goes on when every fitting is completed (§3, Order status).
        if (order.Fittings.All(f => f.CompletedAt is not null))
        {
            MoveTo(order, OrderStatus.InProgress, employee);
        }
        return Save(order);
    }
}
