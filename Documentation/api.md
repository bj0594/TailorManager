# API

Enums are sent as text, like `"NewGarment"` and `"Submitted"`. Times are ISO 8601 with offset, like `"2026-01-01T09:00:00+00:00"`.

Every endpoint except register and login needs a token from POST /auth/login. Register needs one too, except for the very first employee (milestone 3). The role in parentheses after Auth is the part that may use the endpoint. The history records the logged-in employee from the token.

Every endpoint except GET /health and the webhooks needs a token. The webhooks are called by Twilio and Mailgun, and check their signature instead (milestone 2).

Every endpoint except GET /health answers 503 Service Unavailable + the database's message when the database does not answer. The errors below leave it out.

```
GET /health
Request: none
Response: 200 OK + Healthy
Errors: 503 Service Unavailable + Unhealthy (a dependency does not answer)

POST /auth/register
Request: { "username": "kari@tailor.no", "password": "Secret-123", "firstName": "Kari", "lastName": "Nordmann", "role": "FrontDesk" }
Response: 201 Created + { "id": "2c1f4a7e-9d3b-4e8a-b6f5-1a2b3c4d5e6f", "username": "kari@tailor.no" }
Note: the username is the employee's work email (milestone 3). It is stored trimmed and in small letters.
Errors: 400 Bad Request + validation problem (a field is missing or empty)
        400 Bad Request + "Unknown role: …" (role is not FrontDesk, Workshop or Admin)
        400 Bad Request + "The password must be at least 8 characters."
        401 Unauthorized + "Log in to register an employee." (no token, and there are employees already; milestone 3)
        403 Forbidden + "Only an admin can register an admin." (role is Admin, the shop has an admin, and the token is not an admin's; milestone 4)
        403 Forbidden + "Only the admin can register employees." (a token that is not an admin's, and the shop has an admin; milestone 4)

GET /auth/registration
Request: none
Response: 200 OK + { "open": true }
Note: open is true when someone without a token can register, that is while the shop has no employees. The website shows Register only then.
        409 Conflict + "That email is already registered."

POST /auth/login
Request: { "username": "kari@tailor.no", "password": "Secret-123" }
Response: 200 OK + { "token": "eyJ…" }
Note: the email is found however it is typed ("Kari@Tailor.no " logs in too).
Errors: 401 Unauthorized (wrong username or password, or "The account is deactivated. Ask the admin."; milestone 4)
        429 Too Many Requests (more than Auth:LoginPermitLimit tries a minute from one address, 5 by default; milestone 4)

GET /auth/me
Auth: Bearer token
Request: none
Response: 200 OK + the claims in the token, as [{ "type": "…", "value": "…" }], with the username and the role (the type of the role ends with "role")
Errors: 401 Unauthorized (no valid token)

POST /customers
Auth: Bearer token (FrontDesk)
Request: { "name": "Anna Hansen", "phone": "98765432", "email": "anna@example.com", "address": "Storgata 1, 0155 Oslo" }
Response: 201 Created + { "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6", "name": "Anna Hansen", "phone": "98765432", "email": "anna@example.com", "address": "Storgata 1, 0155 Oslo" }
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not FrontDesk)
        400 Bad Request (empty name, phone, email or address)
        400 Bad Request + "The phone number is not valid." (letters, or fewer than 8 digits)

GET /customers?searchTerm={searchTerm}
Auth: Bearer token (FrontDesk)
Request: none
Response: 200 OK + array of the customers whose name contains searchTerm, or whose phone or email is searchTerm (capital letters do not matter), every customer when searchTerm is left out, each with the same fields as in the POST /customers response
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not FrontDesk)

GET /customers/{customerId}
Auth: Bearer token (FrontDesk, Workshop)
Request: none
Response: 200 OK + the customer, with the same fields as in the POST /customers response
Errors: 401 Unauthorized (no valid token)
        404 Not Found (customer does not exist)

POST /orders
Auth: Bearer token (FrontDesk)
Request: { "customerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6", "type": "NewGarment", "workDescription": "Shorten the trousers by 3 cm",
           "lines": [ { "productId": "a1000000-0000-0000-0000-000000000001", "description": null, "quantity": 1, "unitPrice": null } ],
           "relatedOrderId": null, "dueDate": "2026-01-08" }
         (a manual line: "productId": null, with "description" and "unitPrice"; type is NewGarment, Repair or Reclamation)
Response: 201 Created + {
  "id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "orderNumber": 1001,
  "customerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "type": "NewGarment",
  "workDescription": "Shorten the trousers by 3 cm",
  "initialAgreedPrice": 450,
  "currentAgreedPrice": 450,
  "outstandingBalance": 450,
  "status": "Submitted",
  "createdAt": "2026-01-01T09:00:00+00:00",
  "relatedOrderId": null,
  "dueDate": "2026-01-08",
  "assignedEmployeeId": null,
  "assignedEmployeeName": null,
  "readyForPickupAt": null,
  "isCovered": false,
  "lines": [ { "id": "5d6e7f80-1a2b-4c3d-8e9f-0a1b2c3d4e5f", "productId": "a1000000-0000-0000-0000-000000000001", "description": "Shorten trousers", "quantity": 1, "unitPrice": 450, "lineTotal": 450, "decisionRequestId": null } ],
  "approvedPriceAdjustments": [],
  "history": [ { "id": "1b4e28ba-2fa1-11d2-883f-0016d3cca427", "type": "OrderCreated", "occurredAt": "2026-01-01T09:00:00+00:00", "actorId": "2c1f4a7e-9d3b-4e8a-b6f5-1a2b3c4d5e6f", "actorDisplayName": "Kari N.", "relatedEntityId": null, "note": null, "fromStatus": null, "toStatus": "Submitted" } ],
  "fittings": [],
  "customerDecisionRequests": [],
  "customerApprovals": [],
  "communications": [],
  "payments": []
}
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not FrontDesk)
        400 Bad Request (empty work description, no lines, an invalid line, a product that does not belong to the type,
                         a reclamation without an earlier order or with a price, a due date before today)
        404 Not Found (customer or product does not exist)
        404 Not Found (related order does not exist)
        409 Conflict (related order belongs to another customer)

POST /orders/{orderId}/approvals
Auth: Bearer token (FrontDesk)
Request: { "method": "SignedForm", "documentReference": "FORM-1001" }
Response: 201 Created + { "id": "9b2d5f3a-6c1e-4f8a-b7d2-3e4f5a6b7c8d", "scope": "InitialOrder", "method": "SignedForm", "approvedAt": "2026-01-01T09:00:00+00:00", "relatedDecisionRequestId": null, "communicationId": null, "documentReference": "FORM-1001", "approvedAmount": 450 }
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not FrontDesk)
        400 Bad Request (signed form without a document reference)
        404 Not Found (order does not exist)

POST /orders/{orderId}/inspection-fee-agreements
Auth: Bearer token (FrontDesk)
Request: { "amount": 150, "documentReference": "FORM-1002" }
Response: 201 Created + the approval, with the same fields as in the POST /orders/{orderId}/approvals response, and "scope": "InspectionFee"
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not FrontDesk)
        400 Bad Request (negative amount or missing document reference)
        404 Not Found (order does not exist)

GET /orders?status={status}&customerId={customerId}&assignedTo=me&readyBefore={time}&sort={oldest|newest|dueDate}
Auth: Bearer token (FrontDesk, Workshop)
Request: none
Response: 200 OK + array of the orders that match, all orders when every filter is left out, each with the same fields as in the POST /orders response
          sort=dueDate leaves out the Delivered orders, and puts the ones without a due date last
Errors: 401 Unauthorized (no valid token)

GET /orders/number/{orderNumber}
Auth: Bearer token (FrontDesk, Workshop)
Request: none
Response: 200 OK + the order, with the same fields as in the POST /orders response
Errors: 401 Unauthorized (no valid token)
        404 Not Found (no order has the number)

GET /orders/summary
Auth: Bearer token (FrontDesk, Workshop)
Request: none
Response: 200 OK + [ { "status": "Submitted", "payable": 3, "covered": 1 }, … ], one per status except Delivered
Errors: 401 Unauthorized (no valid token)

GET /fittings?from={time}&to={time}
Auth: Bearer token (FrontDesk, Workshop)
Request: none
Response: 200 OK + [ { "orderId": "…", "orderNumber": 1001, "customerName": "Anna Hansen", "fittingId": "…", "scheduledAt": "…", "completedAt": null } ], earliest first
Errors: 401 Unauthorized (no valid token)

GET /products?orderType={orderType}
Auth: Bearer token (FrontDesk, Workshop)
Request: none
Response: 200 OK + [ { "id": "a1000000-0000-0000-0000-000000000001", "name": "Shorten trousers", "kind": "Service", "price": 450, "orderTypes": [ "Repair", "Reclamation" ] }, … ], sorted by name,
          every product when orderType is left out
Errors: 401 Unauthorized (no valid token)

GET /orders/{orderId}
Auth: Bearer token (FrontDesk, Workshop)
Request: none
Response: 200 OK + the order with its history, with the same fields as in the POST /orders response
Errors: 401 Unauthorized (no valid token)
        404 Not Found (order does not exist)

PATCH /orders/{orderId}/start
Auth: Bearer token (Workshop)
Request: none
Response: 200 OK + the order, with "status": "InProgress" and a StatusChanged entry in "history"
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not Workshop)
        404 Not Found (order does not exist)
        409 Conflict (order is not Submitted)

POST /orders/{orderId}/notes
Auth: Bearer token (Workshop)
Request: { "note": "Hem pinned, ready to sew" }
Response: 200 OK + the order, with a WorkNoteAdded entry in "history" that has the note
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not Workshop)
        400 Bad Request (empty note)
        404 Not Found (order does not exist)
        409 Conflict (order is not InProgress)

POST /orders/{orderId}/decision-requests
Auth: Bearer token (Workshop)
Request: { "proposedWorkChange": "Also take in the waist by 2 cm", "proposedPriceAdjustment": 150, "productId": null }
         (with a productId, leave proposedPriceAdjustment out: the price is the product's)
Response: 200 OK + the order, with a pending request in "customerDecisionRequests" and "status": "WaitingForCustomer"
Also: raises a notification request, and queues an SMS and an email to the customer, when the status changes
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not Workshop)
        400 Bad Request (empty work change, or a product and a price together)
        404 Not Found (order or product does not exist)
        409 Conflict (order is not InProgress or WaitingForCustomer)

POST /orders/{orderId}/decision-requests/{requestId}/decision
Auth: Bearer token (Workshop)
Request: { "communicationId": "5f8d2c1e-3a4b-4c6d-8e9f-0a1b2c3d4e5f", "approved": true }
Response: 200 OK + the order, with the decision recorded, a new approval and price adjustment when approved, and "status": "InProgress" when no request is pending
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not Workshop)
        404 Not Found (order does not exist)
        404 Not Found (decision request does not exist)
        409 Conflict (no recorded written response)
        409 Conflict (the request is already answered)

POST /orders/{orderId}/fittings
Auth: Bearer token (Workshop)
Request: { "scheduledAt": "2026-01-03T10:00:00+00:00" }
Response: 200 OK + the order, with the appointment in "fittings" and "status": "WaitingForFitting"
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not Workshop)
        400 Bad Request (the date is before the current time)
        404 Not Found (order does not exist)
        409 Conflict (order is not InProgress or WaitingForFitting)

PATCH /orders/{orderId}/fittings/{fittingId}/complete
Auth: Bearer token (Workshop)
Request: { "outcome": "The length is right" }
Response: 200 OK + the order, with the outcome on the fitting, and "status": "InProgress" when every fitting is completed
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not Workshop)
        404 Not Found (order does not exist)
        404 Not Found (fitting does not exist)
        409 Conflict (order is not WaitingForFitting)
        409 Conflict (the fitting is already completed)

POST /orders/{orderId}/communications
Auth: Bearer token (milestone 3: FrontDesk or Workshop; "channel" can be "InPerson")
Request: { "channel": "Email", "direction": "Incoming", "source": "Customer", "content": "Yes, please take in the waist as well.", "outcome": "Received", "occurredAt": "2026-01-02T14:00:00+00:00" }
Response: 200 OK + the order, with the entry in "communications" and a CommunicationRecorded entry in "history"
Errors: 401 Unauthorized (no valid token)
        400 Bad Request (empty content, "The customer has no email address.", or channel InPerson)
        404 Not Found (order does not exist)

PATCH /orders/{orderId}/status
Auth: Bearer token (FrontDesk, Workshop; milestone 3)
Request: { "status": "WaitingForFitting" }
Response: 200 OK + the order, with the new "status" and a StatusChanged entry in "history"
Also: to ReadyForPickup, the customer is told as with PATCH /orders/{orderId}/ready-for-pickup
Errors: 401 Unauthorized (no valid token)
        400 Bad Request ("An order is delivered when it is paid, and cancelled with a reason.", or "The order already has that status.")
        404 Not Found (order does not exist)
        409 Conflict (the order is delivered or cancelled)

PATCH /orders/{orderId}/ready-for-pickup
Auth: Bearer token (Workshop)
Request: none
Response: 200 OK + the order, with "status": "ReadyForPickup"
Also: raises a notification request to the customer when the status changes
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not Workshop)
        404 Not Found (order does not exist)
        409 Conflict (order is not InProgress)

POST /orders/{orderId}/payments
Auth: Bearer token (FrontDesk)
Request: { "amount": 450, "transactionReference": "TX-1001" }
Response: 200 OK + the order, with the payment in "payments", "outstandingBalance": 0 and "status": "Delivered"
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not FrontDesk)
        400 Bad Request (empty transaction reference)
        404 Not Found (order does not exist)
        409 Conflict (order is not ReadyForPickup)
        409 Conflict (amount is not the outstanding balance)
        409 Conflict (transaction is already registered)

PATCH /orders/{orderId}/delivered
Auth: Bearer token (FrontDesk)
Request: none
Response: 200 OK + the order, with "status": "Delivered"
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not FrontDesk)
        404 Not Found (order does not exist)
        409 Conflict (order is not ReadyForPickup)
        409 Conflict (outstanding balance is not zero)

PATCH /orders/{orderId}/assign
Auth: Bearer token (Workshop)
Request: none
Response: 200 OK + the order, with the logged-in employee in "assignedEmployeeId" and "assignedEmployeeName", and an OrderAssigned entry in "history"
Also: the employee who had the order gets an OrderTakenOver notification
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not Workshop)
        404 Not Found (order does not exist)
        409 Conflict (order is Delivered)

POST /orders/{orderId}/messages
Auth: Bearer token (milestone 3: FrontDesk or Workshop)
Request: { "channel": "SMS", "content": "Hei! Vi har et spørsmål om ordren din." }
Response: 200 OK + the order, with the message in "communications" ("direction": "Outgoing", "source": "Manual", "outcome": "Queued",
          "address": the customer's phone number or email address) and a CommunicationRecorded entry in "history"
Errors: 401 Unauthorized (no valid token)
        400 Bad Request (empty content, "The customer has no email address.", or channel InPerson)
        404 Not Found (order does not exist)

GET /notifications
Auth: Bearer token (FrontDesk, Workshop)
Request: none
Response: 200 OK + [ { "id": "…", "orderId": "…", "orderNumber": 1001, "type": "CustomerReplied", "createdAt": "…", "readAt": null } ],
          the logged-in employee's notifications, unread first, then newest first
Errors: 401 Unauthorized (no valid token)

PATCH /notifications/{notificationId}/read
Auth: Bearer token (FrontDesk, Workshop)
Request: none
Response: 200 OK + the notification, with "readAt"
Errors: 401 Unauthorized (no valid token)
        404 Not Found (the notification does not exist, or belongs to another employee)

POST /webhooks/sms
Auth: X-Twilio-Signature (Twilio's signature of the address and the form, with the auth token)
Request: form, from Twilio: From=+4798765432&Body=Ja, det er greit&MessageSid=SM-1001
Response: 200 OK (also when the reply matches no order, or is already recorded)
Errors: 401 Unauthorized (missing or wrong signature)

POST /webhooks/sms/status
Auth: X-Twilio-Signature
Request: form, from Twilio: MessageSid=SM-1001&MessageStatus=delivered (or failed, undelivered)
Response: 200 OK
Errors: 401 Unauthorized (missing or wrong signature)

POST /webhooks/email
Auth: Mailgun's signature in the form (timestamp, token, signature: HMAC-SHA256 of timestamp + token with the signing key)
Request: form, from Mailgun's inbound route: recipient=reply+{messageId}@…, sender=anna@example.com, stripped-text=Ja, det er greit, Message-Id=MG-1001, timestamp, token, signature
Response: 200 OK (also when the reply matches no order, or is already recorded)
Errors: 401 Unauthorized (missing or wrong signature)

POST /webhooks/email/status
Auth: Mailgun's signature in the JSON ("signature": { "timestamp", "token", "signature" })
Request: JSON, from Mailgun: { "signature": { … }, "event-data": { "event": "delivered" (or "failed"), "message": { "headers": { "message-id": "MG-1001" } } } }
Response: 200 OK
Errors: 401 Unauthorized (missing or wrong signature)

Milestone 3:

PUT /customers/{customerId}
Auth: Bearer token (FrontDesk)
Request: { "name": "Anna Hansen", "phone": "99887766", "email": "anna@example.com", "address": "Storgata 1, 0155 Oslo" }
Response: 200 OK + the customer
Errors: 400 Bad Request + "The phone is required." (a detail is empty), 400 + "The phone number is not valid.", 401, 403 (not FrontDesk), 404 (unknown customer)

GET /customers/{customerId}/export
Auth: Bearer token (FrontDesk)
Response: 200 OK + { "customer": { … }, "orders": [ … ], "exportedAt": "…" }
Errors: 401, 403 (not FrontDesk), 404 (unknown customer)

POST /customers/{customerId}/anonymize
Auth: Bearer token (FrontDesk)
Request: none
Response: 200 OK + the customer, with "name": "Anonymized customer" and empty contact details
Errors: 401, 403 (not FrontDesk), 404 (unknown customer)
        409 Conflict + "The customer has orders that are not delivered."

POST /orders/{orderId}/measurements
Auth: Bearer token (FrontDesk or Workshop)
Request: { "name": "Brystvidde", "valueCm": 92 }
Response: 200 OK + the order, with "measurements": [{ "id": "…", "name": "Brystvidde", "valueCm": 92, "takenAt": "…", "takenByName": "Kari N." }]
Errors: 400 Bad Request (empty name, or not more than 0 and less than 300), 401, 404 (unknown order)
        409 Conflict + "The order is delivered."

POST /orders/{orderId}/signatures
Auth: Bearer token (FrontDesk)
Request: { "signerName": "Anna Hansen", "imagePngBase64": "iVBORw0KGgo…", "inspectionFee": 150 }   (inspectionFee is optional)
Response: 201 Created + { "id": "…", "signerName": "Anna Hansen", "signedAt": "…", "signedText": "Ordrebekreftelse, ordre 1001\n…" }
          The order gets the initial approval (SignedForm, the signature's id as documentReference), and the inspection fee agreement
Errors: 400 Bad Request + "The signature must be a PNG picture." or "The signer's name is required.", 401, 403 (not FrontDesk), 404

GET /orders/{orderId}/signatures/{signatureId}
Auth: Bearer token
Response: 200 OK + the PNG (image/png)
Errors: 401, 404 (unknown order or signature)

POST /orders/{orderId}/invoices
Auth: Bearer token (FrontDesk)
Request: { "description": "Forskudd stoff", "amount": 300, "dueDate": "2026-12-18" }
Response: 200 OK + the order, with "invoices": [{ "id": "…", "invoiceNumber": "1001-1", "description": "Forskudd stoff", "amount": 300, "dueDate": "2026-12-18", "status": "Sent", "paidAt": null }]
          and a queued email to the customer with the amount, the due date and the account number (the setting Invoice:AccountNumber)
Errors: 400 Bad Request (empty description, amount 0 or less, due date passed, or "The amount is more than what is left to invoice."), 401, 403, 404

POST /orders/{orderId}/invoices/{invoiceId}/payments
Auth: Bearer token (FrontDesk)
Request: { "transactionReference": "TX-2001" }
Response: 200 OK + the order, with the invoice Paid and a payment with "invoiceId" and "paidAt"
Errors: 400 Bad Request (empty reference), 401, 403, 404 (unknown order or invoice)
        409 Conflict + "The invoice is already paid." or "The transaction is already registered."

The payments now have "invoiceId" (null at the counter) and "paidAt". The full payment at pickup (POST /orders/{orderId}/payments) is the outstanding balance after the paid invoices, and marks the open invoices paid.

POST /orders/{orderId}/cancel
Auth: Bearer token (FrontDesk)
Request: { "reason": "The customer changed her mind" }
Response: 200 OK + the order, with "status": "Cancelled" and the reason as the note on the StatusChanged entry
Errors: 400 Bad Request (empty reason), 401, 403, 404
        409 Conflict + "The order is delivered." or "The order is cancelled."

PATCH /orders/{orderId}/due-date
Auth: Bearer token (FrontDesk or Workshop)
Request: { "dueDate": "2026-12-11" }   (null for no due date)
Response: 200 OK + the order, with a DueDateChanged entry in "history"
Errors: 400 Bad Request + "The due date has passed.", 401, 404
        409 Conflict + "The order is delivered." or "The order is cancelled."

A customer needs only "name" and "phone" (milestone 3). "email" and "address" can be "" in POST and PUT /customers.
POST /customers/{customerId}/anonymize also works when every order is Delivered or Cancelled.
```

## Milestone 4: the admin, and the timer

Admin is a third role. Every endpoint for FrontDesk or Workshop above lets Admin in too, so where it says "(FrontDesk)" or "(Workshop)", read "(FrontDesk or Admin)" and "(Workshop or Admin)". A token is checked against the user on every request: a deactivated employee gets 401 at once, also with a token from before. The order has "timers" in every answer (below).

```
GET /admin/work-times
Auth: Bearer token (Admin)
Request: none
Response: 200 OK + { "orders": [ { "orderId": "…", "orderNumber": 1002, "employeeId": "…", "employeeName": "Ola H.", "startedAt": "…", "readyAt": "…", "minutes": 200 } ],
                     "employees": [ { "employeeId": "…", "employeeName": "Ola H.", "orders": 2, "averageMinutes": 152.5 } ],
                     "averageMinutes": 152.5 }
Note: from the first StatusChanged to InProgress to the first to ReadyForPickup after it. The employee is the one who marked the order ready.
      The orders come with the last one ready first, the employees by name. averageMinutes is null when no order is ready.
Errors: 401 Unauthorized (no valid token)
        403 Forbidden (not Admin)

GET /admin/employees
Auth: Bearer token (Admin)
Request: none
Response: 200 OK + [ { "id": "…", "username": "kari@tailor.no", "firstName": "Kari", "lastName": "Nordmann", "role": "FrontDesk", "isDeactivated": false }, … ], by name,
          without the password hashes
Errors: 401, 403 (not Admin)

PATCH /admin/employees/{employeeId}/deactivated
Auth: Bearer token (Admin)
Request: { "isDeactivated": true }   (false lets the employee back in)
Response: 200 OK + the employee, as in GET /admin/employees
Errors: 401, 403 (not Admin)
        404 Not Found + "The employee was not found."
        409 Conflict + "You cannot deactivate yourself."

PUT /admin/employees/{employeeId}/password
Auth: Bearer token (Admin)
Request: { "password": "New-Secret-1" }
Response: 200 OK + the employee, as in GET /admin/employees
Errors: 400 Bad Request (no password, or "The password must be at least 8 characters."), 401, 403 (not Admin), 404 Not Found (employee does not exist)

GET /products/hourly
Auth: Bearer token (FrontDesk, Workshop or Admin)
Request: none
Response: 200 OK + [ { "id": "a1000000-0000-0000-0000-000000000010", "name": "Embroidery, per hour", "kind": "Hourly", "price": 950, "orderTypes": [] },
                     { "id": "a1000000-0000-0000-0000-000000000009", "name": "Tailoring work, per hour", "kind": "Hourly", "price": 800, "orderTypes": [] } ]
Note: the price is per hour. The products have no order types, so GET /products?orderType=… leaves them out.
Errors: 401 Unauthorized (no valid token)

POST /orders/{orderId}/timers
Auth: Bearer token (Workshop or Admin)
Request: { "productId": "a1000000-0000-0000-0000-000000000009" }
Response: 200 OK + the order, with the timer in "timers" and a TimerStarted entry in "history":
          "timers": [ { "id": "…", "productId": "…", "productName": "Tailoring work, per hour", "pricePerHour": 800, "employeeId": "…", "employeeName": "Ola H.",
                        "startedAt": "…", "stoppedAt": null, "decisionRequestId": null, "isRunning": true, "quarters": 0, "hours": 0, "amount": 0 } ]
Errors: 400 Bad Request + "… is not work by the hour." (the product is not Hourly)
        401, 403 (not Workshop or Admin)
        404 Not Found (order or product does not exist)
        409 Conflict + "The order is not in progress." or "A timer is already running on the order."

POST /orders/{orderId}/timers/{timerId}/stop
Auth: Bearer token (Workshop or Admin)
Request: none
Response: 200 OK + the order, with "stoppedAt" on the timer and a TimerStopped entry in "history". With at least one whole quarter, the timer has
          "decisionRequestId", the order has a new request in "customerDecisionRequests" with the product and the amount, and "status": "WaitingForCustomer".
          An approval (POST …/decision-requests/{requestId}/decision) adds the line "Tailoring work, per hour, 0.75 h".
Errors: 401, 403 (not Workshop or Admin)
        404 Not Found (order or timer does not exist)
        409 Conflict + "The timer is already stopped.", "The order is delivered." or "The order is cancelled."
```

PATCH /orders/{orderId}/ready-for-pickup, PATCH /orders/{orderId}/status with ReadyForPickup, and POST /orders/{orderId}/cancel answer 409 Conflict + "Stop the timer first." while a timer runs.
