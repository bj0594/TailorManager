namespace TailorManager.Web.Api;

// A timer for work by the hour, as the API sends it on the order (WorkTimer in §4, milestone 4).
// IsRunning, Hours and Amount are calculated by the API: whole quarters at the price per hour.
public record WorkTimerDto(Guid Id, Guid ProductId, string ProductName, decimal PricePerHour, string EmployeeName,
    DateTimeOffset StartedAt, DateTimeOffset? StoppedAt, bool IsRunning, decimal Hours, decimal Amount);
