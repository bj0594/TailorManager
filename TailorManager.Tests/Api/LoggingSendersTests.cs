using TailorManager.Api;

namespace TailorManager.Tests;

// The senders that only write to the log (§6), when no provider is set up. The log is read by more people
// and kept longer than the orders, so it must not have the customer's phone number, email address or message (GDPR).
public class LoggingSendersTests
{
    [Fact]
    public async Task LoggingSmsSender_Always_LogsNeitherTheNumberNorTheText()
    {
        // Arrange
        var logger = new ListLogger<LoggingSmsSender>();
        var sender = new LoggingSmsSender(logger);

        // Act
        var id = await sender.SendAsync(Examples.CustomerPhone, Examples.MessageContent);

        // Assert: the id is there, so the message can be followed, but not the customer's data
        var line = Assert.Single(logger.Lines);
        Assert.Contains(id, line);
        Assert.DoesNotContain(Examples.CustomerPhone, line);
        Assert.DoesNotContain(Examples.MessageContent, line);
    }

    [Fact]
    public async Task LoggingEmailSender_Always_LogsNeitherTheAddressNorTheText()
    {
        // Arrange
        var logger = new ListLogger<LoggingEmailSender>();
        var sender = new LoggingEmailSender(logger);

        // Act
        var id = await sender.SendAsync(Examples.CustomerEmail, "Ordre 1001", Examples.MessageContent, Guid.NewGuid());

        // Assert
        var line = Assert.Single(logger.Lines);
        Assert.Contains(id, line);
        Assert.DoesNotContain(Examples.CustomerEmail, line);
        Assert.DoesNotContain(Examples.MessageContent, line);
    }
}
