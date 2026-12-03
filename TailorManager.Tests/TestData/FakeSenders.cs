using TailorManager.Core;

namespace TailorManager.Tests;

// SMS and email senders that only remember what they sent, for the Core tests.
// Refuse = true makes the next messages fail, like a provider that says no.
public class FakeSmsSender : ISmsSender
{
    public List<(string To, string Text)> Sent { get; } = [];
    public bool Refuse { get; set; }

    public Task<string> SendAsync(string to, string text)
    {
        if (Refuse)
        {
            throw new MessageNotSentException("The provider refused the SMS.");
        }
        Sent.Add((to, text));
        return Task.FromResult($"SM-OUT-{Sent.Count}");
    }
}

public class FakeEmailSender : IEmailSender
{
    public List<(string To, string Subject, string Text, Guid MessageId)> Sent { get; } = [];
    public bool Refuse { get; set; }

    public Task<string> SendAsync(string to, string subject, string text, Guid messageId)
    {
        if (Refuse)
        {
            throw new MessageNotSentException("The provider refused the email.");
        }
        Sent.Add((to, subject, text, messageId));
        return Task.FromResult($"MG-OUT-{Sent.Count}");
    }
}
