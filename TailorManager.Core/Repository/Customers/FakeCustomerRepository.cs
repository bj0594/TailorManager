namespace TailorManager.Core.Repository;

// Keeps the customers in memory, for the tests.
public class FakeCustomerRepository : ICustomerRepository
{
    private readonly List<Customer> _customers = [];

    public void Add(Customer customer) => _customers.Add(customer);

    public List<Customer> GetAll() => _customers.ToList();

    // A part of the name, or the whole phone number or email, without caring about capital letters.
    public IReadOnlyList<Customer> Find(string searchTerm) =>
        _customers.Where(c => c.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                              || c.Phone == searchTerm
                              || string.Equals(c.Email, searchTerm, StringComparison.OrdinalIgnoreCase)).ToList();

    public Customer? GetById(Guid id) => _customers.FirstOrDefault(c => c.Id == id);

    public IReadOnlyList<Customer> FindByPhone(string phone) =>
        _customers.Where(c => PhoneNumber.Digits(c.Phone) == PhoneNumber.Digits(phone)).ToList();

    // The objects in the list are the ones the services change, so there is nothing to save.
    public void Update(Customer customer)
    {
    }
}
