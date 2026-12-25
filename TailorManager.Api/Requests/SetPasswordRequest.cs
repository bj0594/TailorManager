using System.ComponentModel.DataAnnotations;

namespace TailorManager.Api;

// PUT /admin/employees/{employeeId}/password. The employee logs in with it, and can be given a new one again.
public record SetPasswordRequest([Required] string Password);
