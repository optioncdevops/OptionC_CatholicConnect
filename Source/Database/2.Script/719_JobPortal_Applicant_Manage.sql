-- 719_JobPortal_Applicant_Manage.sql
-- Job Portal, phase JP5 hiring (2026-12-07, .claude/phases/JobPortal/phase-5-hiring/PHASE.md D5-1, D5-3 to D5-7, D5-13 to D5-15): the poster's side of the
-- applications of a job.
--
-- JobPortal.usp_Applicant_Manage, @ActionId in ascending order with no gap. Every action is scoped as usp_Job_Manage scopes a job (D5-1): the posting unit is
-- re-read with fn_PosterUnit(@AccountId) (@AccountId = UserContextData.UserId, never the request) and an application is reached only through a JobPortal.Job
-- with OwnerKind / OwnerId of that unit and IsDeleted = 0, whatever the job's state or apply method. Anything else is "not found".
--   1 (DefaultNumber.One)   add a standalone note (D5-7): @Id the application, @Note 1 to @NoteMaxLength characters after trimming tab, LF, CR and space, no
--                           control character other than tab, LF and CR (compared under Latin1_General_BIN2, as 717); at most @NotesMax notes per application,
--                           counted under the Application row lock. Result = the new note id, or -1, -2, -3, -11. A withdrawn application still takes notes
--                           (the unit's own record, D5-15).
--   2 (DefaultNumber.Two)   change the status (D5-5, D5-6): @Id, @ExpectedStatus (the status the poster saw), @Status the new one (2 to 4), @Note optional (the
--                           note rules of 1). Under the Application row lock (UPDLOCK, HOLDLOCK; the seeker's withdraw takes the same lock): -1 not of the unit,
--                           -4 the status is no longer @ExpectedStatus, -6 Withdrawn, -5 not an allowed change (1 -> 2 or 4; 2 -> 3 or 4; 3 or 4 -> 2), -11
--                           200 notes reached (only with a note). Writes Application.Status / StatusChangedAt, one ApplicationHistory row (ChangedBy = the
--                           poster), the note tied to it, cancels the Proposed and future Accepted interviews when the new status is Selected or Not Selected
--                           (status 4, CancelledBy the poster, no own notice) and the seeker's kind-3 notice, in one transaction. Result 1.
--   3 (DefaultNumber.Three) the counts of a job (@JobId): the job (JobId, JobTitle, State 1 Draft 2 Scheduled 3 Open 4 Closed as usp_Job_Manage, Openings), then
--                           one row per status 1 to 5 with its count (two result sets; no job row = not found). Not a delete: a recorded deviation.
--   4 (DefaultNumber.Four)  one applicant (@Id; D5-4, D5-15): sets FirstViewedAt by UPDATE ... WHERE FirstViewedAt IS NULL (race-free; not for a withdrawn one),
--                           then seven result sets: the application (with the snapshot, the cover letter and IsUnderAge read live from Account.IsAdult; the
--                           snapshot and the cover letter NULL when Withdrawn, with WithdrawnAt), the résumé file, the answers, the chosen options with their
--                           screen-out marks, the history with the author and the note of each change, the notes (newest first), the interviews (oldest
--                           first). The résumé, answers and options are empty for a withdrawn application. No first row = not found.
--   5 (DefaultNumber.Five)  the applicants of a job (D5-3): first Result (1, -1 the job is not of the unit, -2 not a Poster), then one page and the total count.
--                           @Status NULL = the active ones 1 to 4, else that status; @NotQualified NULL / 1 / 0; @NotViewed 1 = only not yet opened; @Search a
--                           contained match on ApplicantName (wildcards escaped); @SortBy '1' applied newest (default), '2' applied oldest, '3' name A to Z,
--                           '4' status then newest; tie-breaker Id descending. Each sort is its own statement with a fixed ORDER BY, so the page is read in
--                           index order from IX_Application_JobId_AppliedAt or IX_Application_JobId_ApplicantName; the unread messages and the next interview
--                           are read for the page rows only. A withdrawn row shows the name, applied and withdrawn times only (D5-15).
--   6 (DefaultNumber.Six)   the stored file of an applicant (D5-13): @Id the application, @FileId the ApplicationFile row of that application; not for a Withdrawn
--                           application; sets FirstViewedAt as 4. One row (FileId, FileName, DisplayName, FileType, Kind) or none (= "File not found.").
--   any other value: THROW 50001.
-- Result codes (Infrastructure enum HiringStatus, shared by 719 to 722): -1 not found, -2 not a current Poster, -3 a value breaks a rule, -4 the application
-- changed, -5 status change not allowed, -6 withdrawn, -11 a limit reached, 1 done (an insert returns the new id). A refusal inside a transaction COMMITs its own
-- empty transaction (the JP4 rule, safe under INSERT ... EXEC).
-- Limits passed by the API (HiringLimits, the JP0b pattern): @NoteMaxLength 1,000, @NotesMax 200.
-- Indexes relied on: IX_Job_Owner and PK_Job (the unit's job), PK_Application, IX_Application_JobId_AppliedAt and IX_Application_JobId_ApplicantName (5),
-- UX_Application_JobId_AccountId (3), IX_ApplicationHistory_ApplicationId, IX_ApplicationNote_ApplicationId_CreatedAt, IX_ApplicationFile_ApplicationId,
-- IX_ApplicationMessage_Unread, IX_Interview_ApplicationId_StartsAt, UX_Interview_ApplicationId_Proposed.
-- Plan check: Source/Tests/Database/JobPortal/phase-5-hiring/db-plan-719-applicants.sql (100,000 applications of one job and 100,000 over 1,000 jobs of one unit,
-- rolled back); the timings are in the phase TEST.md and LOG.md.
-- Depends on: 691 (Job, fn_PosterUnit), 708 / 717 (Application and its children), 718. Check: db-test-719-applicant.sql in
-- Source/Tests/Database/JobPortal/phase-5-hiring/. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Applicant_Manage
    @ActionId       int,
    @AccountId      int,
    @Id             int            = NULL,
    @JobId          int            = NULL,
    @FileId         int            = NULL,
    @Status         tinyint        = NULL,
    @ExpectedStatus tinyint        = NULL,
    @Note           nvarchar(max)  = NULL,
    @NotQualified   bit            = NULL,
    @NotViewed      bit            = NULL,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @NoteMaxLength  int            = 1000,
    @NotesMax       int            = 200
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @Found int, @FoundJob int, @OldStatus tinyint, @SeekerId int, @Refusal int, @NewId int, @HistoryId int,
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date),
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            -- a control character other than tab (9), LF (10) and CR (13); matched under a binary collation
            @Ctrl nvarchar(20) = N'%[' + NCHAR(0) + N'-' + NCHAR(8) + NCHAR(11) + NCHAR(12) + NCHAR(14) + N'-' + NCHAR(31) + N']%',
            @Like nvarchar(320);
    DECLARE @Page TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, Id int NOT NULL);

    SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId FROM JobPortal.fn_PosterUnit(@AccountId) AS u;

    IF @ActionId IN (1, 2)
    BEGIN
        IF @UnitKind IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        SET @Note = NULLIF(TRIM(@Ws FROM @Note), N'');
        IF (@ActionId = 1 AND @Note IS NULL) OR LEN(@Note) > @NoteMaxLength OR @Note COLLATE Latin1_General_BIN2 LIKE @Ctrl
           OR (@ActionId = 2 AND (@Status IS NULL OR @Status NOT BETWEEN 2 AND 4 OR @ExpectedStatus IS NULL))
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Found = a.Id, @FoundJob = a.JobId, @OldStatus = a.Status, @SeekerId = a.AccountId
            FROM JobPortal.Application AS a WITH (UPDLOCK, HOLDLOCK)
            JOIN JobPortal.Job AS j ON j.Id = a.JobId
            WHERE a.Id = @Id AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;

            SET @Refusal =
                CASE WHEN @Found IS NULL THEN -1
                     WHEN @ActionId = 2 AND @OldStatus <> @ExpectedStatus THEN -4
                     WHEN @ActionId = 2 AND @OldStatus = 5 THEN -6
                     WHEN @ActionId = 2 AND NOT ((@OldStatus = 1 AND @Status IN (2, 4)) OR (@OldStatus = 2 AND @Status IN (3, 4)) OR (@OldStatus IN (3, 4) AND @Status = 2)) THEN -5
                     WHEN @Note IS NOT NULL AND (SELECT COUNT(1) FROM JobPortal.ApplicationNote AS n WHERE n.ApplicationId = @Found) >= @NotesMax THEN -11
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            IF @ActionId = 2
            BEGIN
                UPDATE JobPortal.Application SET Status = @Status, StatusChangedAt = @Now WHERE Id = @Found;
                INSERT INTO JobPortal.ApplicationHistory (ApplicationId, Status, ChangedAt, ChangedBy) VALUES (@Found, @Status, @Now, @AccountId);
                SET @HistoryId = SCOPE_IDENTITY();

                IF @Status IN (3, 4)        -- Selected or Not Selected: the waiting and the coming interviews are cancelled (the status notice covers it)
                    UPDATE JobPortal.Interview
                    SET Status = 4, CancelledBy = @AccountId, CancelledAt = @Now
                    WHERE ApplicationId = @Found AND (Status = 1 OR (Status = 2 AND StartsAt > @Now));

                INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, Status, [Count], CreatedAt)
                VALUES (@SeekerId, 3, @FoundJob, @Found, @Status, 1, @Now);
            END

            IF @Note IS NOT NULL
            BEGIN
                INSERT INTO JobPortal.ApplicationNote (ApplicationId, HistoryId, Note, CreatedBy, CreatedAt) VALUES (@Found, @HistoryId, @Note, @AccountId, @Now);
                SET @NewId = SCOPE_IDENTITY();
            END
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT CASE WHEN @ActionId = 1 THEN @NewId ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 3        -- the counts of a job of the unit
    BEGIN
        SELECT j.Id AS JobId, j.Title AS JobTitle,
               CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS int) AS State,
               CAST(j.Openings AS int) AS Openings
        FROM JobPortal.Job AS j
        WHERE j.Id = @JobId AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;
        SET @FoundJob = CASE WHEN @@ROWCOUNT = 1 THEN @JobId END;

        SELECT s.Status, COUNT(a.Id) AS [Count]
        FROM (VALUES (1), (2), (3), (4), (5)) AS s (Status)
        LEFT JOIN JobPortal.Application AS a ON a.JobId = @FoundJob AND a.Status = s.Status
        WHERE @FoundJob IS NOT NULL
        GROUP BY s.Status
        ORDER BY s.Status;
    END
    ELSE IF @ActionId IN (4, 6)        -- one applicant / one stored file of an applicant
    BEGIN
        SELECT @Found = a.Id, @OldStatus = a.Status
        FROM JobPortal.Application AS a
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        WHERE a.Id = @Id AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;

        IF @ActionId = 6
        BEGIN
            -- the file row of that application only, never for a withdrawn application
            SELECT @FileId = f.Id FROM JobPortal.ApplicationFile AS f WHERE f.Id = @FileId AND f.ApplicationId = @Found AND @OldStatus <> 5;
            IF @FileId IS NOT NULL
                UPDATE JobPortal.Application SET FirstViewedAt = @Now WHERE Id = @Found AND FirstViewedAt IS NULL;
            SELECT f.Id AS FileId, f.FileName, f.DisplayName, f.FileType, CAST(f.Kind AS int) AS Kind FROM JobPortal.ApplicationFile AS f WHERE f.Id = @FileId;
            RETURN;
        END

        IF @OldStatus <> 5
            UPDATE JobPortal.Application SET FirstViewedAt = @Now WHERE Id = @Found AND FirstViewedAt IS NULL;

        SELECT a.Id AS ApplicationId, a.JobId, j.Title AS JobTitle, CAST(a.Status AS int) AS Status, CAST(CASE WHEN a.Status = 5 THEN 0 ELSE a.IsNotQualified END AS bit) AS IsNotQualified,
               CAST(CASE WHEN ac.IsAdult = 1 THEN 0 ELSE 1 END AS bit) AS IsUnderAge, a.AppliedAt, a.FirstViewedAt, a.ApplicantName,
               CASE WHEN a.Status = 5 THEN a.StatusChangedAt END AS WithdrawnAt,
               CASE WHEN a.Status = 5 THEN NULL ELSE a.ProfileSnapshot END AS ProfileSnapshot,
               CASE WHEN a.Status = 5 THEN NULL ELSE a.CoverLetter END AS CoverLetter,
               CAST(CASE WHEN a.Status = 2 AND NOT EXISTS (SELECT 1 FROM JobPortal.Interview AS i WHERE i.ApplicationId = a.Id AND i.Status = 1) THEN 1 ELSE 0 END AS bit) AS CanProposeInterview,
               (SELECT COUNT(1) FROM JobPortal.ApplicationMessage AS m WHERE m.ApplicationId = a.Id AND m.SenderSide = 2 AND m.ReadAt IS NULL) AS UnreadMessages
        FROM JobPortal.Application AS a
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        JOIN JobPortal.Account AS ac ON ac.Id = a.AccountId
        WHERE a.Id = @Found;

        SELECT f.Id AS FileId, f.DisplayName, f.FileType, f.SizeBytes
        FROM JobPortal.ApplicationFile AS f
        WHERE f.ApplicationId = @Found AND f.Kind = 1 AND @OldStatus <> 5;

        SELECT q.Id AS QuestionId, q.Text AS QuestionText, CAST(q.Kind AS int) AS Kind,
               COALESCE(aa.TextValue, FORMAT(aa.NumberValue, 'G29', 'en-US'), CONVERT(nvarchar(10), aa.DateValue, 23)) AS Value,
               f.Id AS FileId, f.DisplayName AS FileDisplayName
        FROM JobPortal.ApplicationAnswer AS aa
        JOIN JobPortal.JobQuestion AS q ON q.Id = aa.QuestionId
        LEFT JOIN JobPortal.ApplicationFile AS f ON f.ApplicationId = aa.ApplicationId AND f.QuestionId = aa.QuestionId
        WHERE aa.ApplicationId = @Found AND @OldStatus <> 5
        ORDER BY q.SortOrder, q.Id;

        SELECT ao.QuestionId, o.Text, o.IsScreenOut
        FROM JobPortal.ApplicationAnswerOption AS ao
        JOIN JobPortal.JobQuestionOption AS o ON o.Id = ao.OptionId
        WHERE ao.ApplicationId = @Found AND @OldStatus <> 5
        ORDER BY ao.QuestionId, o.SortOrder, o.Id;

        SELECT CAST(h.Status AS int) AS Status, h.ChangedAt AS At, CONCAT_WS(N' ', ac.FirstName, ac.LastName) AS ByName, n.Note
        FROM JobPortal.ApplicationHistory AS h
        JOIN JobPortal.Account AS ac ON ac.Id = h.ChangedBy
        LEFT JOIN JobPortal.ApplicationNote AS n ON n.HistoryId = h.Id
        WHERE h.ApplicationId = @Found
        ORDER BY h.ChangedAt, h.Id;

        SELECT n.Id, n.Note, CONCAT_WS(N' ', ac.FirstName, ac.LastName) AS ByName, n.CreatedAt AS At
        FROM JobPortal.ApplicationNote AS n
        JOIN JobPortal.Account AS ac ON ac.Id = n.CreatedBy
        WHERE n.ApplicationId = @Found
        ORDER BY n.CreatedAt DESC, n.Id DESC;

        SELECT i.Id, CAST(i.Status AS int) AS Status, i.StartsAt, i.TimeZoneId, CAST(i.DurationMinutes AS int) AS DurationMinutes, CAST(i.Mode AS int) AS Mode,
               i.Location, i.MeetingLink, i.Note, i.AnswerNote, i.CancelNote, i.ProposedAt, CONCAT_WS(N' ', ac.FirstName, ac.LastName) AS ProposedByName,
               CAST(CASE WHEN i.Status IN (1, 2) AND i.StartsAt > @Now THEN 1 ELSE 0 END AS bit) AS CanCancel
        FROM JobPortal.Interview AS i
        JOIN JobPortal.Account AS ac ON ac.Id = i.ProposedBy
        WHERE i.ApplicationId = @Found
        ORDER BY i.ProposedAt, i.Id;
    END
    ELSE IF @ActionId = 5        -- the applicants of a job: Result, one page, the total
    BEGIN
        SELECT @FoundJob = j.Id FROM JobPortal.Job AS j WHERE j.Id = @JobId AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;
        SELECT CASE WHEN @UnitKind IS NULL THEN -2 WHEN @FoundJob IS NULL THEN -1 ELSE 1 END AS Result;

        SET @Search = NULLIF(TRIM(@Ws FROM @Search), N'');
        SET @Like = CASE WHEN @Search IS NOT NULL THEN N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        SET @NotViewed = ISNULL(@NotViewed, 0);

        IF @SortBy = N'3'
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL) AND (@Like IS NULL OR a.ApplicantName LIKE @Like)
            ORDER BY a.ApplicantName, a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE IF @SortBy = N'4'
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL) AND (@Like IS NULL OR a.ApplicantName LIKE @Like)
            ORDER BY a.Status, a.AppliedAt DESC, a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE IF @SortBy = N'2'
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL) AND (@Like IS NULL OR a.ApplicantName LIKE @Like)
            ORDER BY a.AppliedAt, a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE        -- '1' and any other value: applied newest first
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL) AND (@Like IS NULL OR a.ApplicantName LIKE @Like)
            ORDER BY a.AppliedAt DESC, a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT a.Id AS ApplicationId, a.ApplicantName, CASE WHEN a.Status = 5 THEN NULL ELSE JSON_VALUE(a.ProfileSnapshot, N'$.Headline') END AS Headline,
               CAST(a.Status AS int) AS Status, CAST(CASE WHEN a.Status = 5 THEN 0 ELSE a.IsNotQualified END AS bit) AS IsNotQualified,
               CAST(CASE WHEN a.Status = 5 OR ac.IsAdult = 1 THEN 0 ELSE 1 END AS bit) AS IsUnderAge, a.AppliedAt,
               CAST(CASE WHEN a.FirstViewedAt IS NULL THEN 0 ELSE 1 END AS bit) AS IsViewed,
               CASE WHEN a.Status = 5 THEN 0 ELSE um.N END AS UnreadMessages,
               CASE WHEN a.Status = 5 THEN NULL ELSE ni.StartsAt END AS NextInterviewAt,
               CASE WHEN a.Status = 5 THEN a.StatusChangedAt END AS WithdrawnAt
        FROM @Page AS p
        JOIN JobPortal.Application AS a ON a.Id = p.Id
        JOIN JobPortal.Account AS ac ON ac.Id = a.AccountId
        OUTER APPLY (SELECT COUNT(1) AS N FROM JobPortal.ApplicationMessage AS m WHERE m.ApplicationId = a.Id AND m.SenderSide = 2 AND m.ReadAt IS NULL) AS um
        OUTER APPLY (SELECT MIN(i.StartsAt) AS StartsAt FROM JobPortal.Interview AS i WHERE i.ApplicationId = a.Id AND i.Status IN (1, 2) AND i.StartsAt > @Now) AS ni
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM JobPortal.Application AS a
        WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
          AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL) AND (@Like IS NULL OR a.ApplicantName LIKE @Like);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Applicant_Manage: unknown @ActionId.', 1;
END
GO
