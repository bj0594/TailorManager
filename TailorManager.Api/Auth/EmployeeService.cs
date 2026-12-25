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
}
