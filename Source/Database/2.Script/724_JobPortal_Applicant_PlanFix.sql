-- 724_JobPortal_Applicant_PlanFix.sql
-- Job Portal, phase JP5 hiring (2026-12-07, .claude/phases/JobPortal/phase-5-hiring/PHASE.md D5-3, D5-13; LOG 12:14 and 12:33): an access fix found by the database
-- test and the fixes of the 100,000-row plan check. 719 and 718 are applied and not edited.
--
--   JobPortal.usp_Applicant_Manage is re-created from the text of 719 with these changes; parameters, ActionIds 1 to 6, result sets and result codes are otherwise
--   unchanged (the header of 719 describes them):
--     6 (DefaultNumber.Six)  the file row is read into a variable of its own: in 719 "SELECT @FileId = f.Id ... WHERE f.ApplicationId = @Found ..." kept the
--                            requested id when no row matched, so a file id of another application, of another unit or of a withdrawn application was served
--                            (db-test-719-applicant.sql H3 and H11).
--     5 (DefaultNumber.Five) sort '2' (applied oldest) has the tie-breaker Id ascending (the mirror of '1'), so the index is read forward with no sort; the search
--                            compares UPPER(ApplicantName) under Latin1_General_BIN2 with the upper-cased pattern (case-insensitive and accent-sensitive like the
--                            database collation, about 3.5 times faster for a contained match) and reads the matches once into a table variable, from which
--                            the page and the total are taken; sort '3' and '4' read their own covering index in order.
--   IX_Application_JobId_ApplicantName re-created with INCLUDE (Status, IsNotQualified, FirstViewedAt) (the 718 index lacked the filter columns, so the name sort
--   used the AppliedAt index and a sort); new IX_Application_JobId_Status (JobId, Status, AppliedAt DESC, Id DESC) INCLUDE (IsNotQualified, FirstViewedAt,
--   ApplicantName) for sort '4'.
--   JobPortal.fn_UnitPosterAccount re-created as three seekable branches (UNION ALL) and a new filtered index IX_Account_OrganizationId (OrganizationId,
--   PortalRole) WHERE OrganizationId IS NOT NULL: the 718 OR form scanned JobPortal.Account (2,226 reads at 100,000 accounts) for an organization unit.
-- Plan check after this script: db-plan-719-applicants.sql (timings in the phase TEST.md and LOG.md).
-- Depends on: 718, 719. Check: db-test-719-applicant.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF EXISTS (SELECT 1 FROM sys.indexes AS i WHERE i.object_id = OBJECT_ID(N'JobPortal.Application') AND i.name = N'IX_Application_JobId_ApplicantName')
   AND NOT EXISTS (SELECT 1 FROM sys.indexes AS i JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 1
                   JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                   WHERE i.object_id = OBJECT_ID(N'JobPortal.Application') AND i.name = N'IX_Application_JobId_ApplicantName' AND c.name = N'FirstViewedAt')
    DROP INDEX IX_Application_JobId_ApplicantName ON JobPortal.Application;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Application') AND name = N'IX_Application_JobId_ApplicantName')
    CREATE INDEX IX_Application_JobId_ApplicantName ON JobPortal.Application (JobId, ApplicantName, Id DESC) INCLUDE (Status, IsNotQualified, FirstViewedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Application') AND name = N'IX_Application_JobId_Status')
    CREATE INDEX IX_Application_JobId_Status ON JobPortal.Application (JobId, Status, AppliedAt DESC, Id DESC) INCLUDE (IsNotQualified, FirstViewedAt, ApplicantName);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Account') AND name = N'IX_Account_OrganizationId')
    CREATE INDEX IX_Account_OrganizationId ON JobPortal.Account (OrganizationId, PortalRole) WHERE OrganizationId IS NOT NULL;
GO

-- the current Poster accounts of a posting unit (UnitKind 1 diocese = PortalRole 2, 2 parish = 3, 3 organization = 4): one seekable branch per kind
CREATE OR ALTER FUNCTION JobPortal.fn_UnitPosterAccount(@UnitKind tinyint, @UnitId int)
RETURNS TABLE
AS
RETURN
(
    SELECT a.AccountId FROM JobPortal.fn_AccountCurrent() AS a WHERE @UnitKind = 1 AND a.DioceseId = @UnitId AND a.PortalRole = 2
    UNION ALL
    SELECT a.AccountId FROM JobPortal.fn_AccountCurrent() AS a WHERE @UnitKind = 2 AND a.ParishId = @UnitId AND a.PortalRole = 3
    UNION ALL
    SELECT a.AccountId FROM JobPortal.fn_AccountCurrent() AS a WHERE @UnitKind = 3 AND a.OrganizationId = @UnitId AND a.PortalRole = 4
);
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
            @Like nvarchar(320), @FoundFile int;
    DECLARE @Page TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, Id int NOT NULL);
    DECLARE @Match TABLE (Id int NOT NULL PRIMARY KEY, Status tinyint NOT NULL, AppliedAt datetime2(3) NOT NULL, ApplicantName nvarchar(201) NULL);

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
            -- (724) a variable of its own: SELECT @FileId = ... kept the requested id when no row matched (719 served another application's file)
            SELECT @FoundFile = f.Id FROM JobPortal.ApplicationFile AS f WHERE f.Id = @FileId AND f.ApplicationId = @Found AND @OldStatus <> 5;
            IF @FoundFile IS NOT NULL
                UPDATE JobPortal.Application SET FirstViewedAt = @Now WHERE Id = @Found AND FirstViewedAt IS NULL;
            SELECT f.Id AS FileId, f.FileName, f.DisplayName, f.FileType, CAST(f.Kind AS int) AS Kind FROM JobPortal.ApplicationFile AS f WHERE f.Id = @FoundFile;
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
        -- (724) the search is upper-cased and compared under a binary collation (case-insensitive and accent-sensitive, as the database collation, about 3.5
        -- times faster for a contained match); the matches are read once and the page and the total come from them
        SET @Like = CASE WHEN @Search IS NOT NULL THEN UPPER(N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%') END;
        SET @NotViewed = ISNULL(@NotViewed, 0);

        IF @Like IS NOT NULL
        BEGIN
            INSERT INTO @Match (Id, Status, AppliedAt, ApplicantName)
            SELECT a.Id, a.Status, a.AppliedAt, a.ApplicantName FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL) AND UPPER(a.ApplicantName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2;

            INSERT INTO @Page (Id)
            SELECT m.Id FROM @Match AS m
            ORDER BY CASE WHEN @SortBy = N'3' THEN m.ApplicantName END, CASE WHEN @SortBy = N'4' THEN m.Status END,
                     CASE WHEN @SortBy = N'2' THEN m.AppliedAt END, CASE WHEN @SortBy = N'2' THEN m.Id END,
                     m.AppliedAt DESC, m.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        END
        ELSE IF @SortBy = N'3'        -- IX_Application_JobId_ApplicantName (JobId, ApplicantName, Id DESC), read in order
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL)
            ORDER BY a.ApplicantName, a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE IF @SortBy = N'4'        -- IX_Application_JobId_Status (JobId, Status, AppliedAt DESC, Id DESC), read in order
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL)
            ORDER BY a.Status, a.AppliedAt DESC, a.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE IF @SortBy = N'2'        -- oldest first: the tie-breaker is Id ascending here, so IX_Application_JobId_AppliedAt is read forward with no sort
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL)
            ORDER BY a.AppliedAt, a.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE        -- '1' and any other value: applied newest first (IX_Application_JobId_AppliedAt read backward)
            INSERT INTO @Page (Id)
            SELECT a.Id FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL)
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

        IF @Like IS NOT NULL
            SELECT COUNT(1) AS TotalCount FROM @Match;
        ELSE
            SELECT COUNT(1) AS TotalCount
            FROM JobPortal.Application AS a
            WHERE a.JobId = @FoundJob AND ((@Status IS NULL AND a.Status <= 4) OR a.Status = @Status) AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
              AND (@NotViewed = 0 OR a.FirstViewedAt IS NULL);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Applicant_Manage: unknown @ActionId.', 1;
END
GO
