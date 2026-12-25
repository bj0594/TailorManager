namespace TailorManager.Tests;

// The answers as the API tests read them. Add a field when a test checks it, with the name from the response in api.md.
public record CustomerResponse(Guid Id, string Name, string Phone, string Email, string Address);
public record CustomerExportResponse(CustomerResponse Customer, List<OrderResponse> Orders, DateTimeOffset ExportedAt);
public record OrderResponse(Guid Id, Guid CustomerId, Guid? RelatedOrderId, string WorkDescription, decimal InitialAgreedPrice, decimal CurrentAgreedPrice, decimal OutstandingBalance, string Status, List<OrderHistoryResponse> History, List<PaymentResponse> Payments,
    List<CustomerDecisionRequestResponse> CustomerDecisionRequests, List<FittingResponse> Fittings, List<CommunicationResponse> Communications,
    List<OrderLineResponse>? Lines = null, int OrderNumber = 0, bool IsCovered = false, DateOnly? DueDate = null,
    Guid? AssignedEmployeeId = null, string? AssignedEmployeeName = null, List<MeasurementResponse>? Measurements = null,
    List<SignatureResponse>? Signatures = null, List<InvoiceResponse>? Invoices = null, List<TimerResponse>? Timers = null);
public record TimerResponse(Guid Id, Guid ProductId, string ProductName, decimal PricePerHour, string EmployeeName, DateTimeOffset StartedAt, DateTimeOffset? StoppedAt,
    bool IsRunning, int Quarters, decimal Amount, Guid? DecisionRequestId);
public record SignatureResponse(Guid Id, string SignerName, DateTimeOffset SignedAt, string SignedText);
public record MeasurementResponse(Guid Id, string Name, decimal ValueCm, DateTimeOffset TakenAt, string? TakenByName);
public record OrderLineResponse(Guid Id, Guid? ProductId, string Description, int Quantity, decimal UnitPrice, decimal LineTotal);
public record OrderHistoryResponse(string? ActorDisplayName, string Type, string? Note, DateTimeOffset OccurredAt, string? FromStatus = null, string? ToStatus = null);
public record PaymentResponse(Guid Id, decimal Amount, string TransactionReference, Guid? InvoiceId = null, DateTimeOffset? PaidAt = null);
public record InvoiceResponse(Guid Id, string InvoiceNumber, string Description, decimal Amount, DateOnly DueDate, string Status, DateTimeOffset? PaidAt);
public record CustomerDecisionRequestResponse(Guid Id, string ProposedWorkChange, decimal? ProposedPriceAdjustment, string Status, Guid? ProductId = null);
public record FittingResponse(Guid Id, DateTimeOffset ScheduledAt, DateTimeOffset? CompletedAt, string? Outcome);
public record CommunicationResponse(Guid Id, string Channel, string Direction, string Source, string Content, string Outcome, DateTimeOffset OccurredAt,
    string? Address = null, string? Subject = null, string? ProviderMessageId = null);
public record ApprovalResponse(Guid Id, string Scope, string Method, string? DocumentReference, decimal? ApprovedAmount);
public record ProductResponse(Guid Id, string Name, string Kind, decimal Price, List<string> OrderTypes);
public record StatusCountResponse(string Status, int Payable, int Covered);
public record FittingOverviewResponse(Guid OrderId, int OrderNumber, string CustomerName, Guid FittingId, DateTimeOffset ScheduledAt, DateTimeOffset? CompletedAt);
public record WorkTimeReportResponse(List<OrderWorkTimeResponse> Orders, List<EmployeeWorkTimeResponse> Employees, double? AverageMinutes);
public record OrderWorkTimeResponse(Guid OrderId, int OrderNumber, string EmployeeName, double Minutes);
public record EmployeeWorkTimeResponse(string EmployeeName, int Orders, double AverageMinutes);
public record EmployeeResponse(Guid Id, string Username, string FirstName, string LastName, string Role, bool IsDeactivated);
public record NotificationResponse(Guid Id, Guid OrderId, int OrderNumber, string Type, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);
