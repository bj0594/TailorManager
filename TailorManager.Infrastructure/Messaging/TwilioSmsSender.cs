using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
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
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.twilio.com/2010-04-01/Accounts/{_settings.AccountSid}/Messages.json")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["To"] = ToE164(to),
                ["From"] = _settings.FromNumber,
                ["Body"] = text
            })
        };
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_settings.AccountSid}:{_settings.AuthToken}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        try
        {
            using var response = await _http.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new MessageNotSentException($"Twilio answered {(int)response.StatusCode}: {body}");
            }
            return JsonDocument.Parse(body).RootElement.GetProperty("sid").GetString()!;
        }
        catch (HttpRequestException e)
        {
            // Twilio did not answer at all.
            throw new MessageNotSentException("Twilio did not answer.", e);
        }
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
