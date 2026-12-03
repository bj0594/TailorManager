namespace TailorManager.Infrastructure;

// An SMS from the customer, as Twilio posts it to /webhooks/sms: From, Body and MessageSid.
public record IncomingSms(string From, string Body, string MessageSid);
