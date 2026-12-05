namespace TailorManager.Core;

// One of the customer's measurements on the order, in centimetres, like Brystvidde 92 (milestone 3).
// The measurements belong to the order, not the customer, because the size can change from one garment to the next (§6).
public class Measurement
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public decimal ValueCm { get; set; }

    // When it was taken, and by whom, shown like in the history ("Kari N.").
    public DateTimeOffset TakenAt { get; set; }
    public string? TakenByName { get; set; }
}
