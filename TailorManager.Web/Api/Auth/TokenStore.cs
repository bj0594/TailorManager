namespace TailorManager.Web.Api;

// Holds the logged-in user's token for this browser tab.
public class TokenStore
{
    public string? Token { get; set; }

    // The part of the website the user sees: their role, or for an admin the part they picked in the menu
    // (Admin, FrontDesk or Workshop). The pages show what this part can do.
    public string? Role { get; set; }

    // True when the account is an admin, who can switch between the three parts. The API lets the admin do all of it.
    public bool IsAdmin { get; set; }

    // The logged-in employee's work email, as the API stores it. The employees page has no Deactivate on their own row.
    public string? Username { get; set; }

    // The logged-in employee's id. The order page has no Take the order on an order that is theirs already.
    public Guid? UserId { get; set; }

    public bool IsLoggedIn => Token is not null;
}
