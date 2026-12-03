namespace TailorManager.Core;

// The fixed texts in the messages to the customer, in Norwegian (§4). Templates are Later.
public static class MessageTexts
{
    // The subject of every email about the order.
    public static string Subject(Order order) => $"Ordre {order.OrderNumber}";

    // WaitingForCustomer: the change, and its price when it has one.
    public static string WaitingForCustomer(Customer customer, Order order, CustomerDecisionRequest request)
    {
        var price = request.ProposedPriceAdjustment is { } amount ? $" ({Kroner(amount)} kr)" : "";
        return $"Hei {customer.Name}! Vi foreslår en endring på ordre {order.OrderNumber}: {request.ProposedWorkChange}{price}. Svar på denne meldingen om det er greit.";
    }

    // An amount like 150 or 150,50, the same on every machine (no culture settings).
    private static string Kroner(decimal amount) => amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
}
