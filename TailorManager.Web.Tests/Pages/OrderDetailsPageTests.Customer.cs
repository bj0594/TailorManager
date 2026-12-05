using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// The customer in the column to the right: the contact details, the correction, and the measurements (milestone 3).
// RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_FrontDeskCorrectsTheCustomer_SavesAndShowsIt()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder();
        var page = RenderOrder(order);

        // Act: Anna has a new phone number
        page.Find("button.edit-customer").Click();
        page.Find("#edit-phone").Change(Examples.CorrectedPhone);
        page.Find("form.edit-customer").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Equal(Examples.CorrectedPhone, _customers.Items.Single(c => c.Id == order.CustomerId).Phone);
            Assert.Contains(Examples.CorrectedPhone, page.Find(".customer").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_WithMeasurements_ShowsThemWithTheCustomer()
    {
        // Arrange
        var order = TestDtos.NewOrder() with
        {
            Measurements = [new MeasurementDto(Guid.NewGuid(), Examples.MeasurementName, Examples.MeasurementValue, DateTimeOffset.Now, "Kari N.")]
        };

        // Act
        var page = RenderOrder(order);

        // Assert: in the column to the right, with the contact details
        Assert.Contains("Brystvidde: 92 cm", page.Find("aside.details .measurements li").TextContent);
    }
}
