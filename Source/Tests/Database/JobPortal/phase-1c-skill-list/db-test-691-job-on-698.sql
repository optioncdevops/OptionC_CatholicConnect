-- Port of phase-1a-job-post/db-test-691-job.sql to the skill-id contract of script 698 (JP1c): the same cases C1 to C24, unchanged except the skill
-- arguments: @Skills (names) became @SkillIds (ids of listed skills). C3 sends two listed skill ids (a repeated name can no longer be sent: a repeated id is -6,
-- db-test-698 K4); C8 sends one. The original file is kept as the test of the 691 contract (it now stops at C3: "@Skills is not a parameter").
-- (original header) Database test of script 691 (Job Portal phase JP1a): JobPortal.usp_Job_Manage, usp_Employer_Manage, fn_PosterUnit, fn_PosterHiringUnit, usp_Job_SaveLists.
-- Cases C1 to C24 of .claude/phases/JobPortal/phase-1a-job-post/TEST.md. Fictional rows (e-mails at example.invalid, an institution named "JP1A Test
-- Institution") are created inside one transaction that is rolled back at the end, so nothing stays. The THROW case is last: under XACT_ABORT it dooms the
-- transaction. Run: sqlcmd -C -I -b -i db-test-691-job.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(200), @Ok bit;
DECLARE @SkillA int = (SELECT MIN(Id) FROM JobPortal.Skill WHERE IsActive = 1), @SkillB int = (SELECT MAX(Id) FROM JobPortal.Skill WHERE IsActive = 1), @SkillIds nvarchar(100);
DECLARE @R TABLE (Result int, F1 nvarchar(150) NULL, F2 nvarchar(150) NULL, F3 nvarchar(150) NULL);
DECLARE @Parish int, @OtherParish int, @Diocese int;
SELECT TOP (1) @Parish = Id, @Diocese = DioceseId FROM dbo.Parish WHERE IsDeleted = 0 AND VicariateId IS NOT NULL ORDER BY Id;
SELECT TOP (1) @OtherParish = Id FROM dbo.Parish WHERE IsDeleted = 0 AND Id <> @Parish ORDER BY Id;

-- three source users and their Job Portal accounts: a parish Admin (Parish Poster), a diocese Admin (Diocese Poster), a parish staff member (Job Seeker)
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@Diocese, @Parish, N'jp1a-parish@example.invalid', 0x00, N'Parish', N'Poster', 1, 1, 0, 0),
       (@Diocese, NULL, N'jp1a-diocese@example.invalid', 0x00, N'Diocese', N'Poster', 1, 1, 0, 0),
       (@Diocese, @Parish, N'jp1a-seeker@example.invalid', 0x00, N'Job', N'Seeker', 7, 1, 0, 0);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, ParishId, IsAdult, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, u.PrimaryRoleId, CASE u.Email WHEN N'jp1a-parish@example.invalid' THEN 3 WHEN N'jp1a-diocese@example.invalid' THEN 2 ELSE 1 END,
       u.DioceseId, u.ParishId, 1, SYSUTCDATETIME()
FROM dbo.UserDetails AS u WHERE u.Email LIKE N'jp1a-%@example.invalid';
DECLARE @P int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp1a-parish@example.invalid');
DECLARE @D int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp1a-diocese@example.invalid');
DECLARE @S int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp1a-seeker@example.invalid');

-- an institution the parish sponsors, and one of another parish
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, SponsorParishId, IsActive, IsDeleted)
VALUES ((SELECT TOP (1) Id FROM dbo.InstitutionType ORDER BY Id), N'JP1A Test Institution', 2, @Diocese, @Parish, 1, 0),
       ((SELECT TOP (1) Id FROM dbo.InstitutionType ORDER BY Id), N'JP1A Other Institution', 2, @Diocese, @OtherParish, 1, 0);
DECLARE @Inst int = (SELECT Id FROM dbo.Institution WHERE Name = N'JP1A Test Institution');
DECLARE @OtherInst int = (SELECT Id FROM dbo.Institution WHERE Name = N'JP1A Other Institution');
DECLARE @Closing date = DATEADD(DAY, 30, CAST(SYSUTCDATETIME() AS date));
DECLARE @Job int, @Copy int;

-- C1 hiring units of the parish Poster: the parish first, then the sponsored institution, not the other parish's institution
SET @Case = N'C1 hiring units: own parish first, own institution, not another parish''s';
SET @Ok = CASE WHEN (SELECT TOP (1) HiringKind FROM JobPortal.fn_PosterHiringUnit(@P) ORDER BY SortGroup) = 2
                AND EXISTS (SELECT 1 FROM JobPortal.fn_PosterHiringUnit(@P) WHERE HiringKind = 4 AND HiringId = @Inst)
                AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_PosterHiringUnit(@P) WHERE HiringKind = 4 AND HiringId = @OtherInst) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C2 a Job Seeker has no posting unit and no hiring unit
SET @Case = N'C2 a Job Seeker has no posting unit';
SET @Ok = CASE WHEN NOT EXISTS (SELECT 1 FROM JobPortal.fn_PosterUnit(@S)) AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_PosterHiringUnit(@S)) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C3 insert a Draft for the sponsored institution: lists saved (two listed skill ids), the Curia office of a parish job is dropped
SET @SkillIds = CONCAT(N'[', @SkillA, N',', @SkillB, N']');
INSERT INTO @R (Result)
EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @P, @HiringKind = 4, @HiringId = @Inst, @CuriaOffice = N'Chancery', @Title = N'JP1A Teacher',
     @CategoryId = 3, @EmploymentTypeId = 1, @Openings = 2, @AboutRole = N'<p>Teach.</p>', @WorkplaceTypeId = 1, @Location = N'Somewhere', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ApplyUrl = N'https://example.invalid/apply', @ResumeMode = 1, @CoverLetterMode = 2,
     @SkillIds = @SkillIds, @Languages = N'["English", "Spanish"]', @Requirements = N'["Safe environment training", " "]';
SELECT @Job = Result FROM @R; DELETE FROM @R;
SET @Case = N'C3 insert a Draft with its lists';
SET @Ok = CASE WHEN @Job > 0
                AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND Status = 1 AND OwnerKind = 2 AND OwnerId = @Parish AND HiringName = N'JP1A Test Institution'
                                                           AND CuriaOffice IS NULL AND ApplyUrl IS NULL AND CreatedBy = @P)
                AND (SELECT COUNT(1) FROM JobPortal.JobSkill WHERE JobId = @Job) = 2
                AND (SELECT COUNT(1) FROM JobPortal.JobLanguage WHERE JobId = @Job) = 2
                AND (SELECT COUNT(1) FROM JobPortal.JobRequirement WHERE JobId = @Job) = 1 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C4 hiring for another parish's institution is refused (-3)
INSERT INTO @R (Result)
EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @P, @HiringKind = 4, @HiringId = @OtherInst, @Title = N'JP1A X', @CategoryId = 3, @EmploymentTypeId = 1,
     @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'x', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SET @Case = N'C4 another parish''s institution answers -3';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -3 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C5 a Job Seeker cannot insert (-2)
INSERT INTO @R (Result)
EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @S, @HiringKind = 2, @HiringId = @Parish, @Title = N'JP1A X', @CategoryId = 3, @EmploymentTypeId = 1,
     @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'x', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SET @Case = N'C5 a Job Seeker answers -2';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -2 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C6 an unknown category or lookup is refused (-6)
INSERT INTO @R (Result)
EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @P, @HiringKind = 2, @HiringId = @Parish, @Title = N'JP1A X', @CategoryId = -5, @EmploymentTypeId = 1,
     @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'x', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SET @Case = N'C6 an unknown category answers -6';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -6 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C7 the diocese Poster cannot update the parish's job (-1: another unit's job is not found)
INSERT INTO @R (Result)
EXEC JobPortal.usp_Job_Manage @ActionId = 2, @AccountId = @D, @Id = @Job, @HiringKind = 1, @HiringId = @Diocese, @Title = N'JP1A Stolen', @CategoryId = 3,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'x', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SET @Case = N'C7 another unit''s job answers -1 and is unchanged';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -1 AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND Title = N'JP1A Teacher') THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C8 update by the parish Poster: fields and lists replaced, external link kept with method 2
SET @SkillIds = CONCAT(N'[', @SkillB, N']');
INSERT INTO @R (Result)
EXEC JobPortal.usp_Job_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @HiringKind = 2, @HiringId = @Parish, @Title = N'JP1A Music Teacher', @CategoryId = 3,
     @EmploymentTypeId = 2, @Openings = 1, @AboutRole = N'<p>Teach music.</p>', @WorkplaceTypeId = 2, @Location = N'Parish hall', @SalaryFrom = 20, @SalaryTo = 30,
     @CurrencyCode = 'USD', @SalaryPer = 1, @ShowSalary = 1, @ClosingDate = @Closing, @ApplyMethod = 2, @ApplyUrl = N'https://example.invalid/apply',
     @ResumeMode = 2, @CoverLetterMode = 3, @SkillIds = @SkillIds, @Languages = N'[]', @Requirements = N'["Choir experience", "Driver''s licence"]';
SET @Case = N'C8 update replaces the fields and the lists';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = 1
                AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND Title = N'JP1A Music Teacher' AND HiringKind = 2 AND ApplyMethod = 2 AND ApplyUrl IS NOT NULL
                                                           AND UpdatedBy = @P)
                AND (SELECT COUNT(1) FROM JobPortal.JobSkill WHERE JobId = @Job) = 1
                AND (SELECT COUNT(1) FROM JobPortal.JobLanguage WHERE JobId = @Job) = 0
                AND (SELECT COUNT(1) FROM JobPortal.JobRequirement WHERE JobId = @Job) = 2 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C9 publish with a closing date that has passed is refused (-5)
UPDATE JobPortal.Job SET ClosingDate = DATEADD(DAY, -3, CAST(SYSUTCDATETIME() AS date)) WHERE Id = @Job;
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @P, @Id = @Job;
SET @Case = N'C9 publish after the closing date answers -5 and stays a Draft';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -5 AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND Status = 1) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END
UPDATE JobPortal.Job SET ClosingDate = @Closing WHERE Id = @Job;

-- C10 publish on a future date: Scheduled; re-scheduling to now makes it Open
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @P, @Id = @Job, @PublishAt = '2099-01-01';
SET @Case = N'C10a a future date is refused when the closing date is earlier (-5)';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -5 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END
DECLARE @Later datetime2(3) = DATEADD(DAY, 5, SYSUTCDATETIME());
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @P, @Id = @Job, @PublishAt = @Later;
SET @Case = N'C10b publish on a future date makes it Scheduled';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = 1 AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND Status = 2 AND PublishAt > SYSUTCDATETIME()) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @P, @Id = @Job;
SET @Case = N'C10c a Scheduled job is published now';
-- PublishAt is datetime2(3): the stored "now" may round up by half a millisecond, so the check allows one second
SET @Ok = CASE WHEN (SELECT Result FROM @R) = 1 AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND Status = 2 AND PublishAt <= DATEADD(SECOND, 1, SYSUTCDATETIME())) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C11 publishing an Open job again is refused (-4)
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @P, @Id = @Job;
SET @Case = N'C11 publishing an Open job answers -4';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -4 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C12 an Open job cannot be deleted (-4)
INSERT INTO @R (Result, F1, F2) EXEC JobPortal.usp_Job_Manage @ActionId = 3, @AccountId = @P, @Id = @Job;
SET @Case = N'C12 deleting an Open job answers -4';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -4 AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND IsDeleted = 0) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C13 close, then close again (-4)
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 7, @AccountId = @P, @Id = @Job;
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 7, @AccountId = @P, @Id = @Job;
SET @Case = N'C13 close answers 1, a second close -4';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'1,-4' AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND Status = 3 AND ClosedAt IS NOT NULL) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C14 a Closed job cannot be updated (-4)
INSERT INTO @R (Result)
EXEC JobPortal.usp_Job_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @HiringKind = 2, @HiringId = @Parish, @Title = N'JP1A Edited', @CategoryId = 3,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'x', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SET @Case = N'C14 updating a Closed job answers -4';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -4 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C15 reopen with a past closing date (-5), then with a future one (Open again)
DECLARE @Past date = DATEADD(DAY, -2, CAST(SYSUTCDATETIME() AS date));
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 8, @AccountId = @P, @Id = @Job, @ClosingDate = @Past;
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 8, @AccountId = @P, @Id = @Job, @ClosingDate = @Closing;
SET @Case = N'C15 reopen: a past date -5, a future date 1';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'-5,1' AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND Status = 2 AND ClosedAt IS NULL) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C16 a job whose closing date has passed counts as Closed: it can be reopened, not closed
UPDATE JobPortal.Job SET ClosingDate = DATEADD(DAY, -3, CAST(SYSUTCDATETIME() AS date)) WHERE Id = @Job;
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 7, @AccountId = @P, @Id = @Job;
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 8, @AccountId = @P, @Id = @Job, @ClosingDate = @Closing;
SET @Case = N'C16 closing date passed: close -4, reopen 1';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'-4,1' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C17 cover photo: set, replace (the old name is returned), and the diocese Poster cannot touch it (-1)
INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Job_Manage @ActionId = 10, @AccountId = @P, @Id = @Job, @FileName = N'a.png';
INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Job_Manage @ActionId = 10, @AccountId = @P, @Id = @Job, @FileName = N'b.png';
INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Job_Manage @ActionId = 10, @AccountId = @D, @Id = @Job, @FileName = N'c.png';
SET @Case = N'C17 cover: set, replace with the old name, another unit -1';
SET @Ok = CASE WHEN (SELECT STRING_AGG(CONCAT(Result, ':', F1), ',') FROM @R) = N'1:,1:a.png,-1:' AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND CoverFileName = N'b.png') THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C18 job-description file with its title; removing it clears the title
INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Job_Manage @ActionId = 11, @AccountId = @P, @Id = @Job, @FileName = N'd.pdf', @FileTitle = N'Job description.pdf';
INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Job_Manage @ActionId = 11, @AccountId = @P, @Id = @Job, @FileName = NULL, @FileTitle = N'ignored';
SET @Case = N'C18 description file: set, remove returns the old name and clears the title';
SET @Ok = CASE WHEN (SELECT STRING_AGG(CONCAT(Result, ':', F1), ',') FROM @R) = N'1:,1:d.pdf'
                AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND DescriptionFileName IS NULL AND DescriptionFileTitle IS NULL) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C19 duplicate: a new Draft with the lists, without the files; the source's file names are returned for the API to copy
INSERT INTO @R (Result, F1, F2, F3) EXEC JobPortal.usp_Job_Manage @ActionId = 9, @AccountId = @P, @Id = @Job;
SELECT @Copy = Result FROM @R;
SET @Case = N'C19 duplicate: a Draft with the lists, no files, the source cover returned';
SET @Ok = CASE WHEN @Copy > @Job AND (SELECT F1 FROM @R) = N'b.png'
                AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Copy AND Status = 1 AND PublishAt IS NULL AND CoverFileName IS NULL AND Title = N'JP1A Music Teacher')
                AND (SELECT COUNT(1) FROM JobPortal.JobRequirement WHERE JobId = @Copy) = 2 AND (SELECT COUNT(1) FROM JobPortal.JobSkill WHERE JobId = @Copy) = 1 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C20 delete the Draft copy (soft), then it is not found
INSERT INTO @R (Result, F1, F2) EXEC JobPortal.usp_Job_Manage @ActionId = 3, @AccountId = @P, @Id = @Copy;
INSERT INTO @R (Result, F1, F2) EXEC JobPortal.usp_Job_Manage @ActionId = 3, @AccountId = @P, @Id = @Copy;
SET @Case = N'C20 delete a Draft: 1, then -1';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'1,-1' AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Copy AND IsDeleted = 1) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C21 the employer profile: a row before the first save, save, logo set and replaced; a Job Seeker answers -2 and gets no row
DECLARE @E TABLE (UnitKind tinyint, UnitId int, UnitName nvarchar(250), About nvarchar(max), Website nvarchar(255), LogoFileName nvarchar(100), UpdatedAt datetime2(3));
IF NOT EXISTS (SELECT 1 FROM JobPortal.Employer WHERE UnitKind = 2 AND UnitId = @Parish)
BEGIN
    INSERT INTO @E EXEC JobPortal.usp_Employer_Manage @ActionId = 1, @AccountId = @P;
    INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Employer_Manage @ActionId = 2, @AccountId = @P, @About = N'<p>About us</p>', @Website = N'https://example.invalid';
    INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Employer_Manage @ActionId = 3, @AccountId = @P, @LogoFileName = N'l1.png';
    INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Employer_Manage @ActionId = 3, @AccountId = @P, @LogoFileName = N'l2.png';
    INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Employer_Manage @ActionId = 2, @AccountId = @S, @About = N'x';
    INSERT INTO @E EXEC JobPortal.usp_Employer_Manage @ActionId = 1, @AccountId = @S;
    SET @Ok = CASE WHEN (SELECT COUNT(1) FROM @E) = 1 AND (SELECT UnitKind FROM @E) = 2 AND (SELECT About FROM @E) IS NULL
                    AND (SELECT STRING_AGG(CONCAT(Result, ':', F1), ',') FROM @R) = N'1:,1:,1:l1.png,-2:'
                    AND EXISTS (SELECT 1 FROM JobPortal.Employer WHERE UnitKind = 2 AND UnitId = @Parish AND About = N'<p>About us</p>' AND LogoFileName = N'l2.png') THEN 1 ELSE 0 END;
END
ELSE
    SET @Ok = 0;        -- the test needs a parish with no employer row: it never changes a real one
SET @Case = N'C21 employer profile: read, save, logo, Job Seeker refused';
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- C22 a locked source user stops the Poster at once (fn_AccountCurrent): no unit, the write answers -2
UPDATE dbo.UserDetails SET IsLocked = 1 WHERE Email = N'jp1a-parish@example.invalid';
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 7, @AccountId = @P, @Id = @Job;
SET @Case = N'C22 a locked source user answers -2';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -2 AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_PosterUnit(@P)) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END
UPDATE dbo.UserDetails SET IsLocked = 0 WHERE Email = N'jp1a-parish@example.invalid';

-- C23 a refusal inside the caller's transaction leaves that transaction open (the procedure commits its own empty transaction)
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @P, @Id = @Job;
SET @Case = N'C23 a refusal keeps the caller''s transaction';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -4 AND @@TRANCOUNT = 1 AND XACT_STATE() = 1 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

PRINT CONCAT(N'Result before C24: ', @Pass, N' passed, ', @Fail, N' failed.');

-- C24 an unknown ActionId ends in THROW 50001 (last: it dooms the transaction)
BEGIN TRY
    EXEC JobPortal.usp_Job_Manage @ActionId = 13, @AccountId = @P;
    SET @Fail += 1; PRINT N'FAIL C24 unknown ActionId did not throw';
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 50001 BEGIN SET @Pass += 1; PRINT N'PASS C24 unknown ActionId throws 50001'; END
    ELSE BEGIN SET @Fail += 1; PRINT N'FAIL C24 unknown ActionId threw ' + CAST(ERROR_NUMBER() AS nvarchar(20)); END
END CATCH

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
PRINT CONCAT(N'db-test-691-job-on-698: ', @Pass, N' passed, ', @Fail, N' failed (rolled back).');
IF @Fail > 0 THROW 50000, N'db-test-691-job-on-698 failed.', 1;
