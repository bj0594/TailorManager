namespace TailorManager.Core.Repository;

// Where the users are kept: FakeUserRepository in memory for the tests, EfUserRepository in PostgreSQL.
public interface IUserRepository
{
    void Add(User user);
    User? GetByUsername(string username);

    // Saves a change to a user, like a new password or a deactivation (the admin pages).
    void Update(User user);

    User? GetById(Guid id);

    // Every user, for the list of employees on the admin page.
    List<User> GetAll();

    // The users with the role, like every Workshop employee for a reply nobody has the order for.
    List<User> GetByRole(string role);

    // True when there is at least one user. The very first employee registers without a token (§6, milestone 3).
    bool HasAny();
}
