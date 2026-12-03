using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Core;
using TailorManager.Infrastructure;

namespace TailorManager.Tests;

// Posting to the webhooks like Twilio and Mailgun do, signed with the keys in ProviderSettings (TestApiFactory gives the API the same keys).
// The test server's address is http://localhost, so that is the address Twilio's signature is made with.
//   var response = await _client.PostTwilioAsync("/webhooks/sms", ApiTestData.SmsReply());
public static partial class ApiTestData
{
    // Sends the queued messages, like the BackgroundService (it is off in the tests). The senders only log.
    public static async Task SendQueuedMessagesAsync(this WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<MessageService>().SendQueuedAsync();
    }

    // A form posted like Twilio, with X-Twilio-Signature. signature: null signs it, "" leaves the header out, anything else is sent as it is.
    public static Task<HttpResponseMessage> PostTwilioAsync(this HttpClient client, string path, Dictionary<string, string> form, string? signature = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new FormUrlEncodedContent(form) };
        signature ??= TwilioWebhook.Sign(ProviderSettings.Twilio.AuthToken, $"http://localhost{path}", form);
        if (signature != "")
        {
            request.Headers.Add("X-Twilio-Signature", signature);
        }
        return client.SendAsync(request);
    }

    // The status Twilio posts for a sent SMS: delivered, failed or undelivered.
    public static Dictionary<string, string> SmsStatus(string messageSid, string status) => new()
    {
        ["MessageSid"] = messageSid,
        ["MessageStatus"] = status,
        ["AccountSid"] = ProviderSettings.Twilio.AccountSid
    };
}
