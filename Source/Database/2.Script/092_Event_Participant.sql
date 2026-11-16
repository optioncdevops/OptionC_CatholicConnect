-- Event phase 5 (Participant Portal and Orders), part 1: the participants of the public event portal, their e-mail verification codes and their notifications.
-- Tables Event.Participant, Event.ParticipantCode, Event.ParticipantNotification; procedures Event.usp_Participant_Manage and Event.usp_ParticipantNotification_Manage.
-- Replaces the legacy procedures [EMS].[SaveParticipantRegistration], [EMS].[ParticipantLogin], [EMS].[UpdateParticipantPassword] and [EMS].[GetNotification] and the
-- inline UPDATE of [EMS].[Notifications], whose bodies are not available: the rules are re-specified from the callers (EMS_ParticipantAuthentication,
-- EMS_ParticipantsController, participantregistration.js, the participant pages) and recorded as decisions of
-- .claude/phases/Event/phase-5-participant-portal-and-orders/PHASE.md (P5-1 to P5-5, P5-13).
-- A participant is one account per e-mail (any letter case), not of a parish (decision EV3, P5-2). The password is encrypted with dbo.usp_Password_Encrypt and checked
-- with dbo.fn_PasswordMatches (EV10); no result set carries it. The e-mail verification code is never stored: only HASHBYTES('SHA2_256', '<participant id>:<code>'),
-- with an expiry and a try counter (P5-3); a new code replaces the previous one; a verified code is deleted.
-- The participant is ALWAYS @ParticipantId from the participant token (or the row found by the e-mail at sign-in); a row of another participant is "not found" (0).
-- Event.usp_Participant_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository):
--   1 = sign up (One)              Result = the new id, or -1 the e-mail is used
--   2 = sign-in read (Two)          one row (Id, Email, FirstName, LastName, IsEmailVerified, IsActive, PasswordMatches) for the e-mail; no row when none
--   3 = profile (Three)             one row of the participant (no password); no row when none or inactive
--   4 = change password (Four)      Result 1, 0 not found or inactive, -3 the current password is wrong
--   5 = save a code (Five)          Result 1 (the code of @Code with @CodeMinutes of life, replaces the previous one), 0 not found
--   6 = verify a code (Six)         Result 1 (IsEmailVerified set, the code deleted), 0 not found, -4 no live code or expired, -5 wrong code, -7 too many tries
-- Event.usp_ParticipantNotification_Manage @ActionId:
--   1 = list (One)                  two result sets: one page (newest first), the total count
--   2 = summary (Two)               two result sets: the unread count, the latest 5
--   3 = mark read (Three)           Result 1, 0 not a notification of the participant
-- Indexes: UX_Participant_Email; PK_ParticipantCode (ParticipantId); IX_ParticipantNotification_ParticipantId_Id (ParticipantId, Id DESC) INCLUDE (IsRead): the list,
-- the summary and the unread count of one participant.
-- Writes: SET XACT_ABORT ON; the e-mail duplicate answered -1 also from the unique-index errors 2601 / 2627 (two sign-ups at once).
-- Depends on: 042_dbo_PasswordEncryption.sql (dbo.usp_Password_Encrypt, dbo.fn_PasswordMatches), dbo.Country, dbo.State, 082_dbo_Event.sql. Safe to run more than once.
-- Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database, 100,000 notifications of one participant inside a rolled-back transaction): ActionId 1 page 1 ParticipantNotification
-- 2 reads (IX_ParticipantNotification_ParticipantId_Id ORDERED), count 188 reads; ActionId 2 unread count 188, latest five 2 reads.

IF OBJECT_ID(N'Event.Participant', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Participant
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        Email             nvarchar(255)  NOT NULL,
        PasswordEncrypted varbinary(512) NOT NULL,
        FirstName         nvarchar(50)   NOT NULL,
        MiddleName        nvarchar(50)   NULL,
        LastName          nvarchar(50)   NOT NULL,
        DateOfBirth       date           NULL,
        Gender            tinyint        NULL,
        Phone             nvarchar(20)   NOT NULL,
        AddressLine1      nvarchar(100)  NOT NULL,
        AddressLine2      nvarchar(100)  NULL,
        City              nvarchar(50)   NOT NULL,
        StateId           int            NULL,
        ZipCode           nvarchar(10)   NOT NULL,
        CountryId         int            NULL,
        IsEmailVerified   bit            NOT NULL CONSTRAINT DF_Participant_IsEmailVerified DEFAULT (0),
        IsActive          bit            NOT NULL CONSTRAINT DF_Participant_IsActive DEFAULT (1),
        CreatedAt         datetime2(3)   NOT NULL CONSTRAINT DF_Participant_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_Participant PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Participant_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Participant_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT CK_Participant_Gender CHECK (Gender IS NULL OR Gender BETWEEN 1 AND 3)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Participant') AND name = N'UX_Participant_Email')
    CREATE UNIQUE INDEX UX_Participant_Email ON Event.Participant (Email);
GO

IF OBJECT_ID(N'Event.ParticipantCode', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ParticipantCode
    (
        ParticipantId int           NOT NULL,
        CodeHash      varbinary(32) NOT NULL,
        ExpiresAtUtc  datetime2(0)  NOT NULL,
        Attempts      tinyint       NOT NULL CONSTRAINT DF_ParticipantCode_Attempts DEFAULT (0),
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_ParticipantCode_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ParticipantCode PRIMARY KEY CLUSTERED (ParticipantId),
        CONSTRAINT FK_ParticipantCode_Participant FOREIGN KEY (ParticipantId) REFERENCES Event.Participant (Id)
    );
END
GO

IF OBJECT_ID(N'Event.ParticipantNotification', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ParticipantNotification
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        ParticipantId int           NOT NULL,
        EventId       int           NULL,
        Title         nvarchar(100) NOT NULL,
        Message       nvarchar(500) NOT NULL,
        IsRead        bit           NOT NULL CONSTRAINT DF_ParticipantNotification_IsRead DEFAULT (0),
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_ParticipantNotification_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ParticipantNotification PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ParticipantNotification_Participant FOREIGN KEY (ParticipantId) REFERENCES Event.Participant (Id),
        CONSTRAINT FK_ParticipantNotification_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ParticipantNotification') AND name = N'IX_ParticipantNotification_ParticipantId_Id')
    CREATE INDEX IX_ParticipantNotification_ParticipantId_Id ON Event.ParticipantNotification (ParticipantId, Id DESC) INCLUDE (IsRead);
GO

CREATE OR ALTER PROCEDURE Event.usp_Participant_Manage
    @ActionId        int,
    @ParticipantId   int            = NULL,
    @Email           nvarchar(255)  = NULL,
    @Password        nvarchar(40)   = NULL,
    @NewPassword     nvarchar(40)   = NULL,
    @FirstName       nvarchar(50)   = NULL,
    @MiddleName      nvarchar(50)   = NULL,
    @LastName        nvarchar(50)   = NULL,
    @DateOfBirth     date           = NULL,
    @Gender          tinyint        = NULL,
    @Phone           nvarchar(20)   = NULL,
    @AddressLine1    nvarchar(100)  = NULL,
    @AddressLine2    nvarchar(100)  = NULL,
    @City            nvarchar(50)   = NULL,
    @StateId         int            = NULL,
    @ZipCode         nvarchar(10)   = NULL,
    @CountryId       int            = NULL,
    @Code            nvarchar(6)    = NULL,
    @CodeMinutes     int            = NULL,
    @MaxAttempts     int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(40), @PasswordEncrypted varbinary(512), @NewId int, @Hash varbinary(32), @Attempts int, @ExpiresAtUtc datetime2(0);
    SET @GivenPassword = @Password;
    SET @Email = LTRIM(RTRIM(@Email));

    IF @ActionId = 1   -- sign up
    BEGIN
        IF EXISTS (SELECT 1 FROM Event.Participant AS p WITH (UPDLOCK, HOLDLOCK) WHERE p.Email = @Email)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
        BEGIN TRY
            INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, MiddleName, LastName, DateOfBirth, Gender, Phone, AddressLine1, AddressLine2, City, StateId,
                                           ZipCode, CountryId)
            VALUES (@Email, @PasswordEncrypted, LTRIM(RTRIM(@FirstName)), NULLIF(LTRIM(RTRIM(@MiddleName)), N''), LTRIM(RTRIM(@LastName)), @DateOfBirth, @Gender,
                    LTRIM(RTRIM(@Phone)), LTRIM(RTRIM(@AddressLine1)), NULLIF(LTRIM(RTRIM(@AddressLine2)), N''), LTRIM(RTRIM(@City)), @StateId, LTRIM(RTRIM(@ZipCode)), @CountryId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2   -- sign-in read: the account of the e-mail and whether the password matches
    BEGIN
        SELECT p.Id, p.Email, p.FirstName, p.LastName, p.IsEmailVerified, p.IsActive, dbo.fn_PasswordMatches(p.PasswordEncrypted, @GivenPassword) AS PasswordMatches
        FROM Event.Participant AS p
        WHERE p.Email = @Email;
    END
    ELSE IF @ActionId = 3   -- profile
    BEGIN
        SELECT p.Id, p.Email, p.FirstName, p.MiddleName, p.LastName, p.DateOfBirth, p.Gender, p.Phone, p.AddressLine1, p.AddressLine2, p.City, p.StateId,
               s.Name AS StateName, p.ZipCode, p.CountryId, c.Name AS CountryName, p.IsEmailVerified
        FROM Event.Participant AS p
        LEFT JOIN dbo.State AS s ON s.Id = p.StateId
        LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
        WHERE p.Id = @ParticipantId AND p.IsActive = 1;
    END
    ELSE IF @ActionId = 4   -- change password (the current password is checked here)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Participant AS p WHERE p.Id = @ParticipantId AND p.IsActive = 1)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @NewPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
        UPDATE p
        SET PasswordEncrypted = @PasswordEncrypted, UpdatedAt = SYSUTCDATETIME()
        FROM Event.Participant AS p
        WHERE p.Id = @ParticipantId AND p.IsActive = 1 AND dbo.fn_PasswordMatches(p.PasswordEncrypted, @GivenPassword) = 1;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -3 END AS Result;
    END
    ELSE IF @ActionId = 5   -- save a verification code (replaces the previous one)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Participant AS p WHERE p.Id = @ParticipantId AND p.IsActive = 1)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        SET @Hash = HASHBYTES('SHA2_256', CONCAT(CAST(@ParticipantId AS nvarchar(12)), N':', @Code));
        SET @ExpiresAtUtc = DATEADD(MINUTE, @CodeMinutes, SYSUTCDATETIME());
        MERGE Event.ParticipantCode WITH (HOLDLOCK) AS target
        USING (SELECT @ParticipantId AS ParticipantId) AS source ON target.ParticipantId = source.ParticipantId
        WHEN MATCHED THEN UPDATE SET CodeHash = @Hash, ExpiresAtUtc = @ExpiresAtUtc, Attempts = 0, CreatedAt = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN INSERT (ParticipantId, CodeHash, ExpiresAtUtc) VALUES (@ParticipantId, @Hash, @ExpiresAtUtc);

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 6   -- verify a code
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Participant AS p WHERE p.Id = @ParticipantId AND p.IsActive = 1)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;
        SELECT @Hash = c.CodeHash, @ExpiresAtUtc = c.ExpiresAtUtc, @Attempts = c.Attempts
        FROM Event.ParticipantCode AS c WITH (UPDLOCK)
        WHERE c.ParticipantId = @ParticipantId;

        IF @Hash IS NULL OR @ExpiresAtUtc <= SYSUTCDATETIME()
        BEGIN
            COMMIT TRANSACTION;
            SELECT -4 AS Result;
            RETURN;
        END

        IF @Attempts >= @MaxAttempts
        BEGIN
            COMMIT TRANSACTION;
            SELECT -7 AS Result;
            RETURN;
        END

        IF @Hash <> HASHBYTES('SHA2_256', CONCAT(CAST(@ParticipantId AS nvarchar(12)), N':', @Code))
        BEGIN
            UPDATE Event.ParticipantCode SET Attempts = Attempts + 1 WHERE ParticipantId = @ParticipantId;
            COMMIT TRANSACTION;
            SELECT CASE WHEN @Attempts + 1 >= @MaxAttempts THEN -7 ELSE -5 END AS Result;
            RETURN;
        END

        DELETE FROM Event.ParticipantCode WHERE ParticipantId = @ParticipantId;
        UPDATE Event.Participant SET IsEmailVerified = 1, UpdatedAt = SYSUTCDATETIME() WHERE Id = @ParticipantId;
        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_ParticipantNotification_Manage
    @ActionId       int,
    @ParticipantId  int,
    @NotificationId int = NULL,
    @PageNumber     int = 1,
    @PageSize       int = 10
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    IF @ActionId = 1   -- list: newest first
    BEGIN
        SELECT n.Id, n.EventId, e.Name AS EventName, n.Title, n.Message, n.IsRead, n.CreatedAt
        FROM Event.ParticipantNotification AS n
        LEFT JOIN dbo.Event AS e ON e.Id = n.EventId
        WHERE n.ParticipantId = @ParticipantId
        ORDER BY n.Id DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT_BIG(*) AS TotalCount FROM Event.ParticipantNotification AS n WHERE n.ParticipantId = @ParticipantId;
    END
    ELSE IF @ActionId = 2   -- summary: the unread count and the latest five
    BEGIN
        SELECT COUNT_BIG(*) AS UnreadCount FROM Event.ParticipantNotification AS n WHERE n.ParticipantId = @ParticipantId AND n.IsRead = 0;

        SELECT TOP (5) n.Id, n.EventId, e.Name AS EventName, n.Title, n.Message, n.IsRead, n.CreatedAt
        FROM Event.ParticipantNotification AS n
        LEFT JOIN dbo.Event AS e ON e.Id = n.EventId
        WHERE n.ParticipantId = @ParticipantId
        ORDER BY n.Id DESC;
    END
    ELSE IF @ActionId = 3   -- mark read
    BEGIN
        UPDATE Event.ParticipantNotification SET IsRead = 1 WHERE Id = @NotificationId AND ParticipantId = @ParticipantId;
        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
