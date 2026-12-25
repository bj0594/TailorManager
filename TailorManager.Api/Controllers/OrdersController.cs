using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TailorManager.Api.Auth;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Api.Controllers;

// The order endpoints, in the same order as in api.md. POST /orders and the two approvals answer 201 Created,
// every other action 200 OK with the order. The errors from Core become 404, 409, 400 and 503 in DomainExceptionFilter.
[ApiController]
[Route("orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly OrderService _service;
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _configuration;

    public OrdersController(OrderService service, IUserRepository userRepository, IConfiguration configuration)
    {
        _service = service;
        _userRepository = userRepository;
        _configuration = configuration;
    }

    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPost]
    public IActionResult Create(CreateOrderRequest request)
    {
        var order = _service.AddOrder(request.CustomerId, request.Type, request.WorkDescription, request.Lines, request.RelatedOrderId, request.DueDate, CurrentEmployee());
        return Created($"/orders/{order.Id}", order);
    }

    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPost("{orderId}/approvals")]
    public IActionResult RecordInitialApproval(Guid orderId, RecordInitialApprovalRequest request)
    {
        var approval = _service.RecordInitialApproval(orderId, request.Method, request.DocumentReference, CurrentEmployee());
        return Created($"/orders/{orderId}", approval);
    }

    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPost("{orderId}/inspection-fee-agreements")]
    public IActionResult RecordInspectionFeeAgreement(Guid orderId, RecordInspectionFeeAgreementRequest request)
    {
        var approval = _service.RecordInspectionFeeAgreement(orderId, request.Amount, request.DocumentReference, CurrentEmployee());
        return Created($"/orders/{orderId}", approval);
    }

    // Every filter is optional: without them, every order, oldest first (§5, List orders).
    // assignedTo=me: the orders the logged-in employee has.
    [HttpGet]
    public IActionResult GetAll([FromQuery] OrderStatus? status, [FromQuery] Guid? customerId, [FromQuery] OrderSort sort = OrderSort.Oldest,
        [FromQuery] DateTimeOffset? readyBefore = null, [FromQuery] string? assignedTo = null) =>
        Ok(_service.ListOrders(new OrderFilter(status, customerId, sort, readyBefore?.ToUniversalTime(),
            assignedTo == "me" ? CurrentEmployee().Id : null)));

    // The queues: per status but Delivered, the payable and the covered orders.
    [HttpGet("summary")]
    public IActionResult GetSummary() => Ok(_service.GetQueueSummary());

    [HttpGet("number/{orderNumber:int}")]
    public IActionResult GetByNumber(int orderNumber) => Ok(_service.GetOrderByNumber(orderNumber));

    [HttpGet("{orderId}")]
    public IActionResult GetById(Guid orderId) => Ok(_service.GetOrder(orderId));

    [Authorize(Roles = Roles.WorkshopOrAdmin)]
    [HttpPatch("{orderId}/start")]
    public IActionResult StartWork(Guid orderId) => Ok(_service.StartOrder(orderId, CurrentEmployee()));

    [Authorize(Roles = Roles.WorkshopOrAdmin)]
    [HttpPost("{orderId}/notes")]
    public IActionResult AddWorkNote(Guid orderId, AddWorkNoteRequest request) =>
        Ok(_service.AddWorkNote(orderId, request.Note, CurrentEmployee()));

    [Authorize(Roles = Roles.WorkshopOrAdmin)]
    [HttpPost("{orderId}/decision-requests")]
    public IActionResult RequestCustomerDecision(Guid orderId, RequestCustomerDecisionRequest request) =>
        Ok(_service.RequestCustomerDecision(orderId, request.ProposedWorkChange, request.ProposedPriceAdjustment, request.ProductId, CurrentEmployee()));

    [Authorize(Roles = Roles.WorkshopOrAdmin)]
    [HttpPost("{orderId}/decision-requests/{requestId}/decision")]
    public IActionResult RecordCustomerDecision(Guid orderId, Guid requestId, RecordCustomerDecisionRequest request) =>
        Ok(_service.RecordCustomerDecision(orderId, requestId, request.CommunicationId, request.Approved, CurrentEmployee()));

    [Authorize(Roles = Roles.WorkshopOrAdmin)]
    [HttpPost("{orderId}/fittings")]
    public IActionResult ScheduleFitting(Guid orderId, ScheduleFittingRequest request) =>
        Ok(_service.ScheduleFitting(orderId, request.ScheduledAt, CurrentEmployee()));

    [Authorize(Roles = Roles.WorkshopOrAdmin)]
    [HttpPatch("{orderId}/fittings/{fittingId}/complete")]
    public IActionResult CompleteFitting(Guid orderId, Guid fittingId, CompleteFittingRequest request) =>
        Ok(_service.CompleteFitting(orderId, fittingId, request.Outcome, CurrentEmployee()));

    // Milestone 4: the timer for work by the hour. Stopping it asks the customer about the whole quarters.
    [Authorize(Roles = Roles.WorkshopOrAdmin)]
    [HttpPost("{orderId}/timers")]
    public IActionResult StartTimer(Guid orderId, StartTimerRequest request) =>
        Ok(_service.StartTimer(orderId, request.ProductId, CurrentEmployee()));

    [Authorize(Roles = Roles.WorkshopOrAdmin)]
    [HttpPost("{orderId}/timers/{timerId}/stop")]
    public IActionResult StopTimer(Guid orderId, Guid timerId) =>
        Ok(_service.StopTimer(orderId, timerId, CurrentEmployee()));

    // Both parts talk to the customer: the counter as much as the workshop (milestone 3).
    [HttpPost("{orderId}/communications")]
    public IActionResult RecordCommunication(Guid orderId, RecordCommunicationRequest request) =>
        Ok(_service.RecordCommunication(orderId, request.ToEntry(), CurrentEmployee()));

    [HttpPost("{orderId}/messages")]
    public IActionResult SendMessage(Guid orderId, SendMessageRequest request) =>
        Ok(_service.SendMessage(orderId, request.Channel, request.Content, CurrentEmployee()));

    [Authorize(Roles = Roles.WorkshopOrAdmin)]
    [HttpPatch("{orderId}/ready-for-pickup")]
    public IActionResult MarkReadyForPickup(Guid orderId) => Ok(_service.MarkReadyForPickup(orderId, CurrentEmployee()));

    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPost("{orderId}/payments")]
    public IActionResult RegisterPayment(Guid orderId, RegisterPaymentRequest request) =>
        Ok(_service.RegisterPayment(orderId, request.Amount, request.TransactionReference, CurrentEmployee()));

    [Authorize(Roles = Roles.WorkshopOrAdmin)]
    [HttpPatch("{orderId}/assign")]
    public IActionResult AssignToMe(Guid orderId) => Ok(_service.AssignToMe(orderId, CurrentEmployee()));

    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPatch("{orderId}/delivered")]
    public IActionResult MarkDelivered(Guid orderId) => Ok(_service.MarkDelivered(orderId, CurrentEmployee()));

    // The customer's signature from the tablet, the last step when the order is created (milestone 3).
    // The answer is the signature without the picture (GetSignatureImage gives it).
    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPost("{orderId}/signatures")]
    public IActionResult RecordSignature(Guid orderId, RecordSignatureRequest request)
    {
        var signature = _service.RecordSignature(orderId, request.SignerName, request.ImagePngBase64, request.InspectionFee, CurrentEmployee());
        return Created($"/orders/{orderId}/signatures/{signature.Id}", signature);
    }

    // The signature as a PNG, for the order page. Both parts can see it.
    [HttpGet("{orderId}/signatures/{signatureId}")]
    public IActionResult GetSignatureImage(Guid orderId, Guid signatureId)
    {
        var signature = _service.GetOrder(orderId).Signatures.FirstOrDefault(s => s.Id == signatureId);
        return signature is null ? NotFound("The signature was not found.") : File(signature.Image, "image/png");
    }

    // An invoice for part of the price, by email to the customer (milestone 3).
    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPost("{orderId}/invoices")]
    public IActionResult SendInvoice(Guid orderId, SendInvoiceRequest request) =>
        Ok(_service.SendInvoice(orderId, request.Description, request.Amount, request.DueDate, _configuration["Invoice:AccountNumber"] ?? "", CurrentEmployee()));

    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPost("{orderId}/invoices/{invoiceId}/payments")]
    public IActionResult RegisterInvoicePayment(Guid orderId, Guid invoiceId, RegisterInvoicePaymentRequest request) =>
        Ok(_service.RegisterInvoicePayment(orderId, invoiceId, request.TransactionReference, CurrentEmployee()));

    // The customer cancels at the counter (milestone 3).
    [Authorize(Roles = Roles.FrontDeskOrAdmin)]
    [HttpPost("{orderId}/cancel")]
    public IActionResult Cancel(Guid orderId, CancelOrderRequest request) =>
        Ok(_service.CancelOrder(orderId, request.Reason, CurrentEmployee()));

    // Both parts set the status by hand (milestone 3). Delivered and Cancelled have their own actions.
    [HttpPatch("{orderId}/status")]
    public IActionResult ChangeStatus(Guid orderId, ChangeStatusRequest request) =>
        Ok(_service.ChangeStatus(orderId, request.Status, CurrentEmployee()));

    // Both parts change the due date (milestone 3).
    [HttpPatch("{orderId}/due-date")]
    public IActionResult ChangeDueDate(Guid orderId, ChangeDueDateRequest request) =>
        Ok(_service.ChangeDueDate(orderId, request.DueDate, CurrentEmployee()));

    // Both parts record the customer's measurements: at the counter and at a fitting (milestone 3).
    [HttpPost("{orderId}/measurements")]
    public IActionResult RecordMeasurement(Guid orderId, RecordMeasurementRequest request) =>
        Ok(_service.RecordMeasurement(orderId, request.Name, request.ValueCm, CurrentEmployee()));

    private User CurrentEmployee() => _userRepository.CurrentEmployee(User);
}
