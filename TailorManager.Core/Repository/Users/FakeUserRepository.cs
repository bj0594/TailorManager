namespace TailorManager.Core.Repository;

// Keeps the users in memory, for the tests.
public class FakeUserRepository : IUserRepository
{
    private readonly List<User> _users = [];

    public void Add(User user) => _users.Add(user);
    public User? GetByUsername(string username) => _users.FirstOrDefault(u => u.Username == username);
    public List<User> GetByRole(string role) => _users.Where(u => u.Role == role).ToList();
    public bool HasAny() => _users.Count > 0;

    // The user in the list is the same object the caller changed, so there is nothing more to do.
    public void Update(User user) { }

    public User? GetById(Guid id) => _users.FirstOrDefault(u => u.Id == id);

    public List<User> GetAll() => _users.ToList();
}
