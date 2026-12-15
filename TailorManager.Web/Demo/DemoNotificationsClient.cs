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

    public Task<List<NotificationDto>> ListNotificationsAsync() =>
        throw new NotImplementedException();

    public Task MarkReadAsync(Guid id) =>
        throw new NotImplementedException();
}
