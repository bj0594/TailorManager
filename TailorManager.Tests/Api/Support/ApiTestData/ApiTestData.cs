using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// What the API tests repeat: the request bodies with the example values from §4, logging in, and making a customer.
// Making an order, and the order actions, are in ApiTestData.Orders.cs. The answers are records in ApiResponses.cs.
//   var client = await _factory.LogInAsFrontDeskAsync();
//   var order = await client.CreateOrderAsync();
public static partial class ApiTestData
{
    // POST /auth/register (and /auth/login, which reads the username and the password from the same object).
    public static object RegisterRequest(string username = "owner", string role = Roles.FrontDesk, string firstName = Examples.EmployeeFirstName, string lastName = Examples.EmployeeLastName) =>
        new { username, password = Examples.Password, firstName, lastName, role };

    // POST /customers
    public static object NewCustomerRequest(string name = Examples.CustomerName) =>
        new { name, phone = Examples.CustomerPhone, email = Examples.CustomerEmail, address = Examples.CustomerAddress };

    // POST /orders/{orderId}/payments
    public static object NewPaymentRequest(decimal amount = Examples.PaymentAmount) =>
        new { amount, transactionReference = Examples.TransactionReference };

    // POST /orders, with one manual line for the agreed price.
    public static object NewOrderRequest(Guid customerId, string workDescription = Examples.WorkDescription, decimal agreedPrice = Examples.AgreedPrice, Guid? relatedOrderId = null) =>
        new { customerId, type = "NewGarment", workDescription, lines = new[] { new { productId = (Guid?)null, description = workDescription, quantity = 1, unitPrice = agreedPrice } }, relatedOrderId };

    // Kari Nordmann at the front desk: she makes customers and orders.
    public static Task<HttpClient> LogInAsFrontDeskAsync(this WebApplicationFactory<Program> factory) =>
        AuthHelper.CreateLoggedInClientAsync(factory, "kari", Roles.FrontDesk);

    // Ola Nordmann in the workshop: he does the work on the orders.
    public static Task<HttpClient> LogInAsWorkshopAsync(this WebApplicationFactory<Program> factory) =>
        AuthHelper.CreateLoggedInClientAsync(factory, "ola", Roles.Workshop, "Ola", "Nordmann");

    // Anne Berg, the owner: the admin pages, and everything Kari and Ola can do.
    public static Task<HttpClient> LogInAsAdminAsync(this WebApplicationFactory<Program> factory) =>
        AuthHelper.CreateLoggedInClientAsync(factory, "anne", Roles.Admin, "Anne", "Berg");

    // The API with the storage down: the customer and order repositories throw (TestData/BrokenRepositories.cs).
    // Logging in still works, because the users are kept apart.
    public static WebApplicationFactory<Program> WithBrokenStorage(this WebApplicationFactory<Program> factory) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ICustomerRepository, BrokenCustomerRepository>();
            services.AddSingleton<IOrderRepository, BrokenOrderRepository>();
        }));

    // The API as it runs outside the tests: a new employee needs a logged-in employee, except the very first one (§6, milestone 3).
    // TestApiFactory opens the registration, so the other tests can register Kari and Ola without a token.
    // The API with a low limit on /auth/login: the number of tries from one address per minute.
    public static WebApplicationFactory<Program> WithLoginLimit(this WebApplicationFactory<Program> factory, int permitLimit) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration(config =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["Auth:LoginPermitLimit"] = permitLimit.ToString() })));

    public static WebApplicationFactory<Program> WithClosedRegistration(this WebApplicationFactory<Program> factory) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration(config =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["Auth:OpenRegistration"] = "false" })));

    // Kari or Ola, by the role a test needs.
    public static Task<HttpClient> LogInAsAsync(this WebApplicationFactory<Program> factory, string role) =>
        role == Roles.FrontDesk ? factory.LogInAsFrontDeskAsync() : factory.LogInAsWorkshopAsync();

    // POST /customers, and the customer from the answer. The client must be logged in as FrontDesk.
    public static async Task<CustomerResponse> CreateCustomerAsync(this HttpClient client, string name = Examples.CustomerName)
    {
        var response = await client.PostAsJsonAsync("/customers", NewCustomerRequest(name));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CustomerResponse>())!;
    }

    // POST /orders, and the whole answer, for the tests that check the status code.
    public static Task<HttpResponseMessage> PostOrderAsync(this HttpClient client, Guid customerId, string workDescription = Examples.WorkDescription, decimal agreedPrice = Examples.AgreedPrice, Guid? relatedOrderId = null) =>
        client.PostAsJsonAsync("/orders", NewOrderRequest(customerId, workDescription, agreedPrice, relatedOrderId));
}
