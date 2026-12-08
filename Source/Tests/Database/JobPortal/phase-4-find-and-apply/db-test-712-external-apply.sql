-- Database test of script 712 (Job Portal JP4: JobPortal.usp_ExternalApply_Manage).
-- Cases X1 to X6 of .claude/phases/JobPortal/phase-4-find-and-apply/TEST.md. Fictional rows (e-mails at example.invalid, titles "JP4 ...", organization ids
-- 990441 and 990442) inside one transaction that is rolled back at the end.
-- Run: sqlcmd -C -I -b -i db-test-712-external-apply.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Dio int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int, Url nvarchar(500));

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp4-x-poster@example.invalid', 3, 990441, N'JP4', N'Poster', 3, 4, 990441, N'JP4 Org X', 1, 1, SYSUTCDATETIME()),
       (N'jp4-x-seeker@example.invalid', 3, 990442, N'JP4', N'Seeker', 3, 1, 990442, N'JP4 Seekers X', 1, 1, SYSUTCDATETIME()),
       (N'jp4-x-other@example.invalid', 3, 990443, N'JP4', N'Other', 3, 1, 990442, N'JP4 Seekers X', 1, 1, SYSUTCDATETIME());
DECLARE @AP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-x-poster@example.invalid'),
        @A1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-x-seeker@example.invalid'),
        @A2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-x-other@example.invalid');

-- E1 external Open Everyone; E2 Easy Apply; E3 external hidden (diocese audience)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, CreatedBy)
VALUES (3, 990441, 3, 990441, N'JP4 Org X', N'JP4 X E1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 2, N'https://example.invalid/jobs/1', @AP),
       (3, 990441, 3, 990441, N'JP4 Org X', N'JP4 X E2', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, NULL, @AP),
       (3, 990441, 3, 990441, N'JP4 Org X', N'JP4 X E3', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 2, N'https://example.invalid/jobs/3', @AP);
DECLARE @E1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 X E1'), @E2 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 X E2'),
        @E3 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 X E3');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@E1, 0, 0), (@E2, 0, 0), (@E3, 1, @Dio);

-- X1 open the link: 1 with the URL; three clicks of A1 and one of A2 -> ClickCount 3 and 1, ExternalClickCount 2 (people, not clicks)
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 1, @AccountId = @A1, @JobId = @E1;
UPDATE JobPortal.ExternalApply SET FirstClickAt = DATEADD(MINUTE, -5, FirstClickAt), LastClickAt = DATEADD(MINUTE, -5, LastClickAt) WHERE AccountId = @A1 AND JobId = @E1;
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 1, @AccountId = @A1, @JobId = @E1;
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 1, @AccountId = @A1, @JobId = @E1;
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 1, @AccountId = @A2, @JobId = @E1;
SET @Case = N'X1 open link: 1 + URL x4; A1 ClickCount 3, first click kept, last click newer; ExternalClickCount 2';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N' ', MAX(Url)) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,1,1,1 https://example.invalid/jobs/1'
                AND (SELECT ClickCount FROM JobPortal.ExternalApply WHERE AccountId = @A1 AND JobId = @E1) = 3
                AND (SELECT CASE WHEN LastClickAt > FirstClickAt THEN 1 ELSE 0 END FROM JobPortal.ExternalApply WHERE AccountId = @A1 AND JobId = @E1) = 1
                AND (SELECT ClickCount FROM JobPortal.ExternalApply WHERE AccountId = @A2 AND JobId = @E1) = 1
                AND (SELECT ExternalClickCount FROM JobPortal.Job WHERE Id = @E1) = 2 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- X2 not found: an Easy Apply job, a hidden job, an unknown id -> -1 and no row; not a seeker (the poster) -> -2
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 1, @AccountId = @A1, @JobId = @E2;
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 1, @AccountId = @A1, @JobId = @E3;
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 1, @AccountId = @A1, @JobId = 999999999;
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 1, @AccountId = @AP, @JobId = @E1;
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 2, @AccountId = @AP, @JobId = @E1, @Applied = 1;
SET @Case = N'X2 Easy Apply, hidden, unknown -1 x3 (no URL); poster -2 x2; no row written';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N' ', ISNULL(MAX(Url), N'no url')) FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-1,-1,-2,-2 no url' AND NOT EXISTS (SELECT 1 FROM JobPortal.ExternalApply WHERE JobId IN (@E2, @E3) OR AccountId = @AP) THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- X3 "I applied" without a click: -9
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 2, @AccountId = @A1, @JobId = @E2, @Applied = 1;
SET @Case = N'X3 I applied without a click -9';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') FROM @R;
SET @Ok = CASE WHEN @Got = N'-9' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- X4 set "I applied": 1, AppliedAt set; set again keeps the first time; after the job closes it can still be marked (own record)
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 2, @AccountId = @A1, @JobId = @E1, @Applied = 1;
UPDATE JobPortal.ExternalApply SET AppliedAt = DATEADD(MINUTE, -1, AppliedAt) WHERE AccountId = @A1 AND JobId = @E1;
DECLARE @At datetime2(3) = (SELECT AppliedAt FROM JobPortal.ExternalApply WHERE AccountId = @A1 AND JobId = @E1);
UPDATE JobPortal.Job SET Status = 3 WHERE Id = @E1;
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 2, @AccountId = @A1, @JobId = @E1, @Applied = 1;
SET @Case = N'X4 I applied 1, again 1 (time kept, also after the job closed)';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,1' AND @At IS NOT NULL AND (SELECT AppliedAt FROM JobPortal.ExternalApply WHERE AccountId = @A1 AND JobId = @E1) = @At THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- X5 clear "I applied": 1, AppliedAt NULL; the click row stays; the closed job's link is not answered any more (-1)
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 2, @AccountId = @A1, @JobId = @E1, @Applied = 0;
INSERT INTO @R (Result, Url) EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 1, @AccountId = @A1, @JobId = @E1;
SET @Case = N'X5 clear 1 (AppliedAt NULL, row kept); the closed job''s link -1';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-1' AND EXISTS (SELECT 1 FROM JobPortal.ExternalApply WHERE AccountId = @A1 AND JobId = @E1 AND AppliedAt IS NULL AND ClickCount = 3) THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- X6 an unknown ActionId THROWs 50001
SET @Case = N'X6 unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_ExternalApply_Manage @ActionId = 3, @AccountId = @A1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
