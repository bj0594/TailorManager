namespace TailorManager.Web.Api;

// The logged-in employee's notifications, for the Workshop start page. NotificationsClient calls the API.
public interface INotificationsClient
{
    Task<List<NotificationDto>> ListNotificationsAsync();
    Task MarkReadAsync(Guid id);
}
