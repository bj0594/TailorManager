using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Infrastructure;

// The customers in PostgreSQL. CustomerRepositoryContractTests runs against it (EfCustomerRepositoryTests).
public class EfCustomerRepository : ICustomerRepository
{
    private readonly TailorManagerDbContext _db;

    public EfCustomerRepository(TailorManagerDbContext db) => _db = db;

    public void Add(Customer customer)
    {
        _db.Customers.Add(customer);
        _db.SaveChanges();
    }

    public List<Customer> GetAll() => _db.Customers.ToList();

    // The search runs in the database (§5, Find customers).
    // Like the fake: a part of the name, or the whole phone number or email. lower() in the database, so capital
    // letters do not matter.
    public IReadOnlyList<Customer> Find(string searchTerm)
    {
        var term = searchTerm.ToLowerInvariant();
        return _db.Customers
            .Where(c => c.Name.ToLower().Contains(term) || c.Phone == searchTerm || c.Email.ToLower() == term)
            .ToList();
    }

    public Customer? GetById(Guid id) => _db.Customers.Find(id);

    // The database finds the numbers that end with the digits, without spaces and dashes.
    // PhoneNumber.Digits then compares them exactly, so 12345678 does not find 9912345678.
    public IReadOnlyList<Customer> FindByPhone(string phone)
    {
        var digits = PhoneNumber.Digits(phone);
        if (digits.Length == 0)
        {
            return [];
        }
        return _db.Customers
            .Where(c => c.Phone.Replace(" ", "").Replace("-", "").EndsWith(digits))
            .AsEnumerable()
            .Where(c => PhoneNumber.Digits(c.Phone) == digits)
            .ToList();
    }

    public void Update(Customer customer)
    {
        _db.Customers.Update(customer);
        _db.SaveChanges();
    }
}
