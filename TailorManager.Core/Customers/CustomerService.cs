using TailorManager.Core.Repository;

namespace TailorManager.Core;

// The rules for customers (§4): add, find and get.
public class CustomerService
{
    private readonly ICustomerRepository _repository;

    public CustomerService(ICustomerRepository repository) => _repository = repository;

    // A customer needs all four details (§6).
    public Customer AddCustomer(string name, string phone, string email, string address)
    {
        Require(name, "name");
        Require(phone, "phone");
        Require(email, "email");
        Require(address, "address");
        var customer = new Customer { Id = Guid.NewGuid(), Name = name, Phone = phone, Email = email, Address = address };
        _repository.Add(customer);
        return customer;
    }

    // The search runs in the repository, so with EF it runs in the database (§5, Find customers).
    // Without a search term, the list has every customer (GET /customers).
    public List<Customer> FindCustomers(string? searchTerm) =>
        string.IsNullOrWhiteSpace(searchTerm) ? _repository.GetAll() : _repository.Find(searchTerm).ToList();

    // The customer's details corrected (§5, Correct a customer's details): the right to rectification (Personvern.md).
    public Customer UpdateCustomer(Guid id, string name, string phone, string email, string address)
    {
        var customer = GetCustomer(id);
        Require(name, "name");
        Require(phone, "phone");
        Require(email, "email");
        Require(address, "address");
        customer.Name = name;
        customer.Phone = phone;
        customer.Email = email;
        customer.Address = address;
        _repository.Update(customer);
        return customer;
    }

    public Customer GetCustomer(Guid id) =>
        _repository.GetById(id) ?? throw new CustomerNotFoundException(id);

    // The message names the field, so the website can show which one is missing.
    private static void Require(string value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"The {field} is required.");
        }
    }
}
