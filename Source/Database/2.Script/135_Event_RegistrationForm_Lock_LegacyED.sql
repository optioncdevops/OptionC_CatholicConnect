-- Event Registration Form: the questions are locked once the event has attendees (parity review of 2026-11-18 against the legacy EMS page CreateRegistrationForm.cshtml / registration.js,
-- which switched every question control off when any registration existed). ONLY FOR THE LEGACY EVENT/DONOR DATABASE optionccom_ed (same as 110); the optionccom_parish twin waits for the owner.
-- Until now a question that had answers could not be deleted either: the foreign key of Event.AttendeeAnswer raised an error (a 500). Now the refusal is a clean code.
-- Event.usp_RegistrationForm_Manage is re-created from the text of 110 with three additions; the ActionIds do not change:
--   1 = get: the header gains HasRegistrations (1 when the event has an attendee; a seek of IX_Attendee_EventId).
--   2 = save the whole form: when the event has attendees and the questions sent differ in any way from the stored ones (a question added, removed, renamed, retyped, re-optioned,
--       made required or optional, or moved), Result -15 and nothing is written; the form title and description may still change when the questions are the same.
--   3 = delete one question: Result -15 when the event has attendees.
-- Result -15 = the questions are locked because registrations exist. Safe to run more than once. Run with sqlcmd -I.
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

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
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

        IF @ActionId = 3 AND EXISTS (SELECT 1 FROM Event.Attendee WHERE EventId = @EventId)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -15 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- get: the header, then the questions in their order (two result sets)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.RegistrationFormEnabled, 1) AS bit) AS IsModuleEnabled, f.Title, f.Description,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.EventId = e.Id) THEN 1 ELSE 0 END AS bit) AS HasRegistrations
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        LEFT JOIN Event.RegistrationForm AS f ON f.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT q.Id, q.Label, CAST(q.InputType AS int) AS InputType, q.Options, q.IsRequired, CAST(q.SortOrder AS int) AS SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0)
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

            IF EXISTS (SELECT 1 FROM Event.Attendee WHERE EventId = @EventId)
               AND (EXISTS (SELECT f.Id, f.Label, f.InputType, f.Options, f.IsRequired, f.SortOrder FROM @Form AS f
                            EXCEPT
                            SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder FROM Event.RegistrationQuestion AS q WHERE q.EventId = @EventId)
                    OR EXISTS (SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder FROM Event.RegistrationQuestion AS q WHERE q.EventId = @EventId
                               EXCEPT
                               SELECT f.Id, f.Label, f.InputType, f.Options, f.IsRequired, f.SortOrder FROM @Form AS f))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -15 AS Result;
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
