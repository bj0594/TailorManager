namespace TailorManager.Core.Repository;

// Where the orders are kept: FakeOrderRepository in memory for the tests, EfOrderRepository in PostgreSQL.
// OrderRepositoryContractTests runs the same tests against both.
public interface IOrderRepository
{
    void Add(Order order);

    // The orders that match the filter, in its sort order (§4).
    List<Order> GetAll(OrderFilter filter);

    Order? GetById(Guid id);

    Order? GetByNumber(int orderNumber);

    // True when a payment on any order has the transaction reference, so the same payment is not registered twice.
    bool HasPayment(string transactionReference);

    void Update(Order order);
}
