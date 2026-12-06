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

    // The customer's reply as Twilio posts it (§4: "Ja, det er greit" from +47 987 65 432, SM-1001).
    public static Dictionary<string, string> SmsReply(string from = "+4798765432", string messageSid = Examples.SmsProviderId) => new()
    {
        ["MessageSid"] = messageSid,
        ["AccountSid"] = ProviderSettings.Twilio.AccountSid,
        ["From"] = from,
        ["To"] = ProviderSettings.Twilio.FromNumber,
        ["Body"] = Examples.ReplyContent
    };

    // The status Twilio posts for a sent SMS: delivered, failed or undelivered.
    public static Dictionary<string, string> SmsStatus(string messageSid, string status) => new()
    {
        ["MessageSid"] = messageSid,
        ["MessageStatus"] = status,
        ["AccountSid"] = ProviderSettings.Twilio.AccountSid
    };

    // A signature like Mailgun's: timestamp, token and signature. A wrong signature is made with another key.
    public static Dictionary<string, string> MailgunSignature(bool valid = true)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var token = Guid.NewGuid().ToString("N");
        var key = valid ? ProviderSettings.Mailgun.SigningKey : "another-key";
        return new() { ["timestamp"] = timestamp, ["token"] = token, ["signature"] = MailgunWebhook.Sign(key, timestamp, token) };
    }

    // The delivery status Mailgun posts as JSON: delivered or failed.
    public static Task<HttpResponseMessage> PostMailgunStatusAsync(this HttpClient client, string messageId, string eventName, bool validSignature = true) =>
        client.PostAsJsonAsync("/webhooks/email/status", new Dictionary<string, object>
        {
            ["signature"] = MailgunSignature(validSignature),
            ["event-data"] = new Dictionary<string, object>
            {
                ["event"] = eventName,
                ["severity"] = "permanent",
                ["message"] = new { headers = new Dictionary<string, string> { ["message-id"] = messageId } }
            }
        });

    // The customer's email reply as Mailgun's route posts it (multipart form), to the reply address of the message.
    public static Task<HttpResponseMessage> PostMailgunEmailAsync(this HttpClient client, Guid repliedToMessageId,
        string messageId = Examples.EmailProviderId, bool validSignature = true)
    {
        var form = new Dictionary<string, string>
        {
            ["recipient"] = $"reply+{repliedToMessageId}@{ProviderSettings.Mailgun.ReplyDomain}",
            ["sender"] = Examples.CustomerEmail,
            ["subject"] = "Re: Ordre 1001",
            ["stripped-text"] = Examples.ReplyContent,
            ["Message-Id"] = $"<{messageId}>"
        };
        var content = new MultipartFormDataContent();
        foreach (var (name, value) in form.Concat(MailgunSignature(validSignature)))
        {
            content.Add(new StringContent(value), name);
        }
        return client.PostAsync("/webhooks/email", content);
    }
}
