using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TailorManager.Web.Api;
using TailorManager.Web.Components;
using TailorManager.Web.Components.Orders;
using TailorManager.Web.Demo;

// The website runs in the browser (Blazor WebAssembly). wwwroot/index.html loads it, and Routes shows the pages in <div id="app">.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// One TokenStore for the website, which runs in one browser tab. The auth client logs in and fills it.
builder.Services.AddScoped<TokenStore>();

// The order page tells the menu when an order changed, so the numbers in the Workshop menu follow (OrderChanges).
builder.Services.AddScoped<OrderChanges>();

// Demo is true only in the live demo on GitHub Pages: pages.yml writes it to wwwroot/appsettings.json.
var demo = bool.TryParse(builder.Configuration["Demo"], out var isOn) && isOn;
builder.Services.AddSingleton(new DemoMode(demo));

// The "Use a test signature" button in the new order window: in the live demo, and when appsettings.json has
// "TestSignature": true. The repository has it on, for the demo data. A real shop sets it to false.
var testSignature = bool.TryParse(builder.Configuration["TestSignature"], out var testOn) && testOn;
builder.Services.AddSingleton(new TestSignature(demo || testSignature));

if (demo)
{
    // No API: the pages get the demo clients, which call the services in Core with the shop in memory.
    // DemoData fills it each time the page loads, so a reload starts the demo over.
    var shop = new DemoShop();
    DemoData.Fill(shop);
    builder.Services.AddSingleton(shop);
    builder.Services.AddScoped<ICustomersClient, DemoCustomersClient>();
    builder.Services.AddScoped<IOrdersClient, DemoOrdersClient>();
    builder.Services.AddScoped<IProductsClient, DemoProductsClient>();
    builder.Services.AddScoped<INotificationsClient, DemoNotificationsClient>();
    builder.Services.AddScoped<IAuthClient, DemoAuthClient>();
    builder.Services.AddScoped<IAdminClient, DemoAdminClient>();
}
else
{
    // The clients call the API at ApiBaseUrl in wwwroot/appsettings.json. The browser calls it directly, so the API allows
    // the website's address (Cors:Origins). The pages only know the interfaces.
    // Transient: each page gets new clients, which read the token when they are created (UseToken).
    var apiBaseUrl = new Uri(builder.Configuration["ApiBaseUrl"]!);
    builder.Services.AddTransient(_ => new HttpClient { BaseAddress = apiBaseUrl });
    builder.Services.AddTransient<ICustomersClient, CustomersClient>();
    builder.Services.AddTransient<IOrdersClient, OrdersClient>();
    builder.Services.AddTransient<IProductsClient, ProductsClient>();
    builder.Services.AddTransient<INotificationsClient, NotificationsClient>();
    builder.Services.AddTransient<IAuthClient, AuthClient>();
    builder.Services.AddTransient<IAdminClient, AdminClient>();
}

await builder.Build().RunAsync();
