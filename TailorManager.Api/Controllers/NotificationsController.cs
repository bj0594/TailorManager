using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Api.Controllers;

// The logged-in employee's notifications in api.md: the list, and marking one read.
[ApiController]
[Route("notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly NotificationService _service;
    private readonly IUserRepository _userRepository;

    public NotificationsController(NotificationService service, IUserRepository userRepository)
    {
        _service = service;
        _userRepository = userRepository;
    }

    // Unread first, then newest first (§5, My notifications).
    [HttpGet]
    public IActionResult GetAll() => Ok(_service.ListNotifications(CurrentEmployee()));

    // Another employee's notification answers 404, like one that does not exist.
    [HttpPatch("{notificationId}/read")]
    public IActionResult MarkRead(Guid notificationId) => Ok(_service.MarkRead(notificationId, CurrentEmployee()));

    // The logged-in employee, from the username in the token.
    private User CurrentEmployee() => _userRepository.GetByUsername(User.Identity!.Name!)!;
}
