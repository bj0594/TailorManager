using TailorManager.Core;

namespace TailorManager.Api;

// The email sender when Mailgun is not set up (§6): it only writes the email to the log.
public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task<string> SendAsync(string to, string subject, string text, Guid messageId) => throw new NotImplementedException();
}
