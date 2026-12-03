namespace TailorManager.Core;

// An email or SMS to or from the customer (§4). The customer's written answers to decision requests are entries like this.
public class CommunicationEntry
{
    public Guid Id { get; set; }
    public CommunicationChannel Channel { get; set; }
    public CommunicationDirection Direction { get; set; }
    public CommunicationSource Source { get; set; }
    public string Content { get; set; } = "";
    public CommunicationOutcome Outcome { get; set; }
    public DateTimeOffset OccurredAt { get; set; }

    // The customer's phone number or email address the message went to or came from (milestone 2).
    public string? Address { get; set; }

    // The subject of an email, or null for an SMS.
    public string? Subject { get; set; }

    // The provider's id for the message (Twilio or Mailgun), for the delivery status and to find a reply twice.
    public string? ProviderMessageId { get; set; }
}
