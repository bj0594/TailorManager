namespace TailorManager.Infrastructure;

// Reads what Twilio posts to the webhooks, and checks that Twilio sent it (X-Twilio-Signature).
public static class TwilioWebhook
{
    public static IncomingSms ReadSms(IReadOnlyDictionary<string, string> form) => throw new NotImplementedException();

    public static bool HasValidSignature(string authToken, string url, IReadOnlyDictionary<string, string> form, string? signature) =>
        throw new NotImplementedException();
}
