using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Api.Auth;

// The admin's work with the employees (AdminController): the list, deactivating one who left, and a new password.
// The errors become 404, 409 and 400 in DomainExceptionFilter, like the errors from Core.
public class EmployeeService
{
    private readonly IUserRepository _users;
    private readonly PasswordHasher _hasher;

    public EmployeeService(IUserRepository users, PasswordHasher hasher)
    {
        _users = users;
        _hasher = hasher;
    }

    // Sorted by name, so the list on the admin page is the same every time.
    public List<User> ListEmployees() =>
        _users.GetAll().OrderBy(u => u.FirstName, StringComparer.Ordinal).ThenBy(u => u.LastName, StringComparer.Ordinal).ToList();

    // An employee who left is deactivated, and can come back (false). The history keeps the name either way.
    public User SetDeactivated(Guid id, bool isDeactivated, User admin)
    {
        if (isDeactivated && id == admin.Id)
        {
            throw new InvalidOperationException("You cannot deactivate yourself.");
        }
        var user = GetEmployee(id);
        user.IsDeactivated = isDeactivated;
        _users.Update(user);
        return user;
    }

    // A new password for an employee who forgot theirs. Only the hash is stored, like at the registration.
    public User SetPassword(Guid id, string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ArgumentException("The password is required.");
        }
        var user = GetEmployee(id);
        user.PasswordHash = _hasher.Hash(password);
        _users.Update(user);
        return user;
    }

    private User GetEmployee(Guid id) =>
        _users.GetById(id) ?? throw new KeyNotFoundException("The employee was not found.");
}
