using System.Net;
using System.Web;
using TailorManager.Core;
using TailorManager.Infrastructure;

namespace TailorManager.Tests;

// MailgunEmailSender against a stubbed HttpClient: what it sends to Mailgun, and what it does with the answer.
public class MailgunEmailSenderTests
{
    [Fact]
    public async Task SendAsync_EmailAccepted_PostsItWithTheReplyAddressAndReturnsItsId()
    {
        // Arrange
        var messageId = Guid.NewGuid();
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, """{ "id": "<MG-OUT-1@mg.example.com>", "message": "Queued. Thank you." }""");
        var sender = new MailgunEmailSender(new HttpClient(handler), ProviderSettings.Mailgun);

        // Act
        var id = await sender.SendAsync(Examples.CustomerEmail, "Ordre 1001", Examples.MessageContent, messageId);

        // Assert: the id without the brackets, like the webhooks send it
        Assert.Equal("MG-OUT-1@mg.example.com", id);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.eu.mailgun.net/v3/mg.example.com/messages", request.RequestUri!.ToString());
        Assert.Equal("Basic", request.Headers.Authorization!.Scheme);
        var form = HttpUtility.ParseQueryString(handler.Bodies.Single()!);
        Assert.Equal(Examples.CustomerEmail, form["to"]);
        Assert.Equal("Ordre 1001", form["subject"]);
        Assert.Equal(Examples.MessageContent, form["text"]);
        Assert.Equal($"reply+{messageId}@reply.example.com", form["h:Reply-To"]);
    }

    [Fact]
    public async Task SendAsync_EmailRefused_ThrowsMessageNotSentException()
    {
        // Arrange: Mailgun says no to the address
        var handler = new StubHttpMessageHandler(HttpStatusCode.BadRequest, """{ "message": "to parameter is not a valid address" }""");
        var sender = new MailgunEmailSender(new HttpClient(handler), ProviderSettings.Mailgun);

        // Act + Assert
        await Assert.ThrowsAsync<MessageNotSentException>(() => sender.SendAsync("not-an-address", "Ordre 1001", Examples.MessageContent, Guid.NewGuid()));
    }
}
