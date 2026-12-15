using TailorManager.Core;
using TailorManager.Web.Api;

namespace TailorManager.Web.Demo;

// The customers without the API, for the live demo. Each method calls Core like the action in CustomersController does.
public class DemoCustomersClient : ICustomersClient
{
    private readonly DemoShop _shop;
    private readonly TokenStore _tokens;

    public DemoCustomersClient(DemoShop shop, TokenStore tokens)
    {
        _shop = shop;
        _tokens = tokens;
    }

    // The logged-in employee, who the history shows.
    private User Employee => _shop.Employee(_tokens);

    public Task<List<CustomerDto>> FindCustomersAsync(string? searchTerm = null) =>
        DemoApi.Answer<List<CustomerDto>>(() => _shop.Customers.FindCustomers(searchTerm));

    public Task<CustomerDto> AddCustomerAsync(string name, string phone, string email, string address) =>
        DemoApi.Answer<CustomerDto>(() => _shop.Customers.AddCustomer(name, phone, email, address));

    public Task<CustomerDto> GetCustomerAsync(Guid id) =>
        DemoApi.Answer<CustomerDto>(() => _shop.Customers.GetCustomer(id));

    public Task<CustomerDto> UpdateCustomerAsync(Guid id, string name, string phone, string email, string address) =>
        DemoApi.Answer<CustomerDto>(() => _shop.Customers.UpdateCustomer(id, name, phone, email, address));

    public Task<string> ExportCustomerAsync(Guid id) =>
        DemoApi.AnswerText(() => _shop.Orders.ExportCustomer(id));

    public Task<CustomerDto> AnonymizeCustomerAsync(Guid id) =>
        DemoApi.Answer<CustomerDto>(() => _shop.Orders.AnonymizeCustomer(id, Employee));
}
