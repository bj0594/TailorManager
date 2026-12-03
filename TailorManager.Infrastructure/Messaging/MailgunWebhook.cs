namespace TailorManager.Infrastructure;

// Reads what Mailgun posts to the webhooks, and checks that Mailgun sent it (timestamp, token and signature).
public static class MailgunWebhook
{
    public static IncomingEmail ReadEmail(IReadOnlyDictionary<string, string> form) => throw new NotImplementedException();

    public static bool HasValidSignature(string signingKey, string? timestamp, string? token, string? signature) =>
        throw new NotImplementedException();
}
