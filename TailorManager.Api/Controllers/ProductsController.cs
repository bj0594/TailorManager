using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TailorManager.Core;

namespace TailorManager.Api.Controllers;

// GET /products in api.md: the fixed list, for both parts.
[ApiController]
[Route("products")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly ProductService _service;

    public ProductsController(ProductService service) => _service = service;

    // Without orderType, every product (§5, List the products for an order type).
    [HttpGet]
    public IActionResult GetAll([FromQuery] OrderType? orderType) => Ok(_service.ListProducts(orderType));
}
