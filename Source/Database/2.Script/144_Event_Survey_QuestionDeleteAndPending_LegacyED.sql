-- Event parity re-check 2026-11-19, owner-approved safe fixes for the survey pages (legacy EMS_PostEvalution): (a) delete ONE question of a survey and (b) the list of the attendees who were
-- sent a survey and have not answered it (legacy GetSurveySharedDonors next to GetSurveyAnsweredDonors). Run ONLY against optionccom_ed, after 115. It creates no table and no index.
-- dbo.usp_Survey_Manage is NOT changed: the Donor service shares it, so both new actions live in the Event-only procedure Event.usp_EventSurvey_Manage, re-created here from the text of 115
-- with new optional parameters (@QuestionId, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending: the old callers pass none of them and are not affected) and two new ActionIds, 6 and 7
-- (ActionIds 1 to 5 are unchanged: share, participant surveys, form, save, image). Result codes of the new actions follow the engine of 114 (Result column):
--   6 = pending (Six)       staff: the attendees who received an invitation of survey @Id (audience Participants, of the organisation @ParishId, optionally only the event @EventId) and whose
--                           participant has no response to it for that event (an attendee added by staff has no participant, so he stays on the list). One row per attendee and event (the latest
--                           invitation). @Search matches the start of the first name, last name or e-mail; @SortBy 'name', 'email' or 'invitedAt' (with @SortDescending choosing the direction); without a known @SortBy the
--                           newest invitation comes first; the tie-break is the attendee id. Two result sets: the page
--                           (AttendeeId, Name, Email, EventName, InvitedAt), then TotalCount. A survey that is not of the organisation gives an empty page and a count of 0.
--   7 = delete question (Seven)  staff: removes the question @QuestionId (with its options) of survey @Id of the organisation: Result 1 done, 0 not found (survey, question or other organisation),
--                           -28 the survey already has responses (its structure is locked, as the update of 114), -2 the survey would be left without a question (the minimum is one). The remaining
--                           questions are renumbered without a gap in their order; the survey UpdatedBy / UpdatedAt are set.
-- The invitations of one survey are few (a share is capped at 200 attendees), so ActionId 6 filters first and pages the filtered table variable; it reads Event.SurveyInvitation by
-- IX_SurveyInvitation_SurveyId_EventId and probes dbo.SurveyResponse by UX_SurveyResponse_Survey_Event_Respondent. Plan: not checked on realistic volume (rule 0.28.8).
-- Safe to run more than once (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_ed.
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
    @Answers   nvarchar(max)  = NULL,
    @QuestionId int           = NULL,
    @PageNumber int           = 1,
    @PageSize  int            = 10,
    @Search    nvarchar(100)  = NULL,
    @SortBy    nvarchar(50)   = NULL,
    @SortDescending bit       = 0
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
    ELSE IF @ActionId = 6   -- the invited attendees who have not answered (staff): one page, then the total count
    BEGIN
        SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

        SELECT @Found = 1 FROM dbo.Survey AS s WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0;

        -- One row per invited attendee and event (the latest invitation); an attendee whose participant already answered this survey for the event is left out. An attendee added by
        -- staff has no participant, so he cannot answer in the portal and stays on the list. The invitations of one survey are few (200 attendees per share), so the page is cut after the filter.
        DECLARE @Pending TABLE (AttendeeId int NOT NULL PRIMARY KEY, Name nvarchar(101) COLLATE DATABASE_DEFAULT NOT NULL, Email nvarchar(255) COLLATE DATABASE_DEFAULT NULL,
                                EventName nvarchar(400) COLLATE DATABASE_DEFAULT NOT NULL, InvitedAt datetime2(3) NOT NULL);

        INSERT INTO @Pending (AttendeeId, Name, Email, EventName, InvitedAt)
        SELECT a.Id, LTRIM(RTRIM(CONCAT(a.FirstName, N' ', a.LastName))), a.Email, e.Name, inv.InvitedAt
        FROM (SELECT si.AttendeeId, si.EventId, MAX(si.CreatedAt) AS InvitedAt
              FROM Event.SurveyInvitation AS si
              WHERE si.SurveyId = @Id AND @Found = 1 AND (@EventId IS NULL OR si.EventId = @EventId)
              GROUP BY si.AttendeeId, si.EventId) AS inv
        INNER JOIN Event.Attendee AS a ON a.Id = inv.AttendeeId
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN dbo.Event AS e ON e.Id = inv.EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0
        WHERE NOT EXISTS (SELECT 1 FROM dbo.SurveyResponse AS r
                          WHERE r.SurveyId = @Id AND r.EventId = inv.EventId AND r.RespondentType = 1 AND r.RespondentId = b.ParticipantId)
          AND (@Search IS NULL OR a.FirstName LIKE @Search + N'%' OR a.LastName LIKE @Search + N'%' OR a.Email LIKE @Search + N'%');

        SELECT p.AttendeeId, p.Name, p.Email, p.EventName, p.InvitedAt
        FROM @Pending AS p
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN p.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.Name END DESC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN p.Email END ASC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN p.Email END DESC,
                 CASE WHEN @SortBy = N'invitedAt' AND @SortDescending = 0 THEN p.InvitedAt END ASC,
                 CASE WHEN @SortBy = N'invitedAt' AND @SortDescending = 1 THEN p.InvitedAt END DESC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'name', N'email', N'invitedAt') THEN p.InvitedAt END DESC,
                 p.AttendeeId DESC
        OFFSET (CAST(@PageNumber AS bigint) - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Pending;
    END
    ELSE IF @ActionId = 7   -- delete one question (staff) of a survey that has no responses and keeps at least one question
    BEGIN
        BEGIN TRANSACTION;
        BEGIN TRY
            SELECT @Found = 1
            FROM dbo.Survey AS s WITH (UPDLOCK)
            INNER JOIN dbo.SurveyQuestion AS q ON q.Id = @QuestionId AND q.SurveyId = s.Id
            WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0;
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.SurveyResponse WHERE SurveyId = @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -28 AS Result;
                RETURN;
            END

            IF (SELECT COUNT(1) FROM dbo.SurveyQuestion WHERE SurveyId = @Id) <= 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            DELETE FROM dbo.SurveyOption WHERE QuestionId = @QuestionId;
            DELETE FROM dbo.SurveyQuestion WHERE Id = @QuestionId AND SurveyId = @Id;

            -- the remaining questions keep their order, renumbered without a gap
            UPDATE q SET SortOrder = n.RowNo
            FROM dbo.SurveyQuestion AS q
            INNER JOIN (SELECT Id, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) AS RowNo FROM dbo.SurveyQuestion WHERE SurveyId = @Id) AS n ON n.Id = q.Id
            WHERE q.SurveyId = @Id AND q.SortOrder <> n.RowNo;

            UPDATE dbo.Survey SET UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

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