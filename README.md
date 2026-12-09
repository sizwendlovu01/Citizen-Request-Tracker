# Citizen Service Request Tracker

![CI](https://github.com/sizwendlovu01/Citizen-Request-Tracker/actions/workflows/ci.yml/badge.svg)

Citizens report problems like potholes and water leaks to their municipality, get a reference number, and track the request until it is fixed. Municipal staff manage every request, and every status change is recorded in an audit trail.

Built with C#, ASP.NET Core Razor Pages (.NET 10), Entity Framework Core and SQLite.

> Demo project. All names, phone numbers and addresses in the app are fictional.

## Features

**Citizens**
- Sign up and log in.
- Report a problem (category, location, ward, description) and get a reference number such as `SR-2026-00042` straight away.
- See all their own requests under **My requests**.

**Anyone (no login)**
- Track a request by reference number: current status, a 4-step progress bar and the history of updates.
- The tracking page refreshes itself every 30 seconds until the request is resolved. It never shows the citizen's name, phone number or email.

**Municipal staff**
- Sign up with a staff sign-up code, then log in.
- Dashboard with counts per status, filters (status, category, reference) and a table of all requests, newest first.
- Open a request, see the citizen's contact details and the full history, and move it to the next status.

## Demo accounts

Created automatically on first run (test accounts for the fictional demo only):

| Role | Email | Password |
|---|---|---|
| Staff | `staff@demo.test` | `Demo@12345` |
| Citizen | `citizen@demo.test` | `Demo@12345` |

Staff sign-up code for new staff accounts: `DEMO-STAFF-2026` (set in `appsettings.json`, under `Staff:SignUpCode`). In a real deployment this code would be a secret set on the server, not stored in the repository.

## Status rules

```
Submitted -> Assigned -> In progress -> Resolved
```

- A request can only move to the **next** step. Skipping a step, going backwards or changing a resolved request is rejected with a clear message.
- Moving to **Assigned** requires a team or person.
- Moving to **Resolved** requires a note explaining the fix.
- Every change records who made it (taken from the logged-in staff account), when, from what, to what, and the note.

The rule lives in one place: `Services/StatusRules.cs`. `RequestService.UpdateStatusAsync` checks it before saving anything.

## Architecture

```
Browser
   |
Razor Pages (Pages/*)          input, display, redirects; no business rules
   |
IRequestService / RequestService   all business rules and validation
   |
AppDbContext (EF Core)         ServiceRequests, StatusHistory, Identity tables
   |
SQLite file (citizentracker.db)
```

- **Accounts and roles:** ASP.NET Core Identity. Two roles, `Citizen` and `Staff`. `Program.cs` protects whole folders: `/Staff` needs the Staff role, and `/Report` and `/MyRequests` need the Citizen role.
- **Atomic updates:** the status change and its history row are saved in one `SaveChangesAsync` call, which EF Core runs as a single transaction. Both are saved or neither is.
- **Privacy (POPIA):** the public tracking page copies only safe fields (reference, category, location, status, history dates and notes) into its own view object. Contact details are shown to staff only.

## Data model

**ServiceRequest:** Id, ReferenceNumber (unique), CitizenName, CitizenPhone, CitizenEmail, CitizenUserId, Category, Description, Location, Ward, Status, AssignedTo, CreatedAt, UpdatedAt.

**StatusHistory:** Id, ServiceRequestId, FromStatus, ToStatus, ChangedBy, ChangedAt, Note. Rows are only ever added.

Enums are stored as text. There are indexes on `ReferenceNumber` (unique), `Status` and `CreatedAt`. Times are stored in UTC and shown in South African time (UTC+2).

## Run it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/sizwendlovu01/Citizen-Request-Tracker.git
cd Citizen-Request-Tracker
dotnet run --project src/CitizenTracker.Web --launch-profile http
```

Open http://localhost:5137. On startup the app creates the SQLite database, applies the migrations and adds the demo data. No manual setup is needed.

To start again with fresh demo data, stop the app and delete `src/CitizenTracker.Web/citizentracker.db`.

## Run the tests

```powershell
dotnet test
```

The tests in `tests/CitizenTracker.Tests/RequestServiceTests.cs` run `RequestService` against a real in-memory SQLite database. They check reference numbers, the first history row, valid and invalid status moves, and that a rejected move saves nothing. They also check `StatusRules.CanMove` for all 16 status pairs.

## Deploy (Vercel)

The app runs on Vercel's Container runtime (in beta), which builds the `Dockerfile` in the project root:

1. In Vercel, choose **Add New > Project** and import this GitHub repository.
2. `vercel.json` sets the framework to `container`, so Vercel builds the root `Dockerfile` whatever preset the project was created with. Leave the other settings as they are and deploy.

Every push to `main` then deploys again automatically.

To try the same image locally (needs Docker):

```powershell
docker build -t citizentracker .
docker run --rm -p 8080:80 citizentracker
```

Then open http://localhost:8080.

**Limitation (demo only):** on Vercel the file system is read-only except `/tmp`, so the SQLite file lives in `/tmp`. Vercel stops an instance after about 5 minutes without traffic, and the next visit starts a new one with fresh demo data. Changes and new accounts are therefore temporary, and two instances running at the same time do not share data. For real use, the next step is a hosted database such as PostgreSQL: switch `UseSqlite` to `UseNpgsql`, create a new migration and set the connection string as a Vercel environment variable.

## What I'd add next

- A hosted PostgreSQL database so data survives restarts on Vercel.
- Password reset and email confirmation for accounts.
- SMS notifications when a request changes status.
- Duplicate detection: warn when a similar request already exists near the same location.
- Paging on the staff dashboard for large numbers of requests.
