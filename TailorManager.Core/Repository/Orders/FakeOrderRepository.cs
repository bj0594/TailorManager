namespace TailorManager.Core.Repository;

// Keeps the orders in memory, for the tests.
public class FakeOrderRepository : IOrderRepository
{
    private readonly List<Order> _orders = [];

    // The next order number, like the database sequence: 1001 for the first order (§6).
    public void Add(Order order)
    {
        order.OrderNumber = _orders.Count == 0 ? 1001 : _orders.Max(o => o.OrderNumber) + 1;
        _orders.Add(order);
    }

    public List<Order> GetAll(OrderFilter filter)
    {
        var orders = _orders.Where(o => (filter.Status is null || o.Status == filter.Status)
                                     && (filter.CustomerId is null || o.CustomerId == filter.CustomerId)
                                     && (filter.Sort != OrderSort.DueDate || o.Status is not (OrderStatus.Delivered or OrderStatus.Cancelled))
                                     && (filter.ReadyForPickupBefore is null || o.ReadyForPickupAt < filter.ReadyForPickupBefore)
                                     && (filter.AssignedEmployeeId is null || o.AssignedEmployeeId == filter.AssignedEmployeeId));
        var sorted = filter.Sort switch
        {
            OrderSort.Newest => orders.OrderByDescending(o => o.CreatedAt),
            OrderSort.DueDate => orders.OrderBy(o => o.DueDate == null).ThenBy(o => o.DueDate),
            _ => orders.OrderBy(o => o.CreatedAt)
        };
        return sorted.Select(OldestFirst).ToList();
    }

    public Order? GetById(Guid id)
    {
        var order = _orders.FirstOrDefault(o => o.Id == id);
        return order is null ? null : OldestFirst(order);
    }

    public Order? GetByNumber(int orderNumber)
    {
        var order = _orders.FirstOrDefault(o => o.OrderNumber == orderNumber);
        return order is null ? null : OldestFirst(order);
    }

    public List<Order> GetWithFittingsBetween(DateTimeOffset from, DateTimeOffset to) =>
        _orders.Where(o => o.Fittings.Any(f => f.ScheduledAt >= from && f.ScheduledAt < to)).Select(OldestFirst).ToList();

    public bool HasPayment(string transactionReference) =>
        _orders.Any(o => o.Payments.Any(p => p.TransactionReference == transactionReference));

    public List<Order> GetWithQueuedMessages() =>
        _orders.Where(o => o.Communications.Any(c => c.Outcome == CommunicationOutcome.Queued)).Select(OldestFirst).ToList();

    public Order? FindByProviderMessageId(string providerMessageId)
    {
        var order = _orders.FirstOrDefault(o => o.Communications.Any(c => c.ProviderMessageId == providerMessageId));
        return order is null ? null : OldestFirst(order);
    }

    public Order? FindByMessageId(Guid messageId)
    {
        var order = _orders.FirstOrDefault(o => o.Communications.Any(c => c.Id == messageId));
        return order is null ? null : OldestFirst(order);
    }

    // The objects in the list are the ones the services change, so there is nothing to save.
    public void Update(Order order)
    {
    }

    // The history oldest first, like the database reads it. OrderBy keeps the order of entries with the same time.
    private static Order OldestFirst(Order order)
    {
        order.History = order.History.OrderBy(h => h.OccurredAt).ToList();
        return order;
    }
}
