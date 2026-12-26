using TailorManager.Core;
using Roles = TailorManager.Web.Api.Roles;

namespace TailorManager.Web.Demo;

// The shop the live demo starts with: the same as the API's demo data (TailorManager.Api/Demo/DemoData.cs).
// Program.cs fills it each time the page loads, so a reload starts the demo over.
public static class DemoData
{
    public const string FrontDeskEmail = "kari@tailor.no";
    public const string WorkshopEmail = "ola@tailor.no";
    public const string AdminEmail = "admin@tailor.no";
    public const string Password = "Demo-1234";

    // A tiny picture for the demo signatures. The website draws real ones.
    private const string SignaturePng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==";

    public static void Fill(DemoShop shop)
    {
        var kari = AddEmployee(shop, FrontDeskEmail, "Kari", "Nordmann", Roles.FrontDesk);
        var ola = AddEmployee(shop, WorkshopEmail, "Ola", "Hansen", Roles.Workshop);
        AddEmployee(shop, AdminEmail, "Anne", "Berg", Roles.Admin);
        var customers = shop.Customers;
        var orders = shop.Orders;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // A new bunad: signed, measured, a deposit invoice, and in the workshop since two hours ago.
        shop.Clock.Offset = TimeSpan.FromHours(-2);
        var anna = customers.AddCustomer("Anna Hansen", "98765432", "anna@example.com", "Storgata 1, 0155 Oslo");
        var bunad = orders.AddOrder(anna.Id, OrderType.NewGarment, "Østlandsk bunad, rød, med skjorte",
            [new NewOrderLine(ProductCatalog.BunadShirt.Id, null, 1, null), new NewOrderLine(null, "Bunad, sydd etter mål", 1, 18000m)],
            null, today.AddDays(42), kari);
        orders.RecordSignature(bunad.Id, anna.Name, SignaturePng, null, kari);
        orders.RecordMeasurement(bunad.Id, "Brystvidde", 92m, kari);
        orders.RecordMeasurement(bunad.Id, "Livvidde", 76m, kari);
        orders.RecordMeasurement(bunad.Id, "Hoftevidde", 98m, kari);
        orders.SendInvoice(bunad.Id, "Forskudd stoff", 5000m, today.AddDays(14), DemoShop.AccountNumber, kari);
        orders.StartOrder(bunad.Id, ola);

        // Ola started the timer for the tailoring 50 minutes ago, so Stop gives three quarters (milestone 4).
        shop.Clock.Offset = TimeSpan.FromMinutes(-50);
        orders.StartTimer(bunad.Id, ProductCatalog.TailoringByTheHour.Id, ola);
        shop.Clock.Offset = TimeSpan.Zero;

        // A repair that is ready for pickup, for a customer with only a phone number. Started at half past nine three days
        // ago, and ready 3 hours and 20 minutes later, so the tracking page has a real time (the clock is moved while it happens).
        var per = customers.AddCustomer("Per Olsen", "41234567", "", "");
        shop.Clock.MoveTo(DaysAgoAt(3, 9, 30));
        var repair = orders.AddOrder(per.Id, OrderType.Repair, "Sy i sølvknapper på vesten",
            [new NewOrderLine(ProductCatalog.SewOnSilverButtons.Id, null, 1, null)], null, null, kari);
        orders.RecordSignature(repair.Id, per.Name, SignaturePng, null, kari);
        orders.StartOrder(repair.Id, ola);
        shop.Clock.Offset += TimeSpan.FromMinutes(200);
        orders.MarkReadyForPickup(repair.Id, ola);
        shop.Clock.Offset = TimeSpan.Zero;

        // A new repair at the counter, waiting for the workshop.
        var ingrid = customers.AddCustomer("Ingrid Berg", "92345678", "ingrid@example.com", "Kirkeveien 5, 0368 Oslo");
        var hem = orders.AddOrder(ingrid.Id, OrderType.Repair, "Legg opp skjørtet 3 cm",
            [new NewOrderLine(null, "Legge opp bunadskjørt", 1, 650m)], null, today.AddDays(7), kari);
        orders.RecordSignature(hem.Id, ingrid.Name, SignaturePng, null, kari);

        // A zipper that was done in 1 hour and 45 minutes last week, from a quarter past ten, paid and delivered.
        var lars = customers.AddCustomer("Lars Moen", "47654321", "", "");
        shop.Clock.MoveTo(DaysAgoAt(6, 10, 15));
        var zipper = orders.AddOrder(lars.Id, OrderType.Repair, "Ny glidelås i jakken",
            [new NewOrderLine(ProductCatalog.ReplaceZipper.Id, null, 1, null)], null, null, kari);
        orders.RecordSignature(zipper.Id, lars.Name, SignaturePng, null, kari);
        orders.StartOrder(zipper.Id, ola);
        shop.Clock.Offset += TimeSpan.FromMinutes(105);
        orders.MarkReadyForPickup(zipper.Id, ola);
        orders.RegisterPayment(zipper.Id, ProductCatalog.ReplaceZipper.Price, "DEMO-1001", kari);
        shop.Clock.Offset = TimeSpan.Zero;

        // A dress for Ingrid, started yesterday, with a fitting at two today, so the front desk has a fitting today.
        shop.Clock.MoveTo(DaysAgoAt(1, 13, 0));
        var dress = orders.AddOrder(ingrid.Id, OrderType.Repair, "Ta inn kjolen i livet",
            [new NewOrderLine(null, "Ta inn kjole", 1, 900m)], null, today.AddDays(5), kari);
        orders.RecordSignature(dress.Id, ingrid.Name, SignaturePng, null, kari);
        orders.StartOrder(dress.Id, ola);
        orders.ScheduleFitting(dress.Id, DaysAgoAt(0, 14, 0), ola);
        shop.Clock.Offset = TimeSpan.Zero;
    }

    // A time on a day this many days ago (0 is today), here (the browser's time zone), so the history is in the working day.
    private static DateTimeOffset DaysAgoAt(int days, int hour, int minute) =>
        new(DateTime.Today.AddDays(-days).AddHours(hour).AddMinutes(minute));

    private static User AddEmployee(DemoShop shop, string email, string firstName, string lastName, string role)
    {
        var user = new User { Id = Guid.NewGuid(), Username = email, PasswordHash = DemoAuthClient.Hash(Password), FirstName = firstName, LastName = lastName, Role = role };
        shop.Users.Add(user);
        return user;
    }
}
