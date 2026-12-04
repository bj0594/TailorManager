namespace TailorManager.Web.Api;

// A product, a service or a manual line on the order, as the API sends it (OrderLine in §4).
public record OrderLineDto(Guid Id, Guid? ProductId, string Description, int Quantity, decimal UnitPrice, decimal LineTotal, Guid? DecisionRequestId = null);
