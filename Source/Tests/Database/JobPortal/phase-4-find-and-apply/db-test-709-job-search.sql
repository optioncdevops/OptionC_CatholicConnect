-- Database test of script 709 (Job Portal JP4: JobPortal.fn_JobCard and JobPortal.usp_JobSearch_Manage).
-- Cases S1 to S12 of .claude/phases/JobPortal/phase-4-find-and-apply/TEST.md. Fictional rows (e-mails at example.invalid, titles "JP4 ...", organization ids
-- 990401 and 990402) inside one transaction that is rolled back at the end.
-- Actions 1, 2, 3 and 5 return several result sets of different shapes, which INSERT ... EXEC cannot capture: they are run and printed (read in TEST.md), and
-- their effects (the Recently Viewed write) are checked here; the card columns are checked through fn_JobCard, and the lists end to end (e2e-phase4.ps1).
-- Actions 4, 6 and 7 return one result set and are captured.
-- Run: sqlcmd -C -I -b -i db-test-709-job-search.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Cat2 int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 AND Id <> @Cat ORDER BY Id);
DECLARE @Dio int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @Files TABLE (CoverFileName nvarchar(100), DescriptionFileName nvarchar(100), DescriptionFileTitle nvarchar(150));
DECLARE @Emp TABLE (UnitKind int, UnitId int, Name nvarchar(250), About nvarchar(max), Website nvarchar(255), HasLogo bit);
DECLARE @Logo TABLE (LogoFileName nvarchar(100));

-- accounts: an organization Poster (owner of every job), two seekers of another organization (they see the Everyone jobs only), an inactive seeker
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp4-s-poster@example.invalid', 3, 990401, N'JP4', N'Poster', 3, 4, 990401, N'JP4 Org', 1, 1, SYSUTCDATETIME()),
       (N'jp4-s-seeker@example.invalid', 3, 990402, N'JP4', N'Seeker', 3, 1, 990402, N'JP4 Seekers', 1, 1, SYSUTCDATETIME()),
       (N'jp4-s-other@example.invalid', 3, 990403, N'JP4', N'Other', 3, 1, 990402, N'JP4 Seekers', 1, 1, SYSUTCDATETIME()),
       (N'jp4-s-gone@example.invalid', 3, 990404, N'JP4', N'Gone', 3, 1, 990402, N'JP4 Seekers', 1, 0, SYSUTCDATETIME());
DECLARE @AP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-s-poster@example.invalid'),
        @A1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-s-seeker@example.invalid'),
        @A2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-s-other@example.invalid'),
        @AX int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-s-gone@example.invalid');

-- jobs: J1 Open Everyone (salary shown, cover and description file), J2 Open Everyone (salary hidden), J3 Open but only for a diocese (hidden from the
-- seekers), J4 Closed, J5 Draft, J6 Open Everyone of another category; plus 50 filler Open Everyone jobs for the Recently Viewed cap
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, SalaryFrom, SalaryTo, ShowSalary, CoverFileName, DescriptionFileName, DescriptionFileTitle, CreatedBy)
VALUES (3, 990401, 3, 990401, N'JP4 Org', N'JP4 S J1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 100, 200, 1, N'jp4c1.png', N'jp4d1.pdf', N'Role.pdf', @AP),
       (3, 990401, 3, 990401, N'JP4 Org', N'JP4 S J2', @Cat, 2, N'<p>x</p>', 2, N'Here', DATEADD(DAY, 5, @Today), 2, DATEADD(MINUTE, -20, @Now), 100, 200, 0, NULL, NULL, NULL, @AP),
       (3, 990401, 3, 990401, N'JP4 Org', N'JP4 S J3', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -30, @Now), NULL, NULL, 0, N'jp4c3.png', NULL, NULL, @AP),
       (3, 990401, 3, 990401, N'JP4 Org', N'JP4 S J4', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 3, DATEADD(MINUTE, -40, @Now), NULL, NULL, 0, N'jp4c4.png', NULL, NULL, @AP),
       (3, 990401, 3, 990401, N'JP4 Org', N'JP4 S J5', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 1, NULL, NULL, NULL, 0, NULL, NULL, NULL, @AP),
       (3, 990401, 3, 990401, N'JP4 Org', N'JP4 S J6', @Cat2, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -50, @Now), NULL, NULL, 0, NULL, NULL, NULL, @AP);
;WITH n AS (SELECT TOP (50) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, CreatedBy)
SELECT 3, 990401, 3, 990401, N'JP4 Org', CONCAT(N'JP4 S F', i), @Cat2, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(DAY, -2, @Now), @AP FROM n;
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 S J1'), @J2 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 S J2'),
        @J3 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 S J3'), @J4 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 S J4'),
        @J5 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 S J5'), @J6 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 S J6');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT Id, 0, 0 FROM JobPortal.Job WHERE CreatedBy = @AP AND Id <> @J3;
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J3, 1, @Dio);

-- S1 the visible set of a seeker: J1, J2, J6 and the 50 fillers; not J3 (audience), J4 (Closed), J5 (Draft)
SET @Case = N'S1 fn_VisibleJob: 53 visible, J3 J4 J5 not';
SELECT @Got = CONCAT(COUNT(1), N'') FROM JobPortal.fn_VisibleJob(@A1) AS v JOIN JobPortal.Job AS j ON j.Id = v.JobId WHERE j.CreatedBy = @AP;
SET @Ok = CASE WHEN @Got = N'53' AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_VisibleJob(@A1) WHERE JobId IN (@J3, @J4, @J5)) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S2 fn_JobCard: the salary only when shown; PostedAt = PublishAt; HasCover; IsSaved and HasApplied of the account
INSERT INTO JobPortal.SavedJob (AccountId, JobId, SavedAt) VALUES (@A1, @J1, @Now);
SET @Case = N'S2 fn_JobCard: J1 salary 100-200 USD, J2 salary NULL, J1 HasCover 1 IsSaved 1 (A1) 0 (A2), HasApplied 0';
SELECT @Got = CONCAT(c.SalaryFrom, N'-', c.SalaryTo, N' ', c.CurrencyCode, N' cover ', c.HasCover, N' saved ', c.IsSaved, N' applied ', c.HasApplied)
FROM JobPortal.fn_JobCard(@A1) AS c WHERE c.Id = @J1;
SET @Ok = CASE WHEN @Got = N'100.00-200.00 USD cover 1 saved 1 applied 0'
                AND (SELECT CONCAT(ISNULL(CAST(SalaryFrom AS nvarchar(20)), N'null'), COALESCE(CurrencyCode, N'null'), HasCover) FROM JobPortal.fn_JobCard(@A1) WHERE Id = @J2) = N'nullnull0'
                AND (SELECT IsSaved FROM JobPortal.fn_JobCard(@A2) WHERE Id = @J1) = 0
                AND (SELECT PostedAt FROM JobPortal.fn_JobCard(@A1) WHERE Id = @J1) = (SELECT PublishAt FROM JobPortal.Job WHERE Id = @J1) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S3 the job files (ActionId 6): the visible J1 answers its stored names; J3 hidden, J4 Closed, J5 Draft, unknown, the poster and an inactive seeker: no row
INSERT INTO @Files EXEC JobPortal.usp_JobSearch_Manage @ActionId = 6, @AccountId = @A1, @Id = @J1;
SET @Case = N'S3 job files: J1 names; hidden, Closed, Draft, unknown, poster, inactive: no row';
SELECT @Got = CONCAT(CoverFileName, N'|', DescriptionFileName, N'|', DescriptionFileTitle) FROM @Files;
DELETE FROM @Files;
INSERT INTO @Files EXEC JobPortal.usp_JobSearch_Manage @ActionId = 6, @AccountId = @A1, @Id = @J3;
INSERT INTO @Files EXEC JobPortal.usp_JobSearch_Manage @ActionId = 6, @AccountId = @A1, @Id = @J4;
INSERT INTO @Files EXEC JobPortal.usp_JobSearch_Manage @ActionId = 6, @AccountId = @A1, @Id = @J5;
INSERT INTO @Files EXEC JobPortal.usp_JobSearch_Manage @ActionId = 6, @AccountId = @A1, @Id = 999999999;
INSERT INTO @Files EXEC JobPortal.usp_JobSearch_Manage @ActionId = 6, @AccountId = @AP, @Id = @J1;
INSERT INTO @Files EXEC JobPortal.usp_JobSearch_Manage @ActionId = 6, @AccountId = @AX, @Id = @J1;
SET @Ok = CASE WHEN @Got = N'jp4c1.png|jp4d1.pdf|Role.pdf' AND NOT EXISTS (SELECT 1 FROM @Files) THEN 1 ELSE 0 END;
DELETE FROM @Files;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S4 the employer (ActionId 4): the organization unit answers with the hiring name of its newest visible job; a unit with no visible job, the poster: no row
INSERT INTO @Emp EXEC JobPortal.usp_JobSearch_Manage @ActionId = 4, @AccountId = @A1, @UnitKind = 3, @UnitId = 990401;
SET @Case = N'S4 employer: 3/990401 "JP4 Org" HasLogo 0; unit without a visible job and poster: no row';
SELECT @Got = CONCAT(UnitKind, N'/', UnitId, N' ', Name, N' ', HasLogo) FROM @Emp;
DELETE FROM @Emp;
INSERT INTO @Emp EXEC JobPortal.usp_JobSearch_Manage @ActionId = 4, @AccountId = @A1, @UnitKind = 3, @UnitId = 990499;
INSERT INTO @Emp EXEC JobPortal.usp_JobSearch_Manage @ActionId = 4, @AccountId = @A1, @UnitKind = 1, @UnitId = @Dio;
INSERT INTO @Emp EXEC JobPortal.usp_JobSearch_Manage @ActionId = 4, @AccountId = @AP, @UnitKind = 3, @UnitId = 990401;
SET @Ok = CASE WHEN @Got = N'3/990401 JP4 Org 0' AND NOT EXISTS (SELECT 1 FROM @Emp) THEN 1 ELSE 0 END;
DELETE FROM @Emp;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S5 the employer logo (ActionId 7): NULL before a profile exists; the stored name after; a unit with no visible job: no row
INSERT INTO @Logo EXEC JobPortal.usp_JobSearch_Manage @ActionId = 7, @AccountId = @A1, @UnitKind = 3, @UnitId = 990401;
SET @Case = N'S5 logo: NULL row, then jp4logo.png with About and HasLogo 1 on the page; unit without a visible job: no row';
SELECT @Got = CONCAT(N'[', ISNULL(LogoFileName, N'null'), N']') FROM @Logo;
DELETE FROM @Logo;
INSERT INTO JobPortal.Employer (UnitKind, UnitId, About, Website, LogoFileName, CreatedBy) VALUES (3, 990401, N'About JP4', N'https://example.invalid', N'jp4logo.png', @AP);
INSERT INTO @Logo EXEC JobPortal.usp_JobSearch_Manage @ActionId = 7, @AccountId = @A1, @UnitKind = 3, @UnitId = 990401;
INSERT INTO @Emp EXEC JobPortal.usp_JobSearch_Manage @ActionId = 4, @AccountId = @A1, @UnitKind = 3, @UnitId = 990401;
SELECT @Got = CONCAT(@Got, N' [', (SELECT LogoFileName FROM @Logo), N'] ', (SELECT CONCAT(About, N' ', HasLogo) FROM @Emp));
DELETE FROM @Logo;
INSERT INTO @Logo EXEC JobPortal.usp_JobSearch_Manage @ActionId = 7, @AccountId = @A1, @UnitKind = 3, @UnitId = 990499;
SET @Ok = CASE WHEN @Got = N'[null] [jp4logo.png] About JP4 1' AND NOT EXISTS (SELECT 1 FROM @Logo) THEN 1 ELSE 0 END;
DELETE FROM @Logo; DELETE FROM @Emp;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S6 the job page (ActionId 3) records Recently Viewed for a visible job only; a second view keeps one row with the newer time
PRINT N'S6 ActionId 3 of J1 (eight result sets: job, employer, apply, mine, skills, languages, requirements, similar jobs):';
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 3, @AccountId = @A1, @Id = @J1;
DECLARE @FirstView datetime2(3) = (SELECT ViewedAt FROM JobPortal.JobView WHERE AccountId = @A1 AND JobId = @J1);
UPDATE JobPortal.JobView SET ViewedAt = DATEADD(MINUTE, -5, ViewedAt) WHERE AccountId = @A1 AND JobId = @J1;
PRINT N'S6 ActionId 3 of J3 (hidden: empty result sets):';
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 3, @AccountId = @A1, @Id = @J3;
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 3, @AccountId = @A1, @Id = @J4;
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 3, @AccountId = @AP, @Id = @J1;
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 3, @AccountId = @A1, @Id = @J1;
SET @Case = N'S6 job page: J1 view recorded once and refreshed; hidden J3, Closed J4 and the poster record nothing';
SELECT @Got = CONCAT(COUNT(1), N' rows') FROM JobPortal.JobView WHERE AccountId IN (@A1, @AP);
SET @Ok = CASE WHEN @Got = N'1 rows' AND @FirstView IS NOT NULL AND (SELECT ViewedAt FROM JobPortal.JobView WHERE AccountId = @A1 AND JobId = @J1) >= @FirstView THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S7 Recently Viewed keeps the newest 50: with 50 older rows stored, viewing J2 keeps 50 rows, J2 newest, the oldest row gone
DELETE FROM JobPortal.JobView WHERE AccountId = @A1;
INSERT INTO JobPortal.JobView (AccountId, JobId, ViewedAt)
SELECT TOP (50) @A1, j.Id, DATEADD(MINUTE, -ROW_NUMBER() OVER (ORDER BY j.Id), @Now) FROM JobPortal.Job AS j WHERE j.CreatedBy = @AP AND j.Title LIKE N'JP4 S F%' ORDER BY j.Id;
DECLARE @Oldest int = (SELECT TOP (1) JobId FROM JobPortal.JobView WHERE AccountId = @A1 ORDER BY ViewedAt, JobId);
PRINT N'S7 ActionId 3 of J2:';
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 3, @AccountId = @A1, @Id = @J2;
SET @Case = N'S7 Recently Viewed cap: 50 rows, J2 the newest, the oldest deleted';
SELECT @Got = CONCAT(COUNT(1), N' rows') FROM JobPortal.JobView WHERE AccountId = @A1;
SET @Ok = CASE WHEN @Got = N'50 rows' AND (SELECT TOP (1) JobId FROM JobPortal.JobView WHERE AccountId = @A1 ORDER BY ViewedAt DESC) = @J2
                AND NOT EXISTS (SELECT 1 FROM JobPortal.JobView WHERE AccountId = @A1 AND JobId = @Oldest) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- S8 to S11 the lists, printed (two result sets each: the page, then TotalCount)
PRINT N'S8 ActionId 1 filters (four result sets; the last: the hiring dioceses of visible jobs, none for organization jobs):';
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 1, @AccountId = @A1;
PRINT N'S9 ActionId 2 search "JP4 S J", employment type [2], sort 2 (expected: J2 only, TotalCount 1):';
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @A1, @Search = N'JP4 S J', @EmploymentTypeIds = N'[2]', @SortBy = '2', @PageNumber = 1, @PageSize = 5;
PRINT N'S9 ActionId 2 search "JP4 S J", malformed list "[x" (expected: no row, TotalCount 0):';
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @A1, @Search = N'JP4 S J', @EmploymentTypeIds = N'[x', @PageNumber = 1, @PageSize = 5;
PRINT N'S10 ActionId 2 search "JP4 S J", sort 3 title (expected: J1, J2, J6, TotalCount 3):';
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 2, @AccountId = @A1, @Search = N'JP4 S J', @SortBy = '3', @PageNumber = 1, @PageSize = 5;
PRINT N'S11 ActionId 5 employer jobs page 2 of 20 (expected: 20 rows, TotalCount 53):';
EXEC JobPortal.usp_JobSearch_Manage @ActionId = 5, @AccountId = @A1, @UnitKind = 3, @UnitId = 990401, @PageNumber = 2, @PageSize = 20;
SET @Pass += 1; PRINT N'PASS S8 to S11 the lists run (result sets above, read in TEST.md)';

-- S12 an unknown ActionId THROWs 50001
SET @Case = N'S12 unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_JobSearch_Manage @ActionId = 8, @AccountId = @A1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
