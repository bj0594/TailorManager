using Bunit;
using TailorManager.Web.Components.Customers;

namespace TailorManager.Web.Tests;

// The window with the customer form, opened from the FrontDesk menu (§5, The new customer window).
// The tests were on the start page, where the form was in milestone 1.
public class NewCustomerWindowTests : PageTestContext
{
    [Fact]
    public void NewCustomerWindow_AddCustomer_SendsItToTheApi()
    {
        // Arrange
        var window = Render<NewCustomerWindow>();

        // Act
        window.Find("#name").Change(Examples.CustomerName);
        window.Find("#email").Change(Examples.CustomerEmail);
        window.Find("#phone").Change(Examples.CustomerPhone);
        window.Find("#address").Change(Examples.CustomerAddress);
        window.Find("form").Submit();

        // Assert
        window.WaitForAssertion(() => Assert.Single(_customers.Items));
    }

    [Fact]
    public void NewCustomerWindow_AddCustomerWithoutPhone_ShowsTheMissingField()
    {
        // Arrange
        var window = Render<NewCustomerWindow>();

        // Act: everything but the phone number
        window.Find("#name").Change(Examples.CustomerName);
        window.Find("#email").Change(Examples.CustomerEmail);
        window.Find("#address").Change(Examples.CustomerAddress);
        window.Find("form").Submit();

        // Assert
        window.WaitForAssertion(() => Assert.Contains("The phone is required.", window.Find(".error").TextContent));
        Assert.Empty(_customers.Items);
    }

    [Fact]
    public void NewCustomerWindow_AddCustomerRejected_ShowsTheMessage()
    {
        // Arrange: the API says no, with its message
        _customers.Fail = new HttpRequestException("The storage is unavailable.");
        var window = Render<NewCustomerWindow>();

        // Act
        window.Find("#name").Change(Examples.CustomerName);
        window.Find("#phone").Change(Examples.CustomerPhone);
        window.Find("#email").Change(Examples.CustomerEmail);
        window.Find("#address").Change(Examples.CustomerAddress);
        window.Find("form").Submit();

        // Assert
        window.WaitForAssertion(() => Assert.Contains("The storage is unavailable.", window.Find(".error").TextContent));
    }

    [Fact]
    public void NewCustomerWindow_WithoutEmailAndAddress_AddsTheCustomer()
    {
        // Arrange
        var window = Render<NewCustomerWindow>();

        // Act: only the name and the phone number
        window.Find("#name").Change(Examples.CustomerName);
        window.Find("#phone").Change(Examples.CustomerPhone);
        window.Find("form").Submit();

        // Assert
        window.WaitForAssertion(() => Assert.Equal("", Assert.Single(_customers.Items).Email));
    }

    [Fact]
    public void NewCustomerWindow_Added_SaysSoInsteadOfTheForm()
    {
        // Arrange
        var window = Render<NewCustomerWindow>();

        // Act
        window.Find("#name").Change(Examples.CustomerName);
        window.Find("#phone").Change(Examples.CustomerPhone);
        window.Find("form").Submit();

        // Assert: the window says the customer is there, and Close closes it
        window.WaitForAssertion(() =>
        {
            Assert.Contains($"{Examples.CustomerName} is added.", window.Find(".success").TextContent);
            Assert.Empty(window.FindAll("form"));
            Assert.NotNull(window.Find("button.done"));
        });
    }
}
