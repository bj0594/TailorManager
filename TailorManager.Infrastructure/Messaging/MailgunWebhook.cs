namespace TailorManager.Infrastructure;

// Reads what Mailgun posts to the webhooks, and checks that Mailgun sent it (timestamp, token and signature).
public static class MailgunWebhook
{
    // The reply in the form Mailgun's route posts to /webhooks/email. stripped-text is the reply without the quoted message.
    // The message id it replies to is in the address: reply+{id}@ReplyDomain (MailgunEmailSender).
    public static IncomingEmail ReadEmail(IReadOnlyDictionary<string, string> form)
    {
        var recipient = form.GetValueOrDefault("recipient", "");
        var plus = recipient.IndexOf('+');
        var at = recipient.IndexOf('@');
        Guid? repliedTo = plus >= 0 && at > plus && Guid.TryParse(recipient[(plus + 1)..at], out var id) ? id : null;
        return new IncomingEmail(repliedTo, form["sender"], form.GetValueOrDefault("stripped-text", ""), form["Message-Id"].Trim('<', '>'));
    }

    public static bool HasValidSignature(string signingKey, string? timestamp, string? token, string? signature) =>
        throw new NotImplementedException();
}
