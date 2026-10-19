# RaceDay - Event Management System

## Part 2 — implemented API

Part 2 implements all **22 operations** in the preserved [Part 1 endpoint plan](docs/api-endpoint-plan.md), using ASP.NET Core Web API (.NET 10), EF Core Code-First with SQL Server, server-side sessions, password hashing, Swagger, and unit/HTTP tests. Source lives in `Part2/`; MVC, Azure Blob Storage and Docker remain Part 3 work.

Setup, testing, design decisions and submission evidence are documented below. The original Part 1 planning documents remain unchanged.

The completed working copy is `D:\University Work\2026\PROG6212\RaceDay`; open `RaceDay.sln` there. It retains the original Git history and GitHub remote. The original E: drive copy is unchanged. Part 2 is maintained on the `part2-api` branch.

> **AI disclosure:** GitHub Copilot was used to help scaffold the application. All code was reviewed and adapted to this project before committing.

### Prerequisites and quick start

Install the .NET 10 SDK and SQL Server. Visual Studio with .NET 10 support and SSMS are optional. The default connection uses Windows authentication against `localhost`, with a separate `RaceDayPart2Db` database. Do not run the destructive Part 1 SQL script to set up Part 2.

For a different SQL Server instance, configure the connection before migrating or running the API (replace the server with your instance):

```powershell
dotnet user-secrets set 'ConnectionStrings:RaceDay' 'Server=.\SQLEXPRESS;Database=RaceDayPart2Db;Trusted_Connection=True;TrustServerCertificate=True' --project Part2/RaceDay.Api
```

```powershell
Set-Location 'D:\University Work\2026\PROG6212\RaceDay'
dotnet tool restore
dotnet restore RaceDay.sln
dotnet build RaceDay.sln --configuration Release
dotnet test RaceDay.sln --configuration Release --no-build
dotnet dev-certs https --trust
dotnet ef database update --project Part2/RaceDay.Api
dotnet run --project Part2/RaceDay.Api
```

Open [Swagger](https://localhost:7248/swagger). Register and then log in using Swagger; the browser automatically keeps the session cookie. Logout before switching accounts. In Visual Studio, select RaceDay.Api as the startup project and use the `https` launch profile. Stop with Ctrl+C.

For optional sample data on an empty database, stop the API, set `$env:Demo__Password = 'RaceDayDemo123!'`, run `dotnet run --project Part2/RaceDay.Api -- --seed-demo`, then `Remove-Item Env:Demo__Password`. The command is development-only and refuses to overwrite existing users. Sample organisers are `themba.nkosi@raceday.co.za` and `anja.vdm@raceday.co.za`; sample participants are `sipho.dlamini@gmail.com` and `kayla.botha@gmail.com`. They use the password you supplied to the seed command. Alternatively, register your own accounts in Swagger.

### Part 2 architecture and behaviour

- `Models` and `Data`: six approved entities, SQL Server mappings, original constraints and explicit development seed.
- `Migrations`: Code-First creation of the planned schema. EF adds migration history and FK indexes; no additional domain entities.
- `Contracts`: validated inputs and safe responses with no password hashes.
- `Auth`: server-side session stores user ID and role; HttpOnly, Secure, SameSite=Strict cookie, 30-minute idle expiry. The in-memory store is suitable for this single-instance submission and is cleared on restart.
- `Controllers`: all planned authentication, profile, event, category, enrolment and result routes, with role and ownership checks.
- `Infrastructure`: safe error responses and Swagger response documentation.
- `RaceDay.Tests`: validation unit tests plus relational HTTP tests for sessions, all protected routes, ownership, persistence and failure scenarios. Tests use isolated SQLite; the actual API uses SQL Server.

Cancellation retains `Cancelled` history; the planned unique participant/event constraint prevents re-entry. Events/categories with enrolments cannot be deleted (409). Results require a past event and non-cancelled entry. SQL TIME limits finish durations to less than 24 hours. Dates are UTC; age ranges are descriptive because Part 1 did not include birth dates. Public browsing follows the original endpoint plan.

### Part 2 verification and CI evidence

Run the following from the repository root whenever you want to test the current code. It builds before testing, so you cannot accidentally test an outdated build. The API does not need to be running; the tests use isolated in-memory SQLite databases and do not change your SQL Server records. If you keep Swagger running, use the default Debug API launch shown above while testing Release, to avoid locking Release build files.

```powershell
dotnet test RaceDay.sln --configuration Release --logger "console;verbosity=minimal" --logger trx --results-directory TestResults
```

Expected result: **39 passed, 0 failed**. Informational startup/shutdown and authentication challenged/forbidden messages are expected from isolated test servers and intentional access-denial cases.

For real SQL Server end-to-end checks, leave the API running and execute `pwsh -File ./Part2/smoke-test.ps1` using PowerShell 7. If `pwsh` is not on PATH and you have the Codex-bundled runtime on this Windows machine, use:

```powershell
& "$env:USERPROFILE\.cache\codex-runtimes\codex-primary-runtime\dependencies\native\powershell\pwsh.exe" -File './Part2/smoke-test.ps1'
```

On another machine, install PowerShell 7 or invoke its installed `pwsh.exe` by full path. Expected result: **54 SQL Server HTTP checks passed**. The smoke script creates uniquely named demo records and retains result/enrolment history, so run it before preparing your recording data. For local certificate errors, trust the certificate using `dotnet dev-certs https --trust`; the smoke script also supports `-SkipCertificateCheck` for local development.

The local Release build was verified with zero warnings/errors, all 39 tests passed, all 54 SQL Server HTTP checks passed, and the EF migration matched the model. This is local verification, not remote CI evidence.

`.github/workflows/part2-ci.yml` runs on every push and pull request: repository structure checks, restore, Release build, tests, migration drift check and TRX artifact upload. The original Part 1 workflow remains preserved.

**Part 2 green-build screenshot: pending the first successful pushed GitHub Actions run.** Save the genuine screenshot to `docs/screenshots/part2-ci-green.png` and embed it here before submission. The Part 1 image below is not Part 2 evidence.

**Part 2 unlisted YouTube walkthrough: pending your recording and upload.** Replace this sentence with the actual unlisted link before submission. Use your own voice to demonstrate the API, authentication, both roles, Swagger, all planned resource operations, database persistence, code structure and tests.

The rubric requires at least 20 meaningful Part 2 commits using your own account. Review and commit the implementation, push, then add the real green-build screenshot and video URL. No local run is presented as a GitHub Actions success.

**Part 2 AI disclosure:** OpenAI Codex assisted with implementation, tests and documentation. Review and understand the source and record your own explanation.

---

## Preserved Part 1 introduction

RaceDay is a full-stack event management platform built for the South African road running,
walking, and cycling community. Event Organisers can create and manage events, define entry
categories and capture participant results. Participants can browse upcoming events, enrol in a
category of their choice, and track their personal race history over time.

The system is being built progressively across three parts of this POE:

- **Part 1** - System planning: ERD, API endpoint plan and a SQL database
  script.
- **Part 2** - A RESTful API in ASP.NET Core with role-based authentication, unit tests and CI/CD.
- **Part 3** - An MVC web application consuming the Part 2 API, Azure Blob Storage integration
  and Docker containerisation.

> **AI disclosure:** Claude/GitHub Copilot were used to help scaffold this repository and format the planning
> documents in this POE. 

## Roles

- **Organiser** - creates, edits and deletes events; manages event categories; captures
  participant results after an event; views all enrolments for events they own.
- **Participant** - registers an account; browses events; enrols in an event under a chosen
  category; views their own enrolments and personal result history.

## Repository Structure & File Summary

```
.
├── .github/workflows/
│   └── validate-docs.yml        # CI/CD workflow - validates required Part 1 files exist
├── docs/
│   ├── erd.drawio                # Editable ERD source (open in diagrams.net / draw.io)
│   ├── screenshots/
│   │   ├── erd.png                # Exported ERD image (required submission artifact)
│   │   ├── ci-green-build.png        # Green tick, showing a successful CI/CD implementation  
│   │   └── database-schema-output.png   # SSMS output showing the script ran successfully
│   ├── api-endpoint-plan.md      # Full API endpoint plan (Auth, Profile, Events, Categories,
│   │                              #   Enrolments, Results)
│   └── database-schema.sql       # SQL Server script - schema, constraints, and seed data
└── README.md                     # This file
```

## ERD - Design Decisions

The ERD (`docs/erd.drawio`, exported to `docs/screenshots/erd.png`) models 6 entities using crow's
foot notation:

![RaceDay ERD](docs/screenshots/erd.png)

### ERD Summary

| Relationship | Cardinality |
|---|---|
| Users (Organiser) -> Events | one-to-many |
| EventTypes -> Events | one-to-many |
| Events -> Categories | one-to-many |
| Users (Participant) -> Enrolments | one-to-many |
| Events -> Enrolments | one-to-many |
| Categories -> Enrolments | one-to-many |
| Enrolments -> Results | one-to-one |

Notes on modelling choices:
- A single `Users` table with a `Role` column (`Organiser` / `Participant`) is used instead of
  separate role tables, to keep authentication and login logic centralised for Part 2.
- `EventTypeId` is a lookup foreign key (Run / Walk / Cycle) rather than a raw string on `Events`,
  keeping the value list constrained and easy to extend.
- `Results.EnrolmentId` is a unique foreign key, enforcing exactly one result per enrolment.

## Setup Notes

### Running the SQL script
1. Open SQL Server Management Studio (SSMS) and connect to a local or clean SQL Server instance.
2. Open `docs/database-schema.sql`.
3. Execute the script (F5). It drops and recreates the `RaceDayDb` database, creates all tables
   with constraints, and seeds sample data (2 Organisers, 2 Participants, 3 Events, categories per
   event and sample enrolments/results).
4. Confirmed working - see the output below for the successful execution.

![SQL script execution output in SSMS](docs/screenshots/database-schema-output.png)

### Viewing / editing the ERD
Open [diagrams.net](https://app.diagrams.net) -> **File -> Open From -> Device** -> select
`docs/erd.drawio`.

## CI/CD

A GitHub Actions workflow at `.github/workflows/validate-docs.yml` runs on every push and confirms
the required Part 1 files are present in `/docs` and that `README.md` exists at the repository
root.

**Green build screenshot:**
Couldn't start the job becuase of an orgnisation issue, we were told not to worry about it as long as our yml exists. 
![GitHub actions confirmation](docs/screenshots/ci-cd.png)

## Video Presentation

**Part 1 walkthrough (unlisted YouTube link):** https://youtu.be/LJF7LCmvjg0 

The video covers: A system overview, the ERD design decisions, the reasoning behind the endpoint
plan and a live run of the SQL script in SSMS.
