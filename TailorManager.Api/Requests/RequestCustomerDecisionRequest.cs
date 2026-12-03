namespace TailorManager.Api;

// POST /orders/{orderId}/decision-requests
// With a ProductId, the price is the product's, and ProposedPriceAdjustment is left out.
public record RequestCustomerDecisionRequest(string ProposedWorkChange, decimal? ProposedPriceAdjustment, Guid? ProductId);
