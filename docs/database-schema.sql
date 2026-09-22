/* RaceDay Database Schema */
IF DB_ID('RaceDayDb') IS NOT NULL
BEGIN
    ALTER DATABASE RaceDayDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE RaceDayDb;
END
GO

CREATE DATABASE RaceDayDb;
GO

USE RaceDayDb;
GO

/* Create Tables */
CREATE TABLE Users (
    UserId          INT IDENTITY(1,1) PRIMARY KEY,
    FirstName       NVARCHAR(50)  NOT NULL,
    LastName        NVARCHAR(50)  NOT NULL,
    Email           NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash    NVARCHAR(255) NOT NULL,
    Role            NVARCHAR(20)  NOT NULL CHECK (Role IN ('Organiser', 'Participant')),
    PhoneNumber     NVARCHAR(20)  NULL,
    CreatedAt       DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE EventTypes (
    EventTypeId     INT IDENTITY(1,1) PRIMARY KEY,
    Name            NVARCHAR(20) NOT NULL UNIQUE CHECK (Name IN ('Run', 'Walk', 'Cycle'))
);
GO

CREATE TABLE Events (
    EventId         INT IDENTITY(1,1) PRIMARY KEY,
    OrganiserId     INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    EventTypeId     INT NOT NULL FOREIGN KEY REFERENCES EventTypes(EventTypeId),
    Name            NVARCHAR(100) NOT NULL,
    Description     NVARCHAR(1000) NULL,
    EventDate       DATETIME2 NOT NULL,
    Location        NVARCHAR(150) NOT NULL,
    DistanceKm      DECIMAL(6,2) NOT NULL,
    BannerImageUrl  NVARCHAR(500) NULL,
    CreatedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE Categories (
    CategoryId      INT IDENTITY(1,1) PRIMARY KEY,
    EventId         INT NOT NULL FOREIGN KEY REFERENCES Events(EventId) ON DELETE CASCADE,
    Name            NVARCHAR(50) NOT NULL,
    MinAge          INT NULL,
    MaxAge          INT NULL,
    DistanceKm      DECIMAL(6,2) NULL
);
GO

CREATE TABLE Enrolments (
    EnrolmentId     INT IDENTITY(1,1) PRIMARY KEY,
    ParticipantId   INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    EventId         INT NOT NULL FOREIGN KEY REFERENCES Events(EventId),
    CategoryId      INT NOT NULL FOREIGN KEY REFERENCES Categories(CategoryId),
    EnrolmentDate   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    Status          NVARCHAR(20) NOT NULL DEFAULT 'Confirmed' CHECK (Status IN ('Pending', 'Confirmed', 'Cancelled')),
    CONSTRAINT UQ_Participant_Event UNIQUE (ParticipantId, EventId)
);
GO

CREATE TABLE Results (
    ResultId        INT IDENTITY(1,1) PRIMARY KEY,
    EnrolmentId     INT NOT NULL UNIQUE FOREIGN KEY REFERENCES Enrolments(EnrolmentId),
    FinishTime      TIME NOT NULL,
    FinishPosition  INT NOT NULL,
    TotalFinishers  INT NOT NULL,
    CapturedDate    DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

/* Seed Data */
INSERT INTO EventTypes (Name) VALUES ('Run'), ('Walk'), ('Cycle');
GO

-- Password hashes below are placeholders (SHA256 of 'Password123!'),
-- will be replacted with real Identity hashes once auth is built in Part 2.
INSERT INTO Users (FirstName, LastName, Email, PasswordHash, Role, PhoneNumber)
VALUES
    ('Themba', 'Nkosi', 'themba.nkosi@raceday.co.za', 'PLACEHOLDER_HASH_1', 'Organiser', '0821234567'),
    ('Anja', 'van der Merwe', 'anja.vdm@raceday.co.za', 'PLACEHOLDER_HASH_2', 'Organiser', '0839876543'),
    ('Sipho', 'Dlamini', 'sipho.dlamini@gmail.com', 'PLACEHOLDER_HASH_3', 'Participant', '0731122334'),
    ('Kayla', 'Botha', 'kayla.botha@gmail.com', 'PLACEHOLDER_HASH_4', 'Participant', '0645566778');
GO

INSERT INTO Events (OrganiserId, EventTypeId, Name, Description, EventDate, Location, DistanceKm)
VALUES
    (1, 1, 'Joburg City Marathon', 'Annual road marathon through the Johannesburg CBD.', '2026-11-15 06:00', 'Johannesburg, Gauteng', 42.2),
    (1, 3, 'Highveld Cycle Classic', 'Scenic cycling route across the Highveld.', '2026-10-04 07:00', 'Benoni, Gauteng', 94.7),
    (2, 2, 'Durban Beachfront Fun Walk', 'Community charity walk along the Durban promenade.', '2026-09-27 07:30', 'Durban, KwaZulu-Natal', 5.0);
GO

INSERT INTO Categories (EventId, Name, MinAge, MaxAge, DistanceKm)
VALUES
    (1, 'Open', 18, 99, 42.2),
    (1, 'Under 20', 15, 19, 42.2),
    (2, '94km Race', 18, 99, 94.7),
    (2, '47km Half Route', 18, 99, 47.0),
    (3, 'Family Walk', 0, 99, 5.0);
GO

INSERT INTO Enrolments (ParticipantId, EventId, CategoryId, Status)
VALUES
    (3, 1, 1, 'Confirmed'),
    (4, 2, 3, 'Confirmed'),
    (3, 3, 5, 'Pending');
GO

INSERT INTO Results (EnrolmentId, FinishTime, FinishPosition, TotalFinishers)
VALUES
    (2, '03:45:12', 58, 412);
GO

/* Select Queries */ 
SELECT *    
FROM Users;

SELECT *
FROM EventTypes;

SELECT *
FROM Events;

SELECT *
FROM Categories;

SELECT *
FROM Enrolments;

SELECT *
FROM Results;
