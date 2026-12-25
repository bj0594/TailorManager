namespace TailorManager.Core;

// How fast the work goes, for the admin's tracking page: the time from "Start the work" to "Ready for pickup" on each
// finished order, the average per employee, and the average for everyone. The employee is the one who marked it ready.
public record WorkTimeReport(List<OrderWorkTime> Orders, List<EmployeeWorkTime> Employees, double? AverageMinutes);

// One finished order: when the work started and when it was ready, from the StatusChanged lines in the history.
public record OrderWorkTime(Guid OrderId, int OrderNumber, Guid EmployeeId, string EmployeeName, DateTimeOffset StartedAt, DateTimeOffset ReadyAt)
{
    // Calculated, and sent in the JSON.
    public double Minutes => (ReadyAt - StartedAt).TotalMinutes;
}

// One employee's finished orders, and their average.
public record EmployeeWorkTime(Guid EmployeeId, string EmployeeName, int Orders, double AverageMinutes);
