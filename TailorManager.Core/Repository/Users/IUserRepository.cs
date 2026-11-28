namespace TailorManager.Core.Repository;

// Where the users are kept: FakeUserRepository in memory for the tests, EfUserRepository in PostgreSQL.
public interface IUserRepository
{
    void Add(User user);
    User? GetByUsername(string username);
}
