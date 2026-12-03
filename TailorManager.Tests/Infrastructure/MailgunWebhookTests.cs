using TailorManager.Infrastructure;

namespace TailorManager.Tests;

// A webhook saved from Mailgun's inbound route (an email reply), with the signature Mailgun made with the signing key in ProviderSettings.
public class MailgunWebhookTests
{
    private const string MessageId = "3f2b8c1e-7a4d-4e9b-b6c5-2d8f1a0e9c73";
    private const string Timestamp = "1764500000";
    private const string Token = "c2f5a8e1b7d94f3a9e0b6d1c4a7f2e58";
    private const string SavedSignature = "d8d7dab09d63d550a8deec2dc5f9598b332ca3347a391a5230203c2f4965a13d";

    private static readonly Dictionary<string, string> SavedForm = new()
    {
        ["recipient"] = $"reply+{MessageId}@reply.example.com",
        ["sender"] = "anna@example.com",
        ["from"] = "Anna Hansen <anna@example.com>",
        ["subject"] = "Re: Ordre 1001",
        ["body-plain"] = "Ja, det er greit\n\nOn Mon, Nov 30, 2026, Skredderiet wrote:\n> Hei!",
        ["stripped-text"] = "Ja, det er greit",
        ["Message-Id"] = "<MG-1001>",
        ["timestamp"] = Timestamp,
        ["token"] = Token,
        ["signature"] = SavedSignature
    };

    [Fact]
    public void ReadEmail_SavedWebhook_ReadsTheReply()
    {
        // Act
        var email = MailgunWebhook.ReadEmail(SavedForm);

        // Assert: the text without the quoted message, and the id without the brackets
        Assert.Equal(Guid.Parse(MessageId), email.RepliedToMessageId);
        Assert.Equal(Examples.CustomerEmail, email.From);
        Assert.Equal(Examples.ReplyContent, email.Text);
        Assert.Equal(Examples.EmailProviderId, email.MessageId);
    }

    [Theory]
    [InlineData("mailgun-signing-key", SavedSignature, true)]
    [InlineData("another-key", SavedSignature, false)]
    [InlineData("mailgun-signing-key", "0000", false)]
    [InlineData("mailgun-signing-key", null, false)]
    public void HasValidSignature_SavedWebhook_ChecksItAgainstTheSigningKey(string signingKey, string? signature, bool expected)
    {
        // Act
        var valid = MailgunWebhook.HasValidSignature(signingKey, Timestamp, Token, signature);

        // Assert
        Assert.Equal(expected, valid);
    }
}
