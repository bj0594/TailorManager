namespace TailorManager.Web.Components.Orders;

// The order page tells the menu that an order changed, since an action can move the order to another queue.
public class OrderChanges
{
    public event Action? Changed;

    public void Notify() => Changed?.Invoke();
}
