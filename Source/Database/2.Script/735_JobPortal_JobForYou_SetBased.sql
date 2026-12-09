-- 735_JobPortal_JobForYou_SetBased.sql
-- Job Portal, phase JP6 Jobs for You (2026-12-07, .claude/phases/JobPortal/phase-6-alerts/PHASE.md D6-11; rule 0.28): JobPortal.usp_JobForYou_Manage re-created
-- with the same rule, weights, ActionId and result sets as 730 / 733 and a set-based shape. Scripts 730 and 733 are applied and are not edited (a plan fix is a
-- new script).
--
-- Why: the 100,000-row plan check (db-plan-730-jobs-for-you.sql) measured 733 at 2.6 to 2.7 s warm for a seeker who may see 100,000 jobs posted in the last 60
-- days (target 300 ms). Each step wrote its rows into a table variable one row at a time (a table variable is never written in parallel): the visible set
-- (100,000 rows, about 1.5 s), the skill matches, the place points and the score each in their own statement and table.
-- Now: (1) a seeker without any signal gets the empty answer at once; (2) one statement scores every visible job (JobPortal.fn_VisibleJob, which answers
-- PublishAt and the two type ids since 734, so JobPortal.Job is read once; the skill matches and the place points as grouped derived tables; the preferred
-- types as joins) and writes the jobs that reach the minimum into the temporary table #Scored with SELECT ... INTO, which SQL Server runs in parallel (the
-- plan preference hint keeps it parallel: the serial plan of the same statement took about three times longer; an INSERT WITH (TABLOCK) into a created
-- table was measured slower); (3) the page and the total are read from #Scored (KEEPFIXED PLAN: the row count of #Scored changes on every call and must not
-- recompile these two small statements). No OPTION (RECOMPILE): the statement uses local variables only, so its plan is compiled on density, not on the first
-- caller's rows (the 8-minute plan of 730 came from table variables compiled with the few rows of a small call), and recompiling the inline functions cost
-- more than it saved (measured). The place points are the highest audience row of a job, ties to the own place first, as before: the key
-- Points * 8 + (7 - PlaceMatch) is unique per (Points, PlaceMatch), so MAX of it is the row ROW_NUMBER() picked in 730. The ranking, the reasons and the
-- total are unchanged (the pages of 733 and 735 compared equal on the 100,000-row data and on db-test-730-jobs-for-you.sql).
--
-- JobPortal.usp_JobForYou_Manage, @ActionId:
--   1 (DefaultNumber.One)   Jobs for You, one page: (1) HasSignals (0 when the seeker has no profile skill and no job preference of any kind: employment type,
--                           workplace type or Place I Would Work; the page is then empty), (2) the page: the JobPortal.fn_JobCard columns and the reasons
--                           SkillMatches (0 to 5), EmploymentTypeMatch, WorkplaceTypeMatch, PlaceMatch (0 none, 1 own parish, 2 own deanery (vicariate), 3 own
--                           diocese, 4 a place the seeker would work), IsNew; sorted by the score descending, then posted newest, then id descending, (3) the
--                           total.
--   any other value: THROW 50001.
-- A recorded deviation (known-deviations.md): 1 is a list, not an insert; the procedure has no other action.
-- Score (unchanged, D6-11; integers, never answered): skills 10 points per profile skill the job asks for (at most 5 counted); employment type in the
-- preferences 20; workplace type in the preferences 15; place: the highest of own parish 15, own deanery 10, a Place I Would Work overlapping an audience place
-- (JobPortal.fn_PlaceOverlap) 10, own diocese 5 (never added up; a tie goes to the own place; "Everyone" scores 0); posted in the last @NewDays (7) days 5. Only
-- the visible jobs posted in the last @FreshDays (60) days that the seeker has not applied to, and only when they score at least @MinScore (10) without the "new"
-- points. The weights are the variables below (one place to tune, the same in every environment). Category is not used (there is no category preference, D3-2).
-- Indexes relied on: IX_Job_PublishAt (the fresh open jobs with their types), IX_JobAudience_Place and PK_PreferencePlace (fn_VisibleJob and the place points),
-- UX_Application_JobId_AccountId / IX_Application_AccountId_AppliedAt (applied jobs), PK_ProfileSkill and IX_JobSkill_SkillId (the skill points),
-- PK_PreferenceEmploymentType, PK_PreferenceWorkplaceType, PK_Job and PK_SavedJob (fn_JobCard).
-- Plan check (rule 0.28.8): Source/Tests/Database/JobPortal/phase-6-alerts/db-plan-730-jobs-for-you.sql (worst case: 100,000 "Everyone" jobs; realistic: 100,000
-- jobs of a year over 5,000 parishes), figures in TEST.md.
-- Depends on: 675 (fn_AccountCurrent), 703, 704 (fn_SeekerAccount), 706 (fn_PlaceOverlap), 709 (fn_JobCard), 734 (fn_VisibleJob with PublishAt and the type ids).
-- Check: db-test-730-jobs-for-you.sql in the same folder. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobForYou_Manage
    @ActionId   int,
    @AccountId  int,
    @PageNumber int = 1,
    @PageSize   int = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- the weights of D6-11
    DECLARE @SkillPoints int = 10, @SkillMax int = 5, @EmploymentPoints int = 20, @WorkplacePoints int = 15, @ParishPoints int = 15, @DeaneryPoints int = 10,
            @DiocesePoints int = 5, @WouldWorkPoints int = 10, @NewPoints int = 5, @MinScore int = 10, @FreshDays int = 60, @NewDays int = 7;
    DECLARE @SeekerId int, @ParishId int, @VicariateId int, @DioceseId int, @HasSignals bit = 0, @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Since datetime2(3) = DATEADD(DAY, -@FreshDays, @Now), @NewSince datetime2(3) = DATEADD(DAY, -@NewDays, @Now);

    SELECT @SeekerId = s.AccountId FROM JobPortal.fn_SeekerAccount(@AccountId) AS s;
    SELECT @ParishId = a.ParishId, @VicariateId = a.VicariateId, @DioceseId = a.DioceseId FROM JobPortal.fn_AccountCurrent() AS a WHERE a.AccountId = @SeekerId;

    IF @ActionId = 1        -- Jobs for You: HasSignals, one page, the total
    BEGIN
        IF @SeekerId IS NOT NULL
           AND (EXISTS (SELECT 1 FROM JobPortal.ProfileSkill WHERE AccountId = @SeekerId) OR EXISTS (SELECT 1 FROM JobPortal.PreferenceEmploymentType WHERE AccountId = @SeekerId)
                OR EXISTS (SELECT 1 FROM JobPortal.PreferenceWorkplaceType WHERE AccountId = @SeekerId) OR EXISTS (SELECT 1 FROM JobPortal.PreferencePlace WHERE AccountId = @SeekerId))
            SET @HasSignals = 1;

        IF @HasSignals = 0        -- no signal: HasSignals 0, an empty page, the total 0 (nothing is scored)
        BEGIN
            SELECT @HasSignals AS HasSignals;
            SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
                   c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied,
                   0 AS SkillMatches, CAST(0 AS bit) AS EmploymentTypeMatch, CAST(0 AS bit) AS WorkplaceTypeMatch, 0 AS PlaceMatch, CAST(0 AS bit) AS IsNew
            FROM JobPortal.fn_JobCard(@SeekerId) AS c
            WHERE 1 = 0;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        -- the scored jobs: the visible jobs posted in the last @FreshDays days, not applied to, with their reasons; only those reaching @MinScore without "new"
        SELECT v.JobId, v.PublishAt, sc.Base + CASE WHEN v.PublishAt >= @NewSince THEN @NewPoints ELSE 0 END AS Score, sc.SkillMatches, sc.EmploymentTypeMatch,
               sc.WorkplaceTypeMatch, sc.PlaceMatch, CAST(CASE WHEN v.PublishAt >= @NewSince THEN 1 ELSE 0 END AS bit) AS IsNew
        INTO #Scored
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        -- the skills the job asks for that the seeker has
        LEFT JOIN (SELECT s.JobId, COUNT(1) AS Matches
                   FROM JobPortal.ProfileSkill AS p
                   JOIN JobPortal.JobSkill AS s ON s.SkillId = p.SkillId
                   WHERE p.AccountId = @SeekerId
                   GROUP BY s.JobId) AS sk ON sk.JobId = v.JobId
        -- the place: the highest audience row (own parish, deanery, diocese; a Place I Would Work), a tie to the own place (the key orders Points, then PlaceMatch)
        LEFT JOIN (SELECT y.JobId, MAX(y.Points * 8 + 7 - y.PlaceMatch) AS PlaceKey
                   FROM (SELECT au.JobId, p.PlaceMatch, p.Points
                         FROM (VALUES (CAST(3 AS tinyint), @ParishId, 1, @ParishPoints), (CAST(2 AS tinyint), @VicariateId, 2, @DeaneryPoints),
                                      (CAST(1 AS tinyint), @DioceseId, 3, @DiocesePoints)) AS p (PlaceKind, PlaceId, PlaceMatch, Points)
                         JOIN JobPortal.JobAudience AS au ON au.PlaceKind = p.PlaceKind AND au.PlaceId = p.PlaceId
                         UNION ALL
                         SELECT au.JobId, 4, @WouldWorkPoints
                         FROM JobPortal.PreferencePlace AS pp
                         CROSS APPLY JobPortal.fn_PlaceOverlap(pp.PlaceKind, pp.PlaceId) AS o
                         JOIN JobPortal.JobAudience AS au ON au.PlaceKind = o.PlaceKind AND au.PlaceId = o.PlaceId
                         WHERE pp.AccountId = @SeekerId) AS y
                   GROUP BY y.JobId) AS pl ON pl.JobId = v.JobId
        LEFT JOIN JobPortal.PreferenceEmploymentType AS pe ON pe.AccountId = @SeekerId AND pe.EmploymentTypeId = v.EmploymentTypeId
        LEFT JOIN JobPortal.PreferenceWorkplaceType AS pw ON pw.AccountId = @SeekerId AND pw.WorkplaceTypeId = v.WorkplaceTypeId
        CROSS APPLY (SELECT CASE WHEN ISNULL(sk.Matches, 0) > @SkillMax THEN @SkillMax ELSE ISNULL(sk.Matches, 0) END AS SkillMatches,
                            ISNULL(pl.PlaceKey / 8, 0) AS PlacePoints) AS f
        CROSS APPLY (SELECT f.SkillMatches,
                            CAST(CASE WHEN pe.AccountId IS NULL THEN 0 ELSE 1 END AS bit) AS EmploymentTypeMatch,
                            CAST(CASE WHEN pw.AccountId IS NULL THEN 0 ELSE 1 END AS bit) AS WorkplaceTypeMatch,
                            CAST(ISNULL(7 - pl.PlaceKey % 8, 0) AS tinyint) AS PlaceMatch,
                            f.SkillMatches * @SkillPoints + CASE WHEN pe.AccountId IS NULL THEN 0 ELSE @EmploymentPoints END
                            + CASE WHEN pw.AccountId IS NULL THEN 0 ELSE @WorkplacePoints END + f.PlacePoints AS Base) AS sc
        WHERE v.PublishAt >= @Since
          AND sc.Base >= @MinScore
          AND NOT EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = v.JobId AND ap.AccountId = @SeekerId)
        OPTION (USE HINT ('ENABLE_PARALLEL_PLAN_PREFERENCE'));

        SELECT @HasSignals AS HasSignals;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied,
               p.SkillMatches, p.EmploymentTypeMatch, p.WorkplaceTypeMatch, CAST(p.PlaceMatch AS int) AS PlaceMatch, p.IsNew
        FROM (SELECT s.JobId, s.Score, s.PublishAt, s.SkillMatches, s.EmploymentTypeMatch, s.WorkplaceTypeMatch, s.PlaceMatch, s.IsNew
              FROM #Scored AS s
              ORDER BY s.Score DESC, s.PublishAt DESC, s.JobId DESC
              OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Score DESC, p.PublishAt DESC, p.JobId DESC
        OPTION (KEEPFIXED PLAN);

        SELECT COUNT(1) AS TotalCount FROM #Scored OPTION (KEEPFIXED PLAN);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobForYou_Manage: unknown @ActionId.', 1;
END
GO
