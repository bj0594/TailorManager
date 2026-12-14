using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TailorManager.Web.Api;
using TailorManager.Web.Components;

// The website runs in the browser (Blazor WebAssembly). wwwroot/index.html loads it, and Routes shows the pages in <div id="app">.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// One TokenStore for the website, which runs in one browser tab. The auth client logs in and fills it.
builder.Services.AddScoped<TokenStore>();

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

await builder.Build().RunAsync();
