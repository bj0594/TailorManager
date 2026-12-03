namespace TailorManager.Core;

// What a list of orders is filtered and sorted on (§4). Every filter is optional: new OrderFilter() is every order, oldest first.
// ReadyForPickupBefore: only the orders that became ReadyForPickup before the time ("ready for a long time").
// AssignedEmployeeId: only the orders the employee has ("my orders").
public record OrderFilter(OrderStatus? Status = null, Guid? CustomerId = null, OrderSort Sort = OrderSort.Oldest, DateTimeOffset? ReadyForPickupBefore = null,
    Guid? AssignedEmployeeId = null);
