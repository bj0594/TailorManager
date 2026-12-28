# TailorManager

TailorManager is an order management system for tailoring businesses that handle new garment orders and repairs.

Employees can register customers and orders, track workshop progress, schedule fittings, communicate with customers, register payments and see the complete history of each order.

**Live demo:** https://bj0594.github.io/TailorManager/. Log in with the **Kari, front desk**, **Ola, workshop** or **Anne, admin** button at the top, or type `kari@tailor.no`, `ola@tailor.no` or `admin@tailor.no`, with the password `Demo-1234`. The demo runs in the browser without the API: it uses the same rules from `TailorManager.Core`, and reloading the page starts it over. See [Live demo](#live-demo).

## Run the tests

From the repository root:

```powershell
dotnet test
```

## Run the API

From the repository root:

```powershell
dotnet run --project TailorManager.Api
```

The API runs on the address it shows, like `http://localhost:5250`. Scalar (the API reference with the Authorize button) is at `/scalar/v1`, the OpenAPI document at `/openapi/v1.json`, and `TailorManager.Api/TailorManager.Api.http` has a request for each endpoint, in the order of the main flow. Its `@host` is the Docker Compose address: change it to `http://localhost:5250` for `dotnet run`.

## Run with Docker Compose

From the repository root:

```powershell
docker compose up --build -d
```

| Service | Address |
|---|---|
| Website | `http://localhost:5100` |
| API | `http://localhost:8080` (health: `/health`) |
| pgAdmin | `http://localhost:5050` |
| PostgreSQL | `localhost:5432` |

The passwords have local defaults. For anything but your own machine, copy `.env.example` to `.env` (it is never committed) and set real ones (Documentation/Privacy.md).

`docker compose ps` shows the status, and the API is ready when it shows `(healthy)`. Stop everything with `docker compose down`. `docker compose down -v` also deletes the database.

To check that the container answers, run `bash scripts/smoke-test.sh` in Git Bash.

## Demo

Docker Compose starts the API with demo data in an empty database (`Demo__SeedData`): open `http://localhost:5100` and log in as

| Work email | Password | Part |
|---|---|---|
| `kari@tailor.no` | `Demo-1234` | FrontDesk |
| `ola@tailor.no` | `Demo-1234` | Workshop |
| `admin@tailor.no` | `Demo-1234` | Admin |

There are three customers: Anna with a new bunad in the workshop (signed, measured, with a deposit invoice), Per with a repair ready for pickup (only a phone number), and Ingrid with a new repair. With a database you have used before, nothing is added: `docker compose down -v` starts from an empty one. For a real shop, set `DEMO_DATA=false` in `.env`.

The last step of a new order is the customer's signature. To try the flow without drawing, **Use a test signature** draws a made-up one. The button is there when `TailorManager.Web/wwwroot/appsettings.json` has `"TestSignature": true`, as in the repository, and always in the live demo. For a real shop, set it to `false`, so the customer must sign.

## Live demo

https://bj0594.github.io/TailorManager/ is the same website, published by `.github/workflows/pages.yml` on each push to `master`. GitHub Pages only serves files, so there is no API and no database: the workflow writes `"Demo": true` to `appsettings.json`, and `Program.cs` gives the pages the demo clients in `TailorManager.Web/Demo` instead of the API clients. They call the services in `TailorManager.Core` with the in-memory repositories, like the controllers do, so the rules, the answers and the error messages are the same.

The demo starts with the same employees and customers as the demo data above, and a little more for the admin's pages: the finished orders have times in the working day for the tracking page, Lars has a zipper that was done and delivered last week, Ingrid has a dress with a fitting today, and the timer on Anna's bunad has run for 50 minutes. The banner at the top has a button per employee, so you can log in without typing. Everything lives in the browser tab: reloading the page starts the demo over, and no SMS or email is sent (the messages stay queued on the order). To try the demo locally, add `"Demo": true` to `TailorManager.Web/wwwroot/appsettings.json` and run `dotnet run --project TailorManager.Web` (take the line out again before you commit).

## Database

The data is stored in PostgreSQL with EF Core. The tables come from the migrations in `TailorManager.Infrastructure/Migrations/`.

With Docker Compose, the API runs the migrations when it starts, so `docker compose up --build -d` is all you need. The data is kept in the volume `db-data`, and `docker compose down -v` deletes it.

To run the API with `dotnet run` instead, start the database and set the connection string once, from the repository root:

~~~powershell
docker compose up -d db
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=tailor;Username=employee;Password=password" --project TailorManager.Api
dotnet ef database update --project TailorManager.Infrastructure --startup-project TailorManager.Api -- --environment Development
~~~

After a change to a model class, add a migration:

~~~powershell
dotnet ef migrations add <MigrationName> --project TailorManager.Infrastructure --startup-project TailorManager.Api
~~~

`dotnet test` also runs the repository contract tests against a PostgreSQL that Testcontainers starts, so Docker must be running.

## Log in

Registration is closed (milestone 3): the very first employee registers without a token, and after that a logged-in employee registers the others (New employee at the bottom of the menu in the website, or with the token in Scalar). The start page only shows **Register** while the shop has no employees (`GET /auth/registration`). Employees log in with their work email; the API calls it `username`, and finds it however it is typed.

1. Register: `POST /auth/register` with `{ "username": "<work email>", "password": "<password>", "firstName": "<first name>", "lastName": "<last name>", "role": "FrontDesk" }`. The role is `FrontDesk`, `Workshop` or `Admin`, and the password needs at least 8 characters. When the shop has an admin, only the admin registers employees. Until then, a logged-in employee can, so a shop from before can register its first admin.
2. Log in: `POST /auth/login` with the same body, and copy `token` from the response.
3. Send the token with each request: in Scalar, click Authorize and paste it. In the `.http` file, the FrontDesk requests use `Authorization: Bearer {{login.response.body.$.token}}`, and the Workshop requests `{{workshopLogin.response.body.$.token}}`.

Without a valid token, the endpoints that require login answer `401 Unauthorized`.

The key the tokens are signed with is in `TailorManager.Api/appsettings.Development.json`. Outside Development, set it as the environment variable `Jwt__Key` (64 random characters).

## SMS and email (milestone 2)

Without provider settings, the API writes the messages to its log instead of sending them, so everything else works without an account. The queued messages are sent every 30 seconds (`Messaging:DispatchIntervalSeconds`).

To send for real, while developing (Twilio's free trial only sends to verified numbers):

~~~powershell
dotnet user-secrets set "Twilio:AccountSid" "<AC...>" --project TailorManager.Api
dotnet user-secrets set "Twilio:AuthToken" "<auth token>" --project TailorManager.Api
dotnet user-secrets set "Twilio:FromNumber" "<+1... the trial number>" --project TailorManager.Api
dotnet user-secrets set "Mailgun:ApiKey" "<api key>" --project TailorManager.Api
dotnet user-secrets set "Mailgun:Domain" "<sandbox... .mailgun.org>" --project TailorManager.Api
dotnet user-secrets set "Mailgun:FromAddress" "Skredderiet <post@<domain>>" --project TailorManager.Api
dotnet user-secrets set "Mailgun:ReplyDomain" "<domain>" --project TailorManager.Api
dotnet user-secrets set "Mailgun:SigningKey" "<webhook signing key>" --project TailorManager.Api
~~~

The replies and the delivery status come to the webhooks, so Twilio and Mailgun must reach the API: start a tunnel (`ngrok http 5000`, or a dev tunnel in Visual Studio), and set its address:

~~~powershell
dotnet user-secrets set "Webhooks:PublicBaseUrl" "https://<tunnel>" --project TailorManager.Api
dotnet user-secrets set "Twilio:StatusCallbackUrl" "https://<tunnel>/webhooks/sms/status" --project TailorManager.Api
~~~

- Twilio: the phone number's "A message comes in" webhook is `https://<tunnel>/webhooks/sms` (HTTP POST).
- Mailgun: a route with `match_recipient("reply\+.*@<domain>")` and `forward("https://<tunnel>/webhooks/email")`, and the webhooks Delivered and Permanent failure to `https://<tunnel>/webhooks/email/status`.

Twilio signs the address it called, so `Webhooks:PublicBaseUrl` must be the tunnel's address, or every SMS webhook answers `401 Unauthorized`. In Docker Compose, the settings are environment variables (`Twilio__AuthToken` and the like).

## Invoices and the signature (milestone 3)

The invoice email has the shop's account number from `Invoice:AccountNumber` (empty in `appsettings.json`):

~~~powershell
dotnet user-secrets set "Invoice:AccountNumber" "<1234.56.78903>" --project TailorManager.Api
~~~

In Docker Compose it is the environment variable `Invoice__AccountNumber`. The signature pad is `TailorManager.Web/wwwroot/signature.js`: it works with a finger or a pen on a tablet, and with the mouse on a PC.

## The admin and the timer (milestone 4)

- **Admin** is the owner. The menu has a switch between **Admin**, **Front desk** and **Workshop**, and the admin can do what both parts do. Kari and Ola only see their own part.
- **Tracking** (`/admin`) shows how fast the work goes, from **Start the work** to **Ready for pickup**: per finished order, the average per employee, and for everyone.
- **Employees** (`/admin/employees`) deactivates an employee who has left (and lets them back in), and gives one a new password. A deactivated employee is out at once, also with a token from before. The admin's own row has no **Deactivate**.
- **New employee** is only in the admin's menu: when the shop has an admin, only the admin adds employees.
- **Work by the hour**: on an order in progress, the workshop starts a timer on a product with a price per hour (**Tailoring work, per hour** or **Embroidery, per hour**). **Stop** counts the whole quarters (rounded down), and asks the customer about the amount, like any other change.
- The login allows 5 tries a minute from one address (`Auth:LoginPermitLimit` in `appsettings.json`), then 429.

A database from before milestone 4 gets the new tables with the migrations (`Database__MigrateOnStartup` in Docker Compose does it on start), but the demo data only runs in an empty database. Either start over with `docker compose down -v`, or let Kari register the first admin (the request is at the end of `TailorManager.Api.http`).

## Run the website

With Docker Compose, the website runs on `http://localhost:5100` (table above). Log in with a work email (the demo employees above), and the menu shows the pages for your part (FrontDesk or Workshop, or the switch for the admin). The logo at the top of the menu leads back to the start page, and Log out is at the bottom.

The website runs in the browser (Blazor WebAssembly): in Docker Compose, nginx sends it the files, and it calls the API on `http://localhost:8080` from there. The API allows the website's addresses (`Cors:Origins` in `TailorManager.Api/appsettings.json`).

To run it with `dotnet run` instead, start the API first (Docker Compose or `dotnet run`), and from the repository root:

```powershell
dotnet run --project TailorManager.Web
```

The website runs on `http://localhost:5123`, and finds the API at `ApiBaseUrl` in `TailorManager.Web/wwwroot/appsettings.json` (`http://localhost:8080/`, the API in Docker Compose). The login is kept while the tab is open, and is lost when the page is reloaded.

## Project structure

| Project | What is in it |
|---|---|
| `TailorManager.Core` | the types, the services and the rules. `Customers/` and `Users/`, and `Orders/` with `OrderService` split into partial files by feature in `Orders/OrderService/` (`OrderService.Decisions.cs`, `.Fittings.cs`, `.Communications.cs`, `.Approvals.cs`, `.Payments.cs`, and in milestone 3 `.Measurements.cs`, `.Signatures.cs`, `.Invoices.cs` and `.Privacy.cs`) and one folder per feature for the types an order is made of. `Exceptions/`, and the repository interfaces with their in-memory fakes in `Repository/` |
| `TailorManager.Infrastructure` | EF Core: the `DbContext`, the repositories in `Repositories/`, and `Migrations/` |
| `TailorManager.Api` | the controllers in `Controllers/`, the request bodies in `Requests/`, login in `Auth/`, and `DomainExceptionFilter` in `Filters/` (the errors from Core as status codes) |
| `TailorManager.Web` | the website. `Api/`: the clients in `Clients/`, the DTOs in `Dtos/`, and the login and the token in `Auth/`. `Components/`: the pages in `Pages/` (one folder per part), the parts of the order page and the order lists in `Orders/`, the new customer form in `Customers/`, and the menu in `Layout/`. `Demo/`: the demo clients, `DemoShop`, `DemoApi` and `DemoData` for the live demo. `wwwroot/index.html` loads the website, and `nginx.conf` serves it in Docker |
| `TailorManager.Tests` | the tests for Core (`Domain/`), the API (`Api/`, with the helpers in `Api/Support/`), the repositories (`Repository/`, the contract tests against the fakes and PostgreSQL), and the shared test data in `TestData/` |
| `TailorManager.Web.Tests` | the tests for the website: `Clients/`, `Pages/`, `Layout/`, the demo clients and data in `Demo/`, and the fake clients and `BasePathNavigationManager` (the website under `/TailorManager/`) in `Fakes/` |

In Core, in `TailorManager.Web/Api/` and in the tests, the folders do not change the namespace: everything in Core is `TailorManager.Core` (the repositories `TailorManager.Core.Repository`), the clients and DTOs are `TailorManager.Web.Api`, and the tests are `TailorManager.Tests` and `TailorManager.Web.Tests`. A new file there keeps that namespace. The Razor components get the namespace of their folder, so a new folder of components needs a line in `Components/_Imports.razor`.

The long test classes are split like `OrderService`: `OrderServiceTests.Payments.cs`, `OrdersApiTests.Payments.cs` and `OrderDetailsPageTests.Payments.cs` hold the payment tests, and the fields and helpers are in the main file. A class split like this has a folder with its name (`Domain/OrderServiceTests/`, `Api/OrdersApiTests/`, `Api/Support/ApiTestData/`, `Pages/OrderDetailsPageTests/`), so every folder is one thing: a feature, or one class in parts.

## Documentation

- [Specification](Documentation/Specification.md): requirements, flow, interface, test list and decisions (the live demo is at the end of §5 and §6)
- [API contract](Documentation/api.md): endpoints, requests, responses and status codes
- [Privacy](Documentation/Privacy.md): the personal data, the customer's rights, the security, and what the shop must do (GDPR)
- [Mockups](Documentation/mockups): the sketches of the start pages, the new order window and the order page, made in Excalidraw. They are shown in the specification (§4, Web pages)
