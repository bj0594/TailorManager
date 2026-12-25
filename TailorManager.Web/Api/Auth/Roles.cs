namespace TailorManager.Web.Api;

// The roles the API puts in the token. The same text as in api.md.
public static class Roles
{
    public const string FrontDesk = "FrontDesk";
    public const string Workshop = "Workshop";
    public const string Admin = "Admin";

    // The start page of each part, without a slash first, so the address stays under the base href (/TailorManager/ on GitHub Pages).
    public static string StartPage(string? role) => role switch
    {
        Workshop => "workshop",
        Admin => "admin",
        _ => "front-desk"
    };
}
