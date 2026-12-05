namespace TailorManager.Core;

// The customer signs the order confirmation on the tablet, as the last step when the order is created (milestone 3).
// The signature becomes the initial approval, like the signed paper form (OrderService.Approvals.cs): the approval's
// document reference is the signature's id, so the website can show the signature from the approval.
public partial class OrderService
{
    public OrderSignature RecordSignature(Guid id, string signerName, string imagePngBase64, decimal? inspectionFee, User employee)
    {
        var order = GetOrder(id);
        RequireText(signerName, "The signer's name is required.");
        var image = ToPng(imagePngBase64);
        var signature = new OrderSignature
        {
            Id = Guid.NewGuid(),
            SignerName = signerName.Trim(),
            SignedAt = _clock.GetUtcNow(),
            SignedText = MessageTexts.OrderConfirmation(CustomerOf(order), order, inspectionFee),
            Image = image
        };
        order.Signatures.Add(signature);

        // The signature is the signed form: for the order, and for the inspection fee when there is one.
        AddInitialApproval(order, ApprovalMethod.SignedForm, signature.Id.ToString(), employee);
        if (inspectionFee is { } fee and > 0)
        {
            AddInspectionFeeAgreement(order, fee, signature.Id.ToString(), employee);
        }
        Save(order);
        return signature;
    }

    // The signature must be a PNG picture: every PNG file starts with the same eight bytes.
    private static byte[] ToPng(string imagePngBase64)
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(imagePngBase64);
        }
        catch (FormatException)
        {
            bytes = [];
        }
        if (bytes.Length < PngStart.Length || !bytes.AsSpan(0, PngStart.Length).SequenceEqual(PngStart))
        {
            throw new ArgumentException("The signature must be a PNG picture.");
        }
        return bytes;
    }

    private static readonly byte[] PngStart = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
}
