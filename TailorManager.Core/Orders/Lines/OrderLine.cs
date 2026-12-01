namespace TailorManager.Core;

// One line on an order (§4): a product or service from the list, or a manual line.
// The name and the price are copied when the line is added, so a later change to the product list does not change it.
public class OrderLine
{
    public Guid Id { get; set; }

    // The product the line came from, or null for a manual line.
    public Guid? ProductId { get; set; }

    public string Description { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    // The decision request the line was approved in, or null for a line from when the order was created.
    public Guid? DecisionRequestId { get; set; }

    // Calculated (§4): Quantity × UnitPrice. Not stored.
    public decimal LineTotal => Quantity * UnitPrice;
}
