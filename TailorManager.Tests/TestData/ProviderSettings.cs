using TailorManager.Infrastructure;

namespace TailorManager.Tests;

// Made-up provider settings for the tests. The real ones are user secrets or environment variables (README).
public static class ProviderSettings
{
    public static TwilioSettings Twilio { get; } = new("AC-test", "twilio-auth-token", "+4740000000");
}
