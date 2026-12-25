namespace TailorManager.Core;

// The work times for the admin's tracking page (milestone 4).
public partial class OrderService
{
    public WorkTimeReport GetWorkTimes() => new([], [], null);
}
