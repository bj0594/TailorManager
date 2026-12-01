namespace TailorManager.Core;

// No order with the id or the order number (§4). It is a KeyNotFoundException, so the API answers 404.
public class OrderNotFoundException : KeyNotFoundException
{
    public OrderNotFoundException(Guid id) : base($"Order {id} was not found.") { }

    public OrderNotFoundException(int orderNumber) : base($"Order {orderNumber} was not found.") { }
}
