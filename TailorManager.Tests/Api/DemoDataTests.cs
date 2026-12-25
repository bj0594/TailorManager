using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using TailorManager.Api;

namespace TailorManager.Tests;

// The demo data (milestone 3): with Demo:SeedData, the API starts with employees, customers and orders to show.
public class DemoDataTests : ApiTestBase
{
    [Fact]
    public async Task Startup_DemoDataOn_KariLogsInAndSeesTheOrders()
    {
        // Arrange: the API as Docker Compose starts it for a demo
        using var demo = _factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration(config =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["Demo:SeedData"] = "true" })));
        var client = demo.CreateClient();

        // Act
        var login = await client.PostAsJsonAsync("/auth/login", new { username = "kari@tailor.no", password = DemoData.Password });

        // Assert: Kari is there, and so are the orders
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!.Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var orders = await client.GetFromJsonAsync<List<OrderResponse>>("/orders");
        Assert.Equal(3, orders!.Count);
    }

    private record TokenResponse(string Token);

    [Fact]
    public async Task Startup_DemoDataOn_TheAdminLogsIn()
    {
        // Arrange
        using var demo = _factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration(config =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["Demo:SeedData"] = "true" })));

        // Act
        var login = await demo.CreateClient().PostAsJsonAsync("/auth/login", new { username = "admin@tailor.no", password = DemoData.Password });

        // Assert
        login.EnsureSuccessStatusCode();
    }
}
