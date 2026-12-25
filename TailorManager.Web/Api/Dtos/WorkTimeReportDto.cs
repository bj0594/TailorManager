namespace TailorManager.Web.Api;

// The work times as GET /admin/work-times sends them (api.md): each finished order, each employee, and the average for everyone.
public record WorkTimeReportDto(List<OrderWorkTimeDto> Orders, List<EmployeeWorkTimeDto> Employees, double? AverageMinutes);

public record OrderWorkTimeDto(Guid OrderId, int OrderNumber, Guid EmployeeId, string EmployeeName, DateTimeOffset StartedAt, DateTimeOffset ReadyAt, double Minutes);

public record EmployeeWorkTimeDto(Guid EmployeeId, string EmployeeName, int Orders, double AverageMinutes);
