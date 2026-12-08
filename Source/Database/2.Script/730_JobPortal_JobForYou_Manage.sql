-- 730_JobPortal_JobForYou_Manage.sql
-- Job Portal, phase JP6 Jobs for You (2026-12-07, .claude/phases/JobPortal/phase-6-alerts/PHASE.md A4, D6-1, D6-11, D6-16): the visible jobs ranked from the
-- signed-in Job Seeker's skills, preferred employment and workplace types and places. A simple, explained score; no machine learning.
--
-- JobPortal.usp_JobForYou_Manage, @ActionId:
--   1 (DefaultNumber.One)   Jobs for You, one page: (1) HasSignals (0 when the seeker has no profile skill and no job preference of any kind: employment type,
--                           workplace type or Place I Would Work; the page is then empty), (2) the page: the JobPortal.fn_JobCard columns and the reasons
--                           SkillMatches (0 to 5), EmploymentTypeMatch, WorkplaceTypeMatch, PlaceMatch (0 none, 1 own parish, 2 own deanery (vicariate), 3 own
--                           diocese, 4 a place the seeker would work), IsNew; sorted by the score descending, then posted newest, then id descending, (3) the
--                           total.
--   any other value: THROW 50001.
-- A recorded deviation (known-deviations.md): 1 is a list, not an insert; the procedure has no other action.
-- Driving set: JobPortal.fn_VisibleJob(account) into a table variable first (the 713 shape), limited to the jobs posted in the last @FreshDays (60) days, minus the
-- jobs the seeker applied to. Score (integers, never answered): skills 10 points per profile skill the job asks for (at most 5 counted); employment type in the
-- preferences 20; workplace type in the preferences 15; place: the highest of own parish 15, own deanery 10, a Place I Would Work overlapping an audience place
-- (JobPortal.fn_PlaceOverlap) 10, own diocese 5 (never added up; a tie goes to the own place; "Everyone" scores 0); posted in the last @NewDays (7) days 5. A
-- job is listed only when it scores at least @MinScore (10) without the "new" points. The weights are the variables below (one place to tune, the same in every
-- environment; PHASE.md D6-11 names the same values). Category is not used (there is no category preference, D3-2).
-- Indexes relied on: IX_JobAudience_Place and PK_PreferencePlace (fn_VisibleJob and the place points), PK_Job, UX_Application_JobId_AccountId, PK_ProfileSkill
-- and IX_JobSkill_SkillId (the skill points), PK_PreferenceEmploymentType, PK_PreferenceWorkplaceType, PK_SavedJob (fn_JobCard).
-- Plan check (rule 0.28.8): Source/Tests/Database/JobPortal/phase-6-alerts/db-plan-730-jobs-for-you.sql (100,000 "Everyone" jobs, a seeker with 50 skills and 5
-- places, rolled back); figures in TEST.md.
-- Depends on: 675 (fn_AccountCurrent), 703, 704 (fn_SeekerAccount), 706 (fn_PlaceOverlap), 707 (fn_VisibleJob), 709 (fn_JobCard). Check:
-- db-test-730-jobs-for-you.sql in the same folder. Safe to run more than once. Run with sqlcmd -C -I -b.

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
    DECLARE @Visible TABLE (JobId int NOT NULL PRIMARY KEY, PublishAt datetime2(3) NOT NULL, EmploymentTypeId tinyint NOT NULL, WorkplaceTypeId tinyint NOT NULL);
    DECLARE @PreferredEmployment TABLE (Id tinyint NOT NULL PRIMARY KEY);
    DECLARE @PreferredWorkplace TABLE (Id tinyint NOT NULL PRIMARY KEY);
    DECLARE @Skill TABLE (JobId int NOT NULL PRIMARY KEY, Matches int NOT NULL);
    DECLARE @Place TABLE (JobId int NOT NULL PRIMARY KEY, PlaceMatch tinyint NOT NULL, Points int NOT NULL);
    DECLARE @Scored TABLE (JobId int NOT NULL PRIMARY KEY, PublishAt datetime2(3) NOT NULL, Score int NOT NULL, SkillMatches int NOT NULL,
                           EmploymentTypeMatch bit NOT NULL, WorkplaceTypeMatch bit NOT NULL, PlaceMatch tinyint NOT NULL, IsNew bit NOT NULL);
    DECLARE @Page TABLE (Seq int NOT NULL PRIMARY KEY, JobId int NOT NULL);

    SELECT @SeekerId = s.AccountId FROM JobPortal.fn_SeekerAccount(@AccountId) AS s;
    SELECT @ParishId = a.ParishId, @VicariateId = a.VicariateId, @DioceseId = a.DioceseId FROM JobPortal.fn_AccountCurrent() AS a WHERE a.AccountId = @SeekerId;

    IF @ActionId = 1        -- Jobs for You: HasSignals, one page, the total
    BEGIN
        IF @SeekerId IS NOT NULL
           AND (EXISTS (SELECT 1 FROM JobPortal.ProfileSkill WHERE AccountId = @SeekerId) OR EXISTS (SELECT 1 FROM JobPortal.PreferenceEmploymentType WHERE AccountId = @SeekerId)
                OR EXISTS (SELECT 1 FROM JobPortal.PreferenceWorkplaceType WHERE AccountId = @SeekerId) OR EXISTS (SELECT 1 FROM JobPortal.PreferencePlace WHERE AccountId = @SeekerId))
            SET @HasSignals = 1;

        IF @HasSignals = 1
        BEGIN
            -- the visible set first, in its own statement (posted in the last 60 days, not applied to)
            INSERT INTO @Visible (JobId, PublishAt, EmploymentTypeId, WorkplaceTypeId)
            SELECT j.Id, j.PublishAt, j.EmploymentTypeId, j.WorkplaceTypeId
            FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
            JOIN JobPortal.Job AS j ON j.Id = v.JobId
            WHERE j.PublishAt >= @Since
              AND NOT EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = j.Id AND ap.AccountId = @SeekerId);

            INSERT INTO @PreferredEmployment (Id) SELECT EmploymentTypeId FROM JobPortal.PreferenceEmploymentType WHERE AccountId = @SeekerId;
            INSERT INTO @PreferredWorkplace (Id) SELECT WorkplaceTypeId FROM JobPortal.PreferenceWorkplaceType WHERE AccountId = @SeekerId;

            -- the skills the job asks for that the seeker has
            INSERT INTO @Skill (JobId, Matches)
            SELECT s.JobId, COUNT(1)
            FROM JobPortal.ProfileSkill AS p
            JOIN JobPortal.JobSkill AS s ON s.SkillId = p.SkillId
            WHERE p.AccountId = @SeekerId AND s.JobId IN (SELECT JobId FROM @Visible)
            GROUP BY s.JobId;

            -- the place: the highest points of the audience rows (own parish, deanery, diocese; a Place I Would Work), a tie to the own place
            INSERT INTO @Place (JobId, PlaceMatch, Points)
            SELECT x.JobId, x.PlaceMatch, x.Points
            FROM (SELECT y.JobId, y.PlaceMatch, y.Points, ROW_NUMBER() OVER (PARTITION BY y.JobId ORDER BY y.Points DESC, y.PlaceMatch) AS Rn
                  FROM (SELECT au.JobId, p.PlaceMatch, p.Points
                        FROM (VALUES (CAST(3 AS tinyint), @ParishId, CAST(1 AS tinyint), @ParishPoints), (CAST(2 AS tinyint), @VicariateId, CAST(2 AS tinyint), @DeaneryPoints),
                                     (CAST(1 AS tinyint), @DioceseId, CAST(3 AS tinyint), @DiocesePoints)) AS p (PlaceKind, PlaceId, PlaceMatch, Points)
                        JOIN JobPortal.JobAudience AS au ON au.PlaceKind = p.PlaceKind AND au.PlaceId = p.PlaceId
                        UNION ALL
                        SELECT au.JobId, CAST(4 AS tinyint), @WouldWorkPoints
                        FROM JobPortal.PreferencePlace AS pp
                        CROSS APPLY JobPortal.fn_PlaceOverlap(pp.PlaceKind, pp.PlaceId) AS o
                        JOIN JobPortal.JobAudience AS au ON au.PlaceKind = o.PlaceKind AND au.PlaceId = o.PlaceId
                        WHERE pp.AccountId = @SeekerId) AS y
                  WHERE y.JobId IN (SELECT JobId FROM @Visible)) AS x
            WHERE x.Rn = 1;

            INSERT INTO @Scored (JobId, PublishAt, Score, SkillMatches, EmploymentTypeMatch, WorkplaceTypeMatch, PlaceMatch, IsNew)
            SELECT v.JobId, v.PublishAt, b.Base + CASE WHEN v.PublishAt >= @NewSince THEN @NewPoints ELSE 0 END, f.SkillMatches, f.EmploymentTypeMatch,
                   f.WorkplaceTypeMatch, ISNULL(pl.PlaceMatch, 0), CASE WHEN v.PublishAt >= @NewSince THEN 1 ELSE 0 END
            FROM @Visible AS v
            LEFT JOIN @Skill AS sk ON sk.JobId = v.JobId
            LEFT JOIN @Place AS pl ON pl.JobId = v.JobId
            LEFT JOIN @PreferredEmployment AS pe ON pe.Id = v.EmploymentTypeId
            LEFT JOIN @PreferredWorkplace AS pw ON pw.Id = v.WorkplaceTypeId
            CROSS APPLY (SELECT CASE WHEN ISNULL(sk.Matches, 0) > @SkillMax THEN @SkillMax ELSE ISNULL(sk.Matches, 0) END AS SkillMatches,
                                CAST(CASE WHEN pe.Id IS NULL THEN 0 ELSE 1 END AS bit) AS EmploymentTypeMatch,
                                CAST(CASE WHEN pw.Id IS NULL THEN 0 ELSE 1 END AS bit) AS WorkplaceTypeMatch) AS f
            CROSS APPLY (SELECT f.SkillMatches * @SkillPoints + CASE WHEN pe.Id IS NULL THEN 0 ELSE @EmploymentPoints END
                                + CASE WHEN pw.Id IS NULL THEN 0 ELSE @WorkplacePoints END + ISNULL(pl.Points, 0) AS Base) AS b
            WHERE b.Base >= @MinScore;

            INSERT INTO @Page (Seq, JobId)
            SELECT x.Seq, x.JobId
            FROM (SELECT s.JobId, ROW_NUMBER() OVER (ORDER BY s.Score DESC, s.PublishAt DESC, s.JobId DESC) AS Seq FROM @Scored AS s) AS x
            ORDER BY x.Seq
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        END

        SELECT @HasSignals AS HasSignals;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied,
               s.SkillMatches, s.EmploymentTypeMatch, s.WorkplaceTypeMatch, CAST(s.PlaceMatch AS int) AS PlaceMatch, s.IsNew
        FROM @Page AS p
        JOIN @Scored AS s ON s.JobId = p.JobId
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        SELECT COUNT(1) AS TotalCount FROM @Scored;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobForYou_Manage: unknown @ActionId.', 1;
END
GO
