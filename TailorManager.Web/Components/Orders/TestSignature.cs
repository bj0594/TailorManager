namespace TailorManager.Web.Components.Orders;

// IsOn shows the "Use a test signature" button in the new order window, so an order can be made without drawing.
// On in the live demo, and when appsettings.json has "TestSignature": true (Program.cs).
public record TestSignature(bool IsOn);
