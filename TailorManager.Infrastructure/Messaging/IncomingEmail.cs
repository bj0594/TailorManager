namespace TailorManager.Infrastructure;

// An email from the customer, as Mailgun's route posts it to /webhooks/email.
// RepliedToMessageId is the message id in the reply address (reply+{id}@…), or null when the address has none.
public record IncomingEmail(Guid? RepliedToMessageId, string From, string Text, string MessageId);
