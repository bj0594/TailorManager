namespace TailorManager.Web.Api;

// What the pages can ask the API for. CustomersClient calls the API, and FakeCustomersClient is used in the tests.
public interface ICustomersClient
{
    Task<List<CustomerDto>> FindCustomersAsync(string? searchTerm = null);
    Task<CustomerDto> AddCustomerAsync(string name, string phone, string email, string address);
    Task<CustomerDto> GetCustomerAsync(Guid id);

    // The customer's details corrected (milestone 3). Throws with the API's message when it says no, like a missing field.
    Task<CustomerDto> UpdateCustomerAsync(Guid id, string name, string phone, string email, string address);

    // The customer's rights (milestone 3, Personvern.md): everything stored about the customer as JSON, and the anonymization.
    Task<string> ExportCustomerAsync(Guid id);
    Task<CustomerDto> AnonymizeCustomerAsync(Guid id);
}
