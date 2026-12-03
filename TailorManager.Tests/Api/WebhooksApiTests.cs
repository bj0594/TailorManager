using System.Net;
using System.Net.Http.Json;

namespace TailorManager.Tests;

// POST /webhooks/... (api.md, milestone 2): what Twilio and Mailgun post to the API, signed instead of a token.
public class WebhooksApiTests : ApiTestBase
{
    // A message from the order (SMS or Email), sent through the sender that only logs, and the provider id it got.
    private async Task<(Guid OrderId, string ProviderId, HttpClient Workshop)> SendThroughTheLogAsync(string channel = "SMS")
    {
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);
        await workshop.SendMessageAsync(order.Id, channel);
        await _factory.SendQueuedMessagesAsync();
        var sent = await workshop.GetFromJsonAsync<OrderResponse>($"/orders/{order.Id}");
        return (order.Id, sent!.Communications.Single().ProviderMessageId!, workshop);
    }

    [Fact]
    public async Task PostWebhooksSmsStatus_Delivered_MarksTheMessageDelivered()
    {
        // Arrange
        var (orderId, providerId, workshop) = await SendThroughTheLogAsync();

        // Act
        var response = await _client.PostTwilioAsync("/webhooks/sms/status", ApiTestData.SmsStatus(providerId, "delivered"));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var order = await workshop.GetFromJsonAsync<OrderResponse>($"/orders/{orderId}");
        Assert.Equal("Delivered", order!.Communications.Single().Outcome);
    }

    [Fact]
    public async Task PostWebhooksEmailStatus_Delivered_MarksTheMessageDelivered()
    {
        // Arrange
        var (orderId, providerId, workshop) = await SendThroughTheLogAsync("Email");

        // Act
        var response = await _client.PostMailgunStatusAsync(providerId, "delivered");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var order = await workshop.GetFromJsonAsync<OrderResponse>($"/orders/{orderId}");
        Assert.Equal("Delivered", order!.Communications.Single().Outcome);
    }

    [Fact]
    public async Task PostWebhooksSms_ReplyFromTheCustomer_RecordsItInTheOrder()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await _client.PostTwilioAsync("/webhooks/sms", ApiTestData.SmsReply());

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stored = await frontDesk.GetFromJsonAsync<OrderResponse>($"/orders/{order.Id}");
        var reply = Assert.Single(stored!.Communications);
        Assert.Equal("Incoming", reply.Direction);
        Assert.Equal(Examples.ReplyContent, reply.Content);
    }

    [Fact]
    public async Task PostWebhooksEmail_ReplyToAMessage_RecordsItInTheOrder()
    {
        // Arrange: an email from the order
        var (orderId, _, workshop) = await SendThroughTheLogAsync("Email");
        var sent = await workshop.GetFromJsonAsync<OrderResponse>($"/orders/{orderId}");

        // Act
        var response = await _client.PostMailgunEmailAsync(sent!.Communications.Single().Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var order = await workshop.GetFromJsonAsync<OrderResponse>($"/orders/{orderId}");
        var reply = order!.Communications.Single(c => c.Direction == "Incoming");
        Assert.Equal("Email", reply.Channel);
        Assert.Equal(Examples.ReplyContent, reply.Content);
    }

    [Fact]
    public async Task PostWebhooksSms_SameReplyTwice_RecordsItOnce()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();
        await _client.PostTwilioAsync("/webhooks/sms", ApiTestData.SmsReply());

        // Act
        var response = await _client.PostTwilioAsync("/webhooks/sms", ApiTestData.SmsReply());

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stored = await frontDesk.GetFromJsonAsync<OrderResponse>($"/orders/{order.Id}");
        Assert.Single(stored!.Communications);
    }

    [Fact]
    public async Task PostWebhooksSms_UnknownNumber_ReturnsOkAndRecordsNothing()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act: 200 OK, so Twilio does not try again
        var response = await _client.PostTwilioAsync("/webhooks/sms", ApiTestData.SmsReply(from: "+4711111111"));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stored = await frontDesk.GetFromJsonAsync<OrderResponse>($"/orders/{order.Id}");
        Assert.Empty(stored!.Communications);
    }

    [Theory]
    [InlineData("")]
    [InlineData("bm90IGEgc2lnbmF0dXJl")]
    public async Task PostWebhooksSms_MissingOrWrongSignature_ReturnsUnauthorizedAndRecordsNothing(string signature)
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act: "" leaves the header out
        var response = await _client.PostTwilioAsync("/webhooks/sms", ApiTestData.SmsReply(), signature);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var stored = await frontDesk.GetFromJsonAsync<OrderResponse>($"/orders/{order.Id}");
        Assert.Empty(stored!.Communications);
    }

    [Fact]
    public async Task PostWebhooksEmail_WrongSignature_ReturnsUnauthorizedAndRecordsNothing()
    {
        // Arrange
        var (orderId, _, workshop) = await SendThroughTheLogAsync("Email");
        var sent = await workshop.GetFromJsonAsync<OrderResponse>($"/orders/{orderId}");

        // Act: signed with another key
        var response = await _client.PostMailgunEmailAsync(sent!.Communications.Single().Id, validSignature: false);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var order = await workshop.GetFromJsonAsync<OrderResponse>($"/orders/{orderId}");
        Assert.DoesNotContain(order!.Communications, c => c.Direction == "Incoming");
    }

    [Fact]
    public async Task PostWebhooksEmailStatus_WithoutSignature_ReturnsUnauthorized()
    {
        // Act: the event without the signature object
        var response = await _client.PostAsJsonAsync("/webhooks/email/status",
            new Dictionary<string, object> { ["event-data"] = new { @event = "delivered" } });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
