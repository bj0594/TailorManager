using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TailorManager.Core;

namespace TailorManager.Api.Controllers;

// The customer endpoints in api.md. The errors from Core become 404 and 400 in DomainExceptionFilter.
[ApiController]
[Route("customers")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly CustomerService _service;

    public CustomersController(CustomerService service) => _service = service;

    [Authorize(Roles = Roles.FrontDesk)]
    [HttpPost]
    public IActionResult Create(CreateCustomerRequest request)
    {
        var customer = _service.AddCustomer(request.Name, request.Phone, request.Email, request.Address);
        return Created($"/customers/{customer.Id}", customer);
    }

    // Without searchTerm, every customer.
    [Authorize(Roles = Roles.FrontDesk)]
    [HttpGet]
    public IActionResult Find([FromQuery] string? searchTerm) => Ok(_service.FindCustomers(searchTerm));

    // The customer's details corrected (milestone 3).
    [Authorize(Roles = Roles.FrontDesk)]
    [HttpPut("{customerId}")]
    public IActionResult Update(Guid customerId, UpdateCustomerRequest request) =>
        Ok(_service.UpdateCustomer(customerId, request.Name, request.Phone, request.Email, request.Address));

    // Both parts open the customer, like on the order page.
    [HttpGet("{customerId}")]
    public IActionResult GetById(Guid customerId) => Ok(_service.GetCustomer(customerId));
}
