namespace TailorManager.Core;

// Work by the hour (milestone 4): the workshop starts a timer on an hourly product, and stops it when the work is done.
// The amount is whole quarters at the product's price per hour, and the customer approves it like any other change.
public partial class OrderService
{
    public Order StartTimer(Guid id, Guid productId, User employee) => GetOrder(id);
}
