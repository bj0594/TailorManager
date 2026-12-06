using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// InitialApprovalForm, InspectionFeeForm and ApprovalList on the order page. RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_RecordInitialApproval_ShowsTheSignedForm()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder();
        var page = RenderOrder(order);

        // Act
        page.Find("form.initialapproval input.documentreference").Change(Examples.ApprovalDocumentReference);
        page.Find("form.initialapproval").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, "SignedForm", (string?)Examples.ApprovalDocumentReference), _orders.InitialApprovals);
            Assert.Contains(Examples.ApprovalDocumentReference, page.Find("ul.approvals").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_Approvals_AreShownInWordsWithoutTheSignaturesId()
    {
        // Arrange: the order confirmation signed on the tablet, which refers to the signature by its id
        var signature = new SignatureDto(Guid.NewGuid(), Examples.CustomerName, DateTimeOffset.Now, "The order");
        var approval = new CustomerApprovalDto(Guid.NewGuid(), "InitialOrder", "SignedForm", signature.Id.ToString(), 650m);
        var order = TestDtos.NewOrder() with { Signatures = [signature], CustomerApprovals = [approval] };

        // Act
        var page = RenderOrder(order);

        // Assert
        var line = Assert.Single(page.FindAll("ul.approvals li")).TextContent;
        Assert.Contains("The order, signed on the tablet, 650 kr", line);
        Assert.DoesNotContain(signature.Id.ToString(), line);
    }

    [Fact]
    public void OrderDetailsPage_RecordInspectionFee_ShowsTheAgreement()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder();
        var page = RenderOrder(order);

        // Act
        page.Find("form.inspectionfee input.feeamount").Change(Examples.InspectionFeeAmount.ToString());
        page.Find("form.inspectionfee input.feedocument").Change(Examples.InspectionFeeDocumentReference);
        page.Find("form.inspectionfee").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, Examples.InspectionFeeAmount, Examples.InspectionFeeDocumentReference), _orders.InspectionFeeAgreements);
            Assert.Contains(Examples.InspectionFeeDocumentReference, page.Find("ul.approvals").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_Signed_ShowsTheSignatureAndTheSignedText()
    {
        // Arrange: Anna signed when the order was created
        var signature = new SignatureDto(Guid.NewGuid(), Examples.CustomerName, DateTimeOffset.Now, "Ordrebekreftelse, ordre 1001");
        var order = TestDtos.NewOrder() with { Signatures = [signature] };

        // Act
        var page = RenderOrder(order);

        // Assert: the picture from the API, who signed, and the text they signed
        page.WaitForAssertion(() =>
            Assert.Equal($"data:image/png;base64,{Examples.SignaturePng}", page.Find("img.signature").GetAttribute("src")));
        Assert.Contains(Examples.CustomerName, page.Find(".signatures").TextContent);
        Assert.Contains("Ordrebekreftelse, ordre 1001", page.Find(".signatures .signed-text").TextContent);
    }
}
