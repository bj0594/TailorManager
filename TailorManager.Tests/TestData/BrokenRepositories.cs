using System.Data.Common;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// The error a database gives when it does not answer. NpgsqlException is a DbException too.
public class BrokenStorageException() : DbException("The storage is unavailable.");

// Repositories whose storage is down: every call throws, like EF when PostgreSQL does not answer (§5, Storage is unavailable).
public class BrokenCustomerRepository : ICustomerRepository
{
    public void Add(Customer customer) => throw new BrokenStorageException();
    public List<Customer> GetAll() => throw new BrokenStorageException();
    public IReadOnlyList<Customer> Find(string searchTerm) => throw new BrokenStorageException();
    public Customer? GetById(Guid id) => throw new BrokenStorageException();
    public IReadOnlyList<Customer> FindByPhone(string phone) => throw new BrokenStorageException();
    public void Update(Customer customer) => throw new BrokenStorageException();
}

// The same for the orders.
public class BrokenOrderRepository : IOrderRepository
{
    public void Add(Order order) => throw new BrokenStorageException();
    public List<Order> GetAll(OrderFilter filter) => throw new BrokenStorageException();
    public Order? GetById(Guid id) => throw new BrokenStorageException();
    public Order? GetByNumber(int orderNumber) => throw new BrokenStorageException();
    public List<Order> GetWithFittingsBetween(DateTimeOffset from, DateTimeOffset to) => throw new BrokenStorageException();
    public bool HasPayment(string transactionReference) => throw new BrokenStorageException();
    public List<Order> GetWithQueuedMessages() => throw new BrokenStorageException();
    public Order? FindByProviderMessageId(string providerMessageId) => throw new BrokenStorageException();
    public Order? FindByMessageId(Guid messageId) => throw new BrokenStorageException();
    public void Update(Order order) => throw new BrokenStorageException();
}
