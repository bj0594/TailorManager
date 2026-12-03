namespace TailorManager.Infrastructure;

// Reads what Twilio posts to the webhooks, and checks that Twilio sent it (X-Twilio-Signature).
public static class TwilioWebhook
{
    // The reply in the form Twilio posts to /webhooks/sms.
    public static IncomingSms ReadSms(IReadOnlyDictionary<string, string> form) =>
        new(form["From"], form.GetValueOrDefault("Body", ""), form["MessageSid"]);

    public static bool HasValidSignature(string authToken, string url, IReadOnlyDictionary<string, string> form, string? signature) =>
        throw new NotImplementedException();
}
