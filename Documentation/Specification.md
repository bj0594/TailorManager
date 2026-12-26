# Specification – TailorManager

## 1 The project in my own words

TailorManager is an order management system for tailoring businesses that handle new garment orders, repairs and reclamations.

Employees can register customers and orders, pick the products and services for an order from a list, track workshop progress, schedule fittings, send and receive SMS and email with customers inside the order, register payments and see the complete history of each order in one timeline.

Delivered as a .NET Web API and a Blazor WebAssembly website for the employees, with PostgreSQL in Docker Compose, from a GitHub repo. The same website is a live demo on GitHub Pages, where it runs the rules from Core in the browser without the API.

Categories: Core, API, Web, EF, Docker, Workflows, Docs, Mermaid

## 2 Requirements

Parts of the system:

- FrontDesk (registers incoming orders, handles payment and delivers completed orders)
- Workshop (processes orders, schedules fittings and communicates with customers)
- Admin (milestone 4: the owner, who switches between the admin pages, FrontDesk and Workshop, and does what both parts do)

Main flow (FrontDesk): an employee registers or finds a customer, creates an order with its work description and agreed price, submits it to the Workshop, and later registers payment, or confirms that nothing is due, before delivering the order.

Main flow (Workshop): an employee starts a submitted order, records the work, asks for written customer approval before changing the agreed work or price, schedules fittings when needed, and marks the order as ready for pickup when it is completed.

Frontend: the main flow can be done in the browser, by FrontDesk (Search, Ready for pickup) and by Workshop (Orders)

Login: employees register and log in, and each part can only do its own actions

Core (MUST):

- (FrontDesk) Register a customer with name, phone number, email and address
- (FrontDesk) Find a customer by name, phone number or email
- (FrontDesk) Create an order for a new garment or a repair, with a work description and an agreed price
- (FrontDesk) Record the customer's initial agreement, with a reference to the signed intake form
- (FrontDesk) Record the customer's written agreement to a possible inspection fee
- (FrontDesk) Link an order to an earlier order from the same customer
- (FrontDesk → Workshop) A new order is submitted, so the Workshop sees the customer and the work
- (Workshop) List orders by status or customer, and open an order with its history
- (Workshop) Start a submitted order
- (Workshop) Record the work performed
- (Workshop) Ask the customer to approve a change to the agreed work or price
- (Workshop) Record the customer's written approval or rejection
- (Workshop) Schedule a fitting with an agreed date and time
- (Workshop) Record the result of a fitting
- (Workshop) Record incoming and outgoing email and SMS
- (Workshop → FrontDesk) Mark a completed order as ready for pickup
- (FrontDesk) Register a confirmed full payment, which delivers the order
- (FrontDesk) Deliver an order with nothing to pay

Milestone 2 (MUST):

- (FrontDesk) Create an order step by step: type, customer, products and services, description and due date, earlier order, signed form, summary
- (FrontDesk) Pick products and services from a fixed list, filtered by the order type, or add a manual line
- (FrontDesk) Create a reclamation, which is always covered (price 0) and linked to an earlier order
- (FrontDesk) Every order gets an order number, and can be found by it
- (FrontDesk) The start page shows the search, today's fittings, the newest orders, the orders ready for pickup, and the orders that have been ready for more than 14 days
- (Workshop) The start page shows the newest orders, my orders, my notifications, the most urgent orders, and the number of orders per status, payable and covered
- (Workshop) Open the orders with one status from the menu
- (Workshop) Take an order, also from another employee
- (Workshop) Propose a product or service during the work, which is added when the customer approves it
- (Workshop) Send SMS and email to the customer from the order, and see the customer's replies in the order
- (Workshop) Get a notification when a customer replies, or when someone takes over my order
- (Workshop → customer) An automated SMS and email is sent when an order enters WaitingForCustomer, WaitingForFitting or ReadyForPickup
- (Both) The order page shows notes, messages, status changes and everything else in one timeline, newest first

Rules:

- An order follows Submitted → InProgress → ReadyForPickup → Delivered, with WaitingForCustomer and WaitingForFitting as temporary states that return to InProgress when all outstanding requests or appointments of that type are resolved.
- An order in WaitingForCustomer has at least one pending customer decision request.
- An order in WaitingForFitting has at least one scheduled fitting that is not completed.
- Every change to the agreed work or price requires written customer approval, linked to the specific change request.
- A rejected change does not modify the agreed work or price.
- An approved price adjustment changes CurrentAgreedPrice only after the written approval is recorded.
- An answered decision request and a completed fitting cannot be answered or completed again.
- An order cannot be marked Delivered while it has an outstanding balance. Full payment must be registered first.
- An order with no outstanding balance can be marked Delivered without a payment.
- Incorrect payment amounts, missing or duplicate transaction references and invalid payment registrations are rejected without changing the order or its status. Core only accepts payments that are already confirmed outside Core.
- Linked orders must belong to the same customer.
- Failed communication does not change the order status, but the failure is recorded in the history.
- An automated notification request is raised when an order enters WaitingForCustomer or ReadyForPickup. It is a NotificationRequested entry in the history, and sending it happens outside Core.
- Delivered orders cannot be reopened. Reclamation work is registered as a new order linked to the original order.
- The order history is append-only: earlier activities are never overwritten or deleted.

Rules (milestone 2):

- An order has at least one line. A line is a product or service from the list, or a manual line with its own description and price.
- The price of a product is copied to the order line when it is picked. A later change to the list does not change earlier orders.
- A product can only be picked for the order types it belongs to.
- A reclamation is always covered: every line is created with price 0, and it must be linked to an earlier order from the same customer.
- A product or service added during the work is a change to the agreed work and price, so it is proposed in a customer decision request and added only when the customer approves it. This is how a reclamation becomes payable.
- An order is covered when it is a reclamation and its current agreed price is 0. Every other order is payable.
- The due date is optional, and cannot be before the day the order is created.
- Order numbers are given by the storage, in order, starting at 1001.
- Only Workshop takes orders. Taking an order assigned to another employee moves it, and that employee gets a notification. Starting an unassigned order assigns it to the employee who starts it.
- A note is internal. SMS and email always go to the customer's phone number and email address.
- A message is queued first, and sent afterwards. A message that cannot be sent is marked Failed, and the failure is recorded in the history without changing the status.
- A reply from the customer is recorded in the order, and an employee records the decision from it (the reply never approves a change by itself).
- A reply by email is matched by the address it was sent to. A reply by SMS is matched by the phone number: to the customer's only order that is not Delivered, or else to the order with the latest message to that number. A reply that matches no order is ignored.
- The same reply is only recorded once (the provider's message id).
- The automated messages are sent by both SMS and email, in Norwegian, with the customer's name and the order number.

Milestone 3 (MUST):

- (FrontDesk) The customer signs the order confirmation on a tablet as the last step when the order is created. The signature, and the text the customer signed, are stored in the order, and become the initial approval (and the inspection fee agreement when there is a fee)
- (Both) Record the customer's measurements on the order, shown with the customer's contact details
- (FrontDesk) Send an invoice for part of the price to the customer by email, and register its payment
- (FrontDesk) Correct a customer's details
- (FrontDesk) Export everything stored about a customer, and anonymize a customer whose orders are all delivered (GDPR)
- Only a logged-in employee can register a new employee, except the very first one
- The log never has the customer's phone number, email address or message text
- (FrontDesk) Cancel an order, with the reason
- (Both) Change the due date
- (Both) Send SMS and email to the customer, and record what the customer said in the shop (InPerson), which can approve a change
- (FrontDesk) A customer needs only a name and a phone number. The email and the address are optional
- (FrontDesk) Export and anonymize a customer from the order page
- Demo data (two employees, three customers and orders) in an empty database, for a demo

Rules (milestone 3):

- A measurement has a name and a value in centimetres, more than 0 and less than 300. A new value for a name the order already has replaces the old one. A delivered order cannot get new measurements.
- An invoice has a description, an amount more than 0, and a due date that has not passed. The amount cannot be more than what is left to invoice: the outstanding balance minus the invoices that are not paid. The invoice number is the order number and the invoice's number on the order, like 1001-1.
- An invoice is paid with a transaction reference, like a payment at the counter, and the payment points to the invoice. The full payment at pickup takes what is left, and marks the open invoices paid.
- The signature must be a PNG picture, and the signer's name is required. The text the customer signed is made by Core from the order, with the privacy notice.
- A customer can only be anonymized when every order is delivered. The amounts, the invoices and the payments are kept (the bookkeeping rules), the name, the contact details, the measurements, the signatures and the message texts are removed.

Milestone 4 (MUST):

- (Admin) An admin role, which switches between the admin part, FrontDesk and Workshop in the menu. FrontDesk and Workshop only see their own part
- (Admin) A tracking page: how fast each employee is on the orders, from "Start the work" to "Ready for pickup", with the average per employee and for everyone
- (Admin) Deactivate an employee who has left (and let them back in), and give an employee a new password
- (Admin) Only the admin adds new employees, once the shop has an admin
- (Workshop) A timer on an order, linked to a product with a price per hour. Stop asks the customer about the amount: whole quarters at the price per hour
- The login allows a few tries a minute from one address (brute force)
- Demo data: the admin (admin@tailor.no), and in the live demo finished orders for the tracking page and a timer that runs

Rules (milestone 4):

- When the shop has an admin, only the admin registers employees, admins included. A shop without an admin (a new shop, or one from before the Admin role) keeps the rule from milestone 3, so a logged-in employee can register the first admin.
- A deactivated employee cannot log in, and a token they already have stops working at once. The admin cannot deactivate themselves. The history keeps the employee's name.
- The tracking counts an order from the first StatusChanged to InProgress to the first StatusChanged to ReadyForPickup after it. The employee is the one who marked it ready. An order that is not ready yet is left out.
- A timer is started on an order in progress, on a product of the kind Hourly, and an order has at most one timer running.
- Only whole quarters count: the minutes from start to stop divided by 15, rounded down (16 minutes is one quarter, 14 minutes is none). The amount is the quarters at the price per hour divided by 4.
- Stopping a timer with at least one quarter asks the customer in a decision request with the product and the amount, like any other change. The approved amount becomes a line, "<product>, <hours> h". Under a quarter, the timer stops without a request.
- An order cannot be marked ready for pickup (also by hand), or be cancelled, while a timer runs.
- The login allows Auth:LoginPermitLimit tries a minute (5) from one address. The next try gets 429 Too Many Requests.

Later / bonus (NOT NOW):

- Charging the inspection fee (only when the customer agreed in writing at intake, no valid reclamation grounds are established, and no other work is performed)
- Deposits paid at the counter without an invoice, and invoices with several lines
- Order cancellation and cancellation fees
- Customer-facing order tracking
- Stock and material management, and an admin page for the product list
- Message templates and macros
- Accounting integration
- Payment terminal integration (the payment already has the transaction reference and the time a terminal reports)
- Advanced reporting and business analytics
- A status for garments on their way to the workshop

## 3 Flow

```mermaid
flowchart TD
    START(["Employee opens TailorManager"])
    subgraph FD1["FrontDesk"]
        CUSTOMER{"Customer already registered?"}
        CUSTOMER -- No --> ADDCUSTOMER["Register new customer"]
        CUSTOMER -- Yes --> FINDCUSTOMER["Find existing customer"]
        ADDCUSTOMER --> CREATE
        FINDCUSTOMER --> CREATE
        CREATE["Create order: NewGarment or Repair<br/>Register work description and agreed price<br/>Optionally link previous order for same customer"]
        INITIAL["Record initial agreement<br/>Support signed intake form<br/>Record any agreed inspection fee"]
        SUBMIT["Submit order<br/>Status: Submitted"]
    end
    subgraph WS["Workshop"]
        RECEIVE["Retrieve submitted order"]
        STARTWORK["Start work<br/>Status: InProgress"]
        WORK["Perform work and record work notes"]
        DECISION{"Customer decision required?"}
        REQUEST["Record proposed work or price change"]
        WAITCUSTOMER["Status: WaitingForCustomer"]
        NOTIFYCUSTOMER["Raise automated email notification request"]
        RESPONSE["Receive and record written customer response<br/>Email or SMS"]
        APPROVED{"Customer approved?"}
        APPLY["Apply approved work and price changes<br/>Record approval in history"]
        REJECT["Record rejection<br/>Keep existing agreed work and price"]
        PENDINGDECISION{"Any outstanding customer requests?"}
        RESUME1["All requests resolved<br/>Resume work: InProgress"]
        FITTING{"Fitting required?"}
        SCHEDULE["Schedule fitting appointment<br/>Record agreed date and time"]
        WAITFITTING["Status: WaitingForFitting"]
        CONDUCT["Conduct fitting<br/>Record fitting result"]
        PENDINGFITTING{"Any outstanding fitting appointments?"}
        RESUME2["All fittings completed<br/>Resume work: InProgress"]
        COMPLETE["Work completed"]
        READY["Mark order ReadyForPickup<br/>Record status change"]
        NOTIFYREADY["Raise automated email notification request"]
        COMM["Record incoming or outgoing email/SMS<br/>Record communication result in history"]
    end
    subgraph FD2["FrontDesk"]
        COLLECT["Customer arrives for collection"]
        PAYMENT_REQUIRED{"Payment outstanding?"}
        TERMINAL["Existing payment terminal confirms payment"]
        CONFIRMED{"Payment confirmed and correct?"}
        FAILED["Show error<br/>Order remains ReadyForPickup"]
        PAYMENT["Register confirmed full payment<br/>Record payment in history"]
        NO_PAYMENT["Confirm no payment is due"]
        DELIVERED["Mark order Delivered"]
        FINISH(["Order completed"])
    end
    START --> CUSTOMER
    CREATE --> INITIAL
    INITIAL --> SUBMIT
    SUBMIT --> RECEIVE
    RECEIVE --> STARTWORK
    STARTWORK --> WORK
    WORK --> DECISION
    DECISION -- Yes --> REQUEST
    REQUEST --> WAITCUSTOMER
    WAITCUSTOMER --> NOTIFYCUSTOMER
    NOTIFYCUSTOMER --> RESPONSE
    RESPONSE --> APPROVED
    APPROVED -- Yes --> APPLY
    APPROVED -- No --> REJECT
    APPLY --> PENDINGDECISION
    REJECT --> PENDINGDECISION
    PENDINGDECISION -- Yes --> WAITCUSTOMER
    PENDINGDECISION -- No --> RESUME1
    RESUME1 --> WORK
    DECISION -- No --> FITTING
    FITTING -- Yes --> SCHEDULE
    SCHEDULE --> WAITFITTING
    WAITFITTING --> CONDUCT
    CONDUCT --> PENDINGFITTING
    PENDINGFITTING -- Yes --> WAITFITTING
    PENDINGFITTING -- No --> RESUME2
    RESUME2 --> WORK
    FITTING -- No --> COMPLETE
    COMPLETE --> READY
    READY --> NOTIFYREADY
    NOTIFYREADY --> COLLECT
    COLLECT --> PAYMENT_REQUIRED
    PAYMENT_REQUIRED -- Yes --> TERMINAL
    TERMINAL --> CONFIRMED
    CONFIRMED -- No --> FAILED
    FAILED --> COLLECT
    CONFIRMED -- Yes --> PAYMENT
    PAYMENT --> DELIVERED
    PAYMENT_REQUIRED -- No --> NO_PAYMENT
    NO_PAYMENT --> DELIVERED
    DELIVERED --> FINISH
    WORK -. "When needed" .-> COMM
    COMM -. "Return to work" .-> WORK
```

All relevant order activities are recorded in an append-only history: order creation, initial approvals, status changes, work notes, customer decisions, fittings, communication, price adjustments, notification requests and payments. The history references the detailed records instead of copying their contents.

### Create an order (milestone 2)

The order is created in one window, one step at a time. Next is only possible when the step is filled in, and the X closes the window without creating anything.

```mermaid
flowchart LR
    type["1 Type<br/>NewGarment, Repair or Reclamation"] --> customer["2 Customer<br/>search, or a new customer"]
    customer --> lines["3 Products and services<br/>from the list for the type, or a manual line"]
    lines --> details["4 Description and due date<br/>(due date optional)"]
    details --> earlier["5 Earlier order<br/>required for a reclamation"]
    earlier --> signed["6 Signed form and inspection fee"]
    signed --> summary["7 Summary<br/>lines, total, covered or payable"]
    summary -- "Create" --> calls["POST /orders, then<br/>POST /approvals and /inspection-fee-agreements"]
```

Milestone 3: the signed form becomes a signature on the tablet, as the last step. The order is only created when the customer has signed, so an order is never left without the customer's agreement.

```mermaid
flowchart LR
    earlier["5 Earlier order"] --> fee["6 Inspection fee<br/>(optional)"]
    fee --> summary["7 Summary"]
    summary --> sign["8 Signature<br/>the confirmation, the name, and the signature on the tablet"]
    sign -- "Sign and create" --> calls["POST /orders, then<br/>POST /orders/{id}/signatures"]
```

### Messages to and from the customer (milestone 2)

```mermaid
sequenceDiagram
    actor w as Workshop
    participant a as API and Core
    participant d as MessageDispatcher
    participant p as Twilio or Mailgun
    actor c as Customer
    w->>a: POST /orders/{orderId}/messages
    a->>a: a queued outgoing message, and a history entry
    d->>a: the queued messages
    d->>p: send the SMS or email
    p-->>d: the provider's message id (Sent)
    p->>c: SMS or email
    p->>a: POST /webhooks/.../status (Delivered or Failed)
    c->>p: reply
    p->>a: POST /webhooks/sms or /webhooks/email, signed
    a->>a: the reply in the order, and a notification to the assigned employee
    w->>a: records the customer's decision from the reply
```

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API
    participant S as AuthService
    participant R as IUserRepository
    C->>A: POST /auth/login
    A->>S: Login(username, password)
    S->>R: GetByUsername(username)
    R-->>S: User with PasswordHash and Role
    S-->>A: JWT with sub, unique_name and role
    A-->>C: 200 OK + token
    C->>A: GET /auth/me with Bearer token
    A-->>C: 200 OK, the claims (username and role)
```

### Data

```mermaid
erDiagram
    Customer ||..o{ Order : "CustomerId (not a foreign key)"
    Customer {
        guid Id
        string Name
    }
    Order {
        guid Id
        guid CustomerId
        string WorkDescription
        string Status
    }
    User {
        guid Id
        string Username
        string PasswordHash
        string Role
        string FirstName
        string LastName
    }
    Order ||--o{ OrderHistoryEntry : "History (OrderId)"
    OrderHistoryEntry {
        guid Id
        guid ActorId
        string ActorDisplayName
        string Type
        datetime OccurredAt
        guid RelatedEntityId
        string Note
    }
    Order ||--o{ CustomerDecisionRequest : "CustomerDecisionRequests (OrderId)"
    CustomerDecisionRequest {
        guid Id
        string ProposedWorkChange
        decimal ProposedPriceAdjustment
        string Status
    }
    Order ||--o{ CustomerApproval : "CustomerApprovals (OrderId)"
    CustomerApproval {
        guid Id
        string Scope
        string Method
        datetime ApprovedAt
        guid RelatedDecisionRequestId
        guid CommunicationId
        decimal ApprovedAmount
        string ApprovedTerms
    }
    Order ||--o{ PriceAdjustment : "ApprovedPriceAdjustments (OrderId)"
    PriceAdjustment {
        guid Id
        string Description
        decimal Amount
        datetime ApprovedAt
        guid CustomerApprovalId
    }
    Order ||--o{ FittingAppointment : "Fittings (OrderId)"
    FittingAppointment {
        guid Id
        datetime ScheduledAt
        datetime CompletedAt
        string Outcome
    }
    Order ||--o{ CommunicationEntry : "Communications (OrderId)"
    CommunicationEntry {
        guid Id
        string Channel
        string Direction
        string Source
        string Content
        string Outcome
        datetime OccurredAt
    }
    Order ||--o{ Payment : "Payments (OrderId)"
    Payment {
        guid Id
        decimal Amount
        string TransactionReference
    }
    Order ||--o{ OrderLine : "Lines (OrderId)"
    OrderLine {
        guid Id
        guid ProductId
        string Description
        int Quantity
        decimal UnitPrice
    }
    Product ||..o{ OrderLine : "ProductId (not a foreign key)"
    Product {
        guid Id
        string Name
        string Kind
        decimal Price
        string OrderTypes
    }
    Notification {
        guid Id
        guid EmployeeId
        guid OrderId
        string Type
        datetime CreatedAt
        datetime ReadAt
    }
```

Users is its own table. The history stores the employee's id and display name, so Order has no foreign key to User either.
Products and Notifications are tables of their own (milestone 2). An order line copies the product's name and price, so a later change to the product does not change the order. The ProductId is kept to show where the line came from. The order's number, due date and assigned employee are columns on Orders.
The history, the payments, the decision requests, the approvals, the price adjustments, the fittings and the communications are tables of their own, with OrderId as the foreign key. Milestone 3 adds Measurements, Signatures (the picture as bytes) and Invoices the same way, and InvoiceId and PaidAt on Payments. They are read with the order (`Include` in `EfOrderRepository`).
Milestone 4 adds WorkTimers the same way (the migration AddWorkTimers), IsDeactivated on Users (AddUserDeactivation), and the two products by the hour in the seeded product list (AddHourlyProducts). The work times are read from the history, so they need no table.

### Order status

Every arrow is a move that is allowed, and becomes a function in §5. Moves without an arrow are not allowed.

```mermaid
stateDiagram-v2
    [*] --> Submitted: FrontDesk creates the order
    Submitted --> InProgress: Workshop starts the work
    InProgress --> WaitingForCustomer: Workshop asks for a decision
    WaitingForCustomer --> InProgress: every request is answered
    InProgress --> WaitingForFitting: Workshop schedules a fitting
    WaitingForFitting --> InProgress: every fitting is completed
    InProgress --> ReadyForPickup: Workshop marks the work completed
    ReadyForPickup --> Delivered: FrontDesk registers payment, or nothing is due
    Delivered --> [*]
    Submitted --> Cancelled: FrontDesk cancels (milestone 3, from every status but Delivered)
    InProgress --> Cancelled
    WaitingForCustomer --> Cancelled
    WaitingForFitting --> Cancelled
    ReadyForPickup --> Cancelled
    Cancelled --> [*]
```

Milestone 4: a timer that runs stops ReadyForPickup (also by hand) and Cancelled, and stopping it with at least one quarter moves the order to WaitingForCustomer, like a decision request.

Milestone 3: an employee can also set any open status by hand (Submitted, InProgress, WaitingForCustomer, WaitingForFitting, ReadyForPickup), for the cases the arrows do not cover, like a fitting that was not needed. Delivered and Cancelled still need the payment or a reason, and the change is in the history like every other status change.

### Architecture

Every part of the system as it runs with Docker Compose. Solid arrows are requests, dotted arrows are dependencies. Start order (depends_on): db, then api when db is healthy, then web. The providers and the webhooks are milestone 2. Locally, the providers reach the webhooks through a tunnel (ngrok or Visual Studio dev tunnels).

```mermaid
flowchart LR
    subgraph host["Your machine (localhost)"]
        browser(["Browser<br/>TailorManager.Web (WebAssembly)<br/>pages per part, the clients, the token in TokenStore"])
        restclient["REST Client<br/>TailorManager.Api.http"]
    end

    subgraph compose["Docker Compose network"]
        subgraph web["web: nginx"]
            webproj["The website's files<br/>TailorManager.Web, published as WebAssembly"]
        end
        subgraph api["api: ASP.NET Core"]
            apiproj["TailorManager.Api<br/>controllers, /auth and /health<br/>JWT and roles"]
            core["TailorManager.Core<br/>CustomerService, OrderService and the rules"]
            dispatcher["MessageDispatcher<br/>a BackgroundService that sends the queued messages"]
            apiproj -- "calls" --> core
            dispatcher -- "calls" --> core
        end

        db[("db<br/>PostgreSQL<br/>Customers, Orders and Users")]
        vol[["volume db-data"]]
        pgadmin["pgadmin"]
    end

    browser -- "HTTP localhost:5100<br/>the files" --> webproj
    browser -- "HTTP localhost:8080 (CORS)<br/>Bearer token" --> apiproj
    restclient -- "HTTP localhost:8080" --> apiproj
    apiproj -- "EF Core, db:5432" --> db
    browser -- "HTTP localhost:5050" --> pgadmin
    pgadmin -- "db:5432" --> db
    db --- vol

    subgraph providers["Providers (internet)"]
        twilio["Twilio<br/>SMS"]
        mailgun["Mailgun<br/>email"]
    end
    dispatcher -- "HTTPS, the API key" --> twilio
    dispatcher -- "HTTPS, the API key" --> mailgun
    twilio -- "POST /webhooks/sms, signed" --> apiproj
    mailgun -- "POST /webhooks/email, signed" --> apiproj
```

### Login flow

```mermaid
sequenceDiagram
    actor e as Employee
    participant w as Web
    participant a as API
    e->>w: username and password on /login
    w->>a: POST /auth/login
    a-->>w: 200 OK + token (role FrontDesk or Workshop)
    w->>w: keeps the token in TokenStore while the tab is open
    w->>a: GET /orders with Bearer token
    a-->>w: 200 OK, or 401 without a token, or 403 for the other part's actions
```

### Pages and navigation

Milestone 2. Every page but Home, login and register has a menu down the left side, with an icon and a name for each item. Logged out, the menu is a bar at the top with only the logo, since the start page and the login page have Log in and Register. Milestone 3: the logo at the top of the menu leads to the start page for the part, so there is no Home item, and New employee and Log out are at the bottom of the menu. The Workshop list for a status has a tab per status, so every list is one click away. A customer has no page of its own: the search on the FrontDesk start page shows the matching customers, each with its orders, and an order number opens the order. New order and New customer open a window over the page.

```mermaid
flowchart LR
    home["/<br/>Home"] -- "Log in" --> login["/login<br/>LoginPage"]
    home -- "Register" --> register["/register<br/>RegisterPage"]
    register -- "registered" --> login
    login -- "logged in as FrontDesk" --> fdhome["/front-desk<br/>FrontDeskHomePage"]
    login -- "logged in as Workshop" --> wshome["/workshop<br/>WorkshopHomePage"]
    fdhome -- "menu: New order" --> wizard[["NewOrderWindow<br/>7 steps"]]
    fdhome -- "menu: New customer" --> newcustomer[["NewCustomerWindow"]]
    fdhome -- "search: a customer's order, or an order number" --> order["/orders/{id}<br/>OrderDetailsPage"]
    fdhome -- "a fitting, a new order, ready for pickup, ready for long" --> order
    wizard -- "Create" --> order
    wshome -- "menu: one icon per status" --> wsorders["/workshop/orders/{status}<br/>WorkshopOrdersPage"]
    wshome -- "newest, my orders, urgent, a notification" --> order
    wsorders -- "clicks an order" --> order
    wsorders -- "a tab: another status, or all" --> wsorders
    fdhome -- "menu: New employee" --> register
    wshome -- "the logo" --> wshome
    fdhome -- "nothing matches" --> nomatch[/Shows: No customers found/]
    fdhome -- "the API fails" --> error[/Shows: Could not load customers/]
    wsorders -- "the list is empty" --> empty[/Shows: No orders yet/]
    wsorders -- "the API fails" --> loaderror[/Shows: Could not load orders/]
    order -- "not logged in (every page but Home, login and register)" --> login
```

## 4 Interface

| Type | Fields |
| --- | --- |
| Customer | Id (Guid), Name (string), Phone (string), Email (string), Address (string) |
| Order | Id (Guid), OrderNumber (int), CustomerId (Guid), Type (OrderType), WorkDescription (string), Lines (List<OrderLine>), InitialAgreedPrice (decimal), DueDate (DateOnly?), AssignedEmployeeId (Guid?), AssignedEmployeeName (string?), ReadyForPickupAt (DateTimeOffset?), IsCovered (bool, calculated), ApprovedPriceAdjustments (List<PriceAdjustment>), CurrentAgreedPrice (decimal, calculated), OutstandingBalance (decimal, calculated), Status (OrderStatus), CreatedAt (DateTimeOffset), RelatedOrderId (Guid?), History (List<OrderHistoryEntry>), Fittings (List<FittingAppointment>), CustomerDecisionRequests (List<CustomerDecisionRequest>), CustomerApprovals (List<CustomerApproval>), Communications (List<CommunicationEntry>), Payments (List<Payment>), Measurements (List<Measurement>), Signatures (List<OrderSignature>), Invoices (List<Invoice>), AmountNotInvoiced (decimal, calculated) (milestone 3) |
| OrderHistoryEntry | Id (Guid), Type (ActivityType), OccurredAt (DateTimeOffset), ActorId (Guid?), ActorDisplayName (string?), RelatedEntityId (Guid?), Note (string?), FromStatus (OrderStatus?), ToStatus (OrderStatus?) |
| FittingAppointment | Id (Guid), ScheduledAt (DateTimeOffset), CompletedAt (DateTimeOffset?), Outcome (string?) |
| CustomerDecisionRequest | Id (Guid), ProposedWorkChange (string), ProposedPriceAdjustment (decimal?), ProductId (Guid?), Status (DecisionStatus), ResponseCommunicationId (Guid?), RespondedAt (DateTimeOffset?) |
| CustomerApproval | Id (Guid), Scope (ApprovalScope), Method (ApprovalMethod), ApprovedAt (DateTimeOffset), RelatedDecisionRequestId (Guid?), CommunicationId (Guid?), DocumentReference (string?), ApprovedAmount (decimal?), ApprovedTerms (string?) |
| PriceAdjustment | Id (Guid), Description (string), Amount (decimal), ApprovedAt (DateTimeOffset), CustomerApprovalId (Guid) |
| CommunicationEntry | Id (Guid), Channel (CommunicationChannel), Direction (CommunicationDirection), Source (CommunicationSource), Content (string), Outcome (CommunicationOutcome), OccurredAt (DateTimeOffset), Address (string?), Subject (string?), ProviderMessageId (string?) |
| Payment | Id (Guid), Amount (decimal), TransactionReference (string), InvoiceId (Guid?), PaidAt (DateTimeOffset?) (milestone 3) |
| Measurement (milestone 3) | Id (Guid), Name (string), ValueCm (decimal), TakenAt (DateTimeOffset), TakenByName (string?) |
| OrderSignature (milestone 3) | Id (Guid), SignerName (string), SignedAt (DateTimeOffset), SignedText (string), Image (byte[], a PNG, not in the JSON) |
| Invoice (milestone 3) | Id (Guid), InvoiceNumber (string), Description (string), Amount (decimal), IssuedAt (DateTimeOffset), DueDate (DateOnly), Status (InvoiceStatus), PaidAt (DateTimeOffset?) |
| CustomerExport (record, milestone 3) | Customer (Customer), Orders (List<Order>), ExportedAt (DateTimeOffset) |
| OrderLine | Id (Guid), ProductId (Guid?), Description (string), Quantity (int), UnitPrice (decimal), DecisionRequestId (Guid?, the request the line was approved in), LineTotal (decimal, calculated) |
| Product | Id (Guid), Name (string), Kind (ProductKind), Price (decimal), OrderTypes (List<OrderType>) |
| Notification | Id (Guid), EmployeeId (Guid), OrderId (Guid), OrderNumber (int), Type (NotificationType), CreatedAt (DateTimeOffset), ReadAt (DateTimeOffset?) |
| WorkTimer (milestone 4) | Id (Guid), ProductId (Guid), ProductName (string), PricePerHour (decimal), EmployeeId (Guid), EmployeeName (string), StartedAt (DateTimeOffset), StoppedAt (DateTimeOffset?), DecisionRequestId (Guid?), IsRunning (bool, calculated), Quarters (int, calculated), Hours (decimal, calculated), Amount (decimal, calculated). On Order as Timers (List<WorkTimer>) |
| WorkTimeReport (record, milestone 4) | Orders (List<OrderWorkTime>: OrderId, OrderNumber, EmployeeId, EmployeeName, StartedAt, ReadyAt, Minutes calculated), Employees (List<EmployeeWorkTime>: EmployeeId, EmployeeName, Orders, AverageMinutes), AverageMinutes (double?) |
| User | Id (Guid), Username (string), PasswordHash (string), FirstName (string), LastName (string), Role (string: FrontDesk, Workshop or Admin), IsDeactivated (bool, milestone 4) |
| NewOrderLine (record) | ProductId (Guid?), Description (string?), Quantity (int), UnitPrice (decimal?) |
| OrderFilter (record) | Status (OrderStatus?), CustomerId (Guid?), AssignedEmployeeId (Guid?), ReadyForPickupBefore (DateTimeOffset?), Sort (OrderSort) |
| StatusCount (record) | Status (OrderStatus), Payable (int), Covered (int) |
| FittingOverview (record) | OrderId (Guid), OrderNumber (int), CustomerName (string), FittingId (Guid), ScheduledAt (DateTimeOffset), CompletedAt (DateTimeOffset?) |

| Enum | Values |
| --- | --- |
| OrderType | NewGarment, Repair, Reclamation |
| OrderStatus | Submitted, InProgress, WaitingForCustomer, WaitingForFitting, ReadyForPickup, Delivered, Cancelled (milestone 3) |
| ActivityType | OrderCreated, InitialApprovalRecorded, StatusChanged, WorkNoteAdded, CustomerDecisionRequested, CustomerDecisionRecorded, FittingScheduled, FittingCompleted, CommunicationRecorded, PriceAdjusted, InspectionFeeAgreementRecorded, NotificationRequested, PaymentReceived, OrderAssigned, LineAdded, CommunicationFailed, MeasurementRecorded, InvoiceSent, CustomerAnonymized, DueDateChanged, TimerStarted, TimerStopped (milestone 4) |
| InvoiceStatus | Sent, Paid |
| ApprovalMethod | SignedForm, Email, SMS, InPerson (milestone 3) |
| ApprovalScope | InitialOrder, WorkChange, InspectionFee |
| DecisionStatus | Pending, Approved, Rejected |
| CommunicationChannel | Email, SMS, InPerson (milestone 3, recorded, never sent) |
| CommunicationDirection | Incoming, Outgoing |
| CommunicationSource | Manual, Automated, Customer |
| CommunicationOutcome | Queued, Sent, Delivered, Received, Failed |
| ProductKind | Product, Service, Hourly (milestone 4: the price is per hour) |
| NotificationType | CustomerReplied, OrderTakenOver |
| OrderSort | Oldest, Newest, DueDate |

Examples (the values the tests use, in the same order as the parameters of the method, after the ids):

- Customer: "Anna Hansen", "98765432", "anna@example.com", "Storgata 1, 0155 Oslo"
- Order: NewGarment, "Shorten the trousers by 3 cm", 450m, null
- Initial approval: SignedForm, "FORM-1001"
- Inspection fee agreement: 150m, "FORM-1002"
- Work note: "Hem pinned, ready to sew"
- Decision request: "Also take in the waist by 2 cm", 150m
- Fitting: two days after the order is created, at 10:00, with the outcome "The length is right"
- Communication: Email, Incoming, Customer, "Yes, please take in the waist as well.", Received
- Payment: 450m, "TX-1001"
- Employee: "Kari", "Nordmann", shown as "Kari N."
- Another employee: "Ola", "Hansen", shown as "Ola H."

Examples (milestone 2):

- The order above has one line: the service "Shorten trousers", quantity 1, 450m, so the agreed price is still 450m. Its order number is 1001.
- Manual line: "Extra lining", 1, 200m
- Due date: one week after the order is created
- Reclamation: one line "Shorten trousers", 1, price 0, linked to order 1001
- Message: SMS, "Hei! Vi har et spørsmål om ordren din."
- Reply by SMS: from "+47 987 65 432", "Ja, det er greit", provider id "SM-1001"
- Reply by email: from "anna@example.com" to the reply address of the message, "Ja, det er greit", provider id "MG-1001"

Examples (milestone 3):

- Measurement: "Brystvidde", 92 cm, and later 94 cm
- Signature: signed by "Anna Hansen", a PNG picture (the smallest PNG, 1 × 1 pixel, in the tests)
- Invoice: "Forskudd stoff", 300m, due 14 days after it is sent, number 1001-1, to the account number "1234.56.78903"
- Invoice payment: "TX-2001"
- Corrected customer: phone "99887766"

The product list (fixed data in the database, the same in the fake):

| Name | Kind | Price | Order types |
| --- | --- | --- | --- |
| Shorten trousers | Service | 450 | Repair, Reclamation |
| Take in the waist | Service | 300 | Repair, Reclamation |
| Replace zipper | Service | 350 | Repair, Reclamation |
| Cleaning and pressing | Service | 400 | Repair, Reclamation |
| Sew on silver buttons | Service | 250 | NewGarment, Repair, Reclamation |
| Bunad shirt, made to measure | Product | 2400 | NewGarment |
| Bunad apron | Product | 1800 | NewGarment |
| Silver button | Product | 120 | NewGarment, Repair |

The automated messages (fixed texts, templates are Later):

- WaitingForCustomer: "Hei {name}! Vi foreslår en endring på ordre {number}: {change} ({price} kr). Svar på denne meldingen om det er greit."
- WaitingForFitting: "Hei {name}! Du har prøving for ordre {number} {date} kl. {time}."
- ReadyForPickup: "Hei {name}! Ordre {number} er klar til henting. Å betale: {balance} kr."

```text
CustomerService

- Customer AddCustomer(string name, string phone, string email, string address)
  → the new customer
  Empty name, phone, email or address: ArgumentException
- IReadOnlyList<Customer> FindCustomers(string searchTerm)
  → customers whose name, phone or email matches
- Customer GetCustomer(Guid customerId)
  → the customer
  Unknown customer: CustomerNotFoundException
- Customer UpdateCustomer(Guid customerId, string name, string phone, string email, string address)  (milestone 3)
  → the corrected customer
  Unknown customer: CustomerNotFoundException
  Empty name, phone, email or address: ArgumentException

OrderService

- Order CreateOrder(Guid customerId, OrderType type, string workDescription, IReadOnlyList<NewOrderLine> lines, Guid? relatedOrderId, DateOnly? dueDate)
  → a new order with status Submitted, the next order number and a history entry
  → a product line gets the product's name and price; InitialAgreedPrice is the sum of the line totals
  → a reclamation gets price 0 on every line
  (milestone 1 had decimal agreedPrice instead of the lines: it is now one manual line)
  Unknown customer: CustomerNotFoundException
  Unknown product: ProductNotFoundException
  Empty work description, no lines, a quantity below 1, a manual line without description or price, a negative price: ArgumentException
  A product that does not belong to the order type: ArgumentException
  A reclamation without an earlier order, or with a manual line that has a price: ArgumentException
  A due date before today: ArgumentException
  Unknown related order: OrderNotFoundException
  Related order belongs to another customer: InvalidOperationException
- CustomerApproval RecordInitialApproval(Guid orderId, ApprovalMethod method, string? documentReference)
  → records the customer's initial agreement
  Unknown order: OrderNotFoundException
  Signed form without a document reference: ArgumentException
- CustomerApproval RecordInspectionFeeAgreement(Guid orderId, decimal amount, string documentReference)
  → records the written agreement to a possible inspection fee
  Unknown order: OrderNotFoundException
  Negative amount or missing document reference: ArgumentException
- IReadOnlyList<Order> ListOrders(OrderFilter filter)
  → the orders that match, all orders when every filter is null
  → sorted oldest first or newest first
  → sorted by due date: only the orders that are not Delivered, the ones without a due date last
  (milestone 1 had ListOrders(OrderStatus? status, Guid? customerId))
- Order GetOrderByNumber(int orderNumber)
  → the order with its history
  Unknown number: OrderNotFoundException
- IReadOnlyList<StatusCount> GetQueueSummary()
  → for every status but Delivered, the number of payable and covered orders
- IReadOnlyList<FittingOverview> ListFittings(DateTimeOffset from, DateTimeOffset to)
  → the fittings in the period, with the order number and the customer's name, earliest first
- Order GetOrder(Guid orderId)
  → the order with its history
  Unknown order: OrderNotFoundException
- Order StartWork(Guid orderId)
  → status Submitted → InProgress, and a history entry
  → assigns the order to the employee when nobody has it (milestone 2)
  Unknown order: OrderNotFoundException
  Not Submitted: InvalidOrderStatusException
- Order AddWorkNote(Guid orderId, string note)
  → the note is added to the history
  Unknown order: OrderNotFoundException
  Not InProgress: InvalidOrderStatusException
  Empty note: ArgumentException
- Order RequestCustomerDecision(Guid orderId, string proposedWorkChange, decimal? proposedPriceAdjustment, Guid? productId)
  → a pending request, status WaitingForCustomer, and a notification request when entering WaitingForCustomer
  → with a product, the proposed price is the product's price (milestone 2)
  → entering WaitingForCustomer queues the automated SMS and email (milestone 2)
  → can add further requests while already WaitingForCustomer, without a new notification request
  → the agreed price is not changed until the request is approved
  Unknown order: OrderNotFoundException
  Not InProgress or WaitingForCustomer: InvalidOrderStatusException
  Empty work change: ArgumentException
  A product and a price adjustment together: ArgumentException
  Unknown product: ProductNotFoundException
- Order RecordCustomerDecision(Guid orderId, Guid requestId, Guid communicationId, bool approved)
  → records the written response, creates a CustomerApproval when approved, applies an approved price adjustment
  → an approved request with a product adds an order line instead of a price adjustment, and a LineAdded history entry (milestone 2)
  → InProgress again when no request is pending
  Unknown order: OrderNotFoundException
  Unknown request: KeyNotFoundException
  No recorded written response: InvalidOperationException
  Request already answered: InvalidOperationException
- Order ScheduleFitting(Guid orderId, DateTimeOffset scheduledAt)
  → a fitting appointment, and status WaitingForFitting
  → can add further appointments while already WaitingForFitting
  → each fitting queues the automated SMS and email with its date and time (milestone 2)
  Unknown order: OrderNotFoundException
  Not InProgress or WaitingForFitting: InvalidOrderStatusException
  A date before the current time: ArgumentException
- Order CompleteFitting(Guid orderId, Guid fittingId, string outcome)
  → records the outcome
  → InProgress again when every fitting is completed
  Unknown order: OrderNotFoundException
  Unknown fitting: KeyNotFoundException
  Not WaitingForFitting: InvalidOrderStatusException
  Fitting already completed: InvalidOperationException
- Order RecordCommunication(Guid orderId, CommunicationEntry communication)
  → records incoming or outgoing communication, and a history entry that references it
  Unknown order: OrderNotFoundException
  Empty content: ArgumentException
- Order MarkReadyForPickup(Guid orderId)
  → status ReadyForPickup, a history entry and a notification request
  → sets ReadyForPickupAt, and queues the automated SMS and email with the outstanding balance (milestone 2)
  Unknown order: OrderNotFoundException
  Not InProgress: InvalidOrderStatusException
- Order RegisterPayment(Guid orderId, decimal amount, string transactionReference)
  → records the full payment, adds history entries, and status Delivered
  Unknown order: OrderNotFoundException
  Empty transaction reference: ArgumentException
  Not ReadyForPickup: InvalidOrderStatusException
  Amount is not the outstanding balance: PaymentAmountMismatchException
  Transaction already registered: DuplicatePaymentException
- Order MarkDelivered(Guid orderId)
  → status Delivered when nothing is due
  Unknown order: OrderNotFoundException
  Not ReadyForPickup: InvalidOrderStatusException
  Outstanding balance: PaymentRequiredException
- Order AssignToMe(Guid orderId)  (milestone 2)
  → the order is assigned to the employee, with an OrderAssigned history entry
  → the employee who had it gets an OrderTakenOver notification
  → no change when the employee already has it
  Unknown order: OrderNotFoundException
  Delivered: InvalidOrderStatusException
- Order SendMessage(Guid orderId, CommunicationChannel channel, string content)  (milestone 2)
  → a queued outgoing message (Manual) to the customer's phone number or email address, and a history entry
  Unknown order: OrderNotFoundException
  Empty content: ArgumentException
- Order RecordMeasurement(Guid orderId, string name, decimal valueCm)  (milestone 3)
  → the measurement, or the new value for a name the order has, and a MeasurementRecorded history entry ("Brystvidde: 92 cm")
  Empty name, or a value that is not more than 0 and less than 300: ArgumentException
  Delivered: InvalidOrderStatusException
- OrderSignature RecordSignature(Guid orderId, string signerName, string imagePngBase64, decimal? inspectionFee)  (milestone 3)
  → the signature with the signed text (MessageTexts.OrderConfirmation), the initial approval with the signature's id as the reference,
    and the inspection fee agreement when the fee is more than 0
  Empty name, or a picture that is not a PNG: ArgumentException
- Order SendInvoice(Guid orderId, string description, decimal amount, DateOnly dueDate, string accountNumber)  (milestone 3)
  → the invoice (Sent, number 1001-1), a queued email to the customer, and an InvoiceSent history entry
  Empty description, an amount of 0 or less, or a due date that has passed: ArgumentException
  More than AmountNotInvoiced: ArgumentException
- Order RegisterInvoicePayment(Guid orderId, Guid invoiceId, string transactionReference)  (milestone 3)
  → a payment with the invoice's amount, the invoice Paid, and a PaymentReceived history entry. The status does not change.
  Unknown invoice: InvoiceNotFoundException
  Already paid: InvalidOperationException
  Transaction already registered: DuplicatePaymentException
- CustomerExport ExportCustomer(Guid customerId)  (milestone 3)
  → the customer and every order of theirs
- Customer AnonymizeCustomer(Guid customerId)  (milestone 3)
  → removes the name, the contact details, the measurements, the signatures and the message texts, keeps the amounts,
    and a CustomerAnonymized history entry on every order
  An order that is not Delivered: InvalidOperationException

ProductService (milestone 2)

- IReadOnlyList<Product> ListProducts(OrderType? orderType)
  → the products for the order type, every product when null, sorted by name

MessageService (milestone 2)

- Task<int> SendQueuedAsync()
  → sends every queued message through ISmsSender or IEmailSender, and returns how many were sent
  → a sent message gets Sent and the provider's message id
  → a message the provider refuses gets Failed, and a CommunicationFailed history entry, without changing the status
- Order? RecordIncomingSms(string fromPhone, string content, string providerMessageId, DateTimeOffset receivedAt)
  → the reply as an incoming message (Customer, Received) in the matched order, and a CustomerReplied notification
  → null when no order matches, or the provider's message id is already recorded
- Order? RecordIncomingEmail(Guid repliedToMessageId, string fromAddress, string content, string providerMessageId, DateTimeOffset receivedAt)
  → the same, in the order of the message that was replied to
- void UpdateDeliveryStatus(string providerMessageId, CommunicationOutcome outcome)
  → Delivered or Failed on the message; Failed also adds a CommunicationFailed history entry
  → nothing when the id is unknown

NotificationService (milestone 2)

- IReadOnlyList<Notification> ListNotifications()
  → the logged-in employee's notifications, unread first, then newest first
- Notification MarkRead(Guid notificationId)
  → sets ReadAt
  Unknown notification, or another employee's: NotificationNotFoundException
```

Exceptions:

- CustomerNotFoundException, OrderNotFoundException, ProductNotFoundException, NotificationNotFoundException and InvoiceNotFoundException derive from KeyNotFoundException.
- InvalidOrderStatusException, PaymentAmountMismatchException, DuplicatePaymentException and PaymentRequiredException derive from InvalidOperationException.

Calculated values:

- CurrentAgreedPrice = InitialAgreedPrice + the sum of approved price adjustments.
- OutstandingBalance = CurrentAgreedPrice − the sum of registered payments.
- InitialAgreedPrice may be zero for an order that is done free of charge.
- A price adjustment is only included in CurrentAgreedPrice after its CustomerApproval is recorded.
- LineTotal = Quantity × UnitPrice.
- InitialAgreedPrice = the sum of the line totals when the order is created (milestone 2).
- CurrentAgreedPrice = InitialAgreedPrice + the approved price adjustments + the line totals of lines added during the work (milestone 2).
- IsCovered = the type is Reclamation and CurrentAgreedPrice is 0 (milestone 2).
- AmountNotInvoiced = OutstandingBalance − the invoices that are Sent (milestone 3).

History:

- OrderHistoryEntry stores the activity type, the time, who did it, and a reference to the detailed record when there is one.
- RelatedEntityId references the fitting, decision request, approval, communication or payment.
- Communication content is stored in CommunicationEntry, not copied into the history.
- ActorDisplayName is the employee's first name and the first letter of the last name, like "Joakim B.".
- A StatusChanged entry stores FromStatus and ToStatus, so the timeline can show "InProgress → WaitingForCustomer" (milestone 2: the fields are in §4, but not in the code yet).
- The API keeps the history oldest first. The website shows it newest first (milestone 2).

Dependencies:

- ICustomerRepository and IOrderRepository, with in-memory fakes for the Core tests.
- TimeProvider (the clock, so the tests can set the time for CreatedAt, fittings and payments).
- Core receives confirmed payment data. Checking it against the payment terminal is a later integration.
- Core records communication and raises notification requests, but does not send email or SMS.
- No HTTP, frontend, database or external providers in Core.
- Milestone 2: IProductRepository (fixed data), INotificationRepository, and IUserRepository.GetByRole (the Workshop employees to notify when nobody has the order).
- Milestone 2: ISmsSender and IEmailSender in Core, implemented in Infrastructure (TwilioSmsSender, MailgunEmailSender) and as fakes in the tests. Without provider settings, the API uses senders that only write to the log.
- Milestone 2: the webhooks check the provider's signature in the API, before Core is called.
- The API (TailorManager.Api) calls CustomerService and OrderService, and only translates their results and exceptions to status codes. The contract is in api.md.

### Web pages

Milestone 2 replaces the pages from milestone 1: FrontDeskSearchPage and FrontDeskOrdersPage become FrontDeskHomePage, and the order forms move into NewOrderWindow and the timeline.

~~~text
Hosting: Blazor WebAssembly (nginx in Docker Compose, and GitHub Pages for the live demo)
Client:  own API (api.md), with the token from POST /auth/login
Menu:    down the left side, an icon and a name per item
         FrontDesk: Home, New order, New customer
         Workshop:  Home, and one item per status with the number of orders (GET /orders/summary)

Home                     /                          shows: the site name, one sentence about it, and the Log in and Register buttons
LoginPage                /login                     does:  log in, and go to the start page for the role
                                                    calls: POST /auth/login, GET /auth/me
                                                    errors: "Wrong username or password"
RegisterPage             /register                  does:  register with first name, last name and part
                                                    calls: POST /auth/register
                                                    errors: shows the message from 400 and 409
FrontDeskHomePage        /front-desk                shows: the search, today's fittings, the newest submitted orders, the orders ready for pickup,
                                                           and the orders ready for more than 14 days
                                                    does:  the search shows the matching customers with their orders in a list under the field;
                                                           an order number opens the order
                                                    calls: GET /customers?searchTerm=, GET /orders?customerId=, GET /orders/number/{orderNumber},
                                                           GET /fittings?from=&to=, GET /orders?status=Submitted&sort=newest,
                                                           GET /orders?status=ReadyForPickup, GET /orders?status=ReadyForPickup&readyBefore=
                                                    states: no match ("No customers found"), error ("Could not load customers")
WorkshopHomePage         /workshop                  shows: the newest orders, my orders, my notifications, the most urgent orders (by due date),
                                                           and the queues: per status, the payable and the covered orders
                                                    calls: GET /orders?sort=newest, GET /orders?assignedTo=me, GET /notifications,
                                                           GET /orders?sort=dueDate, GET /orders/summary
                                                    does:  a notification opens its order and is marked read (PATCH /notifications/{id}/read)
WorkshopOrdersPage       /workshop/orders/{status}  shows: the orders with the status from the menu
                                                    calls: GET /orders?status=
                                                    states: empty ("No orders yet"), error ("Could not load orders")
NewOrderWindow           (a window over the page)   does:  the 7 steps in §3: Next is only possible when the step is filled in,
                                                           Previous goes back, and the X closes it without creating anything
                                                    calls: GET /products?orderType=, GET /customers?searchTerm=, POST /customers, GET /orders?customerId=,
                                                           POST /orders, POST /orders/{id}/approvals, POST /orders/{id}/inspection-fee-agreements
                                                    errors: shows the message from 400, 404 and 409 on the step
NewCustomerWindow        (a window over the page)   does:  the customer form, also used as step 2 of NewOrderWindow
                                                    calls: POST /customers
OrderDetailsPage         /orders/{id}               shows: at the top the order number, the description and the outstanding balance;
                                                           the products and services with their totals;
                                                           to the right, fixed: status, assigned employee, due date, customer (name, phone, email),
                                                           earlier order, next fitting, payable or covered;
                                                           below, the timeline newest first, with a line per date, and an icon per type:
                                                           notes, messages (channel, content, Sent, Delivered or Failed), status changes (from → to),
                                                           decision requests (Approve and Reject while pending), fittings (Complete while open),
                                                           approvals and payments
                                                    does:  the menu on the left has the actions for the logged-in part that the status allows;
                                                           the row above the timeline chooses Note, SMS or Email and sends it;
                                                           Workshop: Take order
                                                    calls: GET /orders/{id}, GET /customers/{id}, and the PATCH and POST endpoints under /orders/{id}
                                                    states: not found ("Order not found")
                                                    errors: shows the message from 400 and 409
~~~

Mockups (milestone 2), drawn in Excalidraw. `Documentation/mockups/tailormanager.excalidraw` is the source, and each page is exported on its own with the scene embedded, so the SVG opens in Excalidraw again:

| Page | Mockup |
|---|---|
| FrontDeskHomePage | ![FrontDesk start page](mockups/frontdesk-home.png) |
| WorkshopHomePage | ![Workshop start page](mockups/workshop-home.png) |
| NewOrderWindow | ![New order window](mockups/new-order-window.png) |
| OrderDetailsPage | ![Order page](mockups/order-page.png) |

Stored in: PostgreSQL with EF Core (tables: Customers, Orders, Users, Products and Notifications, and the lists on an order in tables of their own). The products are fixed data (HasData in TailorManagerDbContext), and the order numbers come from a sequence that starts at 1001.

Notes:

- Reclamation work is registered as a new order linked to the original order. In milestone 2 it is its own OrderType, Reclamation, and is always covered.
- CustomerApproval can record an agreed inspection fee, but how the fee is assessed and applied is Later (§2).
- Milestone 2 changes code from milestone 1: CreateOrder takes lines instead of agreedPrice, ListOrders takes an OrderFilter, RequestCustomerDecision takes a productId, and the website shows the history newest first. The tests for those are changed in the cycle that changes the method (the old agreedPrice becomes one manual line), not deleted.
- The Theory tests get the new order actions: "Act on an unknown order" gets AssignToMe and SendMessage, and "Act on a delivered order" gets AssignToMe (a message can still be sent after delivery).
- OrderStatus holds one status at a time. An order that waits for a customer decision and a fitting at the same time is not defined yet (§6).
- Employees log in (§6). Each method that adds a history entry takes the logged-in employee as its last parameter, and the controllers send the employee from the token. The first one is tested in "The history shows who did it" in §5.

## 5 Test list

One heading per function, with one line per category. The API lines are the first line and status of the block in api.md.

The headings are in the order the cycles are taken: the main flow first, then the rules (409), the invalid input (400) and the unknown ids (404). Login (401) and the role (403) for an endpoint come right after the function that makes the endpoint, so each function is done in every category at once.

No cycle, built on the module page: Register an employee and Log in (Innlogging), Storage is unavailable (Funksjoner), and One menu per part (Web). Pages require login and Infrastructure are taken in a module, not in Funksjoner, so they stand last: Pages require login is taken in the frontend part of Innlogging, which needs the Web project.

### (FrontDesk) Add a customer

- [x] Core: a new customer can be added with name, phone number, email and address
- [x] API: POST /customers → 201 Created
- [x] Web: the new customer form on the search page adds a customer and shows it in the results
- [x] Web client: AddCustomerAsync posts the customer to /customers
- [x] EF: an added customer can be read back by id

### Register an employee

- [x] API: POST /auth/register → 201 Created
- [x] API: POST /auth/register → 409 Conflict (username is taken)
- [x] API: POST /auth/register with missing details or an unknown role → 400 Bad Request
- [x] API: the password is stored as a hash
- [x] Web: the register page creates an employee with a role
- [x] Web: the register page shows the message from 400 and 409
- [x] Web client: RegisterAsync posts to /auth/register
- [x] EF: an employee is saved with a hashed password

### Log in

- [x] API: POST /auth/login → 200 OK with a token
- [x] API: POST /auth/login → 401 Unauthorized (wrong username or password)
- [x] API: GET /auth/me → 200 OK with the username and the role
- [x] Web: the login page keeps the token and shows the menu for the role
- [x] Web: the login page shows "Wrong username or password"
- [x] Web client: LoginAsync posts to /auth/login, and gets the role from /auth/me
- [x] Web client: GetOrdersAsync and GetCustomersAsync send the token

### Customers require login

- [x] API: POST /customers without a token → 401 Unauthorized

### (FrontDesk) Only FrontDesk can add customers

- [x] API: POST /customers as Workshop → 403 Forbidden

### (FrontDesk) Get a customer

- [x] Core: a customer can be found by id
- [x] API: GET /customers/{customerId} → 200 OK
- [x] Web: the order page shows the customer's name and phone
- [x] Web client: GetCustomerAsync gets /customers/{customerId}

### (FrontDesk) Create an order

- [x] Core: a new order for a garment or a repair is Submitted, with its agreed price and a history entry
- [x] Core: a new order gets the current time as CreatedAt
- [x] API: POST /orders → 201 Created
- [x] Web: the new order form on the search page creates an order for the chosen customer
- [x] Web client: CreateOrderAsync posts the order to /orders
- [x] EF: a created order is read back with its history

### Orders require login

- [x] API: POST /orders without a token → 401 Unauthorized

### (FrontDesk) Only FrontDesk can create orders

- [x] API: POST /orders as Workshop → 403 Forbidden

### The history shows who did it

- [x] Core: CreateOrder stores the employee it gets in the history entry
- [x] API: POST /orders records the logged-in employee in the history, like "Kari N."

### (Workshop) Open an order

- [x] Core: an order can be found by id, with its history
- [x] API: GET /orders/{orderId} → 200 OK
- [x] Web: the order page shows the order and its status (the history list comes in "Order history")
- [x] Web client: GetOrderAsync gets /orders/{orderId}

### (Workshop) Start work

- [x] Core: starting a submitted order sets InProgress and adds a history entry
- [x] API: PATCH /orders/{orderId}/start → 200 OK
- [x] Web: clicking Start shows the order as InProgress
- [x] Web client: StartWorkAsync patches /orders/{orderId}/start
- [x] EF: the new status and the history entry are saved

### (Workshop) Only Workshop can start work

- [x] API: PATCH /orders/{orderId}/start as FrontDesk → 403 Forbidden
- [x] Web: the Start button is hidden for FrontDesk

### (Workshop) Start an order that is not submitted

- [x] Core: starting fails when the order is not Submitted
- [x] API: PATCH /orders/{orderId}/start → 409 Conflict
- [x] Web: the page shows "The order is not Submitted"

### (Workshop) Record work

- [x] Core: a work note on an order in progress is added to the history
- [x] API: POST /orders/{orderId}/notes → 200 OK
- [x] Web: the note form sends the note (the page shows it in the history list from "Order history")
- [x] Web client: AddWorkNoteAsync posts the note to /orders/{orderId}/notes

### (Workshop) Only Workshop can record work

- [x] API: POST /orders/{orderId}/notes as FrontDesk → 403 Forbidden
- [x] Web: the note form is hidden for FrontDesk

### (Workshop) Mark ready for pickup

- [x] Core: marking an order in progress ReadyForPickup adds a history entry and a notification request
- [x] API: PATCH /orders/{orderId}/ready-for-pickup → 200 OK
- [x] Web: clicking Ready for pickup shows the order as ReadyForPickup
- [x] Web client: MarkReadyForPickupAsync patches /orders/{orderId}/ready-for-pickup

### (Workshop) Only Workshop can mark orders ready for pickup

- [x] API: PATCH /orders/{orderId}/ready-for-pickup as FrontDesk → 403 Forbidden
- [x] Web: the Ready for pickup button is hidden for FrontDesk

### (FrontDesk) Register payment and deliver

- [x] Core: a correct full payment is recorded, and the order is Delivered
- [x] API: POST /orders/{orderId}/payments → 200 OK
- [x] Web: the payment form registers the payment and shows the order as Delivered
- [x] Web client: RegisterPaymentAsync posts the payment to /orders/{orderId}/payments
- [x] EF: the payment is saved with the order

### (FrontDesk) Only FrontDesk can register payments

- [x] API: POST /orders/{orderId}/payments as Workshop → 403 Forbidden
- [x] Web: the payment form is hidden for Workshop

### (FrontDesk) Create a free order

- [x] Core: an order with price zero has no outstanding balance
- [x] API: POST /orders with agreedPrice 0 → 201 Created, with outstandingBalance 0
- [x] Web: the order page shows nothing to pay

### (FrontDesk) Deliver an order with nothing to pay

- [x] Core: an order with no outstanding balance can be marked Delivered
- [x] API: PATCH /orders/{orderId}/delivered → 200 OK
- [x] Web: clicking Deliver shows the order as Delivered
- [x] Web client: MarkDeliveredAsync patches /orders/{orderId}/delivered

### (FrontDesk) Only FrontDesk can deliver orders

- [x] API: PATCH /orders/{orderId}/delivered as Workshop → 403 Forbidden
- [x] Web: the Deliver button is hidden for Workshop

### (Workshop) List orders

- [x] Core: orders can be listed, filtered by status and by customer
- [x] API: GET /orders?status={status}&customerId={customerId} → 200 OK
- [x] Web: the order list filters by status and by customer
- [x] Web client: ListOrdersAsync gets /orders with the filters
- [x] EF: the filter runs in the database

### (FrontDesk) See the orders ready for pickup

- [x] Web: the Ready for pickup page shows only the orders that are ReadyForPickup

### (FrontDesk) Find customers

- [x] Core: searching by name, phone number or email returns only the matching customers
- [x] Core: without a search term, every customer is returned
- [x] API: GET /customers?searchTerm={searchTerm} → 200 OK
- [x] API: GET /customers without searchTerm → 200 OK, with every customer
- [x] Web: the search shows only the matching customers, each with its orders
- [x] Web client: FindCustomersAsync gets /customers?searchTerm={searchTerm}
- [x] EF: the search runs in the database

### (FrontDesk) Only FrontDesk can find customers

- [x] API: GET /customers as Workshop → 403 Forbidden

### Order history

- [x] Core: the history is returned oldest first, references the detailed records, and earlier entries are never changed
- [x] API: GET /orders/{orderId} → 200 OK, with the history oldest first
- [x] Web: the history list shows who did what and when, oldest first
- [x] EF: the history is read back oldest first

### (Workshop) Ask for a customer decision

- [x] Core: asking for a change sets WaitingForCustomer, adds a notification request, and keeps the agreed price
- [x] API: POST /orders/{orderId}/decision-requests → 200 OK
- [x] Web: the decision form shows the order as WaitingForCustomer
- [x] Web client: RequestCustomerDecisionAsync posts to /orders/{orderId}/decision-requests
- [x] EF: the decision request is saved with the order

### (Workshop) Only Workshop can ask for customer decisions

- [x] API: POST /orders/{orderId}/decision-requests as FrontDesk → 403 Forbidden
- [x] Web: the decision form is hidden for FrontDesk

### (Workshop) Ask for a second decision while waiting

- [x] Core: a second request while WaitingForCustomer is added, the order keeps waiting, and no new notification request is raised
- [x] API: POST /orders/{orderId}/decision-requests → 200 OK, still WaitingForCustomer

### (Workshop) Approve a change

- [x] Core: an approved change records the approval, and updates the agreed work and price
- [x] Core: a change approved by SMS records SMS as the method
- [x] API: POST /orders/{orderId}/decision-requests/{requestId}/decision → 200 OK
- [x] Web: approving a change shows the new agreed price
- [x] Web client: RecordCustomerDecisionAsync posts to /orders/{orderId}/decision-requests/{requestId}/decision
- [x] EF: the approval and the price adjustment are saved with the order

### (Workshop) Only Workshop can record customer decisions

- [x] API: POST /orders/{orderId}/decision-requests/{requestId}/decision as FrontDesk → 403 Forbidden
- [x] Web: the Approve and Reject buttons are hidden for FrontDesk

### (Workshop) Approve a change without a price

- [x] Core: an approved change without a price adjustment is Approved, and the agreed price is unchanged
- [x] API: POST /orders/{orderId}/decision-requests/{requestId}/decision → 200 OK, the price unchanged

### (Workshop) Reject a change

- [x] Core: a rejected change keeps the agreed work and price
- [x] API: POST /orders/{orderId}/decision-requests/{requestId}/decision with approved false → 200 OK, the price unchanged
- [x] Web: rejecting a change keeps the agreed price on the page

### (Workshop) Resume after the customer decisions

- [x] Core: the order returns to InProgress only when no request is pending
- [x] API: the last decision → 200 OK, with status InProgress

### (Workshop) Schedule a fitting

- [x] Core: scheduling a fitting stores the date and time, and sets WaitingForFitting
- [x] API: POST /orders/{orderId}/fittings → 200 OK
- [x] Web: the fitting form shows the appointment and WaitingForFitting
- [x] Web client: ScheduleFittingAsync posts to /orders/{orderId}/fittings
- [x] EF: the fitting is saved with the order

### (Workshop) Only Workshop can schedule fittings

- [x] API: POST /orders/{orderId}/fittings as FrontDesk → 403 Forbidden
- [x] Web: the fitting form is hidden for FrontDesk

### (Workshop) Complete a fitting

- [x] Core: completing a fitting records its outcome
- [x] API: PATCH /orders/{orderId}/fittings/{fittingId}/complete → 200 OK
- [x] Web: completing a fitting shows its outcome
- [x] Web client: CompleteFittingAsync patches /orders/{orderId}/fittings/{fittingId}/complete

### (Workshop) Only Workshop can complete fittings

- [x] API: PATCH /orders/{orderId}/fittings/{fittingId}/complete as FrontDesk → 403 Forbidden
- [x] Web: the Complete button is hidden for FrontDesk

### (Workshop) Resume after the fittings

- [x] Core: the order returns to InProgress only when every fitting is completed
- [x] API: the last completed fitting → 200 OK, with status InProgress

### (Workshop) Record communication

- [x] Core: incoming and outgoing email and SMS are added to the history
- [x] API: POST /orders/{orderId}/communications → 200 OK
- [x] Web: the communication form adds the message to the order
- [x] Web client: RecordCommunicationAsync posts to /orders/{orderId}/communications
- [x] EF: the communication is saved with the order

### (Workshop) Only Workshop can record communication

- [x] ~~API: POST /orders/{orderId}/communications as FrontDesk → 403 Forbidden~~ (milestone 3: both parts can)
- [x] Web: the communication form is hidden for FrontDesk

### (Workshop) Failed communication

- [x] Core: a failed message is recorded without changing the order status
- [x] API: POST /orders/{orderId}/communications with outcome Failed → 200 OK, the status unchanged
- [x] Web: the order page shows the message as Failed

### (FrontDesk) Record the initial approval

- [x] Core: the signed intake form is recorded as the initial approval
- [x] API: POST /orders/{orderId}/approvals → 201 Created
- [x] Web: the intake form records the reference to the signed form
- [x] Web client: RecordInitialApprovalAsync posts to /orders/{orderId}/approvals
- [x] EF: the approval is saved with the order

### (FrontDesk) Only FrontDesk can record the initial approval

- [x] API: POST /orders/{orderId}/approvals as Workshop → 403 Forbidden
- [x] Web: the intake form is hidden for Workshop

### (FrontDesk) Record an inspection fee agreement

- [x] Core: a written inspection fee agreement is recorded with its amount and document reference
- [x] API: POST /orders/{orderId}/inspection-fee-agreements → 201 Created
- [x] Web: the intake form records the inspection fee agreement
- [x] Web client: RecordInspectionFeeAgreementAsync posts to /orders/{orderId}/inspection-fee-agreements

### (FrontDesk) Only FrontDesk can record an inspection fee agreement

- [x] API: POST /orders/{orderId}/inspection-fee-agreements as Workshop → 403 Forbidden
- [x] Web: the inspection fee form is hidden for Workshop

### (FrontDesk) Link to an earlier order

- [x] Core: an order can be linked to an earlier order from the same customer
- [x] API: POST /orders with relatedOrderId → 201 Created
- [x] Web: the order form lets the employee pick an earlier order from the same customer
- [x] EF: the link to the earlier order is saved

### (Web) Empty list and errors

- [x] Web: the order list shows "No orders yet"
- [x] Web: the pages show "Could not load orders" when the API does not answer
- [x] Web: the customer search shows "No customers found"
- [x] Web: the search page shows "Could not load customers" when the API does not answer
- [x] Web: the new customer form shows the API's message when it says no

### (Workshop) Work note on an order not in progress

- [x] Core: adding a work note fails when the order is not InProgress
- [x] API: POST /orders/{orderId}/notes → 409 Conflict
- [x] Web: the page shows "The order is not in progress"

### (Workshop) Mark ready for pickup when not in progress

- [x] Core: marking ReadyForPickup fails when the order is not InProgress
- [x] API: PATCH /orders/{orderId}/ready-for-pickup → 409 Conflict
- [x] Web: the page shows "The order is not in progress"

### (Workshop) Ask for a decision when not in progress

- [x] Core: asking for a change fails when the order is not InProgress or WaitingForCustomer
- [x] API: POST /orders/{orderId}/decision-requests → 409 Conflict

### (Workshop) Decision without a written response

- [x] Core: recording a decision fails when no written response is recorded
- [x] API: POST /orders/{orderId}/decision-requests/{requestId}/decision → 409 Conflict
- [x] Web: the page shows "Record the customer's written response first"

### (Workshop) Decide on a request that is already answered

- [x] Core: recording a second decision for the same request fails and changes nothing
- [x] API: POST /orders/{orderId}/decision-requests/{requestId}/decision → 409 Conflict

### (Workshop) Schedule a fitting when not in progress

- [x] Core: scheduling a fitting fails when the order is not InProgress or WaitingForFitting
- [x] API: POST /orders/{orderId}/fittings → 409 Conflict

### (Workshop) Complete a fitting on an order that is not waiting

- [x] Core: completing a fitting fails when the order is not WaitingForFitting
- [x] API: PATCH /orders/{orderId}/fittings/{fittingId}/complete → 409 Conflict

### (Workshop) Complete a fitting twice

- [x] Core: completing a fitting that is already completed fails and keeps the first outcome
- [x] API: PATCH /orders/{orderId}/fittings/{fittingId}/complete → 409 Conflict

### (FrontDesk) Pay before the order is ready

- [x] Core: payment fails when the order is not ReadyForPickup
- [x] API: POST /orders/{orderId}/payments → 409 Conflict
- [x] Web: the page shows "The order is not ready for pickup"

### (FrontDesk) Pay the wrong amount

- [x] Core: a payment with the wrong amount fails and changes nothing
- [x] API: POST /orders/{orderId}/payments → 409 Conflict
- [x] Web: the page shows "The amount is not the outstanding balance"

### (FrontDesk) Pay with a transaction that is already registered

- [x] Core: a payment with a transaction reference that is already registered fails and changes nothing
- [x] API: POST /orders/{orderId}/payments → 409 Conflict
- [x] EF: the check for the transaction reference runs in the database

### (FrontDesk) Deliver before the order is ready

- [x] Core: marking Delivered fails when the order is not ReadyForPickup
- [x] API: PATCH /orders/{orderId}/delivered → 409 Conflict

### (FrontDesk) Deliver with an outstanding balance

- [x] Core: marking Delivered fails while there is an outstanding balance
- [x] API: PATCH /orders/{orderId}/delivered → 409 Conflict
- [x] Web: the page shows "Register the payment first"

### (Workshop) Act on a delivered order

- [x] Core: every order action with a status rule fails with InvalidOrderStatusException on a Delivered order (one test per method, as a Theory)
- [x] API: PATCH /orders/{orderId}/start on a Delivered order → 409 Conflict

### (FrontDesk) Link to another customer's order

- [x] Core: linking fails when the earlier order belongs to another customer
- [x] API: POST /orders → 409 Conflict
- [x] Web: the order form shows "The earlier order belongs to another customer"

### (FrontDesk) Add a customer with missing details

- [x] Core: adding a customer fails when the name, phone number, email or address is empty
- [x] API: POST /customers → 400 Bad Request
- [x] Web: the customer form shows which field is missing

### (FrontDesk) Create an order with a negative price

- [x] Core: creating an order fails when the price is negative
- [x] API: POST /orders → 400 Bad Request
- [x] Web: the order form shows "The price cannot be negative"

### (FrontDesk) Create an order without a work description

- [x] Core: creating an order fails when the work description is empty
- [x] API: POST /orders → 400 Bad Request
- [x] Web: the order form shows "The work description is required"

### (FrontDesk) Initial approval without a document reference

- [x] Core: recording a signed form fails without a document reference
- [x] API: POST /orders/{orderId}/approvals → 400 Bad Request

### (FrontDesk) Inspection fee with a negative amount

- [x] Core: recording an inspection fee agreement fails when the amount is negative
- [x] API: POST /orders/{orderId}/inspection-fee-agreements → 400 Bad Request

### (FrontDesk) Inspection fee without a document reference

- [x] Core: recording an inspection fee agreement fails without a document reference
- [x] API: POST /orders/{orderId}/inspection-fee-agreements → 400 Bad Request

### (Workshop) Empty work note

- [x] Core: adding an empty work note fails
- [x] API: POST /orders/{orderId}/notes → 400 Bad Request
- [x] Web: the note form shows "The note is required"

### (Workshop) Ask for an empty change

- [x] Core: asking for a decision fails when the proposed work change is empty
- [x] API: POST /orders/{orderId}/decision-requests → 400 Bad Request

### (Workshop) Schedule a fitting in the past

- [x] Core: scheduling a fitting fails when the date is before the current time
- [x] API: POST /orders/{orderId}/fittings → 400 Bad Request
- [x] Web: the fitting form shows "The date has passed"

### (Workshop) Schedule a fitting without a date

- [x] Web: the fitting form shows "Choose a date and time."

### (Workshop) Record a message without content

- [x] Core: recording communication fails when the content is empty
- [x] API: POST /orders/{orderId}/communications → 400 Bad Request

### (FrontDesk) Pay without a transaction reference

- [x] Core: a payment with an empty transaction reference fails and changes nothing
- [x] API: POST /orders/{orderId}/payments → 400 Bad Request

### (FrontDesk) Create an order for an unknown customer

- [x] Core: creating an order fails when the customer does not exist
- [x] API: POST /orders → 404 Not Found

### (FrontDesk) Link to an unknown order

- [x] Core: creating an order fails when the earlier order does not exist
- [x] API: POST /orders → 404 Not Found

### (FrontDesk) Get an unknown customer

- [x] Core: finding a customer fails when the id does not exist
- [x] API: GET /customers/{customerId} → 404 Not Found

### (Workshop) Open an unknown order

- [x] Core: opening an order fails when the id does not exist
- [x] API: GET /orders/{orderId} → 404 Not Found
- [x] Web: the order page shows "Order not found"

### (Workshop) Act on an unknown order

- [x] Core: every order action with an unknown order id fails with OrderNotFoundException (one test per method, as a Theory)
- [x] API: every endpoint under /orders/{orderId} → 404 Not Found

### (Workshop) Complete an unknown fitting

- [x] Core: completing a fitting fails when the fitting id does not exist
- [x] API: PATCH /orders/{orderId}/fittings/{fittingId}/complete → 404 Not Found

### (Workshop) Decision for an unknown request

- [x] Core: recording a decision fails when the request id does not exist
- [x] API: POST /orders/{orderId}/decision-requests/{requestId}/decision → 404 Not Found

### Storage is unavailable

- [x] Core: CustomerService and OrderService let the storage error through (BrokenCustomerRepository and BrokenOrderRepository)
- [x] API: GET /customers when the storage is down → 503 Service Unavailable
- [x] API: GET /orders when the storage is down → 503 Service Unavailable

### Pages require login

- [x] Web: a logged-out user who opens a page is sent to the login page

### One menu per part

- [x] Web: the menu shows the FrontDesk pages or the Workshop pages for the logged-in role
- [x] Web: the menu links every page for the part

### Infrastructure

- [x] Docker: the api container answers /health with 200
- [x] Docker: the website container shows the start page

Manual checks:

- [x] The workflow is green in Actions
- [x] Orders are still there after docker compose restart api
- [x] Login works in Swagger and in the .http file, and a request without a token gets 401
- [x] Frontend: the main flow works in the browser (FrontDesk and Workshop)
- [x] Frontend: a rule that stops an action shows the API's error message
- [x] The site is readable on a phone

Later questions:

- [ ] Can an order wait for a customer decision and a fitting at the same time?
- [x] When is reclamation work free, and who decides that the grounds are valid? (milestone 2: a reclamation is always covered, and FrontDesk decides by choosing the type)
- [ ] When is the inspection fee charged, and how is it calculated?
- [ ] Is a fitting outside opening hours invalid?

**Milestone 2**

The same rules as above: one heading per function, the main flow first, then login (401) and the role (403), the rules (409), the invalid input (400) and the unknown ids (404). The headings come in the order the cycles are taken: the order lines and numbers first, because everything after builds on them, then the lists, the assignment and the notifications, the timeline, the messages, and last the windows and pages in the website.

### (FrontDesk) List the products for an order type

- [x] Core: the products for an order type, sorted by name, and every product without a type
- [x] API: GET /products?orderType={orderType} → 200 OK
- [x] Web client: ListProductsAsync gets /products with the type
- [x] EF: the fixed products are in the database, and the filter runs there

### Products require login

- [x] API: GET /products without a token → 401 Unauthorized

### (FrontDesk) Create an order with products

- [x] Core: a product line gets the product's name and price, and the agreed price is the sum of the lines
- [x] Core: a manual line keeps its own description and price
- [x] API: POST /orders with lines → 201 Created, with the lines and the agreed price
- [x] Web client: CreateOrderAsync posts the lines
- [x] EF: the lines are read back with the order

### (FrontDesk) The order number

- [x] Core: a new order gets the next order number, starting at 1001
- [x] API: POST /orders → 201 Created, with orderNumber
- [x] API: GET /orders/number/{orderNumber} → 200 OK
- [x] Web client: GetOrderByNumberAsync gets /orders/number/{orderNumber}
- [x] EF: the numbers come from the database sequence, and an order is found by its number

### (FrontDesk) Create a reclamation

- [x] Core: a reclamation gets price 0 on every line, and is covered
- [x] API: POST /orders with type Reclamation → 201 Created, with isCovered true

### (FrontDesk) Create an order with a due date

- [x] Core: the due date is stored, and an order without one has none
- [x] API: POST /orders with dueDate → 201 Created
- [x] EF: the due date is saved

### (FrontDesk) Create an order without lines

- [x] Core: creating an order without lines fails
- [x] API: POST /orders → 400 Bad Request

### (FrontDesk) Create an order with an invalid line

- [x] Core: a quantity below 1, a manual line without description or price, and a negative price fail (one Theory)
- [x] API: POST /orders → 400 Bad Request

### (FrontDesk) Pick a product for the wrong order type

- [x] Core: a product that does not belong to the order type fails
- [x] API: POST /orders → 400 Bad Request

### (FrontDesk) Create a reclamation without an earlier order

- [x] Core: a reclamation without an earlier order fails
- [x] API: POST /orders → 400 Bad Request

### (FrontDesk) Create a reclamation with a price

- [x] Core: a reclamation with a manual line that has a price fails
- [x] API: POST /orders → 400 Bad Request

### (FrontDesk) Create an order with a due date in the past

- [x] Core: a due date before today fails
- [x] API: POST /orders → 400 Bad Request

### (FrontDesk) Create an order with an unknown product

- [x] Core: creating an order fails when the product does not exist
- [x] API: POST /orders → 404 Not Found

### (FrontDesk) Open an unknown order number

- [x] Core: finding an order fails when the number does not exist
- [x] API: GET /orders/number/{orderNumber} → 404 Not Found

### (Workshop) The queues

- [x] Core: for every status but Delivered, the number of payable and covered orders
- [x] API: GET /orders/summary → 200 OK
- [x] Web client: GetQueueSummaryAsync gets /orders/summary

### (Workshop) Newest and most urgent orders

- [x] Core: the orders can be sorted newest first, and by due date without the Delivered ones and with no due date last
- [x] API: GET /orders?sort=newest and GET /orders?sort=dueDate → 200 OK
- [x] Web client: ListOrdersAsync sends the sort
- [x] EF: the sorting runs in the database

### (FrontDesk) Ready for pickup for a long time

- [x] Core: marking an order ReadyForPickup sets ReadyForPickupAt, and the orders can be filtered on it
- [x] API: GET /orders?status=ReadyForPickup&readyBefore={time} → 200 OK
- [x] EF: ReadyForPickupAt is saved, and the filter runs in the database

### (FrontDesk) Today's fittings

- [x] Core: the fittings in a period, with the order number and the customer's name, earliest first
- [x] API: GET /fittings?from={time}&to={time} → 200 OK
- [x] Web client: ListFittingsAsync gets /fittings with the period
- [x] EF: the fittings are found in the database

### (Workshop) Take an order

- [x] Core: taking an order assigns it to the employee, with an OrderAssigned history entry
- [x] API: PATCH /orders/{orderId}/assign → 200 OK, with the employee's name
- [x] Web client: AssignToMeAsync patches /orders/{orderId}/assign
- [x] EF: the assigned employee is saved

### (Workshop) Only Workshop can take orders

- [x] API: PATCH /orders/{orderId}/assign as FrontDesk → 403 Forbidden

### (Workshop) Starting an order takes it

- [x] Core: starting an order nobody has assigns it to the employee who starts it

### (Workshop) My orders

- [x] Core: the orders can be filtered on the assigned employee
- [x] API: GET /orders?assignedTo=me → 200 OK, the logged-in employee's orders

### (Workshop) Take over another employee's order

- [x] Core: the order moves, and the employee who had it gets an OrderTakenOver notification
- [x] Core: taking an order you already have changes nothing

### (Workshop) My notifications

- [x] Core: the logged-in employee's notifications, unread first, then newest first
- [x] API: GET /notifications → 200 OK
- [x] Web client: ListNotificationsAsync gets /notifications
- [x] EF: the notifications are saved and read back per employee

### Notifications require login

- [x] API: GET /notifications without a token → 401 Unauthorized

### (Workshop) Mark a notification read

- [x] Core: marking a notification read sets ReadAt
- [x] API: PATCH /notifications/{notificationId}/read → 200 OK
- [x] Web client: MarkReadAsync patches /notifications/{notificationId}/read

### (Workshop) Take a delivered order

- [x] Core: taking a Delivered order fails (in the Theory "Act on a delivered order")
- [x] API: PATCH /orders/{orderId}/assign → 409 Conflict

### (Workshop) Mark another employee's notification read

- [x] Core: marking an unknown notification or another employee's notification read fails
- [x] API: PATCH /notifications/{notificationId}/read → 404 Not Found

### (Workshop) Propose a product during the work

- [x] Core: a decision request with a product proposes the product's price
- [x] Core: an approved request with a product adds an order line and a LineAdded history entry, and a reclamation becomes payable
- [x] API: POST /orders/{orderId}/decision-requests with productId → 200 OK
- [x] Web client: RequestCustomerDecisionAsync sends the productId
- [x] EF: the added line is saved

### (Workshop) Propose a product and a price together

- [x] Core: a decision request with both a product and a price adjustment fails
- [x] API: POST /orders/{orderId}/decision-requests → 400 Bad Request

### (Workshop) Propose an unknown product

- [x] Core: a decision request fails when the product does not exist
- [x] API: POST /orders/{orderId}/decision-requests → 404 Not Found

### Status changes in the history

- [x] Core: a StatusChanged entry stores the status before and after
- [x] API: GET /orders/{orderId} → 200 OK, with fromStatus and toStatus in the history
- [x] EF: fromStatus and toStatus are saved

### (Workshop) Send a message to the customer

- [x] Core: an SMS or email is queued to the customer's phone number or email address, with a history entry
- [x] API: POST /orders/{orderId}/messages → 200 OK, with the queued message
- [x] Web client: SendMessageAsync posts to /orders/{orderId}/messages
- [x] EF: the queued message is saved with its address

### (Workshop) Only Workshop can send messages

- [x] ~~API: POST /orders/{orderId}/messages as FrontDesk → 403 Forbidden~~ (milestone 3: both parts can, see «Both parts talk to the customer»)

### (Workshop) Send an empty message

- [x] Core: sending a message without content fails
- [x] API: POST /orders/{orderId}/messages → 400 Bad Request

### Send the queued messages

- [x] Core: SendQueuedAsync sends each queued message through ISmsSender or IEmailSender, and marks it Sent with the provider's id
- [x] Core: a message the provider refuses is marked Failed, with a CommunicationFailed history entry, and the status is unchanged
- [x] Infrastructure: TwilioSmsSender posts the SMS to Twilio and returns its id (a stubbed HttpClient)
- [x] Infrastructure: MailgunEmailSender posts the email to Mailgun, with the reply address, and returns its id (a stubbed HttpClient)
- [x] API: without provider settings, the API starts with the senders that only write to the log
- [x] EF: the queued messages are found in the database

### Automated messages

- [x] Core: entering WaitingForCustomer queues an SMS and an email with the customer's name, the order number, the change and the price
- [x] Core: each scheduled fitting queues an SMS and an email with its date and time
- [x] Core: ReadyForPickup queues an SMS and an email with the outstanding balance
- [x] Core: a second decision request while waiting queues no new messages

### The delivery status

- [x] Core: Delivered or Failed is set on the message with the provider's id, and Failed adds a CommunicationFailed history entry
- [x] Core: an unknown provider id changes nothing
- [x] API: POST /webhooks/sms/status and /webhooks/email/status with a valid signature → 200 OK

### The customer replies by SMS

- [x] Core: the reply is matched by the phone number's digits, without +47 and spaces, to the customer's only order that is not Delivered, or else to the order with the latest message to that number
- [x] Core: the reply is recorded as an incoming message from the customer, and the assigned employee gets a CustomerReplied notification (every Workshop employee when nobody has the order)
- [x] API: POST /webhooks/sms with a valid signature → 200 OK
- [x] EF: the customer is found by the phone number in the database

### The customer replies by email

- [x] Core: the reply is recorded in the order of the message it replies to, with a notification
- [x] API: POST /webhooks/email with a valid signature → 200 OK

### The same reply twice

- [x] Core: a reply with a provider id that is already recorded is ignored
- [x] API: POST /webhooks/sms twice → 200 OK, one message in the order
- [x] EF: the message is found by the provider id in the database

### A reply that matches no order

- [x] Core: a reply from an unknown number, or to an unknown message, is ignored
- [x] API: POST /webhooks/sms → 200 OK

### A webhook without a valid signature

- [x] API: POST /webhooks/sms and /webhooks/email with a missing or wrong signature → 401 Unauthorized, and nothing is recorded
- [x] Infrastructure: a saved Twilio webhook is read (From, Body, MessageSid), and X-Twilio-Signature is checked against the auth token
- [x] Infrastructure: a saved Mailgun webhook is read (recipient, sender, stripped-text, Message-Id), and its signature (timestamp, token, signature) is checked against the signing key

### (Both) The menu

- [x] Web: the menu is down the left side, with an icon and a name per item, for the logged-in part
- [x] Web: the Workshop menu has one item per status with the number of orders, and opens the list for the status

### (FrontDesk) The FrontDesk start page

- [x] Web: the start page shows today's fittings, the newest submitted orders, the orders ready for pickup, and the ones ready for more than 14 days
- [x] Web: the search shows the matching customers with their orders under the field, and an order number opens the order
- [x] Web: the search shows "No customers found" and "Could not load customers"

### (Workshop) The Workshop start page

- [x] Web: the start page shows the newest orders, my orders, my notifications, the most urgent orders, and the queues
- [x] Web: a notification opens its order and is marked read

### (FrontDesk) The new order window

- [x] Web: the window shows the 7 steps, and Next is only possible when the step is filled in
- [x] Web: the product step only shows the products for the chosen type, and a manual line can be added
- [x] Web: the earlier order is required for a reclamation
- [x] Web: the summary shows the lines, the total, and payable or covered
- [x] Web: Create sends the order, the signed form and the inspection fee, and opens the order
- [x] Web: the X closes the window without creating anything
- [x] Web: a new customer can be added in the customer step
- [x] Web: the step shows the API's message when it says no

### (FrontDesk) The new customer window

- [x] Web: the window adds a customer from the menu

### (Both) The order page

- [x] Web: the top shows the order number, the description and the outstanding balance, and the products and services with their totals
- [x] Web: the column to the right shows the status, the assigned employee, the due date, the customer, the earlier order, the next fitting, and payable or covered
- [x] Web: only the actions for the logged-in part that the status allows are shown (milestone 3: each where it belongs, see «Each action where it belongs»)
- [x] Web: Take order is shown for Workshop

### (Both) The timeline

- [x] Web: the timeline shows every entry newest first, with a line per date and an icon per type
- [x] Web: a note shows its text, a message its channel, content and Sent, Delivered or Failed, and a status change from → to
- [x] Web: a pending decision request has Approve and Reject, and an open fitting has Complete
- [x] Web: the row above the timeline sends a note, an SMS or an email

Manual checks (milestone 2):

- [ ] An SMS from the order reaches a verified phone (Twilio trial), and the reply shows in the order (through a tunnel)
- [ ] An email from the order arrives, and the reply shows in the order
- [ ] The automated messages arrive when the order enters WaitingForCustomer, WaitingForFitting and ReadyForPickup
- [x] The provider keys are not in the repository
- [ ] The queued messages are sent by the BackgroundService within a minute, without anyone calling the API
- [x] The pages look like the mockups in `Documentation/mockups` (§4, Web pages): the menu with icons on the left, the fixed column to the right on the order page, and the timeline that scrolls to the start of the order

### (FrontDesk) The customer signs the order confirmation

- [x] Core: the order confirmation has the lines, the price, the due date and the privacy notice
- [x] Core: the confirmation has the inspection fee when there is one
- [x] Core: the signature is stored with the signed text, and becomes the initial approval
- [x] Core: with an inspection fee, the signature is the fee agreement too
- [x] Core: a signature without a name, or that is not a PNG, fails
- [x] API: POST /orders/{orderId}/signatures → 201 Created, without the picture
- [x] API: POST /orders/{orderId}/signatures as Workshop → 403 Forbidden
- [x] API: GET /orders/{orderId}/signatures/{signatureId} → the PNG
- [x] EF: the signature is saved with its picture
- [x] Web client: SignAsync posts to /orders/{orderId}/signatures, and GetSignatureImageAsync reads the picture
- [x] Web: the last step in the new order window is the signature, and Sign and create creates the order and sends the signature
- [x] Web: Sign and create without a signature shows "The customer must sign."
- [x] Web: the order page shows the signature

### (Both) Record the customer's measurements

- [x] Core: a new measurement is added, with a history entry
- [x] Core: a new value for the same name replaces the old one
- [x] Core: a measurement without a name, or outside 0–300 cm, fails
- [x] Core: a delivered order cannot get new measurements
- [x] API: POST /orders/{orderId}/measurements → 200 OK, for both parts
- [x] EF: the measurements are saved
- [x] Web client: RecordMeasurementAsync posts to /orders/{orderId}/measurements
- [x] Web: the order page shows the measurements with the customer, and records a new one

### (FrontDesk) Send an invoice for part of the price

- [x] Core: the invoice is added, with its number, and queued to the customer's email
- [x] Core: an invoice for more than is left to invoice fails
- [x] Core: an invoice without a description, with an amount of 0 or less, or with a due date that has passed, fails
- [x] Core: an invoice payment is added and the invoice is paid
- [x] Core: an invoice that is paid, or unknown, cannot be paid
- [x] Core: an invoice payment with a transaction that is already registered fails
- [x] Core: the full payment at pickup takes what is left after the invoices, and marks the open invoices paid
- [x] Core: every payment stores when it was paid
- [x] API: POST /orders/{orderId}/invoices → 200 OK; as Workshop → 403 Forbidden
- [x] API: POST /orders/{orderId}/invoices/{invoiceId}/payments → 200 OK
- [x] EF: the invoices and the invoice payments are saved
- [x] EF: the same transaction reference cannot be saved twice (a unique index)
- [x] Web client: SendInvoiceAsync and RegisterInvoicePaymentAsync post to the invoice endpoints
- [x] Web: the order page sends an invoice, lists the invoices, and registers an invoice payment

### (FrontDesk) Correct a customer's details

- [x] Core: the customer's details are changed, with the same rules as a new customer
- [x] API: PUT /customers/{customerId} → 200 OK
- [x] EF: the changed details are saved
- [x] Web client: UpdateCustomerAsync puts to /customers/{customerId}
- [x] Web: the order page lets FrontDesk correct the customer's details

### (FrontDesk) Export and anonymize a customer (GDPR)

- [x] Core: the export has the customer and every order of theirs
- [x] Core: anonymizing removes the name, the contact details, the measurements, the signatures and the message texts, and keeps the amounts
- [x] Core: a customer with an order that is not delivered cannot be anonymized
- [x] API: GET /customers/{customerId}/export → 200 OK
- [x] API: POST /customers/{customerId}/anonymize → 200 OK

### Only employees can register employees

- [x] API: POST /auth/register without a token, when there are users → 401 Unauthorized
- [x] API: POST /auth/register without a token, for the very first user → 201 Created
- [x] API: POST /auth/register with a token → 201 Created
- [x] EF: HasAny is true when there is a user
- [x] Web client: RegisterAsync sends the token when logged in

### The log has no personal data

- [x] API: LoggingSmsSender logs neither the phone number nor the text
- [x] API: LoggingEmailSender logs neither the email address nor the text

### (FrontDesk) Cancel an order

- [x] Core: the order is Cancelled, with the reason as the note on the status change
- [x] Core: a delivered or cancelled order cannot be cancelled, and a reason is required
- [x] Core: a cancelled order is not in the queues, cannot be taken, and does not stop the anonymization
- [x] EF: the most urgent orders leave out the cancelled ones
- [x] API: POST /orders/{orderId}/cancel → 200 OK
- [x] Web client: CancelOrderAsync posts to /orders/{orderId}/cancel
- [x] Web: FrontDesk cancels from the order page, and a closed order shows no actions

### (Both) Change the due date

- [x] Core: the new due date, with a DueDateChanged history entry
- [x] Core: a passed date, or a closed order, fails
- [x] API: PATCH /orders/{orderId}/due-date → 200 OK
- [x] Web client: ChangeDueDateAsync patches /orders/{orderId}/due-date
- [x] Web: the due date is changed in the column to the right

### (Both) Both parts talk to the customer

- [x] API: POST /orders/{orderId}/messages and /communications as FrontDesk → 200 OK
- [x] Web: FrontDesk sends SMS and email from the row above the timeline, without notes
- [x] Core: an InPerson answer approves a change with ApprovalMethod.InPerson
- [x] Core: an InPerson message cannot be sent
- [x] Web: the communication form has In person

### (FrontDesk) A customer without email or address

- [x] Core: a customer with only a name and a phone number is added
- [x] Core: the automated messages are only SMS, an email to them fails, and so does an invoice
- [x] Web: the customer form only requires the name and the phone

### (FrontDesk) The customer's rights on the order page

- [x] Web client: ExportCustomerAsync and AnonymizeCustomerAsync
- [x] Web: Export saves the JSON as a file, and Anonymize asks first

### Demo data

- [x] API: with Demo:SeedData, Kari logs in and sees three orders

### (Both) The look of the mockups

- [x] Web: the FrontDesk start page has the search and today's fittings to the left, and the order lists as cards to the right
- [x] Web: the Workshop start page has the newest orders to the left, my orders, my notifications and the most urgent to the right, and the queues below
- [x] Web: the new order window has the steps down the left, with ✓ for the done ones and → for the current one
- [x] Web: the order page has the number and the description in a card, the products and services as a table with the order total, and to the right the outstanding payment, the order's details, and the customer with the measurements, each in a card
- [x] Manual: the pages look like the mockups in the browser, also on a tablet held upright

### (Both) Change the status by hand

- [x] Core: an open status is set, with a StatusChanged history entry, and ReadyForPickup tells the customer
- [x] Core: Delivered, Cancelled, the same status, or a closed order fails
- [x] API: PATCH /orders/{orderId}/status → 200 OK, for both parts
- [x] Web client: ChangeStatusAsync patches /orders/{orderId}/status
- [x] Web: "Change the status by hand" in the order card sends the status and shows it

### (Both) Each action where it belongs

- [x] Web: the order page has two columns and no menu of actions: the next step for the status and the status change in the order card, the payment, delivery and invoices in the payment card, the proposal under the products, and the customer's answer and the paper form under the timeline
- [x] Web: "Record the customer's answer" is its own choice, for both parts

### (Both) The menu, the start pages and the lists

- [x] Web: the logo leads to the start page for the part, and there is no Home item
- [x] Web: New employee and Log out are at the bottom of the menu, and Log out forgets the token
- [x] Web: the order lists on the start pages show each order as a row with the number, the description, the due date and the status
- [x] Web: the Workshop list for a status is a table with a tab per status
- [x] Web: the FrontDesk search shows each customer's orders as the same rows
- [x] Web: the status, the order type, the timeline, the messages and the approvals are in words ("Waiting for customer", "New garment", "In person from the customer", "The order, signed on the tablet")
- [x] Web: the lists of approvals and messages are hidden when there are none
- [x] Web: the list for a status has the status in words as its heading
- [x] Web: a customer without email is shown as "name, phone", with no empty comma

### (Both) Log in with the work email

- [x] API: the email is found however it is typed (spaces, capital letters)
- [x] API: a second registration with the same email → 409 "That email is already registered."
- [x] Web: New employee asks for the first name, the last name, the work email, the password and the part, and stays on the page with a confirmation
- [x] Web: the login asks for the work email
- [x] API: the demo employees are kari@tailor.no and ola@tailor.no

### (Both) A professional look

- [x] Manual: every page in the browser, as FrontDesk and as Workshop, at full width and on a tablet held upright

### Live demo

- [x] API: the browser may call the API from the website's address (CORS): Preflight_FromTheWebsite_AllowsTheOrigin
- [x] Web: the pages send the user to an address under the base href (/TailorManager/ on GitHub Pages)
- [x] Web demo: log in and register without the API, with the same rules as AuthService (DemoAuthClientTests)
- [x] Web demo: the customers through CustomerService and OrderService, with the API's status codes and messages (DemoCustomersClientTests)
- [x] Web demo: the products, the notifications and every order action through Core (DemoProductsClientTests, DemoNotificationsClientTests, DemoOrdersClientTests)
- [x] Web demo: the demo starts with Kari, Ola and the three customers from the API's demo data (DemoDataTests)
- [x] Web demo: the banner with the demo employees is shown only in the demo (DemoBannerTests)
- [x] Web demo: a button in the banner logs in as Kari or Ola, and the buttons are gone when logged in (DemoBanner_LogInAsFrontDesk_LogsInAndGoesToTheFrontDesk, DemoBanner_LogInAsWorkshop_LogsInAndGoesToTheWorkshop, DemoBanner_LoggedIn_ShowsNoLoginButtons)
- [x] Web: the menu's client sends the token also when it was made before the login (GetQueueSummaryAsync_LoggedInAfterTheClientWasMade_SendsTheToken)
- [x] Web demo: the start pages load their lists with the demo clients, also the sort the pages send in lower case (FrontDeskHomePage_Demo_ShowsTheNewOrders, WorkshopHomePage_Demo_ShowsTheOrders)
- [x] Web: on a phone the Menu button opens the menu, and a link or a window in it closes it (MainLayout_ClickMenuButton_OpensTheMenu, MainLayout_ClickAQueueInTheOpenMenu_ClosesTheMenu, MainLayout_ClickNewOrderInTheOpenMenu_ClosesTheMenuAndOpensTheWindow)
- [x] Web: logged out, the menu only links home (MainLayout_LoggedOut_LinksOnlyHome, which replaces MainLayout_LoggedOut_LinksHomeLogInAndRegister)
- [x] Web: the test signature button draws a made-up signature, and is only there when TestSignature is on (NewOrderWindow_TestSignatureOn_DrawsATestSignatureOnThePad, NewOrderWindow_TestSignatureOff_HasNoTestSignatureButton)
- [x] Web: an action on the order page tells the menu, which reads the numbers in the queues again (MainLayout_AnOrderChanged_ReadsTheNumbersAgain, OrderDetailsPage_ClickStart_TellsTheMenuThatTheOrderChanged)
- [x] Workflow: the smoke test finds the demo on GitHub Pages, with the base href and Demo set (pages.yml)
- [ ] Manual: on https://bj0594.github.io/TailorManager/ as kari@tailor.no: find Anna, create an order with the signature, and send an invoice
- [ ] Manual: as ola@tailor.no: start Ingrid's order, ask for a decision, record the answer, and mark it ready for pickup
- [ ] Manual: reloading the page starts the demo over
- [ ] Manual: on a phone, the menu is a bar at the top with the logo and a Menu button, the lists of orders are cards, the order rows show the whole description, and the new order window fills the screen
- [ ] Manual: logged out, a bar at the top has only the logo, on a PC and on a phone, and Log in is only once on the start page
- [ ] Manual: "Use a test signature" draws a signature, and Sign and create makes the order (in the live demo, and with Docker Compose). On a phone, Clear and Use a test signature are big enough for a finger
- [ ] Manual: Start the work on a submitted order: the Workshop menu shows one less Submitted and one more In progress at once
- [ ] Manual: with Docker Compose, log in as ola@tailor.no: the Workshop menu shows the numbers at once, without reloading
- [ ] Manual: with Docker Compose on http://localhost:5100, the browser calls the API (F12, Network: localhost:8080), and the console shows no CORS error

### (Admin) The Admin role

- [x] API: register an admin → 201 Created (PostAuthRegister_AdminRole_ReturnsCreated)
- [x] API: an employee registers an admin when there is one → 403, and the first admin when there is none → 201
- [x] API: the admin uses the FrontDesk and Workshop endpoints (PostCustomers_AsAdmin_ReturnsCreated, PatchStart_AsAdmin_ReturnsOk)
- [x] Web client: an admin logs in, starts in the admin part and is IsAdmin (AuthClient and DemoAuthClient)
- [x] Web: the admin goes to /admin after the login, and the logo leads there
- [x] Web: the part switch for the admin, which moves to the part's menu and start page. FrontDesk has no switch, and Log out forgets the admin
- [x] API: when the shop has an admin, only the admin registers employees (PostAuthRegister_EmployeeWhenThereIsAnAdmin_ReturnsForbidden, PostAuthRegister_AdminAddsAnEmployee_ReturnsCreated)
- [x] Web: New employee is in the menu only for the admin, the register page tells the others that only the admin adds employees, and the admin can pick the Admin part
- [x] Web demo: the same rule in DemoAuthClient
- [x] Web demo: admin@tailor.no, and the button "Anne, admin" in the banner
- [x] API: with Demo:SeedData, the admin logs in

### (Admin) The employees

- [x] EF: Update, GetById and GetAll in IUserRepository (UserRepositoryContractTests against the fake and PostgreSQL)
- [x] API: a deactivated employee cannot log in, and their token stops working at once
- [x] API: GET /admin/employees → 200 without the password hashes, and 403 for FrontDesk
- [x] API: PATCH /admin/employees/{employeeId}/deactivated → 200, and 409 for the admin herself
- [x] API: PUT /admin/employees/{employeeId}/password → 200, and the employee logs in with it
- [x] Web client: AdminClient and DemoAdminClient (the list, deactivate, a new password)
- [x] Web: /admin/employees shows the employees, Deactivate and Let back in, New password, the API's message, and nothing for FrontDesk

### (Admin) The tracking page

- [x] Core: the minutes from "Start the work" to "Ready for pickup", an order not ready left out, the average per employee and for everyone (GetWorkTimes)
- [x] API: GET /admin/work-times → 200 with the finished order
- [x] Web client: GetWorkTimesAsync (AdminClient and DemoAdminClient)
- [x] Web: /admin shows the average, a row per employee, the finished orders with a link, and nothing for FrontDesk or Workshop
- [x] Web demo: two finished orders for Ola, with real times (DemoClock)

### (Workshop) The timer for work by the hour

- [x] Core: the products by the hour (ListHourly)
- [x] Core: start a timer on an hourly product, only in progress, only Hourly, one at a time
- [x] Core: stop after 50 minutes asks the customer for three quarters, under 15 minutes asks nothing, and a stopped timer cannot stop again
- [x] Core: the approved amount is a line with the hours
- [x] Core: Ready for pickup (also by hand) and Cancel fail while a timer runs
- [x] EF: the timers are stored (Update_NewTimer_IsStored)
- [x] API: POST /orders/{orderId}/timers, POST /orders/{orderId}/timers/{timerId}/stop, GET /products/hourly, and 403 for FrontDesk
- [x] Web client: StartTimerAsync, StopTimerAsync and ListHourlyAsync, in the real and the demo clients
- [x] Web: the workshop starts and stops the timer on the order page, FrontDesk sees the time without buttons, and the timeline has a clock
- [x] Web demo: the bunad has a timer that runs

### The login is limited

- [x] API: the third try in a minute with a limit of two → 429 (PostAuthLogin_TooManyTries_ReturnsTooManyRequests)

### Milestone 4 by hand

- [ ] Manual: in the live demo as Anne, admin: the tracking page shows Ola with two orders, the switch moves to Front desk and Workshop, New employee is in the menu, and Log out removes it
- [ ] Manual: as Kari, the menu has no New employee, and /register says that only the admin adds employees
- [ ] Manual: as Anne, deactivate Kari, and log in as Kari: Wrong email or password. Let her back in, and give her a new password
- [ ] Manual: as Ola, open the bunad (Østlandsk bunad): Stop the timer, and the order waits for the customer with 600 kr. Record the answer and approve it: the line "Tailoring work, per hour, 0.75 h"
- [ ] Manual: on a phone, the switch is in the open menu, and the tables on the admin pages scroll sideways
- [ ] Manual: with Docker Compose, log in as admin@tailor.no (a database from before needs `docker compose down -v` first, or Kari registers the first admin in TailorManager.Api.http)

## 6 Questions, assumptions and decisions

Decisions:

- Decision: a website for the employees, with Blazor Server and one menu per part (they work in the browser at the counter and in the workshop).
- Decision: an own Web API that the website calls (both parts share the orders, and payment, email and SMS can connect to it later).
- Decision: PostgreSQL with EF Core (orders, history and payments must survive a restart).
- Decision: Docker Compose for the API, the website and PostgreSQL (the same setup locally and in production).
- Decision: CI on GitHub Actions (every push is built and tested).
- Decision: employees log in with JWT, with one role per part, FrontDesk and Workshop (the history shows who did what).
- Decision: FrontDesk and Workshop are two parts of the same application, sharing the same orders and customers.
- Decision: a status flow for orders: Submitted, InProgress, WaitingForCustomer, WaitingForFitting, ReadyForPickup, Delivered (the diagram in §3).
- Decision: two types, Customer and Order, and an order points to its customer with CustomerId.
- Decision: rules use the clock through TimeProvider (fitting dates and timestamps).
- Decision: no email or SMS provider in the first version. Core raises notification requests, and sending them is Later. (Milestone 2: Twilio for SMS and Mailgun for email, see below.)
- Decision: no payment terminal integration in the first version. Core only receives confirmed payments.
- Decision: new garments and repairs are the same Order type, separated by OrderType. (Milestone 2: reclamations too.)
- Decision: a customer needs name, phone number, email address and postal address. (Milestone 3: only the name and the phone number; less personal data.)
- Decision: every order has an append-only history of status changes, work notes, communication, fittings, approvals and payments.
- Decision: the agreed price is registered when the order is created. (Milestone 2: as the sum of the order lines.)
- Decision: every change to the agreed work or price requires written customer approval, also when the price does not change.
- Decision: the initial approval is a signed form at intake.
- Decision: changes during the work can be approved by email or SMS, linked to the specific decision request.
- Decision: an order can have several customer decision requests and several fitting appointments at the same time.
- Decision: an order stays in its waiting status until every request or appointment of that type is resolved.
- Decision: an answered decision request and a completed fitting cannot be answered or completed again (the history is append-only, and an approved price adjustment would otherwise be added twice).
- Decision: linked orders must belong to the same customer.
- Decision: employees are shown in the history with their first name and the first letter of their last name.
- Decision: the first version supports one full payment per order. The model allows several payments later, but partial payments are not in scope.
- Decision: incorrect amounts and unconfirmed payments are rejected without changing the order or its status.
- Decision: a payment without a transaction reference is invalid (duplicate payments cannot be found without it).
- Decision: reclamation work is a new order linked to the original order, with its own history.
- Decision: charging the inspection fee is Later, until the shop has answered how the fee is calculated. (Free reclamation work was Later too; milestone 2 decides it, see below.)
- Decision: a possible inspection fee must be agreed in writing at intake.
- Decision: automated customer notifications are raised when an order enters WaitingForCustomer or ReadyForPickup. (Milestone 2: also for each fitting, and they are sent.)
- Decision: delivered orders cannot be reopened. Every order action with a status rule is tested once on a Delivered order, in one Theory.
- Decision: order cancellation is not in the first version.
- Decision: the exceptions for unknown customers and orders derive from KeyNotFoundException, and the exceptions for rules derive from InvalidOperationException, so an API can map them to 404 and 409 later.
- Decision: Core has no dependencies on frontend, HTTP, database, email, SMS or payment terminal code.
- Decision: a notification request is a NotificationRequested entry in the history (no list of its own, and no sending in the first version).
- Decision: until the admin question is answered, an employee chooses FrontDesk or Workshop when registering, with first and last name for the history.
- Decision: a fitting date before the current time is invalid (opening hours are a later question).
- Decision: an unknown order id gives OrderNotFoundException in every OrderService method, tested once per method in one Theory.
- Decision: Storage unavailable → the services let the error through, and the API answers 503.
- Decision: each action only one part does is locked to that role ([Authorize(Roles = ...)]), with one 403 test per endpoint. Both parts can read customers and orders.
- Decision: the website has one menu per part, and the order page only shows the buttons for the logged-in part.
- Decision: JWT in the Authorization header, signed with Jwt:Key. The key is only in appsettings.Development.json, so another environment must set Jwt__Key

Decisions (milestone 2):

- Decision: an order has order lines. A line is a product or service from a fixed list, or a manual line, and its price is copied when it is added.
- Decision: the product list is fixed data in the database (HasData), without an admin page. A manual line is only saved on its order.
- Decision: a product belongs to one or more order types, and the list is filtered on the type of the order.
- Decision: Reclamation is its own OrderType. A reclamation is always covered (price 0 on every line) and linked to an earlier order. FrontDesk decides that it is a reclamation by choosing the type.
- Decision: a product added during the work goes through a customer decision request, like every other change to the work or the price. That is how a reclamation becomes payable.
- Decision: covered or payable is calculated from the type and the price, not stored.
- Decision: every order gets an order number from a database sequence, starting at 1001. The Guid stays the id in the API.
- Decision: the due date is optional, and only a date (DateOnly).
- Decision: an order has one assigned employee. Only Workshop takes orders, and anyone in Workshop can take an order from another employee, who is notified.
- Decision: a notification belongs to one employee: a customer replied (to the assigned employee, or to every Workshop employee when nobody has the order), or my order was taken over.
- Decision: a note is internal. SMS and email go to the customer. Customers have no access to their orders.
- Decision: Twilio for SMS and Mailgun for email (EU region), behind ISmsSender and IEmailSender, with the free trial and the free plan while developing. Another provider is another class in Infrastructure.
- Decision: outgoing messages are queued in the database first, and a BackgroundService in the API sends them (an outbox), so an order action never fails because a provider is down.
- Decision: a reply never approves a change by itself. It is recorded in the order, and an employee records the decision from it.
- Decision: an email is sent with a reply address that holds the message id, so the reply finds its order. An SMS reply is matched by the phone number's digits (without +47 and spaces).
- Decision: the webhooks are open to the internet without JWT, and check the provider's signature instead. A provider can send the same webhook twice, so a message is only recorded once per provider id.
- Decision: the automated messages are fixed texts in Norwegian, sent by both SMS and email when an order enters WaitingForCustomer, for each fitting, and when it enters ReadyForPickup. Templates and macros are Later.
- Decision: the provider keys are environment settings (Twilio__AuthToken, Mailgun__ApiKey and the like), never in the repository. Without them, the API logs the messages instead of sending them.
- Decision: no status for garments on their way between the counter and the workshop (a ten-minute walk). "Newest orders" shows the submitted ones instead.
- Decision: "ready for a long time" means ReadyForPickup for more than 14 days.
- Decision: the website has a menu down the left side, with an icon and a name per item, and a start page per part. New order and New customer are windows over the page.
- Decision: the API keeps the history oldest first, and the website shows it newest first in one timeline.

Assumptions:

- Assumption: customers do not log in. Only employees use the system.
- Assumption: an order is a new garment, a repair or a reclamation.
- Assumption: WaitingForCustomer and WaitingForFitting are temporary statuses.
- Assumption: a fitting needs a date and time, and an employee records when it is completed.
- Assumption: communication and written approvals belong to an order and are kept in its history.
- Assumption: each employee has a stable internal id in addition to the name shown in the history.
- Decision (milestone 3): the customer signs on a tablet at the counter, in the browser with a canvas. The order is created when the customer has signed, and the signature replaces the paper form in the window (the paper form can still be recorded on the order page).
- Decision (milestone 3): the measurements belong to the order, not the customer, because the size can change from one garment to the next. The latest value for a name counts.
- Decision (milestone 3): a partial invoice has one description and one amount, and is sent by email through the same queue as the other messages. The account number is a setting (Invoice:AccountNumber). The invoices do not change the agreed price: they split what is left to pay.
- Decision (milestone 3): personal data is handled as described in Privacy.md: the export is the right of access, the correction the right to rectification, and the anonymization the right to erasure, limited by the bookkeeping rules.
- Decision (milestone 3): both parts send messages to the customer and record what the customer says, because at a small shop the counter talks to the customer as much as the workshop. What the customer says in the shop is a communication with the channel InPerson, and can approve a change.
- Decision (milestone 3): FrontDesk cancels an order with a reason. Money already paid is refunded outside the system, and a cancellation fee is Later.
- Decision (milestone 3): Docker Compose starts with demo data (Demo__SeedData), only when the database has no employees. DEMO_DATA=false turns it off.
- Decision (milestone 3): the pages follow the mockups (cards, two columns, the steps down the left, the timeline as a line). The parts the mockups do not have (the actions, the signature, the invoices, the measurements) are in the same style. Below 1100 px wide, the columns come under each other, for a tablet held upright.
- Decision (milestone 3): registration is closed. The first employee registers without a token, and every later one is registered by a logged-in employee (Auth:OpenRegistration=true opens it, for the tests).
- Decision (milestone 3): employees log in with their work email, not a username, as a workplace does. The email is the username in the API, stored in small letters, so the API and the database did not change.
- Decision (milestone 3): an employee can set an open status by hand, because the real work does not always follow the arrows (a fitting that was not needed, an order put back). Delivered and Cancelled keep their own actions, because they need the payment or a reason.
- Decision (milestone 3): the order page has no menu of actions. Each action is next to what it changes, and the forms that are seldom used open from a line with ⊕, so the page shows the order first.
- Decision (milestone 3): the menu is a narrow rail with the logo as the way home. The serif is only used for page titles; the cards, tables and orders use a plain sans-serif.
- Decision (milestone 3): a class that grew past about a thousand lines is split by feature with `partial` (`OrderService.Payments.cs`, `OrderServiceTests.Payments.cs`), because its parts share the same fields and helpers. The files of such a class are in a folder with the class's name, so every folder is one thing: a feature, or one class in parts. Splitting them into separate classes is a later refactoring, not needed for the milestone.
- Decision (live demo): the website runs in the browser (Blazor WebAssembly), so it can be published on GitHub Pages, which only serves files. In Docker Compose, nginx serves the same files, and the browser calls the API on http://localhost:8080/ (ApiBaseUrl in wwwroot/appsettings.json). The API allows the website's addresses (Cors:Origins in appsettings.json). This replaces Blazor Server, which needed a server for the website.
- Decision (live demo): on GitHub Pages there is no API and no database, so pages.yml writes "Demo": true to appsettings.json. Then Program.cs gives the pages the demo clients (TailorManager.Web/Demo) instead of the API clients. They call CustomerService, OrderService, ProductService and NotificationService with the in-memory repositories from Core, like the controllers do, so the rules are the same and the pages don't know the difference.
- Decision (live demo): DemoApi turns each answer into the API's JSON and back into the DTO, and each error from Core into the HttpRequestException the real clients throw, with the status codes of DomainExceptionFilter. So the pages get the same fields and the same messages as from the API.
- Decision (live demo): the demo starts with the API's demo data (Kari, Ola and three customers), and a banner shows how to log in. There is no JWT: the token is the username, and the password is stored as SHA-256 (the employees only live in the tab).
- Decision (live demo): the pages navigate without a slash first ("login", not "/login"), so the address stays under the base href (/TailorManager/ on GitHub Pages).

Limitations:

- Decision (milestone 4): Admin is its own role. The API lets it in on every FrontDesk and Workshop endpoint (Roles.FrontDeskOrAdmin and Roles.WorkshopOrAdmin), so the website only changes what it shows: TokenStore.Role is the part the user sees, and IsAdmin says the account may switch. FrontDesk and Workshop see their own part, as before
- Decision (milestone 4): when the shop has an admin, only the admin registers employees. A shop without an admin keeps the rule from milestone 3, so any logged-in employee can register the first admin. Otherwise a database from before the Admin role could never get one. The website shows New employee only to the admin, so in such a shop the first admin is registered with TailorManager.Api.http
- Decision (milestone 4): a deactivated employee is kept, not deleted, so the history and the work times keep the name. The token is checked against the user on every request (OnTokenValidated), so the deactivation works at once and not after the hour the token lasts
- Decision (milestone 4): the tracking counts from "Start the work" to "Ready for pickup", read from the StatusChanged lines in the history, so it needs no new data and works for the orders from before. The time a decision or a fitting waits is part of it
- Decision (milestone 4): the timer is linked to a product of the kind Hourly in the fixed list, and copies its name and price, like an order line. Only whole quarters count (rounded down), and the customer approves the amount like any other change, so the price never changes without a written answer (§2)
- Decision (milestone 4): the rate limit on /auth/login is the one built into ASP.NET Core, a fixed window per IP address. The tests set a high limit (Auth:LoginPermitLimit), since they log in many times from the same address
- Decision (milestone 4, live demo): DemoClock moves the time back while DemoData fills the shop, so the tracking page and the timer have real times. The API's demo data uses the real clock
- Limitation (milestone 4): the login page says "Wrong email or password." also after too many tries (429) and for a deactivated account
- Limitation: the login is lost when the page is reloaded (the token is kept in memory while the tab is open).
- Decision (live demo): the banner has a button per employee, which logs in with DemoData and goes to the start page, so a visitor can try both parts without typing. It gets LoggedIn from MainLayout as a parameter, so it is drawn again after a login
- ~~Decision: on a phone (up to 560 px), the menu down the side is a bar at the bottom~~ (replaced: the Workshop has seven items, which did not fit, and the bar had no way home)
- Decision: on a phone (up to 560 px), the menu is a bar at the top with the logo (the way home) and a Menu button, which shows the items under it with their whole names. A link or a window in the menu closes it. 560 px is narrower than the window on the portfolio site on a PC (about 630 px), so the demo there looks as on a computer
- Decision: on a phone, the Workshop list of orders shows a card per order (number and status, the description, the due date and the employee), since the five columns did not fit
- Decision (live demo): the demo clients read the sort without caring about capital letters, like the API does with ?sort=newest. DemoPagesTests shows the pages with the demo clients and DemoData, since the page tests use fakes that take any text
- Decision: logged out, the menu is a bar at the top with only the logo (home). With Log in and Register in it too, they were on the start page twice
- Decision: the new order window has a "Use a test signature" button, which draws a made-up signature, so an order can be made in the demo and with the demo data without drawing. It shows in the live demo, and when appsettings.json has "TestSignature": true, which the repository has. A real shop sets it to false, so the customer must sign
- Decision: OrderChanges tells the menu when an action on the order page changed an order, and the menu reads the numbers in the queues again. Before, they were only read when the page changed, so Start the work left the old numbers in the menu
- Decision: Microsoft.Bcl.Cryptography is referenced directly in 10.0.16 in the API and the tests, since the version that came with the other packages (10.0.2) has a known vulnerability (NU1903)
- Decision: OrdersClient reads the token for each request. MainLayout gets its OrdersClient before the login and keeps it, so a token read once was missing, and the Workshop menu had no numbers until the page was reloaded
- Limitation (live demo): everything is in memory in the browser tab. Reloading the page starts the demo over, two tabs are two separate shops, and no SMS or email is sent: the messages stay queued.

Questions:

- Question: does someone give employees access while the system runs (an admin), or are the users set up once? (the shop) Milestone 4: an admin, who adds employees, deactivates employees who leave and gives new passwords.
- Question: where should the system run in production? (the shop)
- Question: which details are required for a new garment order, and which for a repair? (the shop)
- Question: should the address be one field, or street, postal code and city? (the shop)
- Question: can an order wait for a customer decision and a fitting at the same time? (the shop)
- Question: how is a reclamation documented, beyond the link to the earlier order? (the shop)
- Question: how is the inspection fee calculated? (the shop)
- Question: which payment terminal is used, and how does it report confirmed payments? (the shop)
- Question: can a customer say no to SMS or email, and should the order remember it? (the shop)
- Question: how long are customers and orders kept, and how is a customer deleted? (the shop, GDPR) Milestone 3 has the anonymization; when it is done, and how long the bookkeeping must be kept, is the shop's decision (Privacy.md).
- Question: must a customer have an email address and a postal address? Fewer required details is less personal data (the shop, GDPR). Milestone 3: no, only the name and the phone number.
- Question: which products and services, at which prices, should the list have? (the shop; the list in §4 is examples)
