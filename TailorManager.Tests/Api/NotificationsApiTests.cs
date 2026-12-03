using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// GET /notifications and PATCH /notifications/{notificationId}/read (api.md, milestone 2).
public class NotificationsApiTests : ApiTestBase
{
    [Fact]
    public async Task GetNotifications_OneForMe_ReturnsOnlyThat()
    {
        // Arrange: a notification for Ola, and one for someone else
        var workshop = await _factory.LogInAsWorkshopAsync();
        var mine = AddNotification("ola");
        AddNotificationFor(Guid.NewGuid());

        // Act
        var response = await workshop.GetAsync("/notifications");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(mine.Id, Assert.Single((await response.Content.ReadFromJsonAsync<List<NotificationResponse>>())!).Id);
    }

    // A notification for the logged-in user with the username, straight into the fake repository.
    private Notification AddNotification(string username) =>
        AddNotificationFor(_factory.Services.GetRequiredService<IUserRepository>().GetByUsername(username)!.Id);

    private Notification AddNotificationFor(Guid employeeId)
    {
        var notification = TestData.NewNotification(employeeId, DateTimeOffset.UtcNow);
        _factory.Services.GetRequiredService<INotificationRepository>().Add(notification);
        return notification;
    }

    [Fact]
    public async Task GetNotifications_NoToken_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/notifications");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PatchNotificationsRead_MyNotification_ReturnsItRead()
    {
        // Arrange
        var workshop = await _factory.LogInAsWorkshopAsync();
        var mine = AddNotification("ola");

        // Act
        var response = await workshop.PatchAsync($"/notifications/{mine.Id}/read", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull((await response.Content.ReadFromJsonAsync<NotificationResponse>())!.ReadAt);
    }

    [Fact]
    public async Task PatchNotificationsRead_AnotherEmployeesNotification_ReturnsNotFound()
    {
        // Arrange: Kari's notification, marked by Ola
        var workshop = await _factory.LogInAsWorkshopAsync();
        await _factory.LogInAsFrontDeskAsync();
        var karis = AddNotification("kari");

        // Act
        var response = await workshop.PatchAsync($"/notifications/{karis.Id}/read", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
