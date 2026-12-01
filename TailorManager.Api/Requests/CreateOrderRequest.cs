using TailorManager.Core;

namespace TailorManager.Api;

// POST /orders. Each line is a product (ProductId) or a manual line (Description and UnitPrice).
// RelatedOrderId points to an earlier order of the same customer, or is null. DueDate is optional.
public record CreateOrderRequest(
    Guid CustomerId,
    OrderType Type,
    string WorkDescription,
    List<NewOrderLine> Lines,
    Guid? RelatedOrderId,
    DateOnly? DueDate);
