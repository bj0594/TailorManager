using System.Net.Http.Json;

namespace TailorManager.Web.Api;

// Calls /notifications over HTTP. The pages only know INotificationsClient.
public class NotificationsClient : INotificationsClient
{
    private readonly HttpClient _http;

    public NotificationsClient(HttpClient http, TokenStore tokens)
    {
        _http = http;
        _http.UseToken(tokens);
    }

    public async Task<List<NotificationDto>> ListNotificationsAsync() =>
        await _http.GetFromJsonAsync<List<NotificationDto>>("notifications") ?? [];

    public Task MarkReadAsync(Guid id) =>
        _http.PatchAsync($"notifications/{id}/read", null).EnsureSuccessAsync();
}
