using System.Net;
using System.Web;
using TailorManager.Core;
using TailorManager.Infrastructure;

namespace TailorManager.Tests;

// TwilioSmsSender against a stubbed HttpClient: what it sends to Twilio, and what it does with the answer.
public class TwilioSmsSenderTests
{
    [Fact]
    public async Task SendAsync_Accepted_PostsTheSmsAndReturnsItsId()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.Created, """{ "sid": "SM-OUT-1", "status": "queued" }""");
        var sender = new TwilioSmsSender(new HttpClient(handler), ProviderSettings.Twilio);

        // Act
        var id = await sender.SendAsync(Examples.CustomerPhone, Examples.MessageContent);

        // Assert
        Assert.Equal("SM-OUT-1", id);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.twilio.com/2010-04-01/Accounts/AC-test/Messages.json", request.RequestUri!.ToString());
        Assert.Equal("Basic", request.Headers.Authorization!.Scheme);
        var form = HttpUtility.ParseQueryString(handler.Bodies.Single()!);
        Assert.Equal("+4798765432", form["To"]);
        Assert.Equal(ProviderSettings.Twilio.FromNumber, form["From"]);
        Assert.Equal(Examples.MessageContent, form["Body"]);
    }

    [Fact]
    public async Task SendAsync_Refused_ThrowsMessageNotSentException()
    {
        // Arrange: Twilio says no to the number
        var handler = new StubHttpMessageHandler(HttpStatusCode.BadRequest, """{ "code": 21211, "message": "Invalid 'To' Phone Number" }""");
        var sender = new TwilioSmsSender(new HttpClient(handler), ProviderSettings.Twilio);

        // Act + Assert
        await Assert.ThrowsAsync<MessageNotSentException>(() => sender.SendAsync(Examples.CustomerPhone, Examples.MessageContent));
    }

    [Fact]
    public async Task SendAsync_WithStatusCallback_AsksTwilioForTheDeliveryStatus()
    {
        // Arrange: the API's public address (a tunnel while developing), so Twilio can post the delivery status
        var handler = new StubHttpMessageHandler(HttpStatusCode.Created, """{ "sid": "SM-OUT-1" }""");
        var settings = ProviderSettings.Twilio with { StatusCallbackUrl = "https://tailor.example.com/webhooks/sms/status" };
        var sender = new TwilioSmsSender(new HttpClient(handler), settings);

        // Act
        await sender.SendAsync(Examples.CustomerPhone, Examples.MessageContent);

        // Assert
        var form = HttpUtility.ParseQueryString(handler.Bodies.Single()!);
        Assert.Equal("https://tailor.example.com/webhooks/sms/status", form["StatusCallback"]);
    }
}
