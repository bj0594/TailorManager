using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Answers like the API, without HTTP, in the same order as ICustomersClient. The tests fill Items with what the page should get.
public class FakeCustomersClient : ICustomersClient
{
    public List<CustomerDto> Items { get; } = [];

    // Set LoadFail to make the search throw, like an API that does not answer.
    public Exception? LoadFail { get; set; }

    // Set Fail to make adding or correcting a customer throw, like the API answering with an error.
    public Exception? Fail { get; set; }

    public Task<List<CustomerDto>> FindCustomersAsync(string? searchTerm = null) =>
        LoadFail is not null
            ? Task.FromException<List<CustomerDto>>(LoadFail)
            : Task.FromResult(Items
                .Where(c => searchTerm is null || c.Name == searchTerm || c.Phone == searchTerm || c.Email == searchTerm)
                .ToList());

    public Task<CustomerDto> AddCustomerAsync(string name, string phone, string email, string address)
    {
        if (Fail is not null)
        {
            return Task.FromException<CustomerDto>(Fail);
        }
        var customer = new CustomerDto(Guid.NewGuid(), name, phone, email, address);
        Items.Add(customer);
        return Task.FromResult(customer);
    }

    public Task<CustomerDto> GetCustomerAsync(Guid id) => Task.FromResult(Items.Single(i => i.Id == id));

    public List<Guid> Anonymized { get; } = [];

    // The export is the customer as JSON, enough for the tests.
    public Task<string> ExportCustomerAsync(Guid id) => Task.FromResult(TestDtos.ToJson(new { customer = Items.Single(i => i.Id == id) }));

    // The anonymous customer replaces the old one, like the API. Fail makes it throw, like 409 for an order that is not delivered.
    public Task<CustomerDto> AnonymizeCustomerAsync(Guid id)
    {
        if (Fail is not null)
        {
            return Task.FromException<CustomerDto>(Fail);
        }
        Anonymized.Add(id);
        var customer = new CustomerDto(id, "Anonymized customer", "", "", "");
        Items[Items.FindIndex(i => i.Id == id)] = customer;
        return Task.FromResult(customer);
    }

    // The corrected customer replaces the old one in Items, like the API saves it.
    public Task<CustomerDto> UpdateCustomerAsync(Guid id, string name, string phone, string email, string address)
    {
        if (Fail is not null)
        {
            return Task.FromException<CustomerDto>(Fail);
        }
        var customer = new CustomerDto(id, name, phone, email, address);
        Items[Items.FindIndex(i => i.Id == id)] = customer;
        return Task.FromResult(customer);
    }
}
