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
