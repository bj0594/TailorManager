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

    public WebhooksController(MessageService messages, IConfiguration configuration)
    {
        _messages = messages;
        _configuration = configuration;
    }

    // Twilio: the delivery status of an SMS we sent. Statuses on the way (queued, sent) change nothing.
    [HttpPost("sms/status")]
    public async Task<IActionResult> SmsStatus()
    {
        var form = await ReadFormAsync();
        if (!TwilioWebhook.HasValidSignature(_configuration["Twilio:AuthToken"] ?? "", PublicUrl(), form, Request.Headers["X-Twilio-Signature"]))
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
