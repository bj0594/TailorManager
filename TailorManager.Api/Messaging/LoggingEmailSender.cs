using TailorManager.Core;

namespace TailorManager.Api;

// The email sender when Mailgun is not set up (§6): it only writes to the log, like LoggingSmsSender.
// The log has the ids and the length, never the email address, the subject or the text (GDPR).
public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task<string> SendAsync(string to, string subject, string text, Guid messageId)
    {
        var id = $"LOG-{Guid.NewGuid()}";
        logger.LogInformation("Email {Id} for message {MessageId} not sent (no email provider), {Length} characters.", id, messageId, text.Length);
        return Task.FromResult(id);
    }
}
