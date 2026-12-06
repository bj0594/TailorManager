using TailorManager.Core;

namespace TailorManager.Api;

// PATCH /orders/{orderId}/status (milestone 3): the status set by hand, like "WaitingForCustomer".
public record ChangeStatusRequest(OrderStatus Status);
