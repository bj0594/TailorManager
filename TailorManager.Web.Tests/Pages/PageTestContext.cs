using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Orders;
using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The base class for the page and layout tests. It registers every fake client and the TokenStore,
// so a page that uses one more client (like the order page showing the customer) needs no change in the test class.
//   public class OrderDetailsPageTests : PageTestContext
//   _orders.Items.Add(TestDtos.NewOrder());
public abstract class PageTestContext : BunitContext
{
    protected readonly FakeCustomersClient _customers = new();
    protected readonly FakeOrdersClient _orders = new();
    protected readonly FakeAuthClient _auth = new();
    protected readonly FakeProductsClient _products = new();
    protected readonly FakeNotificationsClient _notifications = new();
    protected readonly FakeAdminClient _admin = new();
    protected readonly TokenStore _tokens = new();
    protected readonly OrderChanges _orderChanges = new();

    protected PageTestContext()
    {
        Services.AddSingleton<ICustomersClient>(_customers);
        Services.AddSingleton<IOrdersClient>(_orders);
        Services.AddSingleton<IAuthClient>(_auth);
        Services.AddSingleton<IProductsClient>(_products);
        Services.AddSingleton<INotificationsClient>(_notifications);
        Services.AddSingleton<IAdminClient>(_admin);
        Services.AddSingleton(_tokens);
        Services.AddSingleton(new DemoMode(false));
        Services.AddSingleton(new TestSignature(false));
        Services.AddSingleton(_orderChanges);
    }

    // The website under /TailorManager/, as on GitHub Pages (BasePathNavigationManager). Call it before Render.
    protected BasePathNavigationManager UseBasePath()
    {
        var navigation = new BasePathNavigationManager();
        Services.AddSingleton<NavigationManager>(navigation);
        return navigation;
    }
}
