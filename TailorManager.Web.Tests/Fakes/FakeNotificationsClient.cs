using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Answers like GET /notifications, and remembers which ones were marked read. The tests fill Items.
public class FakeNotificationsClient : INotificationsClient
{
    public List<NotificationDto> Items { get; } = [];
    public List<Guid> ReadIds { get; } = [];

    public Task<List<NotificationDto>> ListNotificationsAsync() => Task.FromResult(Items.ToList());

    public Task MarkReadAsync(Guid id)
    {
        ReadIds.Add(id);
        var index = Items.FindIndex(n => n.Id == id);
        if (index >= 0)
        {
            Items[index] = Items[index] with { ReadAt = DateTimeOffset.Now };
        }
        return Task.CompletedTask;
    }
}
