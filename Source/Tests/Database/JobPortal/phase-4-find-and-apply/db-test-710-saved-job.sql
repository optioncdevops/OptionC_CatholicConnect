-- Database test of script 710 (Job Portal JP4: JobPortal.usp_SavedJob_Manage).
-- Cases V1 to V8 of .claude/phases/JobPortal/phase-4-find-and-apply/TEST.md. Fictional rows (e-mails at example.invalid, titles "JP4 ...", organization ids
-- 990411 and 990412) inside one transaction that is rolled back at the end. The lists (ActionIds 3 and 4) return two result sets (the page, then TotalCount):
-- they are run and printed; the visible-only rule of the lists is also checked through the rows they read.
-- Run: sqlcmd -C -I -b -i db-test-710-saved-job.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Dio int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp4-v-poster@example.invalid', 3, 990411, N'JP4', N'Poster', 3, 4, 990411, N'JP4 Org V', 1, 1, SYSUTCDATETIME()),
       (N'jp4-v-seeker@example.invalid', 3, 990412, N'JP4', N'Seeker', 3, 1, 990412, N'JP4 Seekers V', 1, 1, SYSUTCDATETIME()),
       (N'jp4-v-gone@example.invalid', 3, 990413, N'JP4', N'Gone', 3, 1, 990412, N'JP4 Seekers V', 1, 0, SYSUTCDATETIME());
DECLARE @AP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-v-poster@example.invalid'),
        @A1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-v-seeker@example.invalid'),
        @AX int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-v-gone@example.invalid');

-- 202 Open Everyone jobs (V1 ... V202) and one hidden job (H: a diocese audience)
;WITH n AS (SELECT TOP (202) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, CreatedBy)
SELECT 3, 990411, 3, 990411, N'JP4 Org V', CONCAT(N'JP4 V', i), @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -i, @Now), @AP FROM n;
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, CreatedBy)
VALUES (3, 990411, 3, 990411, N'JP4 Org V', N'JP4 V H', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -1, @Now), @AP);
DECLARE @H int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 V H');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT Id, 0, 0 FROM JobPortal.Job WHERE CreatedBy = @AP AND Id <> @H;
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@H, 1, @Dio);
SELECT j.Id, CAST(SUBSTRING(j.Title, 6, 10) AS int) AS i INTO #J FROM JobPortal.Job AS j WHERE j.CreatedBy = @AP AND j.Id <> @H;
DECLARE @J1 int = (SELECT Id FROM #J WHERE i = 1), @J2 int = (SELECT Id FROM #J WHERE i = 2);

-- V1 save: 1; save again: 1 with one row and the first SavedAt kept
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @A1, @Id = @J1;
DECLARE @SavedAt datetime2(3) = (SELECT SavedAt FROM JobPortal.SavedJob WHERE AccountId = @A1 AND JobId = @J1);
UPDATE JobPortal.SavedJob SET SavedAt = DATEADD(MINUTE, -3, SavedAt) WHERE AccountId = @A1 AND JobId = @J1;
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @A1, @Id = @J1;
SET @Case = N'V1 save 1, save again 1 (idempotent: one row, SavedAt kept)';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,1' AND (SELECT COUNT(1) FROM JobPortal.SavedJob WHERE AccountId = @A1) = 1
                AND (SELECT SavedAt FROM JobPortal.SavedJob WHERE AccountId = @A1 AND JobId = @J1) = DATEADD(MINUTE, -3, @SavedAt) THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- V2 a job the seeker may not see (hidden, unknown): -1, nothing written
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @A1, @Id = @H;
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @A1, @Id = 999999999;
SET @Case = N'V2 save hidden or unknown job: -1 x2, nothing written';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-1' AND (SELECT COUNT(1) FROM JobPortal.SavedJob WHERE AccountId = @A1) = 1 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- V3 not a current Job Seeker (the poster, an inactive seeker, unknown): -2 on save and unsave
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @AP, @Id = @J1;
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @AX, @Id = @J1;
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 2, @AccountId = @AP, @Id = @J1;
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 2, @AccountId = -1, @Id = @J1;
SET @Case = N'V3 not a seeker: -2 x4, nothing written';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-2,-2,-2,-2' AND NOT EXISTS (SELECT 1 FROM JobPortal.SavedJob WHERE AccountId IN (@AP, @AX)) THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- V4 unsave: 1; again (not saved): 1
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 2, @AccountId = @A1, @Id = @J1;
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 2, @AccountId = @A1, @Id = @J1;
SET @Case = N'V4 unsave 1, again 1 (idempotent), no row left';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,1' AND NOT EXISTS (SELECT 1 FROM JobPortal.SavedJob WHERE AccountId = @A1) THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- V5 the limit: 199 stored, the 200th save 1, the 201st -8, still 200; a save of an already saved job at the limit stays 1
INSERT INTO JobPortal.SavedJob (AccountId, JobId, SavedAt) SELECT @A1, Id, DATEADD(SECOND, -i, @Now) FROM #J WHERE i BETWEEN 3 AND 201;
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @A1, @Id = @J1;
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @A1, @Id = @J2;
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @A1, @Id = @J1;
SET @Case = N'V5 limit: 200th 1, 201st -8, re-save at the limit 1; 200 rows; the outer transaction intact';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'1,-8,1' AND (SELECT COUNT(1) FROM JobPortal.SavedJob WHERE AccountId = @A1) = 200 AND @@TRANCOUNT = 1 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- V6 the Saved Jobs list keeps a hidden job's row stored and does not list it (JP-D15): close V3 (Status 3) -> the list counts 199, the row is still stored
UPDATE JobPortal.Job SET Status = 3 WHERE Id = (SELECT Id FROM #J WHERE i = 3);
PRINT N'V6 ActionId 3 page 1 of 3 (expected: V1 newest saved first, then V4, V5; TotalCount 199):';
EXEC JobPortal.usp_SavedJob_Manage @ActionId = 3, @AccountId = @A1, @PageNumber = 1, @PageSize = 3;
SET @Case = N'V6 a closed job''s saved row stays stored (200 rows) and is not visible (199 visible saved)';
SELECT @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.SavedJob WHERE AccountId = @A1), N'/',
                     (SELECT COUNT(1) FROM JobPortal.SavedJob AS s WHERE s.AccountId = @A1 AND s.JobId IN (SELECT JobId FROM JobPortal.fn_VisibleJob(@A1))));
SET @Ok = CASE WHEN @Got = N'200/199' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- V7 Recently Viewed (ActionId 4) lists the visible viewed jobs, newest first; the poster gets empty sets
INSERT INTO JobPortal.JobView (AccountId, JobId, ViewedAt) VALUES (@A1, @J1, DATEADD(MINUTE, -5, @Now)), (@A1, @J2, @Now), (@A1, (SELECT Id FROM #J WHERE i = 3), @Now);
PRINT N'V7 ActionId 4 (expected: V2 then V1, ViewedAt set, SavedAt NULL; TotalCount 2; the closed V3 not listed):';
EXEC JobPortal.usp_SavedJob_Manage @ActionId = 4, @AccountId = @A1, @PageNumber = 1, @PageSize = 20;
PRINT N'V7 ActionId 4 of the poster (expected: no row, TotalCount 0):';
EXEC JobPortal.usp_SavedJob_Manage @ActionId = 4, @AccountId = @AP, @PageNumber = 1, @PageSize = 20;
SET @Pass += 1; PRINT N'PASS V6 V7 the lists run (result sets above, read in TEST.md)';

-- V8 an unknown ActionId THROWs 50001
SET @Case = N'V8 unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_SavedJob_Manage @ActionId = 5, @AccountId = @A1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
