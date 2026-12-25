using TailorManager.Core;

namespace TailorManager.Api.Auth;

// An employee as the admin endpoints send it: everything but the password hash.
public record EmployeeResponse(Guid Id, string Username, string FirstName, string LastName, string Role, bool IsDeactivated)
{
    public static EmployeeResponse From(User user) =>
        new(user.Id, user.Username, user.FirstName, user.LastName, user.Role, user.IsDeactivated);
}
