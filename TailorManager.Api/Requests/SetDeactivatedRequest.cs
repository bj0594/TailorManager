namespace TailorManager.Api;

// PATCH /admin/employees/{employeeId}/deactivated. true for an employee who left, false to let them back in.
public record SetDeactivatedRequest(bool IsDeactivated);
