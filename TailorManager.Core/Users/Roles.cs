namespace TailorManager.Core;

// The roles a user can have. The same text is in the token and in api.md.
public static class Roles
{
    public const string Workshop = "Workshop";
    public const string FrontDesk = "FrontDesk";

    // The owner of the shop: everything FrontDesk and Workshop can do, and the admin pages (employees, the work times).
    public const string Admin = "Admin";

    // For [Authorize(Roles = ...)]: a comma between the roles lets any of them in.
    public const string FrontDeskOrAdmin = FrontDesk + "," + Admin;
    public const string WorkshopOrAdmin = Workshop + "," + Admin;
}
