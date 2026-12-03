using TailorManager.Core;

namespace TailorManager.Api;

// Sends the queued messages in the background (§3): every Messaging:DispatchIntervalSeconds (30 by default).
// 0 turns it off, like in the tests. Each round gets its own scope, so it has its own DbContext.
// A round that fails (the database is down) is logged, and the next round tries again.
public class MessageDispatcher(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<MessageDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var seconds = configuration.GetValue("Messaging:DispatchIntervalSeconds", 30);
        if (seconds <= 0)
        {
            return;
        }
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(seconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var sent = await scope.ServiceProvider.GetRequiredService<MessageService>().SendQueuedAsync();
                if (sent > 0)
                {
                    logger.LogInformation("Sent {Count} queued messages.", sent);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "Could not send the queued messages.");
            }
        }
    }
}
