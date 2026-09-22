# RaceDay - Event Management System

## Introduction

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
