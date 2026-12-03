namespace TailorManager.Core;

// A notification to one employee about one order (§4). It is unread until ReadAt is set.
public class Notification
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid OrderId { get; set; }

    // The order number, so the start page can show it without reading the order.
    public int OrderNumber { get; set; }

    public NotificationType Type { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}
