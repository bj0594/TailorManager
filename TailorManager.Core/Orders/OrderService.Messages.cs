namespace TailorManager.Core;

// SMS and email to the customer, sent from the order (milestone 2). A message is queued here,
// and MessageService sends it afterwards, so an order action never fails because a provider is down.
public partial class OrderService
{
    public Order SendMessage(Guid id, CommunicationChannel channel, string content, User employee) => throw new NotImplementedException();
}
