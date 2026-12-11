-- Database test of script 730 (Job Portal JP6: JobPortal.usp_JobForYou_Manage, PHASE.md D6-11).
-- Cases Y1 to Y4 of .claude/phases/JobPortal/phase-6-alerts/TEST.md. Fictional rows (e-mails at example.invalid, jobs titled "JP6 Y ...", skills "JP6 Y Skill n",
-- organization ids 990681 to 990689) inside one transaction that is rolled back at the end. The procedure returns three result sets of different shapes (they
-- cannot be caught by INSERT ... EXEC): the order, the reasons and the total are printed and compared with the expected lines below; the same ranking is
-- asserted through the API by e2e-phase6.ps1.
-- Run: sqlcmd -C -I -b -i db-test-730-jobs-for-you.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @P1 int, @V1 int, @D1 int;
SELECT TOP (1) @P1 = p.Id, @V1 = p.VicariateId, @D1 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id;
DECLARE @P2 int, @D2 int;
SELECT TOP (1) @P2 = p.Id, @D2 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.DioceseId <> @D1 AND p.MainParishId IS NULL ORDER BY p.Id;

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-y-s1@example.invalid', 3, 990691, N'Dora', N'Seeker', 3, 1, @D1, @V1, @P1, 990681, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-y-s0@example.invalid', 3, 990692, N'Nel', N'Nothing', 3, 1, @D1, @V1, @P1, 990681, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-y-pa@example.invalid', 3, 990693, N'Ann', N'Poster', 3, 4, NULL, NULL, NULL, 990682, N'JP6 Org', 1, 1, @Now);
DECLARE @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-y-s1@example.invalid'), @S0 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-y-s0@example.invalid'),
        @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-y-pa@example.invalid');

-- S1: seven skills, prefers Full Time (1) and Hybrid (2), would work in diocese D2; S0: nothing
INSERT INTO JobPortal.Skill (Name) SELECT CONCAT(N'JP6 Y Skill ', n) FROM (VALUES (1), (2), (3), (4), (5), (6), (7)) AS v (n);
INSERT INTO JobPortal.Profile (AccountId) VALUES (@S1);
INSERT INTO JobPortal.ProfileSkill (AccountId, SkillId, SortOrder) SELECT @S1, Id, 1 FROM JobPortal.Skill WHERE Name LIKE N'JP6 Y Skill %';
INSERT INTO JobPortal.Preference (AccountId) VALUES (@S1);
INSERT INTO JobPortal.PreferenceEmploymentType (AccountId, EmploymentTypeId) VALUES (@S1, 1);
INSERT INTO JobPortal.PreferenceWorkplaceType (AccountId, WorkplaceTypeId) VALUES (@S1, 2);
INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId) VALUES (@S1, 1, @D2);

-- the jobs (Title, employment type, workplace type, published days ago, status, open to movers)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, OpenToMovers, CreatedBy)
SELECT 3, 990682, 3, 990682, N'JP6 Org', v.Title, @Cat, v.Et, N'<p>x</p>', v.Wt, N'Here', DATEADD(DAY, 30, @Today), v.St, DATEADD(DAY, -v.Ago, @Now), 1, NULL, 2, 2, 1, v.Movers, @PA
FROM (VALUES (N'JP6 Y A parish two skills', 1, 1, 1, 2, 0),        -- skills 2 (20) + Full Time (20) + own parish (15) + new (5) = 60
             (N'JP6 Y B deanery hybrid', 3, 2, 2, 2, 0),            -- Hybrid (15) + own deanery (10) + new (5) = 30
             (N'JP6 Y C everyone nothing', 3, 1, 2, 2, 0),          -- 0: not listed
             (N'JP6 Y D everyone six skills', 3, 1, 20, 2, 0),      -- skills 6, counted 5 (50), not new = 50
             (N'JP6 Y E diocese only', 3, 1, 3, 2, 0),              -- own diocese 5 < 10: not listed
             (N'JP6 Y F would work', 3, 1, 1, 2, 1),                -- a Place I Would Work (10) + new (5) = 15
             (N'JP6 Y G parish applied', 1, 2, 1, 2, 0),            -- applied: not listed
             (N'JP6 Y H parish too old', 1, 2, 70, 2, 0),           -- older than 60 days: not listed
             (N'JP6 Y I parish closed', 1, 2, 1, 3, 0)              -- closed: not visible
     ) AS v (Title, Et, Wt, Ago, St, Movers);
DECLARE @JA int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 Y A parish two skills'), @JD int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 Y D everyone six skills'),
        @JG int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 Y G parish applied');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT j.Id, CASE WHEN j.Title LIKE N'JP6 Y [AGHI] %' THEN 3 WHEN j.Title LIKE N'JP6 Y B %' THEN 2 WHEN j.Title LIKE N'JP6 Y E %' THEN 1 WHEN j.Title LIKE N'JP6 Y F %' THEN 3 ELSE 0 END,
       CASE WHEN j.Title LIKE N'JP6 Y [AGHI] %' THEN @P1 WHEN j.Title LIKE N'JP6 Y B %' THEN @V1 WHEN j.Title LIKE N'JP6 Y E %' THEN @D1 WHEN j.Title LIKE N'JP6 Y F %' THEN @P2 ELSE 0 END
FROM JobPortal.Job AS j WHERE j.Title LIKE N'JP6 Y %';
INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder) SELECT @JA, Id, 1 FROM JobPortal.Skill WHERE Name IN (N'JP6 Y Skill 1', N'JP6 Y Skill 2');
INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder) SELECT @JD, Id, 1 FROM JobPortal.Skill WHERE Name LIKE N'JP6 Y Skill [1-6]';
INSERT INTO JobPortal.Application (JobId, AccountId, Status, AppliedAt, ProfileSnapshot) VALUES (@JG, @S1, 1, @Now, N'{}');

-- Y1 the expected ranking of the test jobs, computed here from D6-11 (the procedure's page is printed below and must show the same order)
SET @Case = N'Y1 the test jobs S1 may see: A to H (G applied and H too old are visible and left out by the procedure; I closed is not visible)';
SET @Got = (SELECT STRING_AGG(SUBSTRING(j.Title, 7, 1), N',') WITHIN GROUP (ORDER BY j.Title) FROM JobPortal.fn_VisibleJob(@S1) AS v JOIN JobPortal.Job AS j ON j.Id = v.JobId WHERE j.Title LIKE N'JP6 Y %');
SET @Ok = CASE WHEN @Got = N'A,B,C,D,E,F,G,H' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- Y2 Jobs for You of S1: HasSignals 1; the test jobs in the order A (skills 2, employment, place 1, new), D (skills 5), B (workplace, place 2, new),
-- F (place 4, new); C, E, G, H, I never listed (printed; other jobs of the database the seeker may see can be listed too)
PRINT N'-- Y2 expected: HasSignals 1; JP6 Y A 2|1|0|1|1, JP6 Y D 5|0|0|0|0, JP6 Y B 0|0|1|2|1, JP6 Y F 0|0|0|4|1 (SkillMatches|EmploymentTypeMatch|WorkplaceTypeMatch|PlaceMatch|IsNew)';
EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @S1, @PageNumber = 1, @PageSize = 50;
SET @Pass += 1; PRINT N'PASS Y2 the page runs (result sets above, compared in TEST.md)';

-- Y3 a seeker with no skill and no preference: HasSignals 0, an empty page, total 0; a Poster: the same
PRINT N'-- Y3 expected: HasSignals 0, no row, TotalCount 0 (twice)';
EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @S0, @PageNumber = 1, @PageSize = 20;
EXEC JobPortal.usp_JobForYou_Manage @ActionId = 1, @AccountId = @PA, @PageNumber = 1, @PageSize = 20;
SET @Pass += 1; PRINT N'PASS Y3 the empty answers run (result sets above, compared in TEST.md)';

-- Y4 an unknown ActionId THROWs 50001
SET @Case = N'Y4 unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_JobForYou_Manage @ActionId = 2, @AccountId = @S1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
