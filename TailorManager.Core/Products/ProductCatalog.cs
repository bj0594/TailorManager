namespace TailorManager.Core;

// The fixed product list in §4, with fixed ids. TailorManagerDbContext seeds the database with it (HasData),
// and FakeProductRepository starts with it, so the database and the tests have the same products.
// The list is examples until the shop gives its own (§6).
public static class ProductCatalog
{
    public static readonly Product ShortenTrousers = New("a1000000-0000-0000-0000-000000000001", "Shorten trousers", ProductKind.Service, 450m, OrderType.Repair, OrderType.Reclamation);
    public static readonly Product TakeInTheWaist = New("a1000000-0000-0000-0000-000000000002", "Take in the waist", ProductKind.Service, 300m, OrderType.Repair, OrderType.Reclamation);
    public static readonly Product ReplaceZipper = New("a1000000-0000-0000-0000-000000000003", "Replace zipper", ProductKind.Service, 350m, OrderType.Repair, OrderType.Reclamation);
    public static readonly Product CleaningAndPressing = New("a1000000-0000-0000-0000-000000000004", "Cleaning and pressing", ProductKind.Service, 400m, OrderType.Repair, OrderType.Reclamation);
    public static readonly Product SewOnSilverButtons = New("a1000000-0000-0000-0000-000000000005", "Sew on silver buttons", ProductKind.Service, 250m, OrderType.NewGarment, OrderType.Repair, OrderType.Reclamation);
    public static readonly Product BunadShirt = New("a1000000-0000-0000-0000-000000000006", "Bunad shirt, made to measure", ProductKind.Product, 2400m, OrderType.NewGarment);
    public static readonly Product BunadApron = New("a1000000-0000-0000-0000-000000000007", "Bunad apron", ProductKind.Product, 1800m, OrderType.NewGarment);
    public static readonly Product SilverButton = New("a1000000-0000-0000-0000-000000000008", "Silver button", ProductKind.Product, 120m, OrderType.NewGarment, OrderType.Repair);

    // Work by the hour: the price is per hour. No order types, so they are not picked when an order is created,
    // only on the timer in the workshop (OrderService.Timers.cs).
    public static readonly Product TailoringByTheHour = New("a1000000-0000-0000-0000-000000000009", "Tailoring work, per hour", ProductKind.Hourly, 800m);
    public static readonly Product EmbroideryByTheHour = New("a1000000-0000-0000-0000-000000000010", "Embroidery, per hour", ProductKind.Hourly, 950m);

    // Every product, in the order of the table in §4.
    public static IReadOnlyList<Product> All =>
        [ShortenTrousers, TakeInTheWaist, ReplaceZipper, CleaningAndPressing, SewOnSilverButtons, BunadShirt, BunadApron, SilverButton,
            TailoringByTheHour, EmbroideryByTheHour];

    private static Product New(string id, string name, ProductKind kind, decimal price, params OrderType[] orderTypes) => new()
    {
        Id = Guid.Parse(id),
        Name = name,
        Kind = kind,
        Price = price,
        OrderTypes = orderTypes.ToList()
    };
}
