namespace TailorManager.Core;

// Emails and SMS to and from the customer (§2). They never change the status, not even when sending failed (§4).
public partial class OrderService
{
    // A message, with a history line that points to it. The customer's written answers are recorded here first.
    public Order RecordCommunication(Guid id, CommunicationEntry communication, User employee)
    {
        var order = GetOrder(id);
        RequireText(communication.Content, "The message is required.");

        if (communication.Id == Guid.Empty)
        {
            communication.Id = Guid.NewGuid();
        }
        communication.OccurredAt = communication.OccurredAt.ToUniversalTime();
        order.Communications.Add(communication);
        AddHistory(order, employee, ActivityType.CommunicationRecorded, relatedEntityId: communication.Id);
        return Save(order);
    }
}
