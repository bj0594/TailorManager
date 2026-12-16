using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Pages.FrontDesk;
using TailorManager.Web.Components.Pages.Workshop;
using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The pages with the demo clients and DemoData, like the live demo on GitHub Pages (Program.cs when Demo is true).
// The page tests use fakes, which take any text. These show that the texts the pages send (like sort: "newest")
// also work in the demo, where Core reads them.
public class DemoPagesTests : BunitContext
{
    private readonly TokenStore _tokens = new();
    private readonly DemoShop _shop = new();

    public DemoPagesTests()
    {
        DemoData.Fill(_shop);
        Services.AddSingleton(_tokens);
        Services.AddSingleton(new DemoMode(true));
        Services.AddSingleton<ICustomersClient>(new DemoCustomersClient(_shop, _tokens));
        Services.AddSingleton<IOrdersClient>(new DemoOrdersClient(_shop, _tokens));
        Services.AddSingleton<IProductsClient>(new DemoProductsClient(_shop));
        Services.AddSingleton<INotificationsClient>(new DemoNotificationsClient(_shop, _tokens));
    }

    // Logs in like the buttons in DemoBanner.
    private async Task LogInAsync(string email) =>
        Assert.True(await new DemoAuthClient(_shop, _tokens).LoginAsync(email, DemoData.Password));

    [Fact]
    public async Task FrontDeskHomePage_Demo_ShowsTheNewOrders()
    {
        // Arrange
        await LogInAsync(DemoData.FrontDeskEmail);

        // Act
        var page = Render<FrontDeskHomePage>();

        // Assert: the lists load (the page asks for sort: "newest"), and DemoData has a new order
        Assert.Empty(page.FindAll(".lists-error"));
        Assert.NotEmpty(page.FindAll(".newest li"));
    }

    [Fact]
    public async Task WorkshopHomePage_Demo_ShowsTheOrders()
    {
        // Arrange
        await LogInAsync(DemoData.WorkshopEmail);

        // Act
        var page = Render<WorkshopHomePage>();

        // Assert: the newest and the most urgent orders (sort: "newest" and sort: "dueDate")
        Assert.NotEmpty(page.FindAll(".newest li"));
        Assert.NotEmpty(page.FindAll(".urgent li"));
    }
}
