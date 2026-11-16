-- Event phase 9 (Surveys and Feedback), part 2: the Event side of the survey engine of script 102. The menu feature 40 Surveys with its default rights, the table
-- Event.SurveyInvitation (the share of a survey with attendees of an event, recorded Not Sent while mail is off) and the procedure Event.usp_EventSurvey_Manage
-- (the share and the participant actions, which check the participant's booking here and then run dbo.usp_Survey_Manage, so the dbo engine never reads an Event
-- table). Replaces the legacy API share-event-survey (a mail relay to any address list, defect 6) and the anonymous fetch-admin-event-survey / save-participant-survey
-- (defect 2: any ParticipantId, repeated answers, no token); decisions P9-7 to P9-9 and P9-12 of .claude/phases/Event/phase-9-surveys-and-feedback/PHASE.md.
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; for the participant actions @UserId is the participant of the participant token and
-- @BookingId one of his bookings, which must be Confirmed (Event.Booking.Status 2) and of an event that is not deleted.
-- Result codes (a Result column): > 0 a number of rows or a response id, 1 done, 0 not found (survey, event, booking), -1 already answered, -2 an attendee is not of
-- the event or the list is empty or longer than 200, -3 none of the selected attendees has an e-mail address (added while the backend was written: 0 recorded
-- and 0 not found were the same answer), -29 a required question is not answered, -30 the survey is not Published.
-- Event.usp_EventSurvey_Manage @ActionId, in ascending order with no gaps:
--   1 = share (DefaultNumber.One)        @Id survey (participants audience, Published, of the event or a default survey), @EventId, @Ids = JSON array of attendee ids
--                                        (1 to 200, each an attendee of the event), @Subject, @Message; records one Event.SurveyInvitation per attendee with an
--                                        e-mail (Status 1 Not Sent); two result sets: Result = the number recorded, or 0 / -2 / -30; then the recipients (Email, Name)
--   2 = participant surveys (Two)        two result sets: the header (EventName; no row unless @BookingId is a Confirmed booking of the participant), the surveys of
--                                        the participants audience that are Published, or answered by the participant, of the event or default ones of its parish
--                                        (at most 200; SurveyId, Title, HasImage, QuestionCount, IsAnswered, AnsweredAt)
--   3 = participant form (Three)         runs dbo.usp_Survey_Manage ActionId 9 for the event of the booking (RespondentType 1); the five result sets of that action
--   4 = participant save (Four)          runs dbo.usp_Survey_Manage ActionId 8 for the event of the booking with the participant's name and e-mail; Result = the
--                                        response id with IsUpdate, or 0 / -1 / -2 / -29 / -30
--   5 = participant image (Five)         one row: Result 1 with the FileName of the survey image, or 0 (no image, no such survey for the booking)
-- Indexes: IX_SurveyInvitation_SurveyId_EventId (the invitations of a survey); the participant actions use PK_Booking and the indexes of script 102.
-- Depends on: 078_Event_ModuleFeature.sql, 093_Event_Booking.sql, 096_Event_Attendee_Staff.sql, 101_Event_LiveStream.sql (the menu order it restates),
-- 102_dbo_Survey.sql. Safe to run more than once. Run with sqlcmd -I.
-- Plan check: the participant list is bounded (200 surveys per parish and audience, P9-13) and reads IX_Survey_ParishId_Audience; the share reads the attendees by
-- PK_Attendee; no volume check needed beyond the hand tests.

IF OBJECT_ID(N'Event.SurveyInvitation', N'U') IS NULL
BEGIN
    CREATE TABLE Event.SurveyInvitation
    (
        Id         int            IDENTITY (1, 1) NOT NULL,
        SurveyId   int            NOT NULL,
        EventId    int            NOT NULL,
        AttendeeId int            NOT NULL,
        Email      nvarchar(255)  NOT NULL,
        Subject    nvarchar(150)  NOT NULL,
        Message    nvarchar(2000) NOT NULL,
        Status     tinyint        NOT NULL CONSTRAINT DF_SurveyInvitation_Status DEFAULT (1),
        CreatedBy  int            NULL,
        CreatedAt  datetime2(3)   NOT NULL CONSTRAINT DF_SurveyInvitation_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_SurveyInvitation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SurveyInvitation_Survey FOREIGN KEY (SurveyId) REFERENCES dbo.Survey (Id),
        CONSTRAINT FK_SurveyInvitation_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_SurveyInvitation_Attendee FOREIGN KEY (AttendeeId) REFERENCES Event.Attendee (Id),
        CONSTRAINT CK_SurveyInvitation_Status CHECK (Status BETWEEN 1 AND 3)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.SurveyInvitation') AND name = N'IX_SurveyInvitation_SurveyId_EventId')
    CREATE INDEX IX_SurveyInvitation_SurveyId_EventId ON Event.SurveyInvitation (SurveyId, EventId, Id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.SurveyInvitation') AND name = N'IX_SurveyInvitation_AttendeeId')
    CREATE INDEX IX_SurveyInvitation_AttendeeId ON Event.SurveyInvitation (AttendeeId);
GO

-- The menu: Surveys after Badges in the group "During & After Event", and the order of the whole menu from there (absolute values, so a second run changes nothing).
MERGE Event.ModuleFeature AS target
USING (SELECT 40 AS Id, N'Surveys' AS Title, CAST(1 AS tinyint) AS Kind, N'/surveys' AS RoutePath, N'ClipboardList' AS Icon, 18 AS SortOrder) AS source
ON target.Id = source.Id
WHEN MATCHED THEN
    UPDATE SET Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, 1);

DECLARE @Order TABLE (Id int NOT NULL PRIMARY KEY, SortOrder int NOT NULL);
INSERT INTO @Order (Id, SortOrder) VALUES
    (40, 18), (33, 19), (11, 20), (12, 21), (13, 22), (14, 23), (15, 24), (39, 25), (34, 26), (16, 27), (17, 28), (18, 29), (19, 30), (20, 31), (21, 32), (22, 33),
    (23, 34), (24, 35), (25, 36), (35, 37), (26, 38), (36, 39), (27, 40);
UPDATE f SET SortOrder = o.SortOrder FROM Event.ModuleFeature AS f INNER JOIN @Order AS o ON o.Id = f.Id WHERE f.SortOrder <> o.SortOrder;

INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, r.Id, 40, 1
FROM dbo.Role AS r
WHERE r.Id IN (1, 6, 7, 11, 12)
  AND NOT EXISTS (SELECT 1 FROM Event.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = r.Id AND mr.FeatureId = 40);
GO

CREATE OR ALTER PROCEDURE Event.usp_EventSurvey_Manage
    @ActionId  int,
    @ParishId  int            = NULL,
    @UserId    int            = NULL,
    @Id        int            = NULL,
    @EventId   int            = NULL,
    @BookingId int            = NULL,
    @Ids       nvarchar(max)  = NULL,
    @Subject   nvarchar(150)  = NULL,
    @Message   nvarchar(2000) = NULL,
    @Answers   nvarchar(max)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @Count int, @Name nvarchar(150), @Email nvarchar(255);
    DECLARE @Attendees TABLE (AttendeeId int NOT NULL PRIMARY KEY);
    DECLARE @Recorded TABLE (Email nvarchar(255) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(150) COLLATE DATABASE_DEFAULT NULL);

    -- The participant actions: the event and the parish of a Confirmed booking of the participant of the token (nothing found leaves both NULL).
    IF @ActionId IN (2, 3, 4, 5)
    BEGIN
        SELECT @EventId = b.EventId, @ParishId = e.ParishId
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId AND e.IsDeleted = 0
        WHERE b.Id = @BookingId AND b.ParticipantId = @UserId AND b.Status = 2;

        IF @EventId IS NULL
            SET @ParishId = NULL;
    END

    IF @ActionId = 1        -- share with attendees of the event (recorded Not Sent while mail is off)
    BEGIN
        SET @Subject = LTRIM(RTRIM(@Subject));
        SET @Message = LTRIM(RTRIM(@Message));

        INSERT INTO @Attendees (AttendeeId)
        SELECT DISTINCT CAST(j.value AS int) FROM OPENJSON(@Ids) AS j;

        BEGIN TRANSACTION;
        BEGIN TRY
            SELECT @Found = 1
            FROM dbo.Survey AS s WITH (UPDLOCK)
            INNER JOIN dbo.Event AS e ON e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0
            WHERE s.Id = @Id AND s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.Audience = 1 AND (s.EventId IS NULL OR s.EventId = @EventId);
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.Survey WHERE Id = @Id AND Status = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -30 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            SET @Count = (SELECT COUNT(1) FROM @Attendees);
            IF @Count NOT BETWEEN 1 AND 200
               OR EXISTS (SELECT 1 FROM @Attendees AS t WHERE NOT EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.Id = t.AttendeeId AND a.EventId = @EventId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.Attendee AS a INNER JOIN @Attendees AS t ON t.AttendeeId = a.Id WHERE NULLIF(LTRIM(RTRIM(a.Email)), N'') IS NOT NULL)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            INSERT INTO Event.SurveyInvitation (SurveyId, EventId, AttendeeId, Email, Subject, Message, Status, CreatedBy)
            OUTPUT inserted.Email, NULL INTO @Recorded (Email, Name)
            SELECT @Id, @EventId, a.Id, a.Email, @Subject, @Message, 1, @UserId
            FROM Event.Attendee AS a
            INNER JOIN @Attendees AS t ON t.AttendeeId = a.Id
            WHERE NULLIF(LTRIM(RTRIM(a.Email)), N'') IS NOT NULL;

            UPDATE r SET Name = LTRIM(RTRIM(CONCAT(a.FirstName, N' ', a.LastName)))
            FROM @Recorded AS r
            INNER JOIN Event.Attendee AS a ON a.Email = r.Email AND a.EventId = @EventId
            INNER JOIN @Attendees AS t ON t.AttendeeId = a.Id;

            COMMIT TRANSACTION;
            SELECT COUNT(1) AS Result FROM @Recorded;
            SELECT Email, Name FROM @Recorded ORDER BY Email;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- the surveys of a Confirmed booking
    BEGIN
        SELECT e.Name AS EventName FROM dbo.Event AS e WHERE e.Id = @EventId AND @ParishId IS NOT NULL;

        SELECT TOP (200) s.Id AS SurveyId, s.Title, CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               (SELECT COUNT(1) FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = s.Id) AS QuestionCount,
               CAST(CASE WHEN r.Id IS NULL THEN 0 ELSE 1 END AS bit) AS IsAnswered, r.SubmittedAt AS AnsweredAt
        FROM dbo.Survey AS s
        LEFT JOIN dbo.SurveyResponse AS r ON r.SurveyId = s.Id AND r.EventId = @EventId AND r.RespondentType = 1 AND r.RespondentId = @UserId
        WHERE s.ParishId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL) AND (s.Status = 2 OR r.Id IS NOT NULL)
        ORDER BY CASE WHEN s.EventId IS NULL THEN 1 ELSE 0 END, s.CreatedAt DESC, s.Id DESC;
    END
    ELSE IF @ActionId = 3   -- the participant form (read only once answered)
    BEGIN
        EXEC dbo.usp_Survey_Manage @ActionId = 9, @ParishId = @ParishId, @Id = @Id, @EventId = @EventId, @Audience = 1, @RespondentType = 1, @RespondentId = @UserId;
    END
    ELSE IF @ActionId = 4   -- the participant's answers (once per survey and event)
    BEGIN
        IF @ParishId IS NULL OR @Id IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(0 AS bit) AS IsUpdate;
            RETURN;
        END

        SELECT @Name = LTRIM(RTRIM(CONCAT(p.FirstName, N' ', p.LastName))), @Email = p.Email FROM Event.Participant AS p WHERE p.Id = @UserId;

        EXEC dbo.usp_Survey_Manage @ActionId = 8, @ParishId = @ParishId, @Id = @Id, @EventId = @EventId, @Audience = 1, @RespondentType = 1, @RespondentId = @UserId,
             @RespondentName = @Name, @RespondentEmail = @Email, @Answers = @Answers;
    END
    ELSE IF @ActionId = 5   -- the image of a survey of the booking
    BEGIN
        SELECT CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS int) AS Result, s.ImageFile AS FileName
        FROM dbo.Survey AS s
        WHERE s.Id = @Id AND s.ParishId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL)
        UNION ALL
        SELECT 0, NULL
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Survey AS s
                          WHERE s.Id = @Id AND s.ParishId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL));
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
