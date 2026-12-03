using TailorManager.Core;

namespace TailorManager.Infrastructure;

// Sends an SMS through Twilio's Messages API (§6): a form with To, From and Body, with the account id and auth token as Basic auth.
// Twilio answers with the message's id (sid), which the delivery status and the replies are matched by.
public class TwilioSmsSender : ISmsSender
{
    private readonly HttpClient _http;
    private readonly TwilioSettings _settings;

    public TwilioSmsSender(HttpClient http, TwilioSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    public async Task<string> SendAsync(string to, string text)
    {
        var form = new Dictionary<string, string>
        {
            ["To"] = ToE164(to),
            ["From"] = _settings.FromNumber,
            ["Body"] = text
        };
        if (_settings.StatusCallbackUrl is not null)
        {
            form["StatusCallback"] = _settings.StatusCallbackUrl;
        }
        var answer = await _http.PostFormAsync("Twilio", $"https://api.twilio.com/2010-04-01/Accounts/{_settings.AccountSid}/Messages.json",
            _settings.AccountSid, _settings.AuthToken, form);
        return answer.GetProperty("sid").GetString()!;
    }

    // Twilio wants the number with the country code (E.164). A Norwegian number has 8 digits, so +47 is added.
    private static string ToE164(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (phone.TrimStart().StartsWith('+'))
        {
            return "+" + digits;
        }
        if (digits.StartsWith("00"))
        {
            return "+" + digits[2..];
        }
        return digits.Length == 8 ? "+47" + digits : "+" + digits;
    }
}
