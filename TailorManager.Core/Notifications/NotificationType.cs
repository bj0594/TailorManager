namespace TailorManager.Core;

// Why an employee gets a notification (§4): the customer replied on their order, or someone took over their order.
public enum NotificationType
{
    CustomerReplied,
    OrderTakenOver
}
