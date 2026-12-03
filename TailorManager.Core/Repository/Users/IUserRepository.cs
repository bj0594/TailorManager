namespace TailorManager.Core.Repository;

// Where the users are kept: FakeUserRepository in memory for the tests, EfUserRepository in PostgreSQL.
public interface IUserRepository
{
    void Add(User user);
    User? GetByUsername(string username);

    // The users with the role, like every Workshop employee for a reply nobody has the order for.
    List<User> GetByRole(string role);
}
