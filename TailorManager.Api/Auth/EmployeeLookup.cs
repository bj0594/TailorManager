using System.Security.Claims;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Api.Auth;

// The logged-in employee, from the username in the token. Every action that writes the history sends it to the service.
// The endpoints have [Authorize], so the user is always there.
public static class EmployeeLookup
{
    public static User CurrentEmployee(this IUserRepository users, ClaimsPrincipal user) =>
        users.GetByUsername(user.Identity!.Name!)!;
}
