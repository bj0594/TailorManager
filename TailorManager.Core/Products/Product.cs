namespace TailorManager.Core;

// One product or service in the fixed list (§4). An order line copies its name and price when it is picked,
// so a later change to the list does not change earlier orders.
public class Product
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public ProductKind Kind { get; set; }
    public decimal Price { get; set; }

    // The order types the product can be picked for.
    public List<OrderType> OrderTypes { get; set; } = [];
}
