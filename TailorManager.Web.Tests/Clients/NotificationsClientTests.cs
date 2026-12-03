using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Tests the real client against answers the test gives it, so no API has to run.
public class NotificationsClientTests
{
    private readonly StubHttpMessageHandler _handler = new();
    private readonly NotificationsClient _client;

    public NotificationsClientTests()
    {
        _client = new NotificationsClient(_handler.CreateHttpClient(), new TokenStore());
    }

    [Fact]
    public async Task ListNotificationsAsync_Always_GetsThem()
    {
        // Arrange
        var notification = new NotificationDto(Guid.NewGuid(), Guid.NewGuid(), Examples.FirstOrderNumber, "CustomerReplied", DateTimeOffset.Now, null);
        _handler.Respond("/notifications", TestDtos.ToJson(new[] { notification }));

        // Act
        var result = await _client.ListNotificationsAsync();

        // Assert
        _handler.AssertSent(HttpMethod.Get, "/notifications");
        Assert.Equal(notification.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task MarkReadAsync_Always_PatchesIt()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/notifications/{id}/read", "{}");

        // Act
        await _client.MarkReadAsync(id);

        // Assert
        _handler.AssertSent(HttpMethod.Patch, $"/notifications/{id}/read");
    }
}
