using System.Security.Cryptography;
using System.Text;

namespace TailorManager.Infrastructure;

// Reads what Twilio posts to the webhooks, and checks that Twilio sent it (X-Twilio-Signature).
public static class TwilioWebhook
{
    // The reply in the form Twilio posts to /webhooks/sms.
    public static IncomingSms ReadSms(IReadOnlyDictionary<string, string> form) =>
        new(form["From"], form.GetValueOrDefault("Body", ""), form["MessageSid"]);

    // Twilio signs the address it called and the form: the address, then each name and value sorted by name,
    // with HMAC-SHA1 and the auth token, in base64. The address must be the public one Twilio used (a tunnel while developing).
    public static bool HasValidSignature(string authToken, string url, IReadOnlyDictionary<string, string> form, string? signature)
    {
        if (string.IsNullOrEmpty(authToken) || string.IsNullOrEmpty(signature))
        {
            return false;
        }
        var expected = Encoding.UTF8.GetBytes(Sign(authToken, url, form));
        return CryptographicOperations.FixedTimeEquals(expected, Encoding.UTF8.GetBytes(signature));
    }

    // The signature Twilio makes. The API tests sign their requests with it.
    public static string Sign(string authToken, string url, IReadOnlyDictionary<string, string> form)
    {
        var data = new StringBuilder(url);
        foreach (var name in form.Keys.Order(StringComparer.Ordinal))
        {
            data.Append(name).Append(form[name]);
        }
        var hash = HMACSHA1.HashData(Encoding.UTF8.GetBytes(authToken), Encoding.UTF8.GetBytes(data.ToString()));
        return Convert.ToBase64String(hash);
    }
}
