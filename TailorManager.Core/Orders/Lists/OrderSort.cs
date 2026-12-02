namespace TailorManager.Core;

// The order of a list of orders (§4). DueDate leaves out the Delivered orders, and puts the ones without a due date last.
public enum OrderSort
{
    Oldest,
    Newest,
    DueDate
}
