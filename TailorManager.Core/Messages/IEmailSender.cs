namespace TailorManager.Core;

// Sends an email through a provider (§6: Mailgun).
public interface IEmailSender
{
    // Sends the email, with a reply address that holds the message id, so the customer's reply finds the order.
    // Returns the provider's id for the message. A message the provider refuses: MessageNotSentException.
    Task<string> SendAsync(string to, string subject, string text, Guid messageId);
}
