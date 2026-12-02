namespace TailorManager.Core;

// One row in the queues on the Workshop start page (§4): how many orders have the status, payable and covered.
public record StatusCount(OrderStatus Status, int Payable, int Covered);
