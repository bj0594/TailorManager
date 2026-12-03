using TailorManager.Core;

namespace TailorManager.Infrastructure;

// Sends an SMS through Twilio's Messages API (§6).
public class TwilioSmsSender : ISmsSender
{
    private readonly HttpClient _http;
    private readonly TwilioSettings _settings;

    public TwilioSmsSender(HttpClient http, TwilioSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    public Task<string> SendAsync(string to, string text) => throw new NotImplementedException();
}
