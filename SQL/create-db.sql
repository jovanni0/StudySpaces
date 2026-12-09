-- Baza de date pentru sistemul de rezervare a spațiilor de studiu.
-- O bază, câte o schemă pe context; fiecare context citește și scrie doar în schema lui.
-- Script idempotent: poate fi rulat de mai multe ori fără eroare.

IF DB_ID(N'StudySpaces') IS NULL
BEGIN
    CREATE DATABASE [StudySpaces];
END
GO

USE [StudySpaces];
GO

IF SCHEMA_ID(N'reservations') IS NULL EXEC(N'CREATE SCHEMA [reservations]');
IF SCHEMA_ID(N'approvals')    IS NULL EXEC(N'CREATE SCHEMA [approvals]');
IF SCHEMA_ID(N'usage')        IS NULL EXEC(N'CREATE SCHEMA [usage]');
GO

-- =====================================================================
-- Rezervări
-- =====================================================================

-- Catalogul de spații. O sală individuală are capacitatea 1.
IF OBJECT_ID(N'reservations.Space', N'U') IS NULL
BEGIN
    CREATE TABLE [reservations].[Space]
    (
        [SpaceId]  VARCHAR(5)    NOT NULL CONSTRAINT [PK_Space] PRIMARY KEY CLUSTERED,
        [Name]     NVARCHAR(100) NOT NULL,
        [Type]     VARCHAR(10)   NOT NULL CONSTRAINT [CK_Space_Type] CHECK ([Type] IN ('Individual', 'Group')),
        [Capacity] INT           NOT NULL CONSTRAINT [CK_Space_Capacity] CHECK ([Capacity] >= 1),
        CONSTRAINT [CK_Space_IndividualCapacity] CHECK ([Type] <> 'Individual' OR [Capacity] = 1)
    );
END
GO

-- Dotările fiecărei săli; folosite doar ca filtru, nu se rezervă separat.
IF OBJECT_ID(N'reservations.SpaceEquipment', N'U') IS NULL
BEGIN
    CREATE TABLE [reservations].[SpaceEquipment]
    (
        [SpaceId]   VARCHAR(5)  NOT NULL CONSTRAINT [FK_SpaceEquipment_Space] REFERENCES [reservations].[Space]([SpaceId]),
        [Equipment] VARCHAR(20) NOT NULL CONSTRAINT [CK_SpaceEquipment_Equipment] CHECK ([Equipment] IN ('Projector', 'Whiteboard', 'Computer')),
        CONSTRAINT [PK_SpaceEquipment] PRIMARY KEY CLUSTERED ([SpaceId], [Equipment])
    );
END
GO

-- Rezervările. Statusul avansează doar înainte; îl actualizează handler-ele de evenimente.
IF OBJECT_ID(N'reservations.Reservation', N'U') IS NULL
BEGIN
    CREATE TABLE [reservations].[Reservation]
    (
        [ReservationId] UNIQUEIDENTIFIER  NOT NULL CONSTRAINT [PK_Reservation] PRIMARY KEY CLUSTERED,
        [StudentId]     VARCHAR(7)        NOT NULL,
        [SpaceId]       VARCHAR(5)        NOT NULL CONSTRAINT [FK_Reservation_Space] REFERENCES [reservations].[Space]([SpaceId]),
        [StartsAt]      DATETIMEOFFSET(0) NOT NULL,
        [EndsAt]        DATETIMEOFFSET(0) NOT NULL,
        [Participants]  INT               NOT NULL CONSTRAINT [CK_Reservation_Participants] CHECK ([Participants] >= 1),
        [Status]        VARCHAR(20)       NOT NULL CONSTRAINT [CK_Reservation_Status]
                        CHECK ([Status] IN ('Requested', 'PendingApproval', 'Confirmed', 'Used', 'Cancelled')),
        [CreatedAt]     DATETIMEOFFSET(0) NOT NULL,
        CONSTRAINT [CK_Reservation_Interval] CHECK ([EndsAt] > [StartsAt])
    );

    -- Căutarea suprapunerilor pe spațiu și a minutelor rezervate de un student într-o zi.
    CREATE INDEX [IX_Reservation_Space_StartsAt]   ON [reservations].[Reservation]([SpaceId], [StartsAt]);
    CREATE INDEX [IX_Reservation_Student_StartsAt] ON [reservations].[Reservation]([StudentId], [StartsAt]);
END
GO

-- Studenții blocați după 3 no-show-uri; actualizat din evenimentul StudentBlocked (venit din Utilizare).
IF OBJECT_ID(N'reservations.BlockedStudent', N'U') IS NULL
BEGIN
    CREATE TABLE [reservations].[BlockedStudent]
    (
        [StudentId]    VARCHAR(7)        NOT NULL CONSTRAINT [PK_BlockedStudent] PRIMARY KEY CLUSTERED,
        [BlockedUntil] DATETIMEOFFSET(0) NOT NULL
    );
END
GO

-- Date de start: două săli individuale și trei săli de grup.
MERGE [reservations].[Space] AS target
USING (VALUES
    ('S-001', N'Sală individuală 1',   'Individual', 1),
    ('S-002', N'Sală individuală 2',   'Individual', 1),
    ('S-101', N'Sală de grup mică',    'Group',      4),
    ('S-102', N'Sală de grup medie',   'Group',      8),
    ('S-103', N'Sală de grup mare',    'Group',      12)
) AS source ([SpaceId], [Name], [Type], [Capacity])
ON target.[SpaceId] = source.[SpaceId]
WHEN NOT MATCHED THEN
    INSERT ([SpaceId], [Name], [Type], [Capacity])
    VALUES (source.[SpaceId], source.[Name], source.[Type], source.[Capacity]);
GO

MERGE [reservations].[SpaceEquipment] AS target
USING (VALUES
    ('S-002', 'Computer'),
    ('S-101', 'Whiteboard'),
    ('S-102', 'Projector'),
    ('S-102', 'Whiteboard'),
    ('S-103', 'Projector'),
    ('S-103', 'Whiteboard'),
    ('S-103', 'Computer')
) AS source ([SpaceId], [Equipment])
ON target.[SpaceId] = source.[SpaceId] AND target.[Equipment] = source.[Equipment]
WHEN NOT MATCHED THEN
    INSERT ([SpaceId], [Equipment]) VALUES (source.[SpaceId], source.[Equipment]);
GO

-- Un student blocat, ca să poți testa eroarea StudentBlocked.
MERGE [reservations].[BlockedStudent] AS target
USING (VALUES ('LM99999')) AS source ([StudentId])
ON target.[StudentId] = source.[StudentId]
WHEN NOT MATCHED THEN
    INSERT ([StudentId], [BlockedUntil]) VALUES (source.[StudentId], DATEADD(DAY, 7, SYSDATETIMEOFFSET()));
GO

-- =====================================================================
-- Aprobări
-- =====================================================================

IF OBJECT_ID(N'approvals.ApprovalRequest', N'U') IS NULL
BEGIN
    CREATE TABLE [approvals].[ApprovalRequest]
    (
        [ReservationId]  UNIQUEIDENTIFIER  NOT NULL CONSTRAINT [PK_ApprovalRequest] PRIMARY KEY CLUSTERED,
        [StudentId]      VARCHAR(7)        NOT NULL,
        [SpaceId]        VARCHAR(5)        NOT NULL,
        [SpaceType]      VARCHAR(10)       NOT NULL CONSTRAINT [CK_ApprovalRequest_SpaceType] CHECK ([SpaceType] IN ('Individual', 'Group')),
        [StartsAt]       DATETIMEOFFSET(0) NOT NULL,
        [EndsAt]         DATETIMEOFFSET(0) NOT NULL,
        [DurationMinutes] INT              NOT NULL CONSTRAINT [CK_ApprovalRequest_Duration] CHECK ([DurationMinutes] > 0),
        [Status]         VARCHAR(10)       NOT NULL CONSTRAINT [CK_ApprovalRequest_Status] CHECK ([Status] IN ('Pending', 'Approved')),
        [ApprovedBy]     VARCHAR(10)       NULL,
        [RequestedAt]    DATETIMEOFFSET(0) NULL,
        [ConfirmedAt]    DATETIMEOFFSET(0) NULL,
        [ReminderAt]     DATETIMEOFFSET(0) NULL,
        CONSTRAINT [CK_ApprovalRequest_Interval] CHECK ([EndsAt] > [StartsAt]),
        CONSTRAINT [CK_ApprovalRequest_Decision] CHECK
        (
            ([Status] = 'Pending' AND [RequestedAt] IS NOT NULL AND [ApprovedBy] IS NULL AND [ConfirmedAt] IS NULL AND [ReminderAt] IS NULL)
            OR
            ([Status] = 'Approved' AND [RequestedAt] IS NULL AND [ApprovedBy] IS NOT NULL AND [ConfirmedAt] IS NOT NULL AND [ReminderAt] IS NOT NULL)
        )
    );

    CREATE INDEX [IX_ApprovalRequest_Status_StartsAt]
        ON [approvals].[ApprovalRequest]([Status], [StartsAt]);
END
GO

-- =====================================================================
-- Utilizare
-- =====================================================================

-- Prezențele așteptate
IF OBJECT_ID(N'usage.ExpectedAttendance', N'U') IS NULL
BEGIN
    CREATE TABLE [usage].[ExpectedAttendance]
    (
        [ReservationId] UNIQUEIDENTIFIER  NOT NULL CONSTRAINT [PK_ExpectedAttendance] PRIMARY KEY CLUSTERED,
        [StudentId]     VARCHAR(7)        NOT NULL,
        [SpaceId]       VARCHAR(5)        NOT NULL,
        [StartsAt]      DATETIMEOFFSET(0) NOT NULL,
        [EndsAt]        DATETIMEOFFSET(0) NOT NULL,
        CONSTRAINT [CK_ExpectedAttendance_Interval] CHECK ([EndsAt] > [StartsAt])
    );

    CREATE INDEX [IX_ExpectedAttendance_Student_StartsAt] ON [usage].[ExpectedAttendance]([StudentId], [StartsAt]);
END
GO

-- Check-in-urile
IF OBJECT_ID(N'usage.CheckIn', N'U') IS NULL
BEGIN
    CREATE TABLE [usage].[CheckIn]
    (
        [ReservationId] UNIQUEIDENTIFIER  NOT NULL CONSTRAINT [PK_CheckIn] PRIMARY KEY CLUSTERED
                        CONSTRAINT [FK_CheckIn_ExpectedAttendance] REFERENCES [usage].[ExpectedAttendance]([ReservationId]),
        [StudentId]     VARCHAR(7)        NOT NULL,
        [CheckedInAt]   DATETIMEOFFSET(0) NOT NULL,
        [MinutesLate]   INT               NOT NULL CONSTRAINT [CK_CheckIn_MinutesLate] CHECK ([MinutesLate] >= 0)
    );
END
GO
