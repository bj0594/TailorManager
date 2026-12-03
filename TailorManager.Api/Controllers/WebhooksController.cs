using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TailorManager.Core;
using TailorManager.Infrastructure;

namespace TailorManager.Api.Controllers;

// What Twilio and Mailgun post to the API (api.md, milestone 2). They have no token, so each request is checked
// by the provider's signature instead: 401 Unauthorized without a valid one, and nothing is recorded.
// The answer is 200 OK also when the message matches nothing, so the provider does not try again.
[ApiController]
[Route("webhooks")]
[AllowAnonymous]
public class WebhooksController : ControllerBase
{
    private readonly MessageService _messages;
    private readonly IConfiguration _configuration;
    private readonly TimeProvider _clock;

    public WebhooksController(MessageService messages, IConfiguration configuration, TimeProvider clock)
    {
        _messages = messages;
        _configuration = configuration;
        _clock = clock;
    }

    // Twilio: an SMS from the customer.
    [HttpPost("sms")]
    public async Task<IActionResult> Sms()
    {
        var form = await ReadFormAsync();
        if (!IsFromTwilio(form))
        {
            return Unauthorized();
        }
        var sms = TwilioWebhook.ReadSms(form);
        _messages.RecordIncomingSms(sms.From, sms.Body, sms.MessageSid, _clock.GetUtcNow());
        return Ok();
    }

    // Twilio: the delivery status of an SMS we sent. Statuses on the way (queued, sent) change nothing.
    [HttpPost("sms/status")]
    public async Task<IActionResult> SmsStatus()
    {
        var form = await ReadFormAsync();
        if (!IsFromTwilio(form))
        {
            return Unauthorized();
        }
        CommunicationOutcome? outcome = form.GetValueOrDefault("MessageStatus") switch
        {
            "delivered" => CommunicationOutcome.Delivered,
            "failed" or "undelivered" => CommunicationOutcome.Failed,
            _ => null
        };
        if (outcome is not null)
        {
            _messages.UpdateDeliveryStatus(form["MessageSid"], outcome.Value);
        }
        return Ok();
    }

    // Mailgun: an email from the customer, through the route for the reply addresses. The signature is in the form.
    [HttpPost("email")]
    public async Task<IActionResult> Email()
    {
        var form = await ReadFormAsync();
        if (!MailgunWebhook.HasValidSignature(_configuration["Mailgun:SigningKey"] ?? "", form.GetValueOrDefault("timestamp"),
                form.GetValueOrDefault("token"), form.GetValueOrDefault("signature")))
        {
            return Unauthorized();
        }
        var email = MailgunWebhook.ReadEmail(form);
        if (email.RepliedToMessageId is { } repliedTo)
        {
            _messages.RecordIncomingEmail(repliedTo, email.From, email.Text, email.MessageId, _clock.GetUtcNow());
        }
        return Ok();
    }

    // Mailgun: the delivery status of an email we sent, as JSON with the signature inside.
    // A temporary failure is tried again by Mailgun, so only a permanent one marks the message Failed.
    [HttpPost("email/status")]
    public IActionResult EmailStatus([FromBody] JsonElement body)
    {
        // Without the signature object, or a part of it, the request is not from Mailgun.
        if (!body.TryGetProperty("signature", out var signature)
            || !MailgunWebhook.HasValidSignature(_configuration["Mailgun:SigningKey"] ?? "", Text(signature, "timestamp"),
                Text(signature, "token"), Text(signature, "signature")))
        {
            return Unauthorized();
        }
        var eventData = body.GetProperty("event-data");
        var severity = eventData.TryGetProperty("severity", out var value) ? value.GetString() : null;
        CommunicationOutcome? outcome = eventData.GetProperty("event").GetString() switch
        {
            "delivered" => CommunicationOutcome.Delivered,
            "failed" when severity != "temporary" => CommunicationOutcome.Failed,
            _ => null
        };
        if (outcome is not null)
        {
            var messageId = eventData.GetProperty("message").GetProperty("headers").GetProperty("message-id").GetString()!;
            _messages.UpdateDeliveryStatus(messageId.Trim('<', '>'), outcome.Value);
        }
        return Ok();
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    // Twilio's signature of the address and the form, made with the auth token.
    private bool IsFromTwilio(Dictionary<string, string> form) =>
        TwilioWebhook.HasValidSignature(_configuration["Twilio:AuthToken"] ?? "", PublicUrl(), form, Request.Headers["X-Twilio-Signature"]);

    private async Task<Dictionary<string, string>> ReadFormAsync()
    {
        var form = await Request.ReadFormAsync();
        return form.ToDictionary(field => field.Key, field => field.Value.ToString());
    }

    // The address Twilio called, which its signature is made with. Behind a tunnel (ngrok while developing)
    // the API sees another address, so Webhooks:PublicBaseUrl gives the public one.
    private string PublicUrl()
    {
        var baseUrl = _configuration["Webhooks:PublicBaseUrl"];
        if (string.IsNullOrEmpty(baseUrl))
        {
            baseUrl = $"{Request.Scheme}://{Request.Host}";
        }
        return $"{baseUrl.TrimEnd('/')}{Request.Path}{Request.QueryString}";
    }
}
