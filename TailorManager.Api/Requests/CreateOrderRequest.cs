using TailorManager.Core;

namespace TailorManager.Api;

// POST /orders. RelatedOrderId points to an earlier order of the same customer, or is null.
public record CreateOrderRequest(
    Guid CustomerId,
    OrderType Type,
    string WorkDescription,
    decimal AgreedPrice,
    Guid? RelatedOrderId);
