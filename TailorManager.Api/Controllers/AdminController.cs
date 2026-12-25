using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TailorManager.Api.Auth;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Api.Controllers;

// The admin endpoints in api.md: only the Admin role. The employees, without their password hashes (EmployeeResponse).
[ApiController]
[Route("admin")]
[Authorize(Roles = Roles.Admin)]
public class AdminController : ControllerBase
{
    private readonly EmployeeService _employees;
    private readonly IUserRepository _users;

    public AdminController(EmployeeService employees, IUserRepository users)
    {
        _employees = employees;
        _users = users;
    }

    [HttpGet("employees")]
    public IActionResult GetEmployees() => Ok(_employees.ListEmployees().Select(EmployeeResponse.From));

    [HttpPatch("employees/{employeeId}/deactivated")]
    public IActionResult SetDeactivated(Guid employeeId, SetDeactivatedRequest request) =>
        Ok(EmployeeResponse.From(_employees.SetDeactivated(employeeId, request.IsDeactivated, CurrentEmployee())));

    [HttpPut("employees/{employeeId}/password")]
    public IActionResult SetPassword(Guid employeeId, SetPasswordRequest request) =>
        Ok(EmployeeResponse.From(_employees.SetPassword(employeeId, request.Password)));

    private User CurrentEmployee() => _users.CurrentEmployee(User);
}
