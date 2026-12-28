using TailorManager.Core;

namespace TailorManager.Tests;

// The rule for a password, at the registration and when the admin gives a new one.
public class PasswordRuleTests
{
    [Fact]
    public void Require_SevenCharacters_Throws()
    {
        // Act
        var ex = Assert.Throws<ArgumentException>(() => PasswordRule.Require("Kort-12"));

        // Assert
        Assert.Equal("The password must be at least 8 characters.", ex.Message);
    }
}
