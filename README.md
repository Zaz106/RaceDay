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
