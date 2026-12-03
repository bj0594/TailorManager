using TailorManager.Infrastructure;

namespace TailorManager.Tests;

// Made-up provider settings for the tests. The real ones are user secrets or environment variables (README).
public static class ProviderSettings
{
    public static TwilioSettings Twilio { get; } = new("AC-test", "twilio-auth-token", "+4740000000");

    public static MailgunSettings Mailgun { get; } = new("mailgun-api-key", "mg.example.com", "Skredderiet <post@mg.example.com>",
        "reply.example.com", "mailgun-signing-key");
}
