namespace TailorManager.Core;

// A line as the employee picks it when the order is created (§4): a ProductId, or a Description and a UnitPrice for a manual line.
public record NewOrderLine(Guid? ProductId, string? Description, int Quantity, decimal? UnitPrice);
