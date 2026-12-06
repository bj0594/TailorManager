using Bunit;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Pages.Orders;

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

    [Fact]
    public void OrderDetailsPage_RecordMeasurement_SendsItAndShowsIt()
    {
        // Arrange: Ola measures at a fitting
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder();
        var page = RenderOrder(order);

        // Act
        page.Find("#measurement-name").Change(Examples.MeasurementName);
        page.Find("#measurement-value").Change(Examples.MeasurementValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
        page.Find("form.measurement").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, Examples.MeasurementName, Examples.MeasurementValue), _orders.RecordedMeasurements);
            Assert.Contains("Brystvidde: 92 cm", page.Find(".measurements li").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_ExportCustomer_SavesTheJsonAsAFile()
    {
        // Arrange: Anna asks for what the shop has stored about her
        _tokens.Role = Roles.FrontDesk;
        JSInterop.SetupVoid("saveTextFile", _ => true);
        var order = TestDtos.NewOrder();
        var page = RenderOrder(order);

        // Act
        page.Find("button.export-customer").Click();

        // Assert: the browser saves the JSON as a file
        page.WaitForAssertion(() =>
        {
            var save = JSInterop.VerifyInvoke("saveTextFile");
            Assert.Equal($"customer-{order.CustomerId}.json", save.Arguments[0]);
            Assert.Contains(Examples.CustomerName, (string)save.Arguments[1]!);
        });
    }

    [Fact]
    public void OrderDetailsPage_AnonymizeCustomer_AsksFirstAndThenAnonymizes()
    {
        // Arrange: Anna's order is delivered, and she asks to be deleted
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder() with { Status = "Delivered" };
        var page = RenderOrder(order);

        // Act: the first click only asks
        page.Find("button.anonymize-customer").Click();
        Assert.Empty(_customers.Anonymized);
        page.Find("button.confirm-anonymize").Click();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains(order.CustomerId, _customers.Anonymized);
            Assert.Contains("Anonymized customer", page.Find(".customer").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_CustomerWithoutEmail_ShowsNoEmptyComma()
    {
        // Arrange: a customer with only a name and a phone (milestone 3)
        var order = TestDtos.NewOrder();
        _orders.Items.Add(order);
        _customers.Items.Add(TestDtos.NewCustomer() with { Id = order.CustomerId, Email = "", Address = "" });

        // Act
        var page = Render<OrderDetailsPage>(p => p.Add(x => x.Id, order.Id));

        // Assert
        page.WaitForAssertion(() => Assert.Equal($"{Examples.CustomerName}, {Examples.CustomerPhone}", page.Find(".customer").TextContent.Trim()));
    }
}
