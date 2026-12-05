namespace TailorManager.Core;

// Where the order is in the flow (§3, Order status). OrderService.RequireStatus checks which actions each status allows.
public enum OrderStatus
{
    Submitted,
    InProgress,
    WaitingForCustomer,
    WaitingForFitting,
    ReadyForPickup,
    Delivered,

    // Milestone 3: the customer cancelled. Like Delivered, the order is closed.
    Cancelled
}
