using TailorManager.Core;

namespace TailorManager.Api;

// The SMS sender when Twilio is not set up (§6): it only writes to the log, so the API runs without an account.
// The log has the id and the length, never the phone number or the text (GDPR: the log is not where customer data is kept).
public class LoggingSmsSender(ILogger<LoggingSmsSender> logger) : ISmsSender
{
    public Task<string> SendAsync(string to, string text)
    {
        var id = $"LOG-{Guid.NewGuid()}";
        logger.LogInformation("SMS {Id} not sent (no SMS provider), {Length} characters.", id, text.Length);
        return Task.FromResult(id);
    }
}
