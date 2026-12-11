-- Database test of scripts 794 and 795 (Job Portal JP9 review fixes: JobPortal.usp_Report_Manage S1 and S2; 795 re-creates 794 with the faster S1 read).
-- Cases F1 to F4 of .claude/phases/JobPortal/phase-9-dashboards/TEST.md. Fictional rows (e-mails at example.invalid, organization ids 990941 to 990943, a job
-- titled "JP9 DBT F1") inside one transaction that is rolled back at the end. A refusal answers int result sets only (INSERT ... EXEC takes them); an answered
-- report has rows of another shape, so F3 and F4 check that the call answers without an error, and the order of a minor's row in a name-sorted export (S1) is
-- checked on the downloaded file by e2e-phase9.ps1 (E9-13).
-- Run: sqlcmd -C -I -b -i db-test-794-report-fix.sql against optionccom_parish (password from SQLCMDPASSWORD).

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
VALUES (N'jp9-f-pa@example.invalid', 3, 990941, N'Fay', N'PosterF', 2, 4, NULL, 990941, N'JP9 Org FA', 1, 1, @Now),
       (N'jp9-f-ad@example.invalid', 3, 990942, N'Zed', N'Adult', 3, 1, @D, 990943, N'JP9 Seekers F', 1, 1, @Now),
       (N'jp9-f-mi@example.invalid', 3, 990943, N'Abe', N'Minor', 3, 1, @D, 990943, N'JP9 Seekers F', 0, 1, @Now);
DECLARE @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-f-pa@example.invalid'), @AD int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-f-ad@example.invalid'),
        @MI int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-f-mi@example.invalid');

INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990941, 3, 990941, N'JP9 Org FA', N'JP9 DBT F1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(DAY, -5, @Now), 1, 2, 2, 1, @PA);
DECLARE @F1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP9 DBT F1' AND OwnerId = 990941);

INSERT INTO JobPortal.Application (JobId, AccountId, Status, ProfileSnapshot, AppliedAt)
VALUES (@F1, @AD, 1, N'{"FirstName":"Zed","LastName":"Adult","Email":"jp9-f-ad@example.invalid"}', DATEADD(DAY, -2, @Now)),
       (@F1, @MI, 1, N'{"FirstName":"Abe","LastName":"Minor","Email":"jp9-f-mi@example.invalid"}', DATEADD(DAY, -1, @Now));
INSERT INTO JobPortal.Interview (ApplicationId, Status, StartsAt, TimeZoneId, DurationMinutes, Mode, Location, ProposedBy)
SELECT a.Id, 2, DATEADD(DAY, 1, CAST(@Now AS datetime2(0))), 'UTC', 30, 1, N'Office', @PA FROM JobPortal.Application AS a WHERE a.JobId = @F1;

-- F1 S2 a date after ReportLimits.DateMax (9999-12-31, which overflowed DATEADD into an error before 794) on each of the six date filters: -3 each
DELETE FROM @R;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @PA, @PostedFrom = '9999-12-31';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @PA, @PostedTo = '9999-12-31';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @AppliedFrom = '9999-12-31';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @AppliedTo = '9999-12-31';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @StartsFrom = '9999-12-31', @StartsTo = '9999-12-31';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @StartsFrom = '2100-12-31', @StartsTo = '9999-12-31', @RangeMaxDays = 3000000;
SET @Got = (SELECT STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R);
SET @Case = N'F1 9999-12-31 on Posted From / To, Applied From / To, Starts From / To: -3 each (no error)';
SET @Ok = CASE WHEN @Got = N'-3,-3,-3,-3,-3,-3' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- F2 S2 a date before ReportLimits.DateMin (1999-12-31) on each of the six date filters: -3 each
DELETE FROM @R;
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @PA, @PostedFrom = '1999-12-31';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @PA, @PostedFrom = '1999-12-30', @PostedTo = '1999-12-31';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @AppliedFrom = '1999-12-31';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @AppliedTo = '1999-12-31';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @StartsFrom = '1999-12-31', @StartsTo = '2000-01-01';
INSERT INTO @R (Result) EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @StartsFrom = '1999-12-30', @StartsTo = '1999-12-31';
SET @Got = (SELECT STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R);
SET @Case = N'F2 1999-12-31 on Posted From / To, Applied From / To, Starts From / To: -3 each';
SET @Ok = CASE WHEN @Got = N'-3,-3,-3,-3,-3,-3' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- F3 S2 the bounds themselves (2000-01-01 and 2100-12-31) are accepted: each report answers its rows without an error (printed below)
SET @Got = NULL;
BEGIN TRY
    PRINT N'(F3: the answered reports at the date bounds follow)';
    EXEC JobPortal.usp_Report_Manage @ActionId = 1, @AccountId = @PA, @PostedFrom = '2000-01-01', @PostedTo = '2100-12-31';
    EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @AppliedFrom = '2000-01-01', @AppliedTo = '2100-12-31';
    EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @StartsFrom = '2100-01-01', @StartsTo = '2100-12-31';
    SET @Got = N'ok';
END TRY
BEGIN CATCH
    SET @Got = ERROR_MESSAGE();
END CATCH
SET @Case = N'F3 the bounds 2000-01-01 and 2100-12-31 are accepted on the three reports';
SET @Ok = CASE WHEN @Got = N'ok' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- F4 S1 a name-sorted export with a minor (Abe Minor, A before Z) answers on reports 2 and 3; printed below: the adult first, the minor last with no name
SET @Got = NULL;
BEGIN TRY
    PRINT N'(F4: the name-sorted exports follow: Zed Adult first, then the minor with ApplicantName NULL)';
    EXEC JobPortal.usp_Report_Manage @ActionId = 2, @AccountId = @PA, @IsExport = 1, @SortBy = '3';
    EXEC JobPortal.usp_Report_Manage @ActionId = 3, @AccountId = @PA, @IsExport = 1, @SortBy = '3', @StartsFrom = @Today, @StartsTo = '2100-12-31', @RangeMaxDays = 40000;
    SET @Got = N'ok';
END TRY
BEGIN CATCH
    SET @Got = ERROR_MESSAGE();
END CATCH
SET @Case = N'F4 name-sorted exports with a minor answer on the Applicant and the Interview Report';
SET @Ok = CASE WHEN @Got = N'ok' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

ROLLBACK TRANSACTION;

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @Fail > 0 THROW 50000, N'db-test-794-report-fix failed.', 1;
