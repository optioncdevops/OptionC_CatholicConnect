-- Database test of script 692 (Job Portal phase JP1a, security review fixes of JobPortal.usp_Job_Manage). Cases G1 to G7 of
-- .claude/phases/JobPortal/phase-1a-job-post/TEST.md. Fictional rows (e-mails at example.invalid, an institution named "JP1A Review Institution") are created
-- inside one transaction that is rolled back at the end, so nothing stays (also the institution and category switched off for a case).
-- Run: sqlcmd -C -I -b -i db-test-692-review-fixes.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(200), @Ok bit;
DECLARE @R TABLE (Result int, F1 nvarchar(150) NULL, F2 nvarchar(150) NULL, F3 nvarchar(150) NULL);
DECLARE @Parish int, @Diocese int;
SELECT TOP (1) @Parish = Id, @Diocese = DioceseId FROM dbo.Parish WHERE IsDeleted = 0 AND VicariateId IS NOT NULL ORDER BY Id;

-- a parish Admin (Parish Poster) and an institution the parish sponsors
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@Diocese, @Parish, N'jp1a-review@example.invalid', 0x00, N'Review', N'Poster', 1, 1, 0, 0);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, ParishId, IsAdult, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, u.PrimaryRoleId, 3, u.DioceseId, u.ParishId, 1, SYSUTCDATETIME()
FROM dbo.UserDetails AS u WHERE u.Email = N'jp1a-review@example.invalid';
DECLARE @P int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp1a-review@example.invalid');
INSERT INTO dbo.Institution (InstitutionTypeId, Name, SponsorKind, DioceseId, SponsorParishId, IsActive, IsDeleted)
VALUES ((SELECT TOP (1) Id FROM dbo.InstitutionType ORDER BY Id), N'JP1A Review Institution', 2, @Diocese, @Parish, 1, 0);
DECLARE @Inst int = (SELECT Id FROM dbo.Institution WHERE Name = N'JP1A Review Institution');
DECLARE @Category int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Closing date = DATEADD(DAY, 30, CAST(SYSUTCDATETIME() AS date));
DECLARE @Job int, @Copy int, @Open int;

-- two Drafts: one for the institution, one for the parish itself
INSERT INTO @R (Result)
EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @P, @HiringKind = 4, @HiringId = @Inst, @Title = N'JP1A Review Teacher', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>Teach.</p>', @WorkplaceTypeId = 1, @Location = N'Somewhere', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @Job = Result FROM @R; DELETE FROM @R;
INSERT INTO @R (Result)
EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @P, @HiringKind = 2, @HiringId = @Parish, @Title = N'JP1A Review Secretary', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>Office.</p>', @WorkplaceTypeId = 1, @Location = N'Somewhere', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @Open = Result FROM @R; DELETE FROM @R;

-- G1 the sponsorship ends (institution inactive): publish -3 and duplicate -3, nothing written
UPDATE dbo.Institution SET IsActive = 0 WHERE Id = @Inst;
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @P, @Id = @Job;
INSERT INTO @R (Result, F1, F2, F3) EXEC JobPortal.usp_Job_Manage @ActionId = 9, @AccountId = @P, @Id = @Job;
SET @Case = N'G1 hiring unit no longer allowed: publish -3, duplicate -3';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'-3,-3' AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND Status = 1)
                AND (SELECT COUNT(1) FROM JobPortal.Job WHERE Title = N'JP1A Review Teacher') = 1 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- G2 the category is switched off: publish -6 and duplicate -6
UPDATE dbo.Institution SET IsActive = 1 WHERE Id = @Inst;
UPDATE dbo.InstitutionRoleCategory SET IsActive = 0 WHERE Id = @Category;
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @P, @Id = @Job;
INSERT INTO @R (Result, F1, F2, F3) EXEC JobPortal.usp_Job_Manage @ActionId = 9, @AccountId = @P, @Id = @Job;
SET @Case = N'G2 category no longer active: publish -6, duplicate -6';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'-6,-6' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END
UPDATE dbo.InstitutionRoleCategory SET IsActive = 1 WHERE Id = @Category;

-- G3 duplicate after a rename takes the current hiring name
UPDATE dbo.Institution SET Name = N'JP1A Review Institution Renamed' WHERE Id = @Inst;
INSERT INTO @R (Result, F1, F2, F3) EXEC JobPortal.usp_Job_Manage @ActionId = 9, @AccountId = @P, @Id = @Job;
SELECT @Copy = Result FROM @R; DELETE FROM @R;
SET @Case = N'G3 duplicate: a new Draft with the current hiring name';
SET @Ok = CASE WHEN @Copy > @Job AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Copy AND Status = 1 AND HiringName = N'JP1A Review Institution Renamed') THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- G4 publish the institution job, close it, end the sponsorship: reopen -3
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @P, @Id = @Job;
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 7, @AccountId = @P, @Id = @Job;
UPDATE dbo.Institution SET IsActive = 0 WHERE Id = @Inst;
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 8, @AccountId = @P, @Id = @Job, @ClosingDate = @Closing;
SET @Case = N'G4 publish 1, close 1, reopen for an ended sponsorship -3';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'1,1,-3' AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND Status = 3) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END
UPDATE dbo.Institution SET IsActive = 1 WHERE Id = @Inst;

-- G5 a Closed job keeps its files: cover -4, file -4, removal -4
INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Job_Manage @ActionId = 10, @AccountId = @P, @Id = @Job, @FileName = N'x.png';
INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Job_Manage @ActionId = 11, @AccountId = @P, @Id = @Job, @FileName = N'x.pdf', @FileTitle = N'x.pdf';
INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Job_Manage @ActionId = 10, @AccountId = @P, @Id = @Job, @FileName = NULL;
SET @Case = N'G5 Closed job: cover -4, file -4, removal -4';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'-4,-4,-4' AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Job AND CoverFileName IS NULL AND DescriptionFileName IS NULL) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- G6 an Open job still takes a cover (1)
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @P, @Id = @Open;
INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Job_Manage @ActionId = 10, @AccountId = @P, @Id = @Open, @FileName = N'open.png';
SET @Case = N'G6 Open job: publish 1, cover 1';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'1,1' AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Open AND CoverFileName = N'open.png') THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- G7 an Open job whose closing date has passed counts as Closed: cover -4
UPDATE JobPortal.Job SET ClosingDate = DATEADD(DAY, -3, CAST(SYSUTCDATETIME() AS date)) WHERE Id = @Open;
INSERT INTO @R (Result, F1) EXEC JobPortal.usp_Job_Manage @ActionId = 10, @AccountId = @P, @Id = @Open, @FileName = N'late.png';
SET @Case = N'G7 closing date passed: cover -4';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -4 AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Open AND CoverFileName = N'open.png') THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
PRINT CONCAT(N'db-test-692: ', @Pass, N' passed, ', @Fail, N' failed (rolled back).');
IF @Fail > 0 THROW 50000, N'db-test-692 failed.', 1;
