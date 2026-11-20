# RaceDay - Event Management System

RaceDay is a full-stack event management platform for the South African road running, walking and cycling community. Organisers create events, define categories, view entries and publish results. Participants browse upcoming events, enter in a category of their choice and track their personal race history.

The project was built in three parts (PROG6212 POE), each building on the last:

| Part | What it delivers | Where it lives |
|---|---|---|
| 1 - Planning | ERD, API endpoint plan, SQL Server script | [`docs/`](docs) |
| 2 - RESTful API | ASP.NET Core Web API, EF Core Code-First, session auth, Swagger, unit tests | [`Part2/`](Part2) |
| 3 - Web application | ASP.NET Core MVC front end, Azure Blob Storage (through the API), Docker | [`Part3/`](Part3) |

## Submission evidence

| Part | Video walkthrough (unlisted YouTube) | Green CI/CD build |
|---|---|---|
| 1 | <https://youtu.be/LJF7LCmvjg0> | [screenshot](docs/screenshots/ci-cd.png) |
| 2 | <https://youtu.be/Lt9aHmDD1o8?si=ZE8MaIeNbR19BLGL> | [screenshot](docs/screenshots/ci-cd-part2.png) |
| 3 | _add link here_ | [screenshot](docs/screenshots/ci-cd-part3.png) |

## Roles

- **Organiser** - creates, edits and deletes their own events (including a banner image), manages each event's age or distance categories, views every enrolment for their events, and captures finish times and positions after an event.
- **Participant** - registers, browses and filters upcoming events, enters an event by choosing a category, views and cancels their own entries, sees their results ("47th of 312 finishers") and manages their profile and profile picture.

A user picks their role when registering. The role is fixed after that, and it is enforced twice: by the API (`[Authorize(Roles = ...)]` plus ownership checks on every protected endpoint) and by the MVC app (separate areas, menus and a role filter on every page).

## Architecture

```mermaid
flowchart LR
    B[Browser] -->|HTML + MVC session cookie| M[RaceDay.Web<br/>ASP.NET Core MVC<br/>Docker container]
    M -->|HTTP + API session cookie| A[RaceDay.Api<br/>ASP.NET Core Web API]
    A -->|EF Core| D[(SQL Server)]
    A -->|image uploads| Z[(Azure Blob Storage)]
    B -.->|loads public image URLs| Z
```

- **RaceDay.Api** owns all data, business rules, security and file storage. It is the only component that talks to SQL Server or Azure.
- **RaceDay.Web** is a pure front end. It has no database access and no business logic: every read and write goes through one typed client, `Services/RaceDayApiClient.cs`. Uploaded images are forwarded to the API as `multipart/form-data`; the MVC app never contacts Azure.
- **Two sessions, one login.** The API keeps its own server-side session (user ID and role) in an HttpOnly cookie. The MVC app stores that cookie inside its own server-side session (`Services/ApiSessionHandler.cs`) and replays it on every API call, so the browser never sees the API cookie. Logging out ends both sessions. If the API session expires, the MVC app clears its session and returns the user to the login page.

## Repository structure

```
.
├── .github/workflows/
│   ├── raceday-ci.yml           # Parts 2 and 3: structure check, build, all tests, migration check, Docker image
│   └── validate-docs.yml        # Part 1: checks the planning documents exist
├── docs/
│   ├── api-endpoint-plan.md     # Part 1 endpoint plan (22 endpoints, unchanged)
│   ├── part3-api-additions.md   # The 3 endpoints added for Part 3
│   ├── database-schema.sql      # Part 1 SQL Server script (schema + seed data)
│   ├── erd.drawio               # Editable ERD source
│   └── screenshots/             # ERD export, SSMS output, CI screenshots
├── Part2/
│   ├── RaceDay.Api/             # Web API: Controllers, Contracts, Models, Data, Migrations, Auth, Storage
│   ├── RaceDay.Tests/           # 53 API tests (SQLite in memory, fake image storage)
│   └── smoke-test.ps1           # Optional end-to-end checks against a running API + SQL Server
├── Part3/
│   ├── RaceDay.Web/             # MVC app: Areas/Organiser, Areas/Participant, Controllers, Services, Dockerfile
│   └── RaceDay.Web.Tests/       # 55 MVC tests (real MVC app in memory, fake API)
├── RaceDay.sln                  # All four projects
├── global.json                  # .NET SDK version
└── dotnet-tools.json            # dotnet-ef tool
```

## Getting started

### Prerequisites

- .NET 10 SDK
- SQL Server (Developer or Express) with Windows authentication. SSMS is optional.
- Docker Desktop (only for the container)
- An Azure account (only for real image uploads; see [Azure Blob Storage](#azure-blob-storage-setup))

### 1. Create the database

The API creates its own database, `RaceDayPart2Db`, from the EF Core migrations. Run this from the repository root:

```powershell
dotnet tool restore
dotnet ef database update --project Part2/RaceDay.Api
```

Run the same `database update` command again whenever you pull new migrations. If login returns "Something went wrong on our side", the usual cause is a migration that has not been applied yet.

For a different SQL Server instance, set the connection string first:

```powershell
dotnet user-secrets set 'ConnectionStrings:RaceDay' 'Server=.\SQLEXPRESS;Database=RaceDayPart2Db;Trusted_Connection=True;TrustServerCertificate=True' --project Part2/RaceDay.Api
```

The Part 1 script (`docs/database-schema.sql`) creates a separate `RaceDayDb` for the Part 1 demonstration. It is not needed to run the application.

### 2. Optional demo data (empty database only)

```powershell
$env:Demo__Password = 'RaceDayDemo123!'
dotnet run --project Part2/RaceDay.Api -- --seed-demo
Remove-Item Env:Demo__Password
```

Demo accounts (all use the password above):

| Role | Email |
|---|---|
| Organiser | `themba.nkosi@raceday.co.za`, `anja.vdm@raceday.co.za` |
| Participant | `sipho.dlamini@gmail.com`, `kayla.botha@gmail.com`, plus `lerato.mokoena`, `pieter.joubert`, `ayesha.patel`, `thabo.molefe`, `nomvula.khumalo` and `ruan.steyn` (all `@gmail.com`) |

The seed dates are relative to the day you run it. It creates 12 events (7 upcoming, 5 finished) with 42 Confirmed, Pending and Cancelled entries and 18 published results. A few events are set up for live demonstrations: Umhlanga 10K (Anja) has finished without results so you can capture them, Ballito Coastal 15K (Anja) has no categories yet, and Sandton Spring Walk (Themba) has no entries so it can be deleted. Sipho has four past results, including "47th of 312 finishers". The seeder refuses to run against a database that already has users. To start again with fresh dates (this deletes all data in `RaceDayPart2Db`), stop the API and run `dotnet ef database drop --project Part2/RaceDay.Api --force`, then repeat steps 1 and 2.

### 3. Run the API and the web app

Use two terminals in the repository root:

```powershell
# terminal 1 - API on http://localhost:5248 (Swagger: http://localhost:5248/swagger)
dotnet run --project Part2/RaceDay.Api --launch-profile http

# terminal 2 - MVC on http://localhost:8080
dotnet run --project Part3/RaceDay.Web --launch-profile http
```

Open <http://localhost:8080>. The MVC app finds the API through `Api:BaseUrl` in `Part3/RaceDay.Web/appsettings.json`.

To use Swagger over HTTPS instead, start the API with `--launch-profile https` and open <https://localhost:7248/swagger> (run `dotnet dev-certs https --trust` once). The MVC app and the Docker container use the plain `http` profile.

## Azure Blob Storage setup

Uploads for event banners and profile pictures go **Browser → MVC → API → Azure**. Only the API holds the connection string. The API creates the container on first upload, validates each file (JPG, PNG or WEBP checked by file signature, 5 MB maximum), stores it under `banners/` or `profiles/` with a random name, and saves only the URL in SQL Server. Replacing or deleting an image removes the old blob.

Until a connection string is configured, the upload endpoints answer `503` and the MVC app shows "That feature is temporarily unavailable". Everything else keeps working.

### Step 1 - Create a storage account

1. Sign in to the [Azure Portal](https://portal.azure.com) with your student account (Azure for Students gives free credit).
2. Search for **Storage accounts** and click **+ Create**.
3. On **Basics**:
   - **Subscription**: Azure for Students.
   - **Resource group**: **Create new**, name it `raceday-rg`.
   - **Storage account name**: lower-case letters and numbers only, globally unique, for example `racedayst` followed by your student number.
   - **Region**: any region your subscription allows. Azure for Students restricts regions; if you get `RequestDisallowedByAzure`, open **Policy → Assignments → Allowed resource deployment regions → View assignment → Parameters** to see the permitted list (for example West Europe or North Europe).
   - **Primary service**: Azure Blob Storage or Azure Data Lake Storage Gen 2.
   - **Performance**: Standard. **Redundancy**: Locally-redundant storage (LRS), the cheapest option.
4. On **Advanced**, tick **Allow enabling anonymous access on individual containers**. Banners and profile pictures are public images that the browser loads directly; everything else in the account stays private.
5. Click **Review + create**, then **Create**, and wait for "Your deployment is complete". Click **Go to resource**.

### Step 2 - Copy the connection string

1. In the storage account, open **Security + networking → Access keys**.
2. Next to **key1 → Connection string**, click **Show**, then the copy icon. The string starts with `DefaultEndpointsProtocol=https;AccountName=...`.

### Step 3 - Give it to the API (never commit it)

From the repository root:

```powershell
dotnet user-secrets set 'AzureStorage:ConnectionString' '<paste the connection string>' --project Part2/RaceDay.Api
```

User secrets are stored in your Windows profile, outside the repository, so the key never reaches GitHub. `appsettings.json` deliberately keeps the value empty. Restart the API after setting the secret.

### Step 4 - Check that it works

1. Log in as an Organiser, open **Events → Edit**, choose a banner image and save.
2. The banner appears on the Organiser events list and on the Participant event page.
3. In the Azure Portal open **Data storage → Containers → raceday-images → banners**: the uploaded file is there. Its URL matches `BannerImageUrl` in the `Events` table.

If the container was created before anonymous access was enabled and images do not display, open the `raceday-images` container, click **Change access level** and choose **Blob (anonymous read access for blobs only)**.

For offline testing you can use [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite): run `azurite-blob --skipApiVersionCheck` and set the connection string to `UseDevelopmentStorage=true`.

## Docker

The image contains the MVC application. It is a multi-stage build: the .NET SDK image compiles and publishes, and the smaller ASP.NET runtime image runs the app as a non-root user on port 8080. Start the API on the host first (step 3, terminal 1), then run:

```powershell
docker build -t raceday-web Part3/RaceDay.Web; docker run --rm -p 8080:8080 --name raceday-web raceday-web
```

Open <http://localhost:8080>. Inside the container the API is reached at `http://host.docker.internal:5248`, which Docker Desktop maps to your machine. To point at another API, add `-e Api__BaseUrl=http://your-api-host:5248` to `docker run`. Stop the container with Ctrl+C or `docker stop raceday-web`.

The container behaves the same as running locally: it uses the same API, database and Azure images (the browser loads image URLs from Azure directly). Sessions are held in memory, so restarting the container logs everyone out.

## Testing and CI/CD

```powershell
dotnet build RaceDay.sln --configuration Release
dotnet test RaceDay.sln --configuration Release --no-build
```

Expected: 0 warnings, **108 tests passed**. Neither suite needs SQL Server, Azure or a running API.

- **`Part2/RaceDay.Tests` (53 tests)** hosts the real API on an isolated in-memory SQLite database. It covers registration and login (hashing, duplicates, bad credentials), event management, every protected route rejecting anonymous users and the wrong role, ownership between organisers, enrolment recording, duplicates and cancellation, results, validation, image upload rules (with a fake image store) and a check that Swagger exposes exactly the planned routes.
- **`Part3/RaceDay.Web.Tests` (55 tests)** hosts the real MVC app with a fake API behind it. It covers login redirects for every protected page, role-based navigation and distinct menus, login and logout ending both sessions, the API cookie never reaching the browser, expired sessions, friendly messages when the API is offline, enrolment and result forms sending the right data, banner uploads going to the API and never to Azure, and display formatting.

`.github/workflows/raceday-ci.yml` runs on every push and pull request. The first job checks the repository structure, restores, builds the whole solution (API, MVC and both test projects), runs all tests, checks that the EF Core model matches the migrations and uploads the test results. The second job builds the Docker image and checks that the container starts and serves the login page. `.github/workflows/validate-docs.yml` is the Part 1 workflow that checks the planning documents.

![Part 3 green build](docs/screenshots/ci-cd-part3.png)

---

## Part 1 - Planning

### ERD

The ERD (`docs/erd.drawio`, exported to `docs/screenshots/erd.png`) models six entities in crow's-foot notation.

![RaceDay ERD](docs/screenshots/erd.png)

| Relationship | Cardinality |
|---|---|
| Users (Organiser) → Events | one-to-many |
| EventTypes → Events | one-to-many |
| Events → Categories | one-to-many |
| Users (Participant) → Enrolments | one-to-many |
| Events → Enrolments | one-to-many |
| Categories → Enrolments | one-to-many |
| Enrolments → Results | one-to-one |

Modelling choices:

- One `Users` table with a `Role` column (`Organiser` or `Participant`) keeps authentication in one place.
- `EventTypeId` is a lookup foreign key (Run, Walk, Cycle) rather than free text, so the values stay constrained and easy to extend.
- `Results.EnrolmentId` is a unique foreign key, so each entry has at most one result.
- `Enrolments` has a unique (`ParticipantId`, `EventId`) pair, so a participant enters an event once.

### API endpoint plan

[`docs/api-endpoint-plan.md`](docs/api-endpoint-plan.md) lists all 22 endpoints (authentication, profile, events, categories, enrolments and results) with method, route, description, role, request body and expected responses, including failure codes. Read-only browsing (events, categories, published results) is public so visitors can look before registering.

### SQL script

Open `docs/database-schema.sql` in SSMS and press F5. It drops and recreates `RaceDayDb`, creates every table with its keys and constraints, and seeds 2 organisers, 2 participants, 3 events with categories, enrolments and results.

![SQL script output in SSMS](docs/screenshots/database-schema-output.png)

To edit the ERD, open [diagrams.net](https://app.diagrams.net), choose **File → Open From → Device** and select `docs/erd.drawio`.

The Part 1 CI job could not start because of an organisation setting on GitHub; we were told this was acceptable as long as the workflow file exists. [Screenshot](docs/screenshots/ci-cd.png).

## Part 2 - RESTful API

- **Code-First EF Core** (`Models`, `Data`, `Migrations`) creates the schema from the Part 1 ERD, with the same keys, unique constraints, check constraints and defaults.
- **Authentication** (`Auth`, `AuthController`): passwords are hashed with ASP.NET Core Identity's `PasswordHasher`. Login creates a server-side session that stores the user ID and role in an HttpOnly, SameSite=Strict cookie with a 30-minute idle timeout. A custom authentication handler turns the session into a user identity, so the standard `[Authorize(Roles = ...)]` attributes work.
- **Controllers** implement all 22 planned endpoints plus the 3 Part 3 additions. Organisers can only change their own events, categories and results (403 otherwise). Participants only see their own enrolments and results.
- **Contracts** validate input with data annotations and never return password hashes.
- **Infrastructure** turns unexpected errors into safe `ProblemDetails` responses and documents the status codes of every operation in Swagger.
- **Swagger** is at `/swagger`. Every endpoint shows its purpose, request body and responses. Register, then log in from Swagger; the browser keeps the session cookie. Log out before switching roles.

Business rules: cancelling an entry keeps it as `Cancelled` for history, and the unique participant/event constraint prevents re-entry. Events or categories with entries cannot be deleted (409). Results need a finished event and a non-cancelled entry. Dates are stored in UTC.

## Part 3 - MVC web application

| Area | Pages |
|---|---|
| Public | Landing page with the next upcoming events, Register (with role choice), Log in |
| Organiser (`/Organiser`) | **Dashboard** (events created, total and pending enrolments, upcoming dates, results due); **Events** (create, edit, delete, banner upload); **Categories** per event; **Enrolments** per event with colour-coded statuses; **Results** entry for finished events (finish time, position, total finishers) |
| Participant (`/Participant`) | **Upcoming events** with type, location and date filters; **Event details** with banner, categories and Enter Event; **My Events** with status and cancel; **My Results** with event, date, category, time and "47th of 312 finishers" |
| Both | **Profile** with personal details and profile picture upload |

Code layout in `Part3/RaceDay.Web`:

- `Areas/Organiser` and `Areas/Participant`: each area has a base controller with `[RequireRole]`, so every page in it is protected in one place.
- `Controllers`: Account (register, login, logout, profile) and the public Home page.
- `Services`: `RaceDayApiClient` (every API call), `ApiSessionHandler` (bridges the two sessions), `ApiResult` (turns API errors into user-friendly messages).
- `Infrastructure`: role filter, expired-session filter, shared display formatting (UTC to SAST, ordinals, distances) and upload pre-checks.
- `Models`: API DTOs, form models with validation, and view models.

The design is flat and sporty: a slate-to-mint gradient behind solid panels, teal accents, pill buttons, DM Sans hosted locally, and Bootstrap 5 for layout. All colours and sizes are defined once at the top of `wwwroot/css/raceday.css`, and icons are inline SVG (`Infrastructure/Icons.cs`). Each role has its own icon menu, and the active page shows its label. Status badges use a dot plus text: **Confirmed** green, **Pending** amber, **Cancelled** red. Invalid input shows field-level messages. API errors, expired sessions and an offline API show friendly alerts, never stack traces or raw JSON.

## Differences from the Part 1 plan

These are deliberate, and documented here as the brief requires:

- **Three extra endpoints for Part 3**, listed in [`docs/part3-api-additions.md`](docs/part3-api-additions.md): `POST /api/events/{id}/banner`, `POST /api/users/me/picture` and `GET /api/events/mine` (dashboard counts), plus an optional `upcoming=true` filter on `GET /api/events`. The original plan file is unchanged. `SwaggerTests` checks that the live API matches both documents exactly.
- **`Users.ProfilePictureUrl`** (`NVARCHAR(500) NULL`) was added in Part 3 for profile pictures (migration `AddProfilePicture`). `Events.BannerImageUrl` was already in the Part 1 ERD.
- The API uses its own database, `RaceDayPart2Db`, so running the destructive Part 1 script can never wipe application data. EF Core adds its `__EFMigrationsHistory` table and indexes on foreign keys; there are no other schema changes.

## AI disclosure

Claude and GitHub Copilot helped scaffold the repository and format the Part 1 planning documents. Codex helped scaffold the Part 2 API. Cursor (Claude) helped scaffold and tidy Part 3. All code was reviewed, run and adapted to this project before it was committed.
