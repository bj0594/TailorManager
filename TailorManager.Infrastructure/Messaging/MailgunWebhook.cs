using System.Security.Cryptography;
using System.Text;

namespace TailorManager.Infrastructure;

// Reads what Mailgun posts to the webhooks, and checks that Mailgun sent it (timestamp, token and signature).
public static class MailgunWebhook
{
    // The reply in the form Mailgun's route posts to /webhooks/email. stripped-text is the reply without the quoted message.
    // The message id it replies to is in the address: reply+{id}@ReplyDomain (MailgunEmailSender).
    public static IncomingEmail ReadEmail(IReadOnlyDictionary<string, string> form)
    {
        var recipient = form.GetValueOrDefault("recipient", "");
        var plus = recipient.IndexOf('+');
        var at = recipient.IndexOf('@');
        Guid? repliedTo = plus >= 0 && at > plus && Guid.TryParse(recipient[(plus + 1)..at], out var id) ? id : null;
        return new IncomingEmail(repliedTo, form["sender"], form.GetValueOrDefault("stripped-text", ""), form["Message-Id"].Trim('<', '>'));
    }

    // Mailgun signs timestamp + token with HMAC-SHA256 and the webhook signing key, in lowercase hex.
    public static bool HasValidSignature(string signingKey, string? timestamp, string? token, string? signature)
    {
        if (string.IsNullOrEmpty(signingKey) || string.IsNullOrEmpty(timestamp) || string.IsNullOrEmpty(token) || string.IsNullOrEmpty(signature))
        {
            return false;
        }
        var expected = Encoding.UTF8.GetBytes(Sign(signingKey, timestamp, token));
        return CryptographicOperations.FixedTimeEquals(expected, Encoding.UTF8.GetBytes(signature));
    }

    // The signature Mailgun makes. The API tests sign their requests with it.
    public static string Sign(string signingKey, string timestamp, string token)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingKey), Encoding.UTF8.GetBytes(timestamp + token));
        return Convert.ToHexStringLower(hash);
    }
}
