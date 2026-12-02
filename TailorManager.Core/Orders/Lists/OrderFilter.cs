namespace TailorManager.Core;

// What a list of orders is filtered and sorted on (§4). Every filter is optional: new OrderFilter() is every order, oldest first.
public record OrderFilter(OrderStatus? Status = null, Guid? CustomerId = null, OrderSort Sort = OrderSort.Oldest);
