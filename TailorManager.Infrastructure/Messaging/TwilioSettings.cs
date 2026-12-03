namespace TailorManager.Infrastructure;

// The Twilio account (appsettings section Twilio). AuthToken also signs the webhooks Twilio sends us.
// StatusCallbackUrl: where Twilio posts the delivery status (/webhooks/sms/status on the API's public address), or null for none.
public record TwilioSettings(string AccountSid, string AuthToken, string FromNumber, string? StatusCallbackUrl = null);
