using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TailorManager.Api.Auth;
using TailorManager.Core;

namespace TailorManager.Api.Controllers;

// The admin endpoints in api.md: only the Admin role. The employees, without their password hashes (EmployeeResponse).
[ApiController]
[Route("admin")]
[Authorize(Roles = Roles.Admin)]
public class AdminController : ControllerBase
{
    private readonly EmployeeService _employees;

    public AdminController(EmployeeService employees)
    {
        _employees = employees;
    }

    [HttpGet("employees")]
    public IActionResult GetEmployees() => Ok(_employees.ListEmployees().Select(EmployeeResponse.From));
}
