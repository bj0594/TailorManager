namespace TailorManager.Web.Components.Orders;

// One icon and one name in words per status, the same in the menu, the lists and the order page.
public static class StatusIcons
{
    public static string For(string status) => status switch
    {
        "Submitted" => "📥",
        "InProgress" => "✂️",
        "WaitingForCustomer" => "💬",
        "WaitingForFitting" => "📏",
        "ReadyForPickup" => "🛍️",
        "Delivered" => "✅",
        "Cancelled" => "❌",
        _ => "•"
    };

    // The status in words, for the pages. The API's name ("WaitingForCustomer") stays in the addresses and the code.
    public static string Label(string status) => status switch
    {
        "InProgress" => "In progress",
        "WaitingForCustomer" => "Waiting for customer",
        "WaitingForFitting" => "Waiting for fitting",
        "ReadyForPickup" => "Ready for pickup",
        _ => status
    };

    // The order type in words, for the pages ("NewGarment" is "New garment").
    public static string TypeLabel(string type) => type switch
    {
        "NewGarment" => "New garment",
        _ => type
    };
}
