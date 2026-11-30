# Citizen Service Request Tracker

![CI](https://github.com/sizwendlovu01/Citizen-Request-Tracker/actions/workflows/ci.yml/badge.svg)

A web app where citizens report problems like potholes and water leaks to their municipality, get a reference number, and track the request until it is fixed. Municipal staff manage every request, and every status change is recorded.

> Work in progress.

## Tech stack

- C# and ASP.NET Core Razor Pages on .NET 10
- Entity Framework Core with SQLite
- Bootstrap 5
- xUnit for unit tests
- GitHub Actions for continuous integration

## Project structure

```
CitizenTracker.sln
src/CitizenTracker.Web/      the website (Razor Pages)
tests/CitizenTracker.Tests/  the unit tests
```

## Data model

**ServiceRequest:** one reported problem. Reference number (unique), citizen contact details, category, description, location, ward, status, assigned team, created and updated times (UTC).

**StatusHistory:** one row per status change (from, to, who, when, note). Rows are only ever added, never edited or deleted, so this is the audit trail.

Status workflow: `Submitted -> Assigned -> In progress -> Resolved`.

Enums are stored as text so the data is readable. There are indexes on `ReferenceNumber` (unique), `Status` and `CreatedAt`. User accounts use ASP.NET Core Identity tables in the same database.

The app creates and upgrades the SQLite database on startup, so there is no manual database setup.

## Business rules

All rules live in `Services/RequestService.cs`, not in the pages, so they are tested once and every page gets the same behaviour.

- A new request gets a reference like `SR-2026-00001`, built from its database Id inside one transaction.
- Status can only move one step forward: `Submitted -> Assigned -> In progress -> Resolved`.
- Moving to Assigned needs a team. Moving to Resolved needs a note. Every change records who made it.
- The status change and its history row are saved together, so the audit trail can never miss a change.
- Rule failures come back as a `ServiceResult` with a clear message instead of an exception.

## Accounts and roles

Logins use ASP.NET Core Identity, so passwords are hashed and never stored as text. There are two roles:

- **Citizen:** anyone can sign up.
- **Staff:** signing up as staff needs the staff sign-up code from `appsettings.json` (`Staff:SignUpCode`). In a real deployment this would be set as a secret on the server, not in the file.

Which role can open which folder of pages is set in one place in `Program.cs` (`AuthorizeFolder`). After 5 wrong passwords an account is locked for a few minutes.

The design is plain black and white.

## Run it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/sizwendlovu01/Citizen-Request-Tracker.git
cd Citizen-Request-Tracker
dotnet run --project src/CitizenTracker.Web --launch-profile http
```

Then open http://localhost:5137.

## Run the tests

```powershell
dotnet test
```
