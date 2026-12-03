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

    // The orders with a fitting from the time, and before the other.
    List<Order> GetWithFittingsBetween(DateTimeOffset from, DateTimeOffset to);

    // True when a payment on any order has the transaction reference, so the same payment is not registered twice.
    bool HasPayment(string transactionReference);

    // The orders with a message that waits to be sent (Queued).
    List<Order> GetWithQueuedMessages();

    // The order with a message that has the provider's id (Twilio's sid or Mailgun's message id), or null.
    Order? FindByProviderMessageId(string providerMessageId);

    // The order with the message (CommunicationEntry.Id), or null. An email reply finds its order by it.
    Order? FindByMessageId(Guid messageId);

    void Update(Order order);
}
