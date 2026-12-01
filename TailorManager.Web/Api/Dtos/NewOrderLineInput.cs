namespace TailorManager.Web.Api;

// A line the page sends with POST /orders: a ProductId, or a Description and a UnitPrice for a manual line (api.md).
public record NewOrderLineInput(Guid? ProductId, string? Description, int Quantity, decimal? UnitPrice);
