namespace TailorManager.Core.Repository;

// Keeps the customers in memory, for the tests.
public class FakeCustomerRepository : ICustomerRepository
{
    private readonly List<Customer> _customers = [];

    public void Add(Customer customer) => _customers.Add(customer);

    public List<Customer> GetAll() => _customers.ToList();

    public IReadOnlyList<Customer> Find(string searchTerm) =>
        _customers.Where(c => c.Name == searchTerm || c.Phone == searchTerm || c.Email == searchTerm).ToList();

    public Customer? GetById(Guid id) => _customers.FirstOrDefault(c => c.Id == id);

    public IReadOnlyList<Customer> FindByPhone(string phone) =>
        _customers.Where(c => PhoneNumber.Digits(c.Phone) == PhoneNumber.Digits(phone)).ToList();

    // The objects in the list are the ones the services change, so there is nothing to save.
    public void Update(Customer customer)
    {
    }
}
