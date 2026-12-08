-- Database test of script 792 (Job Portal JP9: JobPortal.usp_Report_Manage).
-- Cases R2, R6 (the refusals), R7 (the export cap) and R8 of .claude/phases/JobPortal/phase-9-dashboards/TEST.md. Fictional rows (e-mails at example.invalid,
-- organization ids 990921 to 990925, jobs titled "JP9 DBT ...") inside one transaction that is rolled back at the end. Every refusal answers int result sets
-- only (the Result, and for -4 the TotalCount), which INSERT ... EXEC takes; an answered report has rows of another shape: its rows, filters, sorts, paging and
-- the e-mail and minor rules of the export (R1, R3 to R5, R6 rows) are checked by e2e-phase9.ps1 (E9-05 to E9-08).
-- Run: sqlcmd -C -I -b -i db-test-792-report.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME();
DECLARE @Today date = CAST(@Now AS date);
DECLARE @R TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Result int);
DECLARE @D int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp9-r-pa@example.invalid', 3, 990921, N'Ann', N'PosterA', 2, 4, NULL, 990921, N'JP9 Org RA', 1, 1, @Now),
       (N'jp9-r-pb@example.invalid', 3, 990922, N'Bob', N'PosterB', 2, 4, NULL, 990922, N'JP9 Org RB', 1, 1, @Now),
       (N'jp9-r-s1@example.invalid', 3, 990923, N'Cy', N'SeekerR', 3, 1, @D, 990925, N'JP9 Seekers R', 1, 1, @Now),
       (N'jp9-r-s2@example.invalid', 3, 990924, N'Di', N'SeekerR', 3, 1, @D, 990925, N'JP9 Seekers R', 1, 1, @Now);
DECLARE @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-r-pa@example.invalid'), @PB int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-r-pb@example.invalid'),
        @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-r-s1@example.invalid'), @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-r-s2@example.invalid');

-- unit A: two Open jobs (one deleted later), unit B: one Open job
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990921, 3, 990921, N'JP9 Org RA', N'JP9 DBT A1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(DAY, -5, @Now), 1, 2, 2, 1, @PA),
       (3, 990921, 3, 990921, N'JP9 Org RA', N'JP9 DBT A2', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(DAY, -5, @Now), 1, 2, 2, 1, @PA),
       (3, 990922, 3, 990922, N'JP9 Org RB', N'JP9 DBT B1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(DAY, -5, @Now), 1, 2, 2, 1, @PB);
DECLARE @A1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP9 DBT A1' AND OwnerId = 990921), @A2 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP9 DBT A2' AND OwnerId = 990921),
        @B1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP9 DBT B1' AND OwnerId = 990922);
UPDATE JobPortal.Job SET IsDeleted = 1 WHERE Id = @A2;

-- four applications to A1 (two people x ... one each) and the interviews: 4 applications need 4 people; S1 and S2 apply to A1 and B1
INSERT INTO JobPortal.Application (JobId, AccountId, Status, ProfileSnapshot, AppliedAt)
VALUES (@A1, @S1, 1, N'{"FirstName":"Cy","LastName":"SeekerR","Email":"jp9-r-s1@example.invalid"}', DATEADD(DAY, -2, @Now)),
       (@A1, @S2, 2, N'{"FirstName":"Di","LastName":"SeekerR","Email":"jp9-r-s2@example.invalid"}', DATEADD(DAY, -1, @Now)),
       (@B1, @S1, 1, N'{"FirstName":"Cy","LastName":"SeekerR","Email":"jp9-r-s1@example.invalid"}', DATEADD(DAY, -2, @Now));
INSERT INTO JobPortal.Interview (ApplicationId, Status, StartsAt, TimeZoneId, DurationMinutes, Mode, Location, ProposedBy)
SELECT a.Id, 2, DATEADD(DAY, d, CAST(@Now AS datetime2(0))), 'UTC', 30, 1, N'Office', @PA
FROM JobPortal.Application AS a CROSS JOIN (VALUES (1), (2)) AS v (d)
WHERE a.JobId = @A1;

-- R2 a job filter outside the unit: another unit's job, a deleted job of the unit, an unknown id: -1 each, the same answer, on reports 2 and 3
DELETE FROM @R;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @JobId = @B1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @JobId = @A2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @JobId = 2147483647;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @JobId = @B1, @StartsFrom = @Today, @StartsTo = @Today;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @JobId = @A2, @StartsFrom = @Today, @StartsTo = @Today;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @JobId = 2147483647, @StartsFrom = @Today, @StartsTo = @Today;
SET @Got = (SELECT STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R);
SET @Case = N'R2 another unit''s job, a deleted job, an unknown id: -1 on the Applicant and the Interview Report (one row each)';
SET @Ok = CASE WHEN @Got = N'-1,-1,-1,-1,-1,-1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R6 the filter rules: interview range missing, reversed, 367 days; posted and applied dates reversed; page 0: -3. 366 days is accepted (rows answered).
DELETE FROM @R;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @StartsFrom = @Today;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @StartsFrom = '2026-02-01', @StartsTo = '2026-01-01';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @StartsFrom = '2026-01-01', @StartsTo = '2027-01-03';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @PA, @PostedFrom = '2026-02-01', @PostedTo = '2026-01-01';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @AppliedFrom = '2026-02-01', @AppliedTo = '2026-01-01';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @PageNumber = 0;
SET @Got = (SELECT STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R);
SET @Case = N'R6 range missing (both, one), reversed, 367 days; posted and applied dates reversed; page 0: -3 each';
SET @Ok = CASE WHEN @Got = N'-3,-3,-3,-3,-3,-3,-3' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R7 the export cap: unit A has 4 interviews in the range and 2 applications; a cap of 3 refuses the interviews (-4 and the total 4, no row), a cap of 1 the
-- applications (-4, 2) and of 0 the jobs (-4, 1)
DELETE FROM @R;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @StartsFrom = @Today, @StartsTo = '2099-01-01', @IsExport = 1, @ExportMaxRows = 3, @RangeMaxDays = 40000;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @IsExport = 1, @ExportMaxRows = 1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @PA, @IsExport = 1, @ExportMaxRows = 0;
SET @Got = (SELECT STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R);
SET @Case = N'R7 export over the cap: -4 then TotalCount and no rows (interviews 4 > 3, applications 2 > 1, jobs 1 > 0)';
SET @Ok = CASE WHEN @Got = N'-4,4,-4,2,-4,1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R7b at the cap the export answers every row: printed below (4 interviews soonest first, the Result 1, TotalCount 4)
SET @Got = NULL;
BEGIN TRY
    PRINT N'(the answered exports follow: 4 interviews, 2 applications with the e-mail, 1 job)';
    EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @StartsFrom = @Today, @StartsTo = '2099-01-01', @IsExport = 1, @ExportMaxRows = 4, @RangeMaxDays = 40000;
    EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @IsExport = 1, @ExportMaxRows = 2;
    EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @PA, @IsExport = 1, @ExportMaxRows = 1;
    SET @Got = N'ok';
END TRY
BEGIN CATCH
    SET @Got = ERROR_MESSAGE();
END CATCH
SET @Case = N'R7b exports at the cap answer without an error';
SET @Ok = CASE WHEN @Got = N'ok' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R8 a Job Seeker and an unknown account on 1 to 3: -2
DELETE FROM @R;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @S1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @S1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @S1, @StartsFrom = @Today, @StartsTo = @Today;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = -1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = -1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = -1, @StartsFrom = @Today, @StartsTo = @Today;
SET @Got = (SELECT STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R);
SET @Case = N'R8 a Job Seeker and an unknown account: -2 on the three reports';
SET @Ok = CASE WHEN @Got = N'-2,-2,-2,-2,-2,-2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- (R6b, the columns of report 3: the printed result set of R7b has no Location, MeetingLink or note column; the e2e checks the JSON names, E9-05.)

ROLLBACK TRANSACTION;

-- R8b an unknown ActionId: THROW 50001 (outside the transaction, which the error would doom)
SET @Got = NULL;
BEGIN TRY
    EXEC JobPortal.usp_Report_Manage @ActionId = 4, @AccountId = -1;
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Case = N'R8b unknown ActionId 4: THROW 50001';
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @Fail > 0 THROW 50000, N'db-test-792-report failed.', 1;
