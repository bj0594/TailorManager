namespace TailorManager.Api;

// POST /orders/{orderId}/timers. The product must be work by the hour (GET /products/hourly).
public record StartTimerRequest(Guid ProductId);
