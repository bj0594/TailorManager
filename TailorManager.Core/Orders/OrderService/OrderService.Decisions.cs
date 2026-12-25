namespace TailorManager.Core;

// Customer decisions (§2): the workshop asks about a change, and records the customer's written answer.
public partial class OrderService
{
    // The workshop asks the customer about a change. The price stays until the customer approves it (RecordCustomerDecision).
    // With a product, the proposed price is the product's price, and the approved change adds it as a line (§4).
    public Order RequestCustomerDecision(Guid id, string proposedWorkChange, decimal? proposedPriceAdjustment, Guid? productId, User employee)
    {
        var order = GetOrder(id);
        RequireStatus(order, "The order is not in progress or waiting for the customer.", OrderStatus.InProgress, OrderStatus.WaitingForCustomer);
        RequireText(proposedWorkChange, "The proposed change is required.");
        if (productId is not null)
        {
            if (proposedPriceAdjustment is not null)
            {
                throw new ArgumentException("A product has its own price: leave the price out.");
            }
            var product = _productRepository.GetById(productId.Value) ?? throw new ProductNotFoundException(productId.Value);
            proposedPriceAdjustment = product.Price;
        }

        var request = new CustomerDecisionRequest
        {
            Id = Guid.NewGuid(),
            ProposedWorkChange = proposedWorkChange,
            ProposedPriceAdjustment = proposedPriceAdjustment,
            ProductId = productId
        };
        AskCustomer(order, request, employee);
        return Save(order);
    }

    // The request goes on the order. The customer is told once, when the order starts waiting (§4): an SMS and an email.
    // The timer for work by the hour asks the same way (StopTimer).
    private void AskCustomer(Order order, CustomerDecisionRequest request, User employee)
    {
        order.CustomerDecisionRequests.Add(request);
        AddHistory(order, employee, ActivityType.CustomerDecisionRequested, relatedEntityId: request.Id);
        if (order.Status != OrderStatus.WaitingForCustomer)
        {
            MoveTo(order, OrderStatus.WaitingForCustomer, employee);
            AddHistory(order, employee, ActivityType.NotificationRequested);
            QueueToCustomer(order, customer => MessageTexts.WaitingForCustomer(customer, order, request), employee);
        }
    }

    // The customer's written answer to a request. communicationId is the customer's message on the order.
    public Order RecordCustomerDecision(Guid id, Guid requestId, Guid communicationId, bool approved, User employee)
    {
        var order = GetOrder(id);
        var request = order.CustomerDecisionRequests.SingleOrDefault(r => r.Id == requestId)
            ?? throw new KeyNotFoundException($"Decision request {requestId} was not found.");

        // An answered request cannot be answered again: the approved price would be added twice (§6).
        if (request.Status != DecisionStatus.Pending)
        {
            throw new InvalidOperationException("The request is already answered.");
        }

        // The decision must point to the customer's written answer: a message from the customer on this order (§2).
        var response = order.Communications.SingleOrDefault(c => c.Id == communicationId && c.Direction == CommunicationDirection.Incoming)
            ?? throw new InvalidOperationException("Record the customer's written response first.");

        request.Status = approved ? DecisionStatus.Approved : DecisionStatus.Rejected;
        request.ResponseCommunicationId = communicationId;
        request.RespondedAt = _clock.GetUtcNow();
        AddHistory(order, employee, ActivityType.CustomerDecisionRecorded, relatedEntityId: request.Id);

        // A rejected change keeps the agreed work and price (§5, Reject a change).
        if (approved)
        {
            var method = response.Channel switch
            {
                CommunicationChannel.SMS => ApprovalMethod.SMS,
                CommunicationChannel.InPerson => ApprovalMethod.InPerson,
                _ => ApprovalMethod.Email
            };
            ApproveChange(order, request, method, employee);
        }

        // The work goes on when the customer has answered every request (§3, Order status).
        if (order.CustomerDecisionRequests.All(r => r.Status != DecisionStatus.Pending))
        {
            MoveTo(order, OrderStatus.InProgress, employee);
        }
        return Save(order);
    }

    // An approved change is a CustomerApproval, and its price adjustment is part of CurrentAgreedPrice from now on.
    // The method is the channel the customer answered in: Email or SMS.
    private void ApproveChange(Order order, CustomerDecisionRequest request, ApprovalMethod method, User employee)
    {
        var approval = new CustomerApproval
        {
            Id = Guid.NewGuid(),
            Scope = ApprovalScope.WorkChange,
            Method = method,
            ApprovedAt = request.RespondedAt!.Value,
            RelatedDecisionRequestId = request.Id,
            CommunicationId = request.ResponseCommunicationId,
            ApprovedAmount = request.ProposedPriceAdjustment,
            ApprovedTerms = request.ProposedWorkChange
        };
        order.CustomerApprovals.Add(approval);

        // A change with a product adds it as a line, with the price the customer approved (§4).
        if (request.ProductId is { } productId)
        {
            var product = _productRepository.GetById(productId)!;
            var timer = order.Timers.SingleOrDefault(t => t.DecisionRequestId == request.Id);
            var line = new OrderLine
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                // Work by the hour says how many hours (StopTimer), like "Tailoring work, per hour, 0.75 h".
                Description = timer is null ? product.Name : $"{timer.ProductName}, {HoursText(timer)} h",
                Quantity = 1,
                UnitPrice = request.ProposedPriceAdjustment!.Value,
                DecisionRequestId = request.Id
            };
            order.Lines.Add(line);
            AddHistory(order, employee, ActivityType.LineAdded, relatedEntityId: line.Id);
            return;
        }

        // A change without a price keeps the agreed price (§5, Approve a change without a price).
        if (request.ProposedPriceAdjustment is not { } amount)
        {
            return;
        }

        var adjustment = new PriceAdjustment
        {
            Id = Guid.NewGuid(),
            Description = request.ProposedWorkChange,
            Amount = amount,
            ApprovedAt = approval.ApprovedAt,
            CustomerApprovalId = approval.Id
        };
        order.ApprovedPriceAdjustments.Add(adjustment);
        AddHistory(order, employee, ActivityType.PriceAdjusted, relatedEntityId: adjustment.Id);
    }
}
