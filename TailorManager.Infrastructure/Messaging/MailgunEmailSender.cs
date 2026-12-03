using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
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
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_settings.BaseUrl}/v3/{_settings.Domain}/messages")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["from"] = _settings.FromAddress,
                ["to"] = to,
                ["subject"] = subject,
                ["text"] = text,
                ["h:Reply-To"] = $"reply+{messageId}@{_settings.ReplyDomain}"
            })
        };
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"api:{_settings.ApiKey}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        try
        {
            using var response = await _http.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new MessageNotSentException($"Mailgun answered {(int)response.StatusCode}: {body}");
            }
            return JsonDocument.Parse(body).RootElement.GetProperty("id").GetString()!.Trim('<', '>');
        }
        catch (HttpRequestException e)
        {
            // Mailgun did not answer at all.
            throw new MessageNotSentException("Mailgun did not answer.", e);
        }
    }
}
