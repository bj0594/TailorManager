namespace TailorManager.Infrastructure;

// The Mailgun account (appsettings section Mailgun). The replies come to reply+{messageId}@ReplyDomain,
// through a Mailgun route that posts them to /webhooks/email. SigningKey signs the webhooks. EU region by default (§6).
public record MailgunSettings(string ApiKey, string Domain, string FromAddress, string ReplyDomain, string SigningKey,
    string BaseUrl = "https://api.eu.mailgun.net");
