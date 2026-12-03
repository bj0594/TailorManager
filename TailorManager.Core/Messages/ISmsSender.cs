namespace TailorManager.Core;

// Sends an SMS through a provider (§6: Twilio). Core only knows this interface, so another provider is another class in Infrastructure.
public interface ISmsSender
{
    // Sends the text to the phone number, and returns the provider's id for the message.
    // A message the provider refuses: MessageNotSentException.
    Task<string> SendAsync(string to, string text);
}
