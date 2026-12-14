using TailorManager.Core;
using TailorManager.Web.Api;
using TailorManager.Web.Demo;
using Roles = TailorManager.Web.Api.Roles;

namespace TailorManager.Web.Tests;

// The base class for the tests of the demo clients: a new DemoShop for every test, with Kari (FrontDesk) and Ola (Workshop),
// and helpers that set up a customer and an order through Core, the way the shop would have them.
public abstract class DemoTestBase
{
    // A tiny PNG, like the one in the API's demo data. The website draws real signatures.
    protected const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==";

    protected readonly DemoShop _shop = new();
    protected readonly TokenStore _tokens = new();
    protected readonly User _kari = new() { Id = Guid.NewGuid(), Username = "kari@tailor.no", FirstName = "Kari", LastName = "Nordmann", Role = Roles.FrontDesk };
    protected readonly User _ola = new() { Id = Guid.NewGuid(), Username = "ola@tailor.no", FirstName = "Ola", LastName = "Hansen", Role = Roles.Workshop };

    protected DemoTestBase()
    {
        _shop.Users.Add(_kari);
        _shop.Users.Add(_ola);
    }

    protected static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    // Logs in like DemoAuthClient does: the token is the username.
    protected void LogIn(User employee)
    {
        _tokens.Token = employee.Username;
        _tokens.Role = employee.Role;
    }

    protected Customer AddCustomer() =>
        _shop.Customers.AddCustomer("Anna Hansen", "98765432", "anna@example.com", "Storgata 1, 0155 Oslo");

    // A repair with one manual line, created by Kari.
    protected Order AddOrder(decimal price = 650m, Customer? customer = null) =>
        _shop.Orders.AddOrder((customer ?? AddCustomer()).Id, OrderType.Repair, "Shorten the skirt 3 cm",
            [new NewOrderLine(null, "Shorten the skirt", 1, price)], null, null, _kari);

    // The order in the workshop, started by Ola.
    protected Order AddStartedOrder(decimal price = 650m)
    {
        var order = AddOrder(price);
        return _shop.Orders.StartOrder(order.Id, _ola);
    }

    protected Order Reload(Order order) => _shop.Orders.GetOrder(order.Id);
}
