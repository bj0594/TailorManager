namespace TailorManager.Api;

// POST /orders/{orderId}/cancel (milestone 3): why the customer cancelled.
public record CancelOrderRequest(string Reason);
