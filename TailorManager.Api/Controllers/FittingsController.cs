using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TailorManager.Core;

namespace TailorManager.Api.Controllers;

// GET /fittings in api.md: the fittings in a period, for the FrontDesk start page (§5, Today's fittings).
[ApiController]
[Route("fittings")]
[Authorize]
public class FittingsController : ControllerBase
{
    private readonly OrderService _service;

    public FittingsController(OrderService service) => _service = service;

    // The website sends today in the shop's time zone, as two times. They are compared in UTC, like they are stored.
    [HttpGet]
    public IActionResult GetAll([FromQuery] DateTimeOffset from, [FromQuery] DateTimeOffset to) =>
        Ok(_service.ListFittings(from.ToUniversalTime(), to.ToUniversalTime()));
}
