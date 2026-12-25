using TailorManager.Api.Auth;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Api;

// Example data for a demo (milestone 3): three employees (the admin since milestone 4), and customers with orders in different statuses, so the
// website has something to show right after docker compose up. It runs when Demo:SeedData is true, and only when
// there are no employees yet, so it never touches a shop's real data. Turn it off outside a demo.
public static class DemoData
{
    // The password of the demo employees kari@tailor.no (FrontDesk), ola@tailor.no (Workshop) and admin@tailor.no (Admin).
    // It is in the README.
    public const string Password = "Demo-1234";

    // A tiny picture for the demo signature. The website draws real ones.
    private const string SignaturePng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==";

    public static void Seed(IServiceProvider services, string? accountNumber)
    {
        var users = services.GetRequiredService<IUserRepository>();
        if (users.HasAny())
        {
            return;
        }
        var auth = services.GetRequiredService<AuthService>();
        var kari = auth.Register("kari@tailor.no", Password, "Kari", "Nordmann", Roles.FrontDesk);
        var ola = auth.Register("ola@tailor.no", Password, "Ola", "Hansen", Roles.Workshop);
        auth.Register("admin@tailor.no", Password, "Anne", "Berg", Roles.Admin);
        var customers = services.GetRequiredService<CustomerService>();
        var orders = services.GetRequiredService<OrderService>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // A new bunad: signed, measured, a deposit invoice, and in the workshop.
        var anna = customers.AddCustomer("Anna Hansen", "98765432", "anna@example.com", "Storgata 1, 0155 Oslo");
        var bunad = orders.AddOrder(anna.Id, OrderType.NewGarment, "Østlandsk bunad, rød, med skjorte",
            [new NewOrderLine(ProductCatalog.BunadShirt.Id, null, 1, null), new NewOrderLine(null, "Bunad, sydd etter mål", 1, 18000m)],
            null, today.AddDays(42), kari);
        orders.RecordSignature(bunad.Id, anna.Name, SignaturePng, null, kari);
        orders.RecordMeasurement(bunad.Id, "Brystvidde", 92m, kari);
        orders.RecordMeasurement(bunad.Id, "Livvidde", 76m, kari);
        orders.RecordMeasurement(bunad.Id, "Hoftevidde", 98m, kari);
        orders.SendInvoice(bunad.Id, "Forskudd stoff", 5000m, today.AddDays(14), string.IsNullOrWhiteSpace(accountNumber) ? "1234.56.78903" : accountNumber, kari);
        orders.StartOrder(bunad.Id, ola);

        // A repair that is ready for pickup, for a customer with only a phone number.
        var per = customers.AddCustomer("Per Olsen", "41234567", "", "");
        var repair = orders.AddOrder(per.Id, OrderType.Repair, "Sy i sølvknapper på vesten",
            [new NewOrderLine(ProductCatalog.SewOnSilverButtons.Id, null, 1, null)], null, null, kari);
        orders.RecordSignature(repair.Id, per.Name, SignaturePng, null, kari);
        orders.StartOrder(repair.Id, ola);
        orders.MarkReadyForPickup(repair.Id, ola);

        // A new repair at the counter, waiting for the workshop.
        var ingrid = customers.AddCustomer("Ingrid Berg", "92345678", "ingrid@example.com", "Kirkeveien 5, 0368 Oslo");
        var hem = orders.AddOrder(ingrid.Id, OrderType.Repair, "Legg opp skjørtet 3 cm",
            [new NewOrderLine(null, "Legge opp bunadskjørt", 1, 650m)], null, today.AddDays(7), kari);
        orders.RecordSignature(hem.Id, ingrid.Name, SignaturePng, null, kari);
    }
}
