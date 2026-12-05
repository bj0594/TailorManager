namespace TailorManager.Core;

// The customer signs the order confirmation on the tablet, as the last step when the order is created (milestone 3).
public partial class OrderService
{
    public OrderSignature RecordSignature(Guid id, string signerName, string imagePngBase64, decimal? inspectionFee, User employee) =>
        throw new NotImplementedException();
}
