using TailorManager.Web.Components.Orders;

namespace TailorManager.Web.Tests;

// The status as the employees read it (milestone 3): words with spaces, not the name in the code.
public class StatusIconsTests
{
    [Theory]
    [InlineData("Submitted", "Submitted")]
    [InlineData("InProgress", "In progress")]
    [InlineData("WaitingForCustomer", "Waiting for customer")]
    [InlineData("WaitingForFitting", "Waiting for fitting")]
    [InlineData("ReadyForPickup", "Ready for pickup")]
    [InlineData("Delivered", "Delivered")]
    [InlineData("Cancelled", "Cancelled")]
    public void Label_EveryStatus_IsInWords(string status, string label)
    {
        // Act + Assert
        Assert.Equal(label, StatusIcons.Label(status));
    }
}
