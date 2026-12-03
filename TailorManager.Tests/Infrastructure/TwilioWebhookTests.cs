using System.Web;
using TailorManager.Infrastructure;

namespace TailorManager.Tests;

// A webhook saved from Twilio (an SMS reply), with the signature Twilio made for it with the auth token in ProviderSettings.
public class TwilioWebhookTests
{
    private const string Url = "https://tailor.example.com/webhooks/sms";
    private const string SavedBody = "ToCountry=NO&SmsMessageSid=SM-1001&NumMedia=0&SmsSid=SM-1001&SmsStatus=received&Body=Ja%2C+det+er+greit"
        + "&FromCountry=NO&To=%2B4740000000&NumSegments=1&MessageSid=SM-1001&AccountSid=AC-test&From=%2B4798765432&ApiVersion=2010-04-01";
    private const string SavedSignature = "f5qvvaFcz/wRcdYsmrAfBoQPr6s=";

    private static IReadOnlyDictionary<string, string> Form()
    {
        var form = HttpUtility.ParseQueryString(SavedBody);
        return form.AllKeys.ToDictionary(key => key!, key => form[key]!);
    }

    [Fact]
    public void ReadSms_SavedWebhook_ReadsTheReply()
    {
        // Act
        var sms = TwilioWebhook.ReadSms(Form());

        // Assert
        Assert.Equal("+4798765432", sms.From);
        Assert.Equal(Examples.ReplyContent, sms.Body);
        Assert.Equal(Examples.SmsProviderId, sms.MessageSid);
    }

    [Theory]
    [InlineData("twilio-auth-token", SavedSignature, true)]
    [InlineData("another-token", SavedSignature, false)]
    [InlineData("twilio-auth-token", "bm90IGEgc2lnbmF0dXJl", false)]
    [InlineData("twilio-auth-token", null, false)]
    public void HasValidSignature_SavedWebhook_ChecksItAgainstTheAuthToken(string authToken, string? signature, bool expected)
    {
        // Act
        var valid = TwilioWebhook.HasValidSignature(authToken, Url, Form(), signature);

        // Assert
        Assert.Equal(expected, valid);
    }
}
