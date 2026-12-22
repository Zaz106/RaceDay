![RaceDay on desktop and mobile](.github/assets/banner.jpg)

# RaceDay

An event platform for South African road runners, walkers and cyclists. Organisers set up events and publish results. Participants find a race, enter it and keep their race history in one place.

I built it in my second year at university, as three stages of one project: the design, the API, then the web app.

![Finding an event, entering it and viewing results](.github/assets/demo.webp)

## What it does

- **Participants** filter events by type, place and date, enter a category, cancel an entry and see results like "47th of 312 finishers".
- **Organisers** manage their own events and categories, see who has entered and capture finish times.
- **Roles are checked twice**, in the API and again in the web app, so nobody reaches a page or record that isn't theirs.
- **Images** go to Azure Blob Storage through the API, checked by file signature first.

## How it fits together

```mermaid
flowchart LR
    B[Browser] --> M[Web app<br/>ASP.NET Core MVC]
    M --> A[API<br/>ASP.NET Core, 25 endpoints]
    A --> D[(SQL Server)]
    A --> Z[(Azure Blob Storage)]
```

The web app never touches the database. Every read and write goes through the API, which holds all the rules.

## Built with

C#, ASP.NET Core on .NET 10, Entity Framework Core, SQL Server, Azure Blob Storage and Docker.

It has 108 automated tests: 53 for the API and 55 for the web app. CI builds everything, runs the tests, checks the migrations and starts the Docker image on every push.

## Run it

You need the .NET 10 SDK and SQL Server. From the repository root:

```powershell
dotnet tool restore
dotnet ef database update --project Part2/RaceDay.Api

# optional demo events and accounts
$env:Demo__Password = 'RaceDayDemo123!'
dotnet run --project Part2/RaceDay.Api -- --seed-demo
```

Then start each app in its own terminal:

```powershell
dotnet run --project Part2/RaceDay.Api --launch-profile http
dotnet run --project Part3/RaceDay.Web --launch-profile http
```

Open [localhost:8080](http://localhost:8080) and log in as `sipho.dlamini@gmail.com` (participant) or `themba.nkosi@raceday.co.za` (organiser) with the demo password. Swagger is at [localhost:5248/swagger](http://localhost:5248/swagger).

Image uploads need an Azure connection string in `AzureStorage:ConnectionString`. Everything else works without it.

## Go deeper

[Endpoint plan](docs/api-endpoint-plan.md) · [Later API additions](docs/part3-api-additions.md) · [Database script](docs/database-schema.sql) · [Data model](docs/screenshots/erd.png)
