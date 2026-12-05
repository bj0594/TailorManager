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

    // The order confirmation the customer signs on the tablet (§5, The customer signs the order confirmation).
    // It is stored with the signature, so it shows what the customer agreed to even if the order changes later.
    // One line per part, like a receipt.
    public static string OrderConfirmation(Customer customer, Order order, decimal? inspectionFee)
    {
        var lines = new List<string>
        {
            $"Ordrebekreftelse, ordre {order.OrderNumber}",
            $"Kunde: {customer.Name}, {customer.Phone}, {customer.Email}",
            $"Arbeid: {order.WorkDescription}"
        };
        lines.AddRange(order.Lines.Select(line => $"{line.Quantity} × {line.Description}: {Kroner(line.LineTotal)} kr"));
        lines.Add(order.IsCovered ? "Reklamasjon: dekkes av butikken (0 kr)." : $"Avtalt pris: {Kroner(order.CurrentAgreedPrice)} kr");
        lines.Add(order.DueDate is { } due ? $"Ferdig: {due.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture)}" : "Ferdig: ingen dato avtalt");
        if (inspectionFee is > 0)
        {
            lines.Add($"Undersøkelsesgebyr: {Kroner(inspectionFee.Value)} kr, hvis arbeidet ikke blir utført.");
        }
        lines.Add("Endringer i arbeidet eller prisen avtales skriftlig før de gjøres.");
        lines.Add(PrivacyNotice);
        return string.Join("\n", lines);
    }

    // The invoice email (milestone 3): what it is for, the amount, the due date, and the account to pay to.
    // The invoice number is the payment's message (KID is Later), so the shop can match the payment to the invoice.
    public static string Invoice(Customer customer, Order order, Invoice invoice, string accountNumber) =>
        string.Join("\n",
            $"Hei {customer.Name}! Her er faktura {invoice.InvoiceNumber} for ordre {order.OrderNumber}.",
            $"{invoice.Description}: {Kroner(invoice.Amount)} kr",
            $"Å betale: {Kroner(invoice.Amount)} kr innen {invoice.DueDate.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture)} til konto {accountNumber}.",
            $"Skriv {invoice.InvoiceNumber} som melding med betalingen.");

    // The subject of the invoice email.
    public static string InvoiceSubject(Invoice invoice) => $"Faktura {invoice.InvoiceNumber}";

    // What the customer is told about personal data when signing (Documentation/Personvern.md).
    public const string PrivacyNotice =
        "Personvern: Vi lagrer navn, kontaktopplysninger, mål og signatur for å utføre og dokumentere ordren, og sender deg SMS og e-post om den. " +
        "Opplysningene deles bare med leverandørene som sender meldingene. Du kan be om innsyn, retting og sletting. " +
        "Beløp, fakturaer og betalinger oppbevares så lenge bokføringsloven krever.";

    // The times are stored in UTC (§4), and the customer reads them in Norwegian time, with summer time.
    // Europe/Oslo works on Windows, macOS and Linux (.NET 6 and later). The container needs tzdata (the .NET images have it).
    private static readonly TimeZoneInfo Norway = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    // An amount like 150 or 150,50, the same on every machine (no culture settings).
    private static string Kroner(decimal amount) => amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
}
