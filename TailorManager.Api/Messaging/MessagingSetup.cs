using TailorManager.Core;
using TailorManager.Infrastructure;

namespace TailorManager.Api;

// The SMS and email senders, and MessageService (§6). Twilio and Mailgun when their settings are there
// (user secrets while developing, environment variables in Docker), and otherwise the senders that only log.
// The settings are read when a sender is made, not at startup, so the tests can clear them (TestApiFactory).
public static class MessagingSetup
{
    public static IServiceCollection AddMessaging(this IServiceCollection services)
    {
        services.AddHttpClient();
        services.AddScoped<ISmsSender>(provider =>
        {
            var twilio = provider.GetRequiredService<IConfiguration>().GetSection("Twilio");
            return string.IsNullOrEmpty(twilio["AccountSid"])
                ? ActivatorUtilities.CreateInstance<LoggingSmsSender>(provider)
                : new TwilioSmsSender(provider.GetRequiredService<IHttpClientFactory>().CreateClient(),
                    new TwilioSettings(twilio["AccountSid"]!, twilio["AuthToken"]!, twilio["FromNumber"]!, twilio["StatusCallbackUrl"]));
        });
        services.AddScoped<IEmailSender>(provider =>
        {
            var mailgun = provider.GetRequiredService<IConfiguration>().GetSection("Mailgun");
            return string.IsNullOrEmpty(mailgun["ApiKey"])
                ? ActivatorUtilities.CreateInstance<LoggingEmailSender>(provider)
                : new MailgunEmailSender(provider.GetRequiredService<IHttpClientFactory>().CreateClient(),
                    new MailgunSettings(mailgun["ApiKey"]!, mailgun["Domain"]!, mailgun["FromAddress"]!, mailgun["ReplyDomain"]!,
                        mailgun["SigningKey"]!, mailgun["BaseUrl"] ?? "https://api.eu.mailgun.net"));
        });
        services.AddScoped<MessageService>();
        services.AddHostedService<MessageDispatcher>();
        return services;
    }
}
