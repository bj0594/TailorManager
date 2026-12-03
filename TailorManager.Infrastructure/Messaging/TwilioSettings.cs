namespace TailorManager.Infrastructure;

// The Twilio account (appsettings section Twilio). AuthToken also signs the webhooks Twilio sends us.
public record TwilioSettings(string AccountSid, string AuthToken, string FromNumber);
