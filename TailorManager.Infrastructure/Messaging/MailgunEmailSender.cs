using TailorManager.Core;

namespace TailorManager.Infrastructure;

// Sends an email through Mailgun's Messages API (§6): a form with from, to, subject and text, with "api" and the API key as Basic auth.
// The Reply-To address holds the message id, so the customer's reply is recorded in the right order.
// Mailgun answers with the message's id in brackets (<…>). The webhooks send it without them, so they are removed.
public class MailgunEmailSender : IEmailSender
{
    private readonly HttpClient _http;
    private readonly MailgunSettings _settings;

    public MailgunEmailSender(HttpClient http, MailgunSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    public async Task<string> SendAsync(string to, string subject, string text, Guid messageId)
    {
        var answer = await _http.PostFormAsync("Mailgun", $"{_settings.BaseUrl}/v3/{_settings.Domain}/messages",
            "api", _settings.ApiKey, new Dictionary<string, string>
            {
                ["from"] = _settings.FromAddress,
                ["to"] = to,
                ["subject"] = subject,
                ["text"] = text,
                ["h:Reply-To"] = $"reply+{messageId}@{_settings.ReplyDomain}"
            });
        return answer.GetProperty("id").GetString()!.Trim('<', '>');
    }
}
