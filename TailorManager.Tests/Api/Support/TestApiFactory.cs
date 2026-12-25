using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// Starts the API in memory with the fake repositories, so the API tests need no database.
// Every test class creates its own, so each test starts with empty repositories.
// The provider settings are cleared, so a test never sends a real SMS or email, even with user secrets on the machine,
// and the BackgroundService does not send the queued messages (the tests call MessageService themselves).
// The registration is open, so AuthHelper can register Kari and Ola without a token (WithClosedRegistration closes it).
// The webhooks get the made-up keys in ProviderSettings, so the tests can sign what they post (ApiTestData.Webhooks.cs).
// The tests log in many times from the same address, so the limit on /auth/login is high (WithLoginLimit sets a low one).
public class TestApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Twilio:AccountSid"] = "",
            ["Twilio:AuthToken"] = ProviderSettings.Twilio.AuthToken,
            ["Mailgun:ApiKey"] = "",
            ["Mailgun:SigningKey"] = ProviderSettings.Mailgun.SigningKey,
            ["Webhooks:PublicBaseUrl"] = "",
            ["Messaging:DispatchIntervalSeconds"] = "0",
            ["Auth:OpenRegistration"] = "true",
            ["Auth:LoginPermitLimit"] = "1000",
            ["Invoice:AccountNumber"] = Examples.InvoiceAccountNumber
        }));
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ICustomerRepository, FakeCustomerRepository>();
            services.AddSingleton<IOrderRepository, FakeOrderRepository>();
            services.AddSingleton<IUserRepository, FakeUserRepository>();
            services.AddSingleton<IProductRepository, FakeProductRepository>();
            services.AddSingleton<INotificationRepository, FakeNotificationRepository>();
        });
    }
}
