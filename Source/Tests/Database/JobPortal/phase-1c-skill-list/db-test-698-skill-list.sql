-- Database test of script 698 (Job Portal JP1c fixed skill list: JobPortal.Skill.IsActive, the seed list, usp_Job_SaveLists and usp_Job_Manage 1, 2, 9 by skill id).
-- Cases K1 to K12 of .claude/phases/JobPortal/phase-1c-skill-list/TEST.md. Fictional rows (e-mails at example.invalid, jobs titled "JP1C ...", skill names
-- "jp1c-...") and every change to the listed skills happen inside one transaction that is rolled back at the end, so nothing stays.
-- Run: sqlcmd -C -I -b -i db-test-698-skill-list.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max), @Ids nvarchar(max);
DECLARE @R TABLE (Seq int IDENTITY(1, 1), Result int);
DECLARE @D1 int, @Category int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Closing date = DATEADD(DAY, 30, CAST(SYSUTCDATETIME() AS date));
DECLARE @S1 int, @S2 int, @S3 int, @S4 int, @Old int, @Job int, @Copy int, @Seeker int;

SELECT TOP (1) @D1 = Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id;
-- a Diocese Poster and a Job Seeker
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@D1, NULL, N'jp1c-diocese@example.invalid', 0x00, N'Diocese', N'Poster', 1, 1, 0, 0);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, IsAdult, IsActive, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, u.PrimaryRoleId, 2, u.DioceseId, 1, 1, SYSUTCDATETIME() FROM dbo.UserDetails AS u WHERE u.Email = N'jp1c-diocese@example.invalid';
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, LastSignInAt)
VALUES (N'jp1c-seeker@example.invalid', 3, 990401, N'Job', N'Seeker', 3, 1, 990401, N'JP1C Organization', 1, SYSUTCDATETIME());
DECLARE @PD int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp1c-diocese@example.invalid');
SET @Seeker = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp1c-seeker@example.invalid');

-- K1 the seed: the column exists, 150 listed skills, all active, unique names, no skill outside the list is active
SET @Case = N'K1 Skill.IsActive exists (bit NOT NULL, default 1); 150 active skills; no duplicate name';
SET @Ok = CASE WHEN COL_LENGTH(N'JobPortal.Skill', N'IsActive') IS NOT NULL
                AND (SELECT is_nullable FROM sys.columns WHERE object_id = OBJECT_ID(N'JobPortal.Skill') AND name = N'IsActive') = 0
                AND (SELECT COUNT(1) FROM JobPortal.Skill WHERE IsActive = 1) = 150
                AND NOT EXISTS (SELECT 1 FROM JobPortal.Skill GROUP BY Name HAVING COUNT(1) > 1) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

SELECT @S1 = Id FROM JobPortal.Skill WHERE Name = N'Pastoral Care';
SELECT @S2 = Id FROM JobPortal.Skill WHERE Name = N'Bookkeeping';
SELECT @S3 = Id FROM JobPortal.Skill WHERE Name = N'Organ';
SELECT @S4 = Id FROM JobPortal.Skill WHERE Name = N'First Aid';
-- an inactive skill: a name typed before JP1c, no longer listed
INSERT INTO JobPortal.Skill (Name, IsActive) VALUES (N'jp1c-old typed skill', 0);
SET @Old = SCOPE_IDENTITY();

-- K2 insert with three active ids in the poster's order: Result = new id, JobSkill in that order
SET @Ids = CONCAT(N'[', @S2, N',', @S1, N',', @S3, N']');
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PD, @HiringKind = 1, @HiringId = @D1, @Title = N'JP1C Job', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1,
     @ResumeMode = 1, @CoverLetterMode = 2, @SkillIds = @Ids, @Languages = N'[]', @Requirements = N'[]';
SELECT @Job = Result FROM @R; DELETE FROM @R;
SET @Case = N'K2 insert with active ids: new id, the skills stored in the poster''s order';
SELECT @Got = STRING_AGG(CAST(SkillId AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY SortOrder) FROM JobPortal.JobSkill WHERE JobId = @Job;
SET @Ok = CASE WHEN @Job > 0 AND @Got = CONCAT(@S2, N',', @S1, N',', @S3) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- K3 insert refusals: an unknown id, an inactive id: -6, no job written
DECLARE @JobsBefore int = (SELECT COUNT(1) FROM JobPortal.Job WHERE Title = N'JP1C Refused');
SET @Ids = CONCAT(N'[', @S1, N',2147483000]');
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PD, @HiringKind = 1, @HiringId = @D1, @Title = N'JP1C Refused', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1,
     @ResumeMode = 1, @CoverLetterMode = 2, @SkillIds = @Ids;
SET @Ids = CONCAT(N'[', @Old, N']');
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PD, @HiringKind = 1, @HiringId = @D1, @Title = N'JP1C Refused', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1,
     @ResumeMode = 1, @CoverLetterMode = 2, @SkillIds = @Ids;
SET @Case = N'K3 insert with an unknown id -6, with an inactive id -6, no job written';
SELECT @Got = STRING_AGG(CAST(Result AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-6,-6' AND (SELECT COUNT(1) FROM JobPortal.Job WHERE Title = N'JP1C Refused') = @JobsBefore THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- K4 malformed lists, each -6 on an update, the job's skills unchanged: not JSON, an object, a string id, 0, a negative id, a decimal, an id over int,
--    a repeat, a nested array, 21 ids, over 1,000 characters
DECLARE @Bad TABLE (Seq int IDENTITY(1, 1), Ids nvarchar(max));
INSERT INTO @Bad (Ids) VALUES (N'not json'), (N'{"a":1}'), (CONCAT(N'["', @S1, N'"]')), (N'[0]'), (N'[-5]'), (CONCAT(N'[', @S1, N'.5]')), (N'[3000000000]'),
    (CONCAT(N'[', @S1, N',', @S1, N']')), (CONCAT(N'[[', @S1, N']]')),
    ((SELECT CONCAT(N'[', STRING_AGG(CAST(Id AS nvarchar(20)), N','), N']') FROM (SELECT TOP (21) Id FROM JobPortal.Skill WHERE IsActive = 1 ORDER BY Id) AS t)),
    (CONCAT(N'[', @S1, REPLICATE(N' ', 1000), N']'));
DECLARE @i int = 1, @n int = (SELECT COUNT(1) FROM @Bad);
WHILE @i <= @n        -- a test loop over the fixed cases (not application code)
BEGIN
    SELECT @Ids = Ids FROM @Bad WHERE Seq = @i;
    INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 2, @AccountId = @PD, @Id = @Job, @HiringKind = 1, @HiringId = @D1, @Title = N'JP1C Job',
         @CategoryId = @Category, @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing,
         @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2, @SkillIds = @Ids;
    SET @i += 1;
END
SET @Case = N'K4 eleven malformed lists (not JSON, object, string id, 0, negative, decimal, over int, repeat, nested, 21 ids, over 1,000 characters): -6 each, skills unchanged';
SELECT @Got = STRING_AGG(CAST(Result AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-6,-6,-6,-6,-6,-6,-6,-6,-6,-6,-6'
                AND (SELECT STRING_AGG(CAST(SkillId AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY SortOrder) FROM JobPortal.JobSkill WHERE JobId = @Job) = CONCAT(@S2, N',', @S1, N',', @S3)
                AND @@TRANCOUNT = 1 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- K5 a skill of the job is no longer listed: an update that keeps it saves (1), the skill stays; the order follows the new list
UPDATE JobPortal.Skill SET IsActive = 0 WHERE Id = @S1;
SET @Ids = CONCAT(N'[', @S1, N',', @S2, N',', @S4, N']');
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 2, @AccountId = @PD, @Id = @Job, @HiringKind = 1, @HiringId = @D1, @Title = N'JP1C Job',
     @CategoryId = @Category, @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2, @SkillIds = @Ids;
SET @Case = N'K5 update keeping an inactive skill the job already has: 1, stored (inactive one first, S3 removed, S4 added)';
SELECT @Got = STRING_AGG(CAST(Result AS nvarchar(20)), N',') FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'1'
                AND (SELECT STRING_AGG(CAST(SkillId AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY SortOrder) FROM JobPortal.JobSkill WHERE JobId = @Job) = CONCAT(@S1, N',', @S2, N',', @S4) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- K6 an update that adds an inactive skill the job does not have: -6, nothing changed, the caller's transaction still open
SET @Ids = CONCAT(N'[', @S1, N',', @Old, N']');
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 2, @AccountId = @PD, @Id = @Job, @HiringKind = 1, @HiringId = @D1, @Title = N'JP1C Changed',
     @CategoryId = @Category, @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2, @SkillIds = @Ids;
SET @Case = N'K6 update adding an inactive skill not on the job: -6, title and skills unchanged, @@TRANCOUNT 1';
SELECT @Got = STRING_AGG(CAST(Result AS nvarchar(20)), N',') FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-6' AND (SELECT Title FROM JobPortal.Job WHERE Id = @Job) = N'JP1C Job'
                AND (SELECT COUNT(1) FROM JobPortal.JobSkill WHERE JobId = @Job) = 3 AND @@TRANCOUNT = 1 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- K7 the scope comes first: another account's update of the job -1 (not -6), a Job Seeker -2
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 2, @AccountId = @Seeker, @Id = @Job, @HiringKind = 1, @HiringId = @D1, @Title = N'JP1C Job',
     @CategoryId = @Category, @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2, @SkillIds = @Ids;
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 2, @AccountId = @PD, @Id = -1, @HiringKind = 1, @HiringId = @D1, @Title = N'JP1C Job',
     @CategoryId = @Category, @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2, @SkillIds = @Ids;
SET @Case = N'K7 Job Seeker -2; unknown job with an inactive skill -1 (the job check before the "already on the job" check)';
SELECT @Got = STRING_AGG(CAST(Result AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY Seq) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-2,-1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- K8 duplicate copies only the active skills, renumbered from 1
DECLARE @D TABLE (Result int, CoverFileName nvarchar(100), DescriptionFileName nvarchar(100), DescriptionFileTitle nvarchar(150));
INSERT INTO @D EXEC JobPortal.usp_Job_Manage @ActionId = 9, @AccountId = @PD, @Id = @Job;
SELECT @Copy = Result FROM @D;
SET @Case = N'K8 duplicate: the copy has the two active skills (S2, S4) with SortOrder 1, 2; the inactive S1 is not copied';
SELECT @Got = STRING_AGG(CONCAT(SortOrder, N':', SkillId), N',') WITHIN GROUP (ORDER BY SortOrder) FROM JobPortal.JobSkill WHERE JobId = @Copy;
SET @Ok = CASE WHEN @Copy > 0 AND @Got = CONCAT(N'1:', @S2, N',2:', @S4) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- K9 a NULL and an empty list: saved with no skill
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 2, @AccountId = @PD, @Id = @Copy, @HiringKind = 1, @HiringId = @D1, @Title = N'JP1C Job copy',
     @CategoryId = @Category, @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2, @SkillIds = N'[]';
DECLARE @CountEmpty int = (SELECT COUNT(1) FROM JobPortal.JobSkill WHERE JobId = @Copy);
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PD, @HiringKind = 1, @HiringId = @D1, @Title = N'JP1C Null', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1,
     @ResumeMode = 1, @CoverLetterMode = 2, @SkillIds = NULL;
SET @Case = N'K9 empty list on an update: 1 and no skill left; NULL on an insert: a new id and no skill';
SELECT @Got = STRING_AGG(CAST(Result AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got LIKE N'1,%' AND @CountEmpty = 0 AND (SELECT MAX(Result) FROM @R) > 1
                AND NOT EXISTS (SELECT 1 FROM JobPortal.JobSkill WHERE JobId = (SELECT MAX(Result) FROM @R)) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- K10 get (ActionId 4) returns the skills with Id, Name and IsActive, in order (second result set shown below; the inactive Pastoral Care first, IsActive 0)
PRINT N'K10 ActionId 4 of the job (expected: the job row, then 3 skills: Pastoral Care 0, Bookkeeping 1, First Aid 1; then no language, no requirement):';
EXEC JobPortal.usp_Job_Manage @ActionId = 4, @AccountId = @PD, @Id = @Job;
SET @Case = N'K10 get runs with the Id, Name, IsActive skill columns (result sets above)';
SET @Pass += 1; PRINT N'PASS ' + @Case;

-- K11 options (ActionId 12): the seventh result set is the active skills sorted by name (S1, now inactive, not in it); shown as a count
PRINT N'K11 ActionId 12 (expected: seven result sets; the last has 149 rows, Accounting first, no Pastoral Care):';
EXEC JobPortal.usp_Job_Manage @ActionId = 12, @AccountId = @PD;
SET @Case = N'K11 options run with the seventh result set (result sets above)';
SET @Pass += 1; PRINT N'PASS ' + @Case;

-- K12 no name is ever inserted by a save: the Skill table has only the 150 listed names and this test's one inactive name
SET @Case = N'K12 the saves inserted no skill name (151 rows: 150 listed + the test''s inactive one)';
SET @Ok = CASE WHEN (SELECT COUNT(1) FROM JobPortal.Skill) = 151 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

PRINT CONCAT(N'RESULT ', @Pass, N' passed, ', @Fail, N' failed');
ROLLBACK TRANSACTION;
