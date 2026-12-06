using TailorManager.Web.Api;

namespace TailorManager.Web.Components.Orders;

// A message to or from the customer in words, the same in the timeline and the list of messages:
// "In person from the customer: Yes, go ahead (Received)".
public static class MessageWords
{
    public static string Channel(string channel) => channel switch
    {
        "InPerson" => "In person",
        _ => channel
    };

    public static string For(CommunicationDto message)
    {
        var direction = message.Direction == "Incoming" ? "from the customer" : "to the customer";
        return $"{Channel(message.Channel)} {direction}: {message.Content} ({message.Outcome})";
    }
}
