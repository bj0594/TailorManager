using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TailorManager.Web.Demo;

// What the API does around each call, for the demo clients: the answer becomes the JSON the API sends, and is read back
// into the DTO like the real clients read it, so the pages get the same fields. An error from Core becomes the
// HttpRequestException the real clients throw (DomainExceptionFilter in the API, EnsureSuccessAsync in the website).
public static class DemoApi
{
    // The API's JSON: camelCase, and the enums as text (Program.cs in the API).
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static Task<T> Answer<T>(Func<object> action) =>
        Value(() => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(action(), Json), Json)!);

    // The answer as the text the API sends, like the export of a customer.
    public static Task<string> AnswerText(Func<object> action) =>
        Value(() => JsonSerializer.Serialize(action(), Json));

    // A call whose answer the client does not read.
    public static Task Run(Action action) =>
        Value(() =>
        {
            action();
            return true;
        });

    // Runs the call, and turns an error from Core into the status code and the message the API answers with.
    public static Task<T> Value<T>(Func<T> action)
    {
        try
        {
            return Task.FromResult(action());
        }
        catch (Exception ex) when (StatusFor(ex) is not null)
        {
            throw new HttpRequestException(ex.Message, null, StatusFor(ex));
        }
    }

    // The same status codes as DomainExceptionFilter in the API.
    private static HttpStatusCode? StatusFor(Exception ex) => ex switch
    {
        KeyNotFoundException => HttpStatusCode.NotFound,
        InvalidOperationException => HttpStatusCode.Conflict,
        ArgumentException => HttpStatusCode.BadRequest,
        _ => null
    };
}
