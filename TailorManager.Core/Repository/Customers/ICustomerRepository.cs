namespace TailorManager.Core.Repository;

// Where the customers are kept: FakeCustomerRepository in memory for the tests, EfCustomerRepository in PostgreSQL.
// CustomerRepositoryContractTests runs the same tests against both.
public interface ICustomerRepository
{
    void Add(Customer customer);
    List<Customer> GetAll();

    // The customers whose name, phone or email is the search term.
    IReadOnlyList<Customer> Find(string searchTerm);

    Customer? GetById(Guid id);

    // The customers with the phone number, compared by its digits without +47 and spaces (PhoneNumber.Digits).
    IReadOnlyList<Customer> FindByPhone(string phone);
    void Update(Customer customer);
}
