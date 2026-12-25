namespace TailorManager.Core;

// What a line in the product list is: a thing the customer gets, or work the shop does (§4),
// or work by the hour, where the price is per hour and the timer on the order measures the time.
public enum ProductKind
{
    Product,
    Service,
    Hourly
}
