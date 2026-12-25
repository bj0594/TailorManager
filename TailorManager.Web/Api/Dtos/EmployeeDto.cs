namespace TailorManager.Web.Api;

// An employee as GET /admin/employees sends it: everything but the password.
public record EmployeeDto(Guid Id, string Username, string FirstName, string LastName, string Role, bool IsDeactivated);
