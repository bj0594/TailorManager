namespace TailorManager.Core;

// The work times for the admin's tracking page (milestone 4).
public partial class OrderService
{
    // Every finished order, the last one ready first.
    public WorkTimeReport GetWorkTimes()
    {
        var orders = _repository.GetAll(new OrderFilter())
            .Select(WorkTimeFor)
            .OfType<OrderWorkTime>()
            .OrderByDescending(o => o.ReadyAt)
            .ToList();
        var employees = orders
            .GroupBy(o => o.EmployeeId)
            .Select(g => new EmployeeWorkTime(g.Key, g.First().EmployeeName, g.Count(), g.Average(o => o.Minutes)))
            .OrderBy(e => e.EmployeeName, StringComparer.Ordinal)
            .ToList();
        return new WorkTimeReport(orders, employees, orders.Count == 0 ? null : orders.Average(o => o.Minutes));
    }

    // The first start of the work, and the first time the order was ready after it, or null when it is not ready yet.
    // The employee is the one who marked it ready.
    private static OrderWorkTime? WorkTimeFor(Order order)
    {
        var started = order.History.FirstOrDefault(h => h.Type == ActivityType.StatusChanged && h.ToStatus == OrderStatus.InProgress);
        var ready = started is null ? null : order.History.FirstOrDefault(h =>
            h.Type == ActivityType.StatusChanged && h.ToStatus == OrderStatus.ReadyForPickup && h.OccurredAt >= started.OccurredAt);
        if (started is null || ready is null)
        {
            return null;
        }
        return new OrderWorkTime(order.Id, order.OrderNumber, ready.ActorId ?? Guid.Empty, ready.ActorDisplayName ?? "", started.OccurredAt, ready.OccurredAt);
    }
}
