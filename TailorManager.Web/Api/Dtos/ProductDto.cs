namespace TailorManager.Web.Api;

// One product or service in the fixed list, as GET /products sends it (api.md).
public record ProductDto(Guid Id, string Name, string Kind, decimal Price, List<string> OrderTypes);
