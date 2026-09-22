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
