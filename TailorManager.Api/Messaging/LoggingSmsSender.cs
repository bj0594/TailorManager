using TailorManager.Core;

namespace TailorManager.Api;

// The SMS sender when Twilio is not set up (§6): it only writes the message to the log, so the API runs without an account.
public class LoggingSmsSender(ILogger<LoggingSmsSender> logger) : ISmsSender
{
    public Task<string> SendAsync(string to, string text)
    {
        var id = $"LOG-{Guid.NewGuid()}";
        logger.LogInformation("SMS {Id} to {To}: {Text}", id, to, text);
        return Task.FromResult(id);
    }
}
