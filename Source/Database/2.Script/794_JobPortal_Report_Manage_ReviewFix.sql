-- 794_JobPortal_Report_Manage_ReviewFix.sql
-- Job Portal, phase JP9 reports, security review fixes (2026-12-07, .claude/phases/JobPortal/phase-9-dashboards/PHASE.md section 7). 792 and 793 are applied and
-- not edited.
--
--   JobPortal.usp_Report_Manage  re-created from 793 with two changes, nothing else (parameters added at the end with defaults; ActionIds 1 to 3, result sets
--                                and result codes unchanged; the header of 792 describes them):
--     S1  In an export (@IsExport = 1) of the Applicant Report (2) or the Interview Report (3) sorted by name (@SortBy '3'), a minor's row (fn_AccountUnderAge,
--         the live rule) is no longer placed by the hidden name: the minors come after every adult, in the report's tie-breaker order (2: applied newest,
--         3: start soonest), so the file's order cannot reveal a name the file leaves out. The minor flag is read only for that export, after the -4 count,
--         for the matched rows only. A page (@IsExport = 0) sorts by name as before: the screen shows the name.
--     S2  @DateMin / @DateMax (ReportLimits.DateMin 2000-01-01 and ReportLimits.DateMax 2100-12-31, passed by ReportRepository): a date filter outside them
--         (@PostedFrom, @PostedTo, @AppliedFrom, @AppliedTo, @StartsFrom, @StartsTo) answers -3, before any DATEADD (9999-12-31 + 1 day overflowed into a 500).
-- Check: db-test-794-report-fix.sql (F1 to F4), db-test-792-report.sql (R2, R6 to R8); plans db-plan-791-792-dashboard-report.sql (TEST.md Q1 to Q6).
-- Depends on: 790, 792, 793. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Report_Manage
    @ActionId      int,
    @AccountId     int,
    @PageNumber    int           = 1,
    @PageSize      int           = 20,
    @Search        nvarchar(100) = NULL,
    @SortBy        varchar(50)   = NULL,
    @IsExport      bit           = 0,
    @ExportMaxRows int           = 10000,     -- ReportLimits.ExportMaxRows
    @State         tinyint       = NULL,
    @PostedFrom    date          = NULL,
    @PostedTo      date          = NULL,
    @JobId         int           = NULL,
    @Status        tinyint       = NULL,
    @AppliedFrom   date          = NULL,
    @AppliedTo     date          = NULL,
    @NotQualified  bit           = NULL,
    @StartsFrom    date          = NULL,
    @StartsTo      date          = NULL,
    @Mode          tinyint       = NULL,
    @RangeMaxDays  int           = 366,       -- ReportLimits.InterviewRangeMaxDays
    @DateMin       date          = '20000101',        -- ReportLimits.DateMin
    @DateMax       date          = '21001231'         -- ReportLimits.DateMax
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @Total int, @Like nvarchar(320),
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = CAST(DATEADD(HOUR, -12, @Now) AS date);        -- the earliest calendar date anywhere (692)
    DECLARE @FromAt datetime2(3), @ToEnd datetime2(3), @StartsAt datetime2(0), @StartsEnd datetime2(0);        -- Interview.StartsAt is datetime2(0)
    DECLARE @Jobs TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @JobMatch TABLE (Id int NOT NULL PRIMARY KEY, PublishAt datetime2(3) NULL, ClosingDate date NOT NULL, Title nvarchar(150) NOT NULL, AppCount int NULL);
    DECLARE @Match TABLE (Id int NOT NULL PRIMARY KEY, At datetime2(3) NOT NULL, Name nvarchar(201) NULL, Title nvarchar(150) NULL, JobId int NOT NULL,
                          AccountId int NOT NULL, Minor bit NULL);        -- Minor: read only for an export sorted by name (S1)
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    IF @ActionId NOT IN (1, 2, 3)
        THROW 50001, 'Unknown ActionId.', 1;

    SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId FROM JobPortal.fn_PosterUnit(@AccountId) AS u;
    IF @UnitKind IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    -- the rules of the filters, again after the validator (S2: every date within @DateMin to @DateMax)
    IF @PageNumber < 1 OR @PageSize < 1 OR @PostedFrom > @PostedTo OR @AppliedFrom > @AppliedTo
       OR @PostedFrom < @DateMin OR @PostedFrom > @DateMax OR @PostedTo < @DateMin OR @PostedTo > @DateMax
       OR @AppliedFrom < @DateMin OR @AppliedFrom > @DateMax OR @AppliedTo < @DateMin OR @AppliedTo > @DateMax
       OR @StartsFrom < @DateMin OR @StartsFrom > @DateMax OR @StartsTo < @DateMin OR @StartsTo > @DateMax
       OR (@ActionId = 3 AND (@StartsFrom IS NULL OR @StartsTo IS NULL OR @StartsFrom > @StartsTo OR DATEDIFF(DAY, @StartsFrom, @StartsTo) > @RangeMaxDays))
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    -- a job filter outside the unit (another unit's, deleted, unknown): one answer
    IF @ActionId IN (2, 3) AND @JobId IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM JobPortal.Job AS j WHERE j.Id = @JobId AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0)
    BEGIN
        SELECT -1 AS Result;
        RETURN;
    END

    SET @Search = NULLIF(TRIM(@Ws FROM @Search), N'');
    SET @Like = CASE WHEN @Search IS NOT NULL THEN UPPER(N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%') END;

    IF @ActionId = 1        -- Job Report
    BEGIN
        SELECT @FromAt = @PostedFrom, @ToEnd = DATEADD(DAY, 1, CAST(@PostedTo AS datetime2(3)));

        INSERT INTO @JobMatch (Id, PublishAt, ClosingDate, Title)
        SELECT j.Id, j.PublishAt, j.ClosingDate, j.Title
        FROM JobPortal.Job AS j
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@State IS NULL OR st.State = @State)
          AND (@FromAt IS NULL OR (st.State <> 1 AND j.PublishAt >= @FromAt))
          AND (@ToEnd IS NULL OR (st.State <> 1 AND j.PublishAt < @ToEnd))
          AND (@Like IS NULL OR UPPER(j.Title) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
        OPTION (RECOMPILE);
        SET @Total = @@ROWCOUNT;

        IF @IsExport = 1 AND @Total > @ExportMaxRows
        BEGIN
            SELECT -4 AS Result;
            SELECT @Total AS TotalCount;
            RETURN;
        END
        IF @IsExport = 1
            SELECT @PageNumber = 1, @PageSize = CASE WHEN @Total > 0 THEN @Total ELSE 1 END;

        -- most applications: counted for the matched jobs only when that sort is asked
        IF @SortBy = '4'
            UPDATE m SET AppCount = (SELECT COUNT(1) FROM JobPortal.Application AS a WHERE a.JobId = m.Id) FROM @JobMatch AS m;

        INSERT INTO @Page (Id)
        SELECT m.Id FROM @JobMatch AS m
        ORDER BY CASE WHEN @SortBy = '2' THEN m.Title END,
                 CASE WHEN @SortBy = '3' THEN m.ClosingDate END,
                 CASE WHEN @SortBy = '4' THEN m.AppCount END DESC,
                 CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3', '4') THEN CASE WHEN m.PublishAt IS NULL THEN 1 ELSE 0 END END,
                 CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3', '4') THEN m.PublishAt END DESC,
                 m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT 1 AS Result;

        SELECT j.Id AS JobId, j.Title, j.HiringName,
               CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS int) AS State,
               j.PublishAt, j.ClosingDate, CAST(j.Openings AS int) AS Openings,
               ISNULL(c.Applied, 0) AS Applied, ISNULL(c.Shortlisted, 0) AS Shortlisted, ISNULL(c.Selected, 0) AS Selected, ISNULL(c.NotSelected, 0) AS NotSelected,
               ISNULL(c.Withdrawn, 0) AS Withdrawn, ISNULL(c.Total, 0) AS Total, ISNULL(c.NotViewed, 0) AS NotViewed,
               (SELECT COUNT(1) FROM JobPortal.Application AS a JOIN JobPortal.Interview AS i ON i.ApplicationId = a.Id AND i.Status <> 4 WHERE a.JobId = j.Id) AS InterviewCount,
               (SELECT COUNT(1) FROM JobPortal.Invitation AS v WHERE v.JobId = j.Id) AS InvitationCount,
               j.ExternalClickCount AS WebsiteClicks,
               (SELECT COUNT(1) FROM JobPortal.ExternalApply AS e WHERE e.JobId = j.Id AND e.AppliedAt IS NOT NULL) AS WebsiteApplied
        FROM @Page AS p
        JOIN JobPortal.Job AS j ON j.Id = p.Id
        OUTER APPLY (SELECT SUM(CASE WHEN a.Status = 1 THEN 1 ELSE 0 END) AS Applied, SUM(CASE WHEN a.Status = 2 THEN 1 ELSE 0 END) AS Shortlisted,
                            SUM(CASE WHEN a.Status = 3 THEN 1 ELSE 0 END) AS Selected, SUM(CASE WHEN a.Status = 4 THEN 1 ELSE 0 END) AS NotSelected,
                            SUM(CASE WHEN a.Status = 5 THEN 1 ELSE 0 END) AS Withdrawn, COUNT(1) AS Total,
                            SUM(CASE WHEN a.Status <> 5 AND a.FirstViewedAt IS NULL THEN 1 ELSE 0 END) AS NotViewed
                     FROM JobPortal.Application AS a WHERE a.JobId = j.Id) AS c
        ORDER BY p.RowNo
        OPTION (RECOMPILE);

        SELECT @Total AS TotalCount;
        RETURN;
    END

    -- the jobs of reports 2 and 3: the one job asked for, else every job of the unit
    INSERT INTO @Jobs (Id)
    SELECT j.Id FROM JobPortal.Job AS j
    WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0 AND (@JobId IS NULL OR j.Id = @JobId);

    IF @ActionId = 2        -- Applicant Report
    BEGIN
        SELECT @FromAt = @AppliedFrom, @ToEnd = DATEADD(DAY, 1, CAST(@AppliedTo AS datetime2(3)));

        INSERT INTO @Match (Id, At, Name, Title, JobId, AccountId)
        SELECT a.Id, a.AppliedAt, a.ApplicantName, CASE WHEN @SortBy = '4' THEN j.Title END, a.JobId, a.AccountId
        FROM @Jobs AS x
        JOIN JobPortal.Application AS a ON a.JobId = x.Id
        JOIN JobPortal.Job AS j ON j.Id = x.Id
        WHERE (@Status IS NULL OR a.Status = @Status)
          AND (@FromAt IS NULL OR a.AppliedAt >= @FromAt)
          AND (@ToEnd IS NULL OR a.AppliedAt < @ToEnd)
          AND (@NotQualified IS NULL OR a.IsNotQualified = @NotQualified)
          AND (@Like IS NULL OR UPPER(a.ApplicantName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
        OPTION (RECOMPILE);
        SET @Total = @@ROWCOUNT;

        IF @IsExport = 1 AND @Total > @ExportMaxRows
        BEGIN
            SELECT -4 AS Result;
            SELECT @Total AS TotalCount;
            RETURN;
        END
        IF @IsExport = 1
            SELECT @PageNumber = 1, @PageSize = CASE WHEN @Total > 0 THEN @Total ELSE 1 END;

        -- S1: an export sorted by name places the minors after the adults, never by the name it leaves out
        IF @IsExport = 1 AND @SortBy = '3'
            UPDATE m SET Minor = ISNULL((SELECT u.IsUnderAge FROM JobPortal.fn_AccountUnderAge(m.AccountId) AS u), CAST(1 AS bit))
            FROM @Match AS m
            OPTION (RECOMPILE);

        INSERT INTO @Page (Id)
        SELECT m.Id FROM @Match AS m
        ORDER BY CASE WHEN @SortBy = '3' THEN ISNULL(m.Minor, 0) END,
                 CASE WHEN @SortBy = '3' AND ISNULL(m.Minor, 0) = 0 THEN m.Name END,
                 CASE WHEN @SortBy = '4' THEN m.Title END, CASE WHEN @SortBy = '4' THEN m.JobId END,
                 CASE WHEN @SortBy = '2' THEN m.At END, CASE WHEN @SortBy = '2' THEN m.Id END,
                 m.At DESC, m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT 1 AS Result;

        SELECT a.Id AS ApplicationId, a.JobId, j.Title AS JobTitle, j.HiringName,
               CASE WHEN @IsExport = 1 AND ua.IsUnderAge = 1 THEN NULL ELSE a.ApplicantName END AS ApplicantName,
               ua.IsUnderAge, a.AppliedAt, CAST(a.Status AS int) AS Status, a.StatusChangedAt, a.FirstViewedAt, a.IsNotQualified,
               (SELECT COUNT(1) FROM JobPortal.Interview AS i WHERE i.ApplicationId = a.Id AND i.Status <> 4) AS InterviewCount,
               CASE WHEN a.Status <> 5 THEN (SELECT MIN(i.StartsAt) FROM JobPortal.Interview AS i WHERE i.ApplicationId = a.Id AND i.StartsAt >= @Now AND i.Status IN (1, 2)) END AS NextInterviewAt,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Invitation AS v WHERE v.JobId = a.JobId AND v.SeekerAccountId = a.AccountId) THEN 1 ELSE 0 END AS bit) AS FromInvitation,
               CASE WHEN @IsExport = 1 AND ua.IsUnderAge = 0 AND a.Status <> 5 THEN CAST(JSON_VALUE(a.ProfileSnapshot, N'$.Email') AS nvarchar(255)) END AS Email
        FROM @Page AS p
        JOIN JobPortal.Application AS a ON a.Id = p.Id
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        CROSS APPLY (SELECT ISNULL((SELECT u.IsUnderAge FROM JobPortal.fn_AccountUnderAge(a.AccountId) AS u), CAST(1 AS bit)) AS IsUnderAge) AS ua
        ORDER BY p.RowNo
        OPTION (RECOMPILE);

        SELECT @Total AS TotalCount;
        RETURN;
    END

    -- 3 Interview Report: the range seeked on IX_Interview_StartsAt, then joined to the unit's applications
    SELECT @StartsAt = @StartsFrom, @StartsEnd = DATEADD(DAY, 1, CAST(@StartsTo AS datetime2(0)));

    INSERT INTO @Match (Id, At, Name, JobId, AccountId)
    SELECT i.Id, i.StartsAt, a.ApplicantName, a.JobId, a.AccountId
    FROM JobPortal.Interview AS i
    JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId
    JOIN @Jobs AS x ON x.Id = a.JobId
    WHERE i.StartsAt >= @StartsAt AND i.StartsAt < @StartsEnd
      AND (@Status IS NULL OR i.Status = @Status)
      AND (@Mode IS NULL OR i.Mode = @Mode)
    OPTION (RECOMPILE);
    SET @Total = @@ROWCOUNT;

    IF @IsExport = 1 AND @Total > @ExportMaxRows
    BEGIN
        SELECT -4 AS Result;
        SELECT @Total AS TotalCount;
        RETURN;
    END
    IF @IsExport = 1
        SELECT @PageNumber = 1, @PageSize = CASE WHEN @Total > 0 THEN @Total ELSE 1 END;

    -- S1: as report 2
    IF @IsExport = 1 AND @SortBy = '3'
        UPDATE m SET Minor = ISNULL((SELECT u.IsUnderAge FROM JobPortal.fn_AccountUnderAge(m.AccountId) AS u), CAST(1 AS bit))
        FROM @Match AS m
        OPTION (RECOMPILE);

    INSERT INTO @Page (Id)
    SELECT m.Id FROM @Match AS m
    ORDER BY CASE WHEN @SortBy = '3' THEN ISNULL(m.Minor, 0) END,
             CASE WHEN @SortBy = '3' AND ISNULL(m.Minor, 0) = 0 THEN m.Name END,
             CASE WHEN @SortBy = '2' THEN m.At END DESC, CASE WHEN @SortBy = '2' THEN m.Id END DESC,
             m.At, m.Id
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

    SELECT 1 AS Result;

    SELECT i.Id AS InterviewId, i.ApplicationId, a.JobId, j.Title AS JobTitle,
           CASE WHEN @IsExport = 1 AND ua.IsUnderAge = 1 THEN NULL ELSE a.ApplicantName END AS ApplicantName,
           ua.IsUnderAge, i.StartsAt, i.TimeZoneId, CAST(i.DurationMinutes AS int) AS DurationMinutes, CAST(i.Mode AS int) AS Mode, CAST(i.Status AS int) AS Status,
           CAST(CONCAT_WS(N' ', b.FirstName, b.LastName) AS nvarchar(250)) AS ProposedByName, i.ProposedAt, i.AnsweredAt
    FROM @Page AS p
    JOIN JobPortal.Interview AS i ON i.Id = p.Id
    JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId
    JOIN JobPortal.Job AS j ON j.Id = a.JobId
    JOIN JobPortal.Account AS b ON b.Id = i.ProposedBy
    CROSS APPLY (SELECT ISNULL((SELECT u.IsUnderAge FROM JobPortal.fn_AccountUnderAge(a.AccountId) AS u), CAST(1 AS bit)) AS IsUnderAge) AS ua
    ORDER BY p.RowNo
    OPTION (RECOMPILE);

    SELECT @Total AS TotalCount;
END
GO
