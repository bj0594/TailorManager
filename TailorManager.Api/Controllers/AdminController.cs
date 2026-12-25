using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TailorManager.Api.Auth;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Api.Controllers;

// The admin endpoints in api.md: only the Admin role. The work times, and the employees without their password hashes
// (EmployeeResponse).
[ApiController]
[Route("admin")]
[Authorize(Roles = Roles.Admin)]
public class AdminController : ControllerBase
{
    private readonly EmployeeService _employees;
    private readonly IUserRepository _users;
    private readonly OrderService _orders;

    public AdminController(EmployeeService employees, IUserRepository users, OrderService orders)
    {
        _employees = employees;
        _users = users;
        _orders = orders;
    }

    // How fast the work goes: from "Start the work" to "Ready for pickup", per order, per employee and for everyone.
    [HttpGet("work-times")]
    public IActionResult GetWorkTimes() => Ok(_orders.GetWorkTimes());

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
