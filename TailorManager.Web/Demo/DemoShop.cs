using TailorManager.Core;
using TailorManager.Core.Repository;
using TailorManager.Web.Api;

namespace TailorManager.Web.Demo;

// The shop the live demo runs on: the services from Core with the in-memory repositories, in this browser tab.
// The demo clients call it like the controllers call the services in the API.
public class DemoShop
{
    // The account number on the demo invoices (Invoice:AccountNumber in the API).
    public const string AccountNumber = "1234.56.78903";

    public FakeUserRepository Users { get; } = new();
    public CustomerService Customers { get; }
    public OrderService Orders { get; }
    public ProductService Products { get; }
    public NotificationService Notifications { get; }

    // The time the services write in the history. DemoData moves it back while it fills the shop.
    public DemoClock Clock { get; } = new();

    public DemoShop()
    {
        var customers = new FakeCustomerRepository();
        var orders = new FakeOrderRepository();
        var products = new FakeProductRepository();
        var notifications = new FakeNotificationRepository();
        Customers = new CustomerService(customers);
        Orders = new OrderService(orders, customers, products, notifications, Clock);
        Products = new ProductService(products);
        Notifications = new NotificationService(notifications);
    }

    // The logged-in employee. DemoAuthClient puts the username in the token, like the name in the API's token.
    public User Employee(TokenStore tokens) => Users.GetByUsername(tokens.Token!)!;
}
