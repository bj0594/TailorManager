using TailorManager.Core.Repository;

namespace TailorManager.Core;

// The rules for customers (§4): add, find, get and correct. The export and the anonymization need the orders too,
// so they are in OrderService.Privacy.cs.
public class CustomerService
{
    private readonly ICustomerRepository _repository;

    public CustomerService(ICustomerRepository repository) => _repository = repository;

    // A customer needs a name and a phone number. The email and the address are optional (§6, milestone 3).
    public Customer AddCustomer(string name, string phone, string email, string address)
    {
        RequireDetails(name, phone);
        var customer = new Customer { Id = Guid.NewGuid(), Name = name, Phone = phone, Email = email ?? "", Address = address ?? "" };
        _repository.Add(customer);
        return customer;
    }

    // The search runs in the repository, so with EF it runs in the database (§5, Find customers).
    // Without a search term, the list has every customer (GET /customers).
    public List<Customer> FindCustomers(string? searchTerm) =>
        string.IsNullOrWhiteSpace(searchTerm) ? _repository.GetAll() : _repository.Find(searchTerm).ToList();

    // The customer's details corrected (§5, Correct a customer's details): the right to rectification (Privacy.md).
    public Customer UpdateCustomer(Guid id, string name, string phone, string email, string address)
    {
        var customer = GetCustomer(id);
        RequireDetails(name, phone);
        customer.Name = name;
        customer.Phone = phone;
        customer.Email = email;
        customer.Address = address;
        _repository.Update(customer);
        return customer;
    }

    public Customer GetCustomer(Guid id) =>
        _repository.GetById(id) ?? throw new CustomerNotFoundException(id);

    // The same rules for a new and a corrected customer: a name, and a phone number for the SMS (§6).
    // The email and the address are optional (milestone 3): the shop only stores what it needs (GDPR).
    private static void RequireDetails(string name, string phone)
    {
        Require(name, "name");
        Require(phone, "phone");

        // A number the SMS can reach: at least 8 digits, and no letters (spaces, +, - and brackets are fine).
        if (phone.Any(char.IsLetter) || PhoneNumber.Digits(phone).Length < 8)
        {
            throw new ArgumentException("The phone number is not valid.");
        }
    }

    // The message names the field, so the website can show which one is missing.
    private static void Require(string value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"The {field} is required.");
        }
    }
}
