using TailorManager.Core;
using TailorManager.Web.Api;

namespace TailorManager.Web.Demo;

// The logged-in employee's notifications without the API, for the live demo, like NotificationsController.
public class DemoNotificationsClient : INotificationsClient
{
    private readonly DemoShop _shop;
    private readonly TokenStore _tokens;

    public DemoNotificationsClient(DemoShop shop, TokenStore tokens)
    {
        _shop = shop;
        _tokens = tokens;
    }

    // The logged-in employee, who the history shows.
    private User Employee => _shop.Employee(_tokens);

    public Task<List<NotificationDto>> ListNotificationsAsync() =>
        DemoApi.Answer<List<NotificationDto>>(() => _shop.Notifications.ListNotifications(Employee));

    public Task MarkReadAsync(Guid id) =>
        DemoApi.Run(() => _shop.Notifications.MarkRead(id, Employee));
}
