using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TailorManager.Api.Auth;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Api.Controllers;

// The customer endpoints in api.md. The errors from Core become 404 and 400 in DomainExceptionFilter.
[ApiController]
[Route("customers")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly CustomerService _service;
    private readonly OrderService _orders;
    private readonly IUserRepository _userRepository;

    public CustomersController(CustomerService service, OrderService orders, IUserRepository userRepository)
    {
        _service = service;
        _orders = orders;
        _userRepository = userRepository;
    }

    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPost]
    public IActionResult Create(CreateCustomerRequest request)
    {
        var customer = _service.AddCustomer(request.Name, request.Phone, request.Email, request.Address);
        return Created($"/customers/{customer.Id}", customer);
    }

    // Without searchTerm, every customer.
    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpGet]
    public IActionResult Find([FromQuery] string? searchTerm) => Ok(_service.FindCustomers(searchTerm));

    // The customer's details corrected (milestone 3).
    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPut("{customerId}")]
    public IActionResult Update(Guid customerId, UpdateCustomerRequest request) =>
        Ok(_service.UpdateCustomer(customerId, request.Name, request.Phone, request.Email, request.Address));

    // Everything stored about the customer, for the right of access (milestone 3, Privacy.md).
    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpGet("{customerId}/export")]
    public IActionResult Export(Guid customerId) => Ok(_orders.ExportCustomer(customerId));

    // The right to erasure, as far as the bookkeeping rules allow (milestone 3, Privacy.md).
    // 409 when an order is not delivered.
    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPost("{customerId}/anonymize")]
    public IActionResult Anonymize(Guid customerId) =>
        Ok(_orders.AnonymizeCustomer(customerId, _userRepository.CurrentEmployee(User)));

    // Both parts open the customer, like on the order page.
    [HttpGet("{customerId}")]
    public IActionResult GetById(Guid customerId) => Ok(_service.GetCustomer(customerId));
}
