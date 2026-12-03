using Microsoft.Extensions.DependencyInjection;
using TailorManager.Api;
using TailorManager.Core;

namespace TailorManager.Tests;

// Without the Twilio and Mailgun settings (TestApiFactory clears them), the API starts with the senders
// that only write to the log, so nobody needs a provider account to run it (§5, Send the queued messages).
public class MessagingStartupTests : ApiTestBase
{
    [Fact]
    public void Startup_WithoutProviderSettings_UsesTheSendersThatOnlyLog()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();

        // Act
        var sms = scope.ServiceProvider.GetRequiredService<ISmsSender>();
        var email = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        // Assert
        Assert.IsType<LoggingSmsSender>(sms);
        Assert.IsType<LoggingEmailSender>(email);
    }
}
