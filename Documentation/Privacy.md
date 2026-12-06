# Privacy (GDPR)

How TailorManager processes personal data, what the code does to comply with the General Data Protection Regulation (GDPR),
and what the shop must do itself. The code alone does not make a business GDPR compliant: it provides the tools,
and the shop is responsible for the agreements, routines and assessments in the last part.

## What is stored, and why

| Data | Where | Purpose | Legal basis (art. 6) |
| --- | --- | --- | --- |
| Name and phone (email and address if the customer wants) | `Customers` | find the customer, send SMS and email about the order | contract (b) |
| The order, the lines, the price, the history | `Orders` and the tables under it | carry out and document the work | contract (b) |
| Measurements (cm) | `Measurements` | sew the garment | contract (b) |
| Signature (PNG) and the text the customer signed | `Signatures` | prove what the customer agreed to | contract (b), legitimate interest (f) |
| SMS and email, with address and text | `Communications` | contact about the order, the customer's written answers | contract (b) |
| Invoices and payments | `Invoices`, `Payments` | accounting | legal obligation (c, the Norwegian Bookkeeping Act) |
| Employees: work email (the username), name, role, password hash | `Users` | login, and who did what in the history | legitimate interest (f) |

Data minimisation (art. 5): only the name and the phone number are required. The email and the address are only stored when the customer gives them, and a customer without an email address only gets SMS.

Measurements are not health data (art. 9) in themselves, but they are personal: they are only shown to logged-in employees, and are deleted when the customer is anonymized.

The customer is told this in the order confirmation they sign (`MessageTexts.PrivacyNotice`).

## The customer's rights, and where they are in the code

| Right | How | Code |
| --- | --- | --- |
| Access (art. 15) and data portability (art. 20) | "Export the customer's data" on the order page, or `GET /customers/{id}/export`, gives the customer and all their orders as JSON. The signatures are fetched with `GET /orders/{id}/signatures/{signatureId}` | `OrderService.ExportCustomer` |
| Rectification (art. 16) | "Edit customer" on the order page, or `PUT /customers/{id}` | `CustomerService.UpdateCustomer` |
| Erasure (art. 17) | "Anonymize the customer" on the order page, or `POST /customers/{id}/anonymize`, when every order is delivered or cancelled | `OrderService.AnonymizeCustomer` |

The anonymization removes the name, phone, email, address, measurements, signatures, message texts and addresses, and the measurements in the history.
It keeps the amounts, lines, invoices and payments, because the Bookkeeping Act requires it, and a line in the history shows who anonymized the customer and when.
Messages that are still queued are not sent.

## Security in the code

- Only logged-in employees see customer data. Every action requires the right role (FrontDesk or Workshop), and the API tests check 401 and 403.
- Registration is closed: only a logged-in employee can register a new one, except the very first (`AuthController.CanRegister`).
- Passwords are stored as BCrypt hashes. The token (JWT) lasts one hour, and is only kept in memory in the browser tab.
- The log never contains a phone number, email address or message text (`LoggingSmsSender`, `LoggingEmailSender`, and the tests in `LoggingSendersTests`).
- The webhooks from Twilio and Mailgun check the signature, so nobody can put fake replies into an order.
- Secrets are not in the repository, except the development key: Twilio and Mailgun in user secrets, the Docker Compose passwords in `.env` (see `.env.example`). Outside a local machine, `Jwt__Key` is set as an environment variable.
- The transaction reference is unique in the database, so the same payment cannot be registered twice.

## Data processors

| Provider | What they get | Note |
| --- | --- | --- |
| Twilio (USA) | phone number and SMS text | Needs a data processing agreement (DPA). Transfer to the USA: check that Twilio is certified under the EU–US Data Privacy Framework, otherwise standard contractual clauses (SCC). |
| Mailgun | email address and email text | Choose the EU region, and sign a DPA. |
| Whoever runs the server and the database | everything | DPA, and preferably hosting in the EU/EEA. |

## What the shop must do (the code cannot)

1. Sign data processing agreements with the providers above.
2. Keep a record of processing activities (art. 30). The table at the top is a starting point.
3. Decide how long data is kept: for example, anonymize customers who have not had an order for some years, and check with the accountant how long the accounting records must be kept. The anonymization is manual for now, and a scheduled job that does it is a possible extension.
4. Use HTTPS with a valid certificate, strong passwords in `.env`, and a new `Jwt__Key` (64 random characters) in production. Do not open port 5432 (PostgreSQL) or 5050 (pgAdmin) to the internet.
5. Back up the database, encrypted, and test restoring it.
6. Lock the tablet at the counter when it is not in use, and log out employees who leave (an admin role that can block users does not exist yet).
7. Have a routine for breaches: a personal data breach must be reported to the Norwegian Data Protection Authority (Datatilsynet) within 72 hours (art. 33).

## Known gaps

- No log of who has viewed a customer (only of who has changed an order).
- No admin role, blocking of users or password reset.
- No limit on the number of login attempts.
- The demo data (`Demo__SeedData`) must be turned off in a real shop (`DEMO_DATA=false`). It is only added to an empty database.
