using Microsoft.EntityFrameworkCore;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Infrastructure;

// The orders in PostgreSQL, with every list on them. OrderRepositoryContractTests runs against it (EfOrderRepositoryTests).
public class EfOrderRepository : IOrderRepository
{
    private readonly TailorManagerDbContext _db;

    public EfOrderRepository(TailorManagerDbContext db) => _db = db;

    public void Add(Order order)
    {
        _db.Orders.Add(order);
        _db.SaveChanges();
    }

    // The filters and the sorting run in the database (§5, Newest and most urgent orders).
    public List<Order> GetAll(OrderFilter filter)
    {
        var query = WithLists();
        if (filter.Status is not null)
        {
            query = query.Where(o => o.Status == filter.Status);
        }
        if (filter.CustomerId is not null)
        {
            query = query.Where(o => o.CustomerId == filter.CustomerId);
        }
        if (filter.ReadyForPickupBefore is not null)
        {
            query = query.Where(o => o.ReadyForPickupAt < filter.ReadyForPickupBefore);
        }
        if (filter.AssignedEmployeeId is not null)
        {
            query = query.Where(o => o.AssignedEmployeeId == filter.AssignedEmployeeId);
        }
        if (filter.Sort == OrderSort.DueDate)
        {
            query = query.Where(o => o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled);
        }
        query = filter.Sort switch
        {
            OrderSort.Newest => query.OrderByDescending(o => o.CreatedAt),
            OrderSort.DueDate => query.OrderBy(o => o.DueDate == null).ThenBy(o => o.DueDate),
            _ => query.OrderBy(o => o.CreatedAt)
        };
        return query.ToList();
    }

    public Order? GetById(Guid id) => WithLists().FirstOrDefault(o => o.Id == id);

    public Order? GetByNumber(int orderNumber) => WithLists().FirstOrDefault(o => o.OrderNumber == orderNumber);

    // The fittings are found in the database (§5, Today's fittings).
    public List<Order> GetWithFittingsBetween(DateTimeOffset from, DateTimeOffset to) =>
        WithLists().Where(o => o.Fittings.Any(f => f.ScheduledAt >= from && f.ScheduledAt < to)).ToList();

    // One query in the database, without reading the orders.
    public bool HasPayment(string transactionReference) =>
        _db.Orders.Any(o => o.Payments.Any(p => p.TransactionReference == transactionReference));

    // The queued messages are found in the database, so the dispatcher does not read every order.
    public List<Order> GetWithQueuedMessages() =>
        WithLists().Where(o => o.Communications.Any(c => c.Outcome == CommunicationOutcome.Queued)).ToList();

    // The provider's id is looked up in the database, for the delivery status and for a reply sent twice.
    public Order? FindByProviderMessageId(string providerMessageId) =>
        WithLists().FirstOrDefault(o => o.Communications.Any(c => c.ProviderMessageId == providerMessageId));

    public Order? FindByMessageId(Guid messageId) =>
        WithLists().FirstOrDefault(o => o.Communications.Any(c => c.Id == messageId));

    // An order read through this repository is tracked, and SaveChanges finds what changed, also new lines in the lists.
    // An order from somewhere else (Detached) is attached first.
    public void Update(Order order)
    {
        if (_db.Entry(order).State == EntityState.Detached)
        {
            _db.Orders.Update(order);
        }
        _db.SaveChanges();
    }

    // The orders with the lists on them, so they are read from the database too.
    // The history is read oldest first (§5, Order history).
    private IQueryable<Order> WithLists() => _db.Orders
        .Include(o => o.Lines)
        .Include(o => o.History.OrderBy(h => h.OccurredAt))
        .Include(o => o.Payments)
        .Include(o => o.CustomerDecisionRequests)
        .Include(o => o.CustomerApprovals)
        .Include(o => o.ApprovedPriceAdjustments)
        .Include(o => o.Fittings)
        .Include(o => o.Communications)
        .Include(o => o.Measurements)
        .Include(o => o.Signatures)
        .Include(o => o.Invoices)
        .Include(o => o.Timers);
}
