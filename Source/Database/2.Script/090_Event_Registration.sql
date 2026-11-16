-- Event phase 4 (Ticketing and Registration Setup), part 3: the registration settings and the registration form (custom questions) of an event. Tables
-- Event.RegistrationSetting, Event.RegistrationForm and Event.RegistrationQuestion, procedures Event.usp_RegistrationSetting_Manage and
-- Event.usp_RegistrationForm_Manage. Replaces the legacy procedures [EMS].[SaveRegistrationSettings] (1 get, 2 save), [EMS].[SaveCustomQuestions] and
-- [EMS].[GetCustomQuestions] (1 get, 2 delete), whose bodies are not available: the rules are re-specified from the callers (EMS_SettingsController,
-- EMS_RegistrationController, registration.js, RegistrationSettings.cshtml, CreateRegistrationForm.cshtml) and recorded as decisions of
-- .claude/phases/Event/phase-4-ticketing-and-registration-setup/PHASE.md (P4-13 to P4-17).
-- Registration settings (one row per event, none = registration off): enabled, the registration period (StartDate, EndDate: dates of the event's time zone, the end
-- no later than the event's end date; both NULL when registration is off, as the legacy cleared them) and the most registrations (0 = no limit, at most 99,999).
-- Registration form: a title (100) and a description (150) and at most 30 questions (the validator), each a field name (100, unique in the form), an input type
-- (1 text, 2 radio button, 3 dropdown, 4 date), the input values of a radio button or dropdown (a comma separated list, NULL otherwise), required or not, and the
-- order of the form. The form is saved whole (the questions not sent are removed); one question can also be deleted. No answer exists before phase 5, so a question
-- is deleted for good (phase 5 adds the rule that a question with answers is kept).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (one result set, one row: Result): 1 done, 0 the event (or the question) is not found in the parish, -2 a question sent with an id is not a question
-- of the event, -5 the registration period ends after the event's end date, -6 the event is Completed, -9 the Registration Form module of the event is switched off
-- (the form only; the registration settings have no module switch, as the legacy menu).
-- Every write first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9, the form only).
-- Event.usp_RegistrationSetting_Manage @ActionId, in ascending order with no gaps:
--   1 = get (DefaultNumber.One)             one row: EventName, IsCompleted, EventStartDate, EventEndDate (yyyy-MM-dd, the event's time zone), IsRegistrationEnabled,
--                                           StartDate, EndDate, MaxRegistrations (the defaults when there is no row); no row when the event is not of the parish
--   2 = save (Two)                          insert or update the row; Result 1, or 0 / -5 / -6
-- Event.usp_RegistrationForm_Manage @ActionId, in ascending order with no gaps:
--   1 = get (DefaultNumber.One)             two result sets: the header (EventName, IsCompleted, IsModuleEnabled, Title, Description; no row when the event is not of the
--                                           parish), then the questions in their order (Id, Label, InputType, Options, IsRequired, SortOrder)
--   2 = save (Two)                          the title, the description and the questions (@Questions: a JSON array of Id, Label, InputType, Options, IsRequired in the
--                                           order of the form; Id 0 = a new question); Result 1, or 0 / -2 / -6 / -9
--   3 = delete a question (Three)           Result 1, or 0 / -6 / -9
-- Indexes: PK_RegistrationSetting (EventId), PK_RegistrationForm (EventId), IX_RegistrationQuestion_EventId_SortOrder (EventId, SortOrder, Id) covering the form.
-- The form holds at most 30 questions, so every read is bounded.
-- Writes: SET XACT_ABORT ON, one transaction. Depends on: 082_dbo_Event.sql, 083_Event_Event.sql. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-13, scratch database CcEventScratch): every read is bounded (one settings row by its primary key; one form row by its primary key and at most
-- 30 questions by a seek of IX_RegistrationQuestion_EventId_SortOrder in order), so no list needs paging; the hand tests read the same seeks.

IF OBJECT_ID(N'Event.RegistrationSetting', N'U') IS NULL
BEGIN
    CREATE TABLE Event.RegistrationSetting
    (
        EventId               int          NOT NULL,
        IsRegistrationEnabled bit          NOT NULL CONSTRAINT DF_RegistrationSetting_IsRegistrationEnabled DEFAULT (0),
        StartDate             date         NULL,
        EndDate               date         NULL,
        MaxRegistrations      int          NOT NULL CONSTRAINT DF_RegistrationSetting_MaxRegistrations DEFAULT (0),
        CreatedBy             int          NULL,
        CreatedAt             datetime2(3) NOT NULL CONSTRAINT DF_RegistrationSetting_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy             int          NULL,
        UpdatedAt             datetime2(3) NULL,
        CONSTRAINT PK_RegistrationSetting PRIMARY KEY CLUSTERED (EventId),
        CONSTRAINT FK_RegistrationSetting_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_RegistrationSetting_Period CHECK ((IsRegistrationEnabled = 0 AND StartDate IS NULL AND EndDate IS NULL)
                                                       OR (IsRegistrationEnabled = 1 AND StartDate IS NOT NULL AND EndDate >= StartDate)),
        CONSTRAINT CK_RegistrationSetting_MaxRegistrations CHECK (MaxRegistrations BETWEEN 0 AND 99999)
    );
END
GO

IF OBJECT_ID(N'Event.RegistrationForm', N'U') IS NULL
BEGIN
    CREATE TABLE Event.RegistrationForm
    (
        EventId     int           NOT NULL,
        Title       nvarchar(100) NULL,
        Description nvarchar(150) NULL,
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_RegistrationForm_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_RegistrationForm PRIMARY KEY CLUSTERED (EventId),
        CONSTRAINT FK_RegistrationForm_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id)
    );
END
GO

IF OBJECT_ID(N'Event.RegistrationQuestion', N'U') IS NULL
BEGIN
    CREATE TABLE Event.RegistrationQuestion
    (
        Id         int            IDENTITY (1, 1) NOT NULL,
        EventId    int            NOT NULL,
        Label      nvarchar(100)  NOT NULL,
        InputType  tinyint        NOT NULL,
        Options    nvarchar(1000) NULL,
        IsRequired bit            NOT NULL,
        SortOrder  smallint       NOT NULL,
        CreatedBy  int            NULL,
        CreatedAt  datetime2(3)   NOT NULL CONSTRAINT DF_RegistrationQuestion_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy  int            NULL,
        UpdatedAt  datetime2(3)   NULL,
        CONSTRAINT PK_RegistrationQuestion PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_RegistrationQuestion_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_RegistrationQuestion_InputType CHECK ((InputType IN (1, 4) AND Options IS NULL) OR (InputType IN (2, 3) AND Options IS NOT NULL))
    );
    CREATE INDEX IX_RegistrationQuestion_EventId_SortOrder ON Event.RegistrationQuestion (EventId, SortOrder, Id) INCLUDE (Label, InputType, Options, IsRequired);
END
GO

CREATE OR ALTER PROCEDURE Event.usp_RegistrationSetting_Manage
    @ActionId              int,
    @ParishId              int  = NULL,
    @UserId                int  = NULL,
    @EventId               int  = NULL,
    @IsRegistrationEnabled bit  = NULL,
    @StartDate             date = NULL,
    @EndDate               date = NULL,
    @MaxRegistrations      int  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @EventEndDate date;

    IF @ActionId = 1        -- get
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventStartDate,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventEndDate,
               CAST(ISNULL(r.IsRegistrationEnabled, 0) AS bit) AS IsRegistrationEnabled, CONVERT(char(10), r.StartDate, 23) AS StartDate,
               CONVERT(char(10), r.EndDate, 23) AS EndDate, ISNULL(r.MaxRegistrations, 0) AS MaxRegistrations
        FROM dbo.Event AS e
        LEFT JOIN Event.RegistrationSetting AS r ON r.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE IF @ActionId = 2   -- save: insert or update the one row of the event
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1, @EventEndDate = CAST(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date)
            FROM dbo.Event AS e WITH (UPDLOCK)
            WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF Event.fn_EventIsCompleted(@EventId) = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            -- Registration off clears the period (the legacy page did the same); on, the period ends no later than the event's end date.
            SET @StartDate = CASE WHEN @IsRegistrationEnabled = 1 THEN @StartDate END;
            SET @EndDate = CASE WHEN @IsRegistrationEnabled = 1 THEN @EndDate END;
            IF @IsRegistrationEnabled = 1 AND @EndDate > @EventEndDate
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.RegistrationSetting WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId)
                UPDATE Event.RegistrationSetting
                SET IsRegistrationEnabled = @IsRegistrationEnabled, StartDate = @StartDate, EndDate = @EndDate, MaxRegistrations = @MaxRegistrations,
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE EventId = @EventId;
            ELSE
                INSERT INTO Event.RegistrationSetting (EventId, IsRegistrationEnabled, StartDate, EndDate, MaxRegistrations, CreatedBy)
                VALUES (@EventId, @IsRegistrationEnabled, @StartDate, @EndDate, @MaxRegistrations, @UserId);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_RegistrationForm_Manage
    @ActionId    int,
    @ParishId    int            = NULL,
    @UserId      int            = NULL,
    @EventId     int            = NULL,
    @Id          int            = NULL,
    @Title       nvarchar(100)  = NULL,
    @Description nvarchar(150)  = NULL,
    @Questions   nvarchar(max)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @Rows int;
    DECLARE @Form TABLE (Id int NOT NULL, Label nvarchar(100) NOT NULL, InputType tinyint NOT NULL, Options nvarchar(1000) NULL, IsRequired bit NOT NULL, SortOrder smallint NOT NULL);

    SET @Title = NULLIF(LTRIM(RTRIM(@Title)), N'');
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');

    -- The write guard of ActionIds 2 and 3: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    IF @ActionId IN (2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND RegistrationFormEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- get: the header, then the questions in their order (two result sets)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.RegistrationFormEnabled, 1) AS bit) AS IsModuleEnabled, f.Title, f.Description
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        LEFT JOIN Event.RegistrationForm AS f ON f.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        SELECT q.Id, q.Label, CAST(q.InputType AS int) AS InputType, q.Options, q.IsRequired, CAST(q.SortOrder AS int) AS SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0)
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE IF @ActionId = 2   -- save the whole form: the header, the questions sent (in their order), the questions not sent removed
    BEGIN
        BEGIN TRY
            -- The questions of the JSON array; the position in the array is the order of the form. Only the fields of the input type are kept.
            INSERT INTO @Form (Id, Label, InputType, Options, IsRequired, SortOrder)
            SELECT ISNULL(q.Id, 0), LTRIM(RTRIM(q.Label)), q.InputType, CASE WHEN q.InputType IN (2, 3) THEN LTRIM(RTRIM(q.Options)) END, ISNULL(q.IsRequired, 0),
                   CAST(j.[key] AS smallint) + 1
            FROM OPENJSON(ISNULL(@Questions, N'[]')) AS j
            CROSS APPLY OPENJSON(j.value) WITH (Id int '$.Id', Label nvarchar(100) '$.Label', InputType tinyint '$.InputType', Options nvarchar(1000) '$.Options',
                                                IsRequired bit '$.IsRequired') AS q;

            IF EXISTS (SELECT 1 FROM @Form AS f WHERE f.Id > 0 AND NOT EXISTS (SELECT 1 FROM Event.RegistrationQuestion AS q WHERE q.Id = f.Id AND q.EventId = @EventId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.RegistrationForm WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId)
                UPDATE Event.RegistrationForm SET Title = @Title, Description = @Description, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE EventId = @EventId;
            ELSE
                INSERT INTO Event.RegistrationForm (EventId, Title, Description, CreatedBy) VALUES (@EventId, @Title, @Description, @UserId);

            DELETE q
            FROM Event.RegistrationQuestion AS q
            WHERE q.EventId = @EventId AND NOT EXISTS (SELECT 1 FROM @Form AS f WHERE f.Id = q.Id);

            UPDATE q
            SET Label = f.Label, InputType = f.InputType, Options = f.Options, IsRequired = f.IsRequired, SortOrder = f.SortOrder, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Event.RegistrationQuestion AS q
            INNER JOIN @Form AS f ON f.Id = q.Id
            WHERE q.EventId = @EventId;

            INSERT INTO Event.RegistrationQuestion (EventId, Label, InputType, Options, IsRequired, SortOrder, CreatedBy)
            SELECT @EventId, f.Label, f.InputType, f.Options, f.IsRequired, f.SortOrder, @UserId
            FROM @Form AS f
            WHERE f.Id = 0
            ORDER BY f.SortOrder;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete one question
    BEGIN
        BEGIN TRY
            DELETE FROM Event.RegistrationQuestion WHERE Id = @Id AND EventId = @EventId;
            SET @Rows = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Rows = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
