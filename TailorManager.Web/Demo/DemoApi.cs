using System.Text.Json;
using System.Text.Json.Serialization;

namespace TailorManager.Web.Demo;

// What the API does around each call, for the demo clients: the answer becomes the JSON the API sends, and is read back
// into the DTO like the real clients read it, so the pages get the same fields.
public static class DemoApi
{
    // The API's JSON: camelCase, and the enums as text (Program.cs in the API).
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static Task<T> Answer<T>(Func<object> action) =>
        Task.FromResult(JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(action(), Json), Json)!);
}
