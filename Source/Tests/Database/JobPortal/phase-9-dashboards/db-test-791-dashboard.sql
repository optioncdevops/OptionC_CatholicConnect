-- Database test of script 791 (Job Portal JP9: JobPortal.usp_Dashboard_Manage).
-- Cases D1, D7 and D12 of .claude/phases/JobPortal/phase-9-dashboards/TEST.md. Fictional rows (e-mails at example.invalid, organization ids 990911 to 990913)
-- inside one transaction that is rolled back at the end. An answered dashboard returns several result sets of different shapes, which INSERT ... EXEC cannot
-- take: the figures (D2 to D6, D8 to D11) are checked by the end-to-end script (e2e-phase9.ps1, E9-01 and E9-02, on hand-built data in every state); here every
-- refusal (the Result only), a run of both actions without an error, and the unknown ActionId.
-- Run: sqlcmd -C -I -b -i db-test-791-dashboard.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME();
DECLARE @R TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Result int);
DECLARE @D int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp9-d-p1@example.invalid', 3, 990911, N'Pia', N'PosterD', 2, 4, NULL, 990911, N'JP9 Org D1', 1, 1, @Now),
       (N'jp9-d-s1@example.invalid', 3, 990912, N'Sid', N'SeekerD', 3, 1, @D, 990913, N'JP9 Seekers D', 1, 1, @Now),
       (N'jp9-d-x1@example.invalid', 3, 990913, N'Xen', N'Inactive', 3, 1, @D, 990913, N'JP9 Seekers D', 1, 0, @Now);
DECLARE @P1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-d-p1@example.invalid'), @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-d-s1@example.invalid'),
        @X1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp9-d-x1@example.invalid');

-- D1 the poster dashboard refuses a Job Seeker, an inactive account and an unknown account (-2, the Result only)
DELETE FROM @R;
INSERT INTO @R (Result) EXEC JobPortal.usp_Dashboard_Manage @ActionId = 1, @AccountId = @S1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Dashboard_Manage @ActionId = 1, @AccountId = @X1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Dashboard_Manage @ActionId = 1, @AccountId = -1;
SET @Got = (SELECT STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R);
SET @Case = N'D1 poster dashboard: a Job Seeker, an inactive and an unknown account -2 (one row each)';
SET @Ok = CASE WHEN @Got = N'-2,-2,-2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- D7 the seeker dashboard refuses a Poster, an inactive and an unknown account
DELETE FROM @R;
INSERT INTO @R (Result) EXEC JobPortal.usp_Dashboard_Manage @ActionId = 2, @AccountId = @P1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Dashboard_Manage @ActionId = 2, @AccountId = @X1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Dashboard_Manage @ActionId = 2, @AccountId = -1;
SET @Got = (SELECT STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R);
SET @Case = N'D7 seeker dashboard: a Poster, an inactive and an unknown account -2 (one row each)';
SET @Ok = CASE WHEN @Got = N'-2,-2,-2' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- both actions answer for their role without an error (their result sets are printed below; the figures are E9-01 and E9-02)
SET @Got = NULL;
BEGIN TRY
    PRINT N'(the answered dashboards follow)';
    EXEC JobPortal.usp_Dashboard_Manage @ActionId = 1, @AccountId = @P1;
    EXEC JobPortal.usp_Dashboard_Manage @ActionId = 2, @AccountId = @S1;
    SET @Got = N'ok';
END TRY
BEGIN CATCH
    SET @Got = ERROR_MESSAGE();
END CATCH
SET @Case = N'D1b / D7b the poster and the seeker dashboard answer for their own role (empty unit, empty seeker)';
SET @Ok = CASE WHEN @Got = N'ok' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

ROLLBACK TRANSACTION;

-- D12 an unknown ActionId: THROW 50001 (outside the transaction, which the error would doom)
SET @Got = NULL;
BEGIN TRY
    EXEC JobPortal.usp_Dashboard_Manage @ActionId = 3, @AccountId = -1;
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Case = N'D12 unknown ActionId 3: THROW 50001';
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @Fail > 0 THROW 50000, N'db-test-791-dashboard failed.', 1;
