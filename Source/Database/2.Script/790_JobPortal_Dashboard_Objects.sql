-- 790_JobPortal_Dashboard_Objects.sql
-- Job Portal, phase JP9 dashboards and reports (2026-12-07, .claude/phases/JobPortal/phase-9-dashboards/PHASE.md D9-7, D9-10, D9-15, D9-16). No table, no check
-- change, no change to an existing procedure.
--
--   IX_Interview_StartsAt (StartsAt, Id) INCLUDE (ApplicationId, Status)
--                          the time window of the dashboards (the next 7 days, the future "another time asked") and the range of the Interview Report is seeked
--                          first across all units and then joined to the unit's applications, instead of reading every application of a large unit to find its
--                          interviews (D9-15). The only index JP9 adds.
--   JobPortal.fn_ProfileCompleteness(@AccountId)
--                          the completeness items of a profile (D3-6, D9-7): (SortOrder, Code, IsDone) in a fixed order, headline, about, experience, education,
--                          skills (at least 3), languages, resume, preferences. A copy of the ninth result set of usp_Profile_Manage 1 (704; its copy in
--                          usp_Application_Manage 3 of 711 / 723): 704 and 723 are applied and are not edited, so the next script that re-creates either
--                          procedure calls this function instead of its copy; until then a change of the rule is made in all three. No row for a NULL account.
--   JobPortal.fn_AccountUnderAge(@AccountId)
--                          one row, IsUnderAge (bit), for an existing account (D9-10.1, the live minor rule of D7-3 without the Open to Work parts): 1 when
--                          Account.IsAdult = 0, or the live parish birth date says under 18 now (@AdultBorn = today less 18 years: source 1 a live
--                          Parish.Member row of the user born after it, source 2 the parishioner with no birth date or born after it; source 3 keeps the stored
--                          flag), so a birth date corrected after the last sign-in counts at once. Read by usp_Dashboard_Manage and usp_Report_Manage for the
--                          shown or exported rows only. Stricter than the Applicants page of JP5 (IsAdult only): a difference for JP10 to align.
-- Check: Source/Tests/Database/JobPortal/phase-9-dashboards/db-test-790-objects.sql (O1 to O3). Depends on: 674, 675, 703, 704, 718.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Interview') AND name = N'IX_Interview_StartsAt')
    CREATE INDEX IX_Interview_StartsAt ON JobPortal.Interview (StartsAt, Id) INCLUDE (ApplicationId, Status);
GO

-- the completeness items of a profile (the 704 SELECT, D3-6)
CREATE OR ALTER FUNCTION JobPortal.fn_ProfileCompleteness(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT c.SortOrder, c.Code, CAST(c.IsDone AS bit) AS IsDone
    FROM (SELECT @AccountId AS AccountId) AS s
    CROSS APPLY (VALUES
        (1, N'headline', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.Headline IS NOT NULL) THEN 1 ELSE 0 END),
        (2, N'about', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.About IS NOT NULL) THEN 1 ELSE 0 END),
        (3, N'experience', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileExperience AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
        (4, N'education', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileEducation AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
        (5, N'skills', CASE WHEN (SELECT COUNT(1) FROM JobPortal.ProfileSkill AS k WHERE k.AccountId = s.AccountId) >= 3 THEN 1 ELSE 0 END),
        (6, N'languages', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileLanguage AS l WHERE l.AccountId = s.AccountId) THEN 1 ELSE 0 END),
        (7, N'resume', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Resume AS r WHERE r.AccountId = s.AccountId) THEN 1 ELSE 0 END),
        (8, N'preferences', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Preference AS p WHERE p.AccountId = s.AccountId) THEN 1 ELSE 0 END)
    ) AS c (SortOrder, Code, IsDone)
    WHERE s.AccountId IS NOT NULL
);
GO

-- the live minor rule of one account (D7-3, D9-10.1)
CREATE OR ALTER FUNCTION JobPortal.fn_AccountUnderAge(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE WHEN ac.IsAdult = 0
                       OR (ac.SourceKind = 1 AND EXISTS (SELECT 1 FROM Parish.Member AS pm
                                                         WHERE pm.UserId = ac.SourceId AND pm.IsDeleted = 0
                                                           AND pm.DateOfBirth > DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date))))
                       OR (ac.SourceKind = 2 AND EXISTS (SELECT 1 FROM Parish.Member AS pm
                                                         WHERE pm.Id = ac.SourceId
                                                           AND (pm.DateOfBirth IS NULL OR pm.DateOfBirth > DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date)))))
                     THEN 1 ELSE 0 END AS bit) AS IsUnderAge
    FROM JobPortal.Account AS ac
    WHERE ac.Id = @AccountId
);
GO
