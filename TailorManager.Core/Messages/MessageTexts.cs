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

    // WaitingForFitting: the date and time of the fitting, in Norwegian time.
    public static string Fitting(Customer customer, Order order, FittingAppointment fitting)
    {
        var local = TimeZoneInfo.ConvertTime(fitting.ScheduledAt, Norway);
        var date = local.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture);
        var time = local.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        return $"Hei {customer.Name}! Du har prøving for ordre {order.OrderNumber} {date} kl. {time}.";
    }

    // ReadyForPickup: what is left to pay.
    public static string ReadyForPickup(Customer customer, Order order) =>
        $"Hei {customer.Name}! Ordre {order.OrderNumber} er klar til henting. Å betale: {Kroner(order.OutstandingBalance)} kr.";

    // The times are stored in UTC (§4), and the customer reads them in Norwegian time, with summer time.
    // Europe/Oslo works on Windows, macOS and Linux (.NET 6 and later). The container needs tzdata (the .NET images have it).
    private static readonly TimeZoneInfo Norway = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    // An amount like 150 or 150,50, the same on every machine (no culture settings).
    private static string Kroner(decimal amount) => amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
}
