namespace TailorManager.Core;

// What the order is for (§4). A reclamation is always covered, and linked to an earlier order (§6).
public enum OrderType
{
    NewGarment,
    Repair,
    Reclamation
}
