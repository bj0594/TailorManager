namespace TailorManager.Web.Components.Orders;

// One icon per status, the same in the menu, the lists and the order page.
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

    public static string Label(string status) => throw new NotImplementedException();
}
