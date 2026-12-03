using TailorManager.Core;

namespace TailorManager.Infrastructure;

// Sends an email through Mailgun's Messages API (§6).
public class MailgunEmailSender : IEmailSender
{
    private readonly HttpClient _http;
    private readonly MailgunSettings _settings;

    public MailgunEmailSender(HttpClient http, MailgunSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    public Task<string> SendAsync(string to, string subject, string text, Guid messageId) => throw new NotImplementedException();
}
