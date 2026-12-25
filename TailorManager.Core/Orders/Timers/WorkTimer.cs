namespace TailorManager.Core;

// The time the workshop spends on work by the hour (milestone 4). It is linked to an hourly product in the list, and
// copies its name and price per hour, like an order line, so a later change to the list does not change it.
// Stopping it asks the customer about the amount (OrderService.Timers.cs).
public class WorkTimer
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public decimal PricePerHour { get; set; }

    // The employee who started it, with the name shown like in the history, "Ola H.".
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public DateTimeOffset StartedAt { get; set; }

    // null while it runs.
    public DateTimeOffset? StoppedAt { get; set; }

    // The request to the customer about the amount, or null: running, or stopped before a whole quarter.
    public Guid? DecisionRequestId { get; set; }

    // Calculated. Not stored.
    public bool IsRunning => StoppedAt is null;
}
