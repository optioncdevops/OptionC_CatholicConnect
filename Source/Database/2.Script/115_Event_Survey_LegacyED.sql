-- Event phase 9 (Surveys and Feedback), part 2, on the legacy Event/Donor database optionccom_ed (owner decision 2026-11-16): the Event side of the survey engine of script
-- 114. Run ONLY against optionccom_ed, after 104 to 114 (dbo.Event, Event.Booking, Event.Attendee, Event.Participant of 107, 111 and 112, and dbo.Survey of 114). The text of
-- 103_Event_Survey.sql (the table Event.SurveyInvitation and the procedure Event.usp_EventSurvey_Manage), with only these changes (the procedure name, its parameters,
-- ActionIds and result columns are those of 103, which the Event API (EventSurveyRepository, ParticipantSurveyRepository) already calls, so the C# is unchanged):
--   * the tenant column of dbo.Event is OrgId (script 107) and of dbo.Survey is OrgId (script 114): every "event / survey of the parish" check reads OrgId; the procedure keeps
--     its parameter @ParishId, which carries the organisation id (the participant actions take it from the event of the Confirmed booking: e.OrgId), so the API is unchanged;
--   * the menu and rights block of 103 (the MERGE of Event.ModuleFeature 40 Surveys, the order of the menu and the default Event.ModuleRight rows) is left out: script 106
--     already wrote the final menu on optionccom_ed (40 Surveys at /surveys, 27 Event Evaluations at /event-evaluations), script 109 placed the pages, and every active page
--     is Read/Write for the organiser (104, Event.usp_ModuleRight_GetAccess); there is no Event.ModuleRight table;
--   * nothing here reads a user table: the participant name and e-mail come from Event.Participant (script 111), the share recipients from Event.Attendee (script 111).
--   Nothing else differs from 103. The "default surveys" are the default surveys of the organisation (see script 114).
-- Legacy objects that overlap: see the header of script 114 (Event.FeedBackQuestion, Event.FeedBackAnswer, EMS.* and the legacy Survey / Donor / Volunteer objects). They are
-- not touched, copied or altered (owner decision EV13); no Event.SurveyInvitation table and no Event.usp_EventSurvey_Manage procedure existed on optionccom_ed.
-- ---- the design of 103 (text unchanged except for the changes above) ----
-- The share records one Event.SurveyInvitation per attendee with an e-mail, Status 1 Not Sent while mail is off (decision P9-7: replaces the legacy share-event-survey mail relay
-- to any address list). The participant actions check the participant's booking here and then run dbo.usp_Survey_Manage, so the dbo engine never reads an Event table.
-- The organisation and the user are ALWAYS @ParishId / @UserId from the token; for the participant actions @UserId is the participant of the participant token and @BookingId
-- one of his bookings, which must be Confirmed (Event.Booking.Status 2) and of an event that is not deleted (decisions P9-8, P9-9, P9-12).
-- Result codes (a Result column): > 0 a number of rows or a response id, 1 done, 0 not found (survey, event, booking), -1 already answered, -2 an attendee is not of the
-- event or the list is empty or longer than 200, -3 none of the selected attendees has an e-mail address, -29 a required question is not answered, -30 the survey is not
-- Published.
-- Event.usp_EventSurvey_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository):
--   1 = share (One)                 @Id survey (participants audience, Published, of the event or a default survey of the organisation), @EventId, @Ids = JSON array of attendee ids
--                                   (1 to 200, each an attendee of the event), @Subject, @Message; records one Event.SurveyInvitation per attendee with an e-mail (Status 1 Not
--                                   Sent); two result sets: Result = the number recorded, or 0 / -2 / -3 / -30; then the recipients (Email, Name)
--   2 = participant surveys (Two)   two result sets: the header (EventName; no row unless @BookingId is a Confirmed booking of the participant), the surveys of the participants
--                                   audience that are Published, or answered by the participant, of the event or default ones of its organisation (at most 200; SurveyId, Title,
--                                   HasImage, QuestionCount, IsAnswered, AnsweredAt)
--   3 = participant form (Three)    runs dbo.usp_Survey_Manage ActionId 9 for the event of the booking (RespondentType 1); the five result sets of that action
--   4 = participant save (Four)     runs dbo.usp_Survey_Manage ActionId 8 for the event of the booking with the participant's name and e-mail; Result = the response id with
--                                   IsUpdate, or 0 / -1 / -2 / -29 / -30
--   5 = participant image (Five)    one row: Result 1 with the FileName of the survey image, or 0 (no image, no such survey for the booking)
-- Indexes: IX_SurveyInvitation_SurveyId_EventId (the invitations of a survey), IX_SurveyInvitation_AttendeeId; the participant actions use PK_Booking and the indexes of script 114.
-- Never run 103 on optionccom_ed, and never run this script on a database built from 001 to 103. Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.
-- Dry run (2026-11-16, throw-away LocalDB database CcEdMock9 with the stubs listed in script 114): 114 and 115 applied twice (exit 0 both times); every ActionId 1 to 5 of
-- Event.usp_EventSurvey_Manage hand-tested for its success and each result code: share 2 recorded of 3 selected (one attendee without e-mail), -3 only that attendee, -2 an
-- attendee of another event and an empty list, -30 a Closed survey, 0 a survey or an event of another organisation; participant surveys / form / save / image for a Confirmed
-- booking, an empty header for a Pending booking and for a booking of another participant, save -29, -2, 1, -1 (answered twice), 0 (Pending booking), -30 (Closed survey);
-- the answered survey stays readable (SubmittedAt and the answers); an unknown ActionId throws 50001.
-- Plan check: the participant list is bounded (the organisation is capped at 200 live surveys per audience, P9-13, and the action returns at most 200 rows), the share reads
-- the attendees by PK_Attendee and is capped at 200 attendees, and the form and the save run dbo.usp_Survey_Manage ActionIds 9 and 8 (one survey, one response): no volume
-- check beyond the hand tests, as for script 103.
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
        SELECT @EventId = b.EventId, @ParishId = e.OrgId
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
            INNER JOIN dbo.Event AS e ON e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0
            WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0 AND s.Audience = 1 AND (s.EventId IS NULL OR s.EventId = @EventId);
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
        WHERE s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL) AND (s.Status = 2 OR r.Id IS NOT NULL)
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
        WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL)
        UNION ALL
        SELECT 0, NULL
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Survey AS s
                          WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL));
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO