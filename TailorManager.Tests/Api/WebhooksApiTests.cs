using System.Net;
using System.Net.Http.Json;

namespace TailorManager.Tests;

// POST /webhooks/... (api.md, milestone 2): what Twilio and Mailgun post to the API, signed instead of a token.
public class WebhooksApiTests : ApiTestBase
{
    // An SMS (or email) from the order, sent through the sender that only logs, and the id it got.
    private async Task<(Guid OrderId, string ProviderId, HttpClient Workshop)> SendSmsAsync(string channel = "SMS")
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
        var (orderId, providerId, workshop) = await SendSmsAsync();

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
        var (orderId, providerId, workshop) = await SendSmsAsync("Email");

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
        var (orderId, _, workshop) = await SendSmsAsync("Email");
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
}
