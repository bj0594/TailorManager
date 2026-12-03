using System.Net;
using System.Text;

namespace TailorManager.Tests;

// Answers every request with the status and JSON the test gives it, and remembers the requests and their bodies.
// For the provider senders in Infrastructure, so no test calls Twilio or Mailgun:
//   var handler = new StubHttpMessageHandler(HttpStatusCode.Created, """{ "sid": "SM-OUT-1" }""");
//   var sender = new TwilioSmsSender(new HttpClient(handler), ProviderSettings.Twilio);
public class StubHttpMessageHandler(HttpStatusCode status, string json) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];
    public List<string?> Bodies { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        Bodies.Add(request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken));
        return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
