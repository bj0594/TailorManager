namespace TailorManager.Core;

// A password the shop accepts: at least 8 characters (milestone 4). The registration and a new password from the admin
// use the same rule, in the API (AuthService, EmployeeService) and in the demo.
public static class PasswordRule
{
    public const int MinimumLength = 8;

    // What is wrong with the password, or null when it is fine.
    public static string? Problem(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return "The password is required.";
        }
        return password.Length < MinimumLength ? $"The password must be at least {MinimumLength} characters." : null;
    }

    public static void Require(string password)
    {
        if (Problem(password) is { } problem)
        {
            throw new ArgumentException(problem);
        }
    }
}
