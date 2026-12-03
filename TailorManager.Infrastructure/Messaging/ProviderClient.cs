using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using TailorManager.Core;

namespace TailorManager.Infrastructure;

// What TwilioSmsSender and MailgunEmailSender share: a form posted with Basic auth, and the answer as JSON.
// A provider that says no, or does not answer, gives MessageNotSentException, so MessageService marks the message Failed.
internal static class ProviderClient
{
    public static async Task<JsonElement> PostFormAsync(this HttpClient http, string provider, string url, string user, string password,
        Dictionary<string, string> form)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new FormUrlEncodedContent(form) };
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        try
        {
            using var response = await http.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new MessageNotSentException($"{provider} answered {(int)response.StatusCode}: {body}");
            }
            return JsonDocument.Parse(body).RootElement.Clone();
        }
        catch (HttpRequestException e)
        {
            throw new MessageNotSentException($"{provider} did not answer.", e);
        }
    }
}
