namespace TailorManager.Core;

// The fixed texts in the messages to the customer, in Norwegian (§4). Templates are Later.
public static class MessageTexts
{
    // The subject of every email about the order.
    public static string Subject(Order order) => $"Ordre {order.OrderNumber}";
}
