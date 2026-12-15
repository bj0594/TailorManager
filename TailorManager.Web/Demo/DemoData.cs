using TailorManager.Core;
using Roles = TailorManager.Web.Api.Roles;

namespace TailorManager.Web.Demo;

// The shop the live demo starts with: the same as the API's demo data (TailorManager.Api/Demo/DemoData.cs).
// Program.cs fills it each time the page loads, so a reload starts the demo over.
public static class DemoData
{
    public const string FrontDeskEmail = "kari@tailor.no";
    public const string WorkshopEmail = "ola@tailor.no";
    public const string Password = "Demo-1234";

    public static void Fill(DemoShop shop)
    {
        AddEmployee(shop, FrontDeskEmail, "Kari", "Nordmann", Roles.FrontDesk);
        AddEmployee(shop, WorkshopEmail, "Ola", "Hansen", Roles.Workshop);
    }

    private static User AddEmployee(DemoShop shop, string email, string firstName, string lastName, string role)
    {
        var user = new User { Id = Guid.NewGuid(), Username = email, PasswordHash = DemoAuthClient.Hash(Password), FirstName = firstName, LastName = lastName, Role = role };
        shop.Users.Add(user);
        return user;
    }
}
