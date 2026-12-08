-- Database test of script 722 (Job Portal JP5: JobPortal.usp_Notice_Manage).
-- Cases N1 to N7 of .claude/phases/JobPortal/phase-5-hiring/TEST.md. Fictional rows (e-mails at example.invalid, a job titled "JP5 ...", organization ids 990561 to
-- 990563) inside one transaction that is rolled back at the end. The list (ActionId 4) returns three result sets: it is run and printed.
-- Run: sqlcmd -C -I -b -i db-test-722-notice.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);
DECLARE @C TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int, [Count] int);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp5-n-pa@example.invalid', 3, 990571, N'Ann', N'PosterA', 3, 4, 990561, N'JP5 Org A', 1, 1, @Now),
       (N'jp5-n-s1@example.invalid', 3, 990572, N'Dora', N'Seeker', 3, 1, 990563, N'JP5 Seekers', 1, 1, @Now),
       (N'jp5-n-gone@example.invalid', 3, 990573, N'Gus', N'Gone', 3, 1, 990563, N'JP5 Seekers', 1, 0, @Now);
DECLARE @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-n-pa@example.invalid'), @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-n-s1@example.invalid'),
        @GX int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-n-gone@example.invalid');
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990561, 3, 990561, N'JP5 Org A', N'JP5 N J1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, NULL, 2, 2, 1, @PA);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @PA AND Title = N'JP5 N J1');
INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, Status, [Count], CreatedAt, ReadAt)
VALUES (@PA, 1, @J1, NULL, NULL, 3, DATEADD(MINUTE, -3, @Now), NULL), (@S1, 3, @J1, NULL, 2, 1, DATEADD(MINUTE, -2, @Now), NULL),
       (@S1, 4, @J1, NULL, NULL, 2, DATEADD(MINUTE, -1, @Now), NULL), (@S1, 8, @J1, NULL, NULL, 1, DATEADD(MINUTE, -9, @Now), @Now), (@GX, 3, @J1, NULL, 3, 1, @Now, NULL);
DECLARE @NP bigint = (SELECT Id FROM JobPortal.Notice WHERE AccountId = @PA), @NS3 bigint = (SELECT Id FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 3),
        @NS8 bigint = (SELECT Id FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 8);

-- N1 an account that is not current (inactive, unknown): -2 on every action
INSERT INTO @R (Result) EXEC JobPortal.usp_Notice_Manage @ActionId = 1, @AccountId = @GX, @Id = @NS3;
INSERT INTO @R (Result) EXEC JobPortal.usp_Notice_Manage @ActionId = 2, @AccountId = -1;
INSERT INTO @C EXEC JobPortal.usp_Notice_Manage @ActionId = 3, @AccountId = @GX;
SET @Case = N'N1 not current -2 x3; its notice untouched';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N','), N'|', (SELECT CONCAT(Result, N':', [Count]) FROM @C), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @GX AND ReadAt IS NULL)) FROM @R; DELETE FROM @R; DELETE FROM @C;
SET @Ok = CASE WHEN @Got = N'-2,-2|-2:0|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- N2 the unread count of each account (rows, not their Count)
INSERT INTO @C EXEC JobPortal.usp_Notice_Manage @ActionId = 3, @AccountId = @S1;
INSERT INTO @C EXEC JobPortal.usp_Notice_Manage @ActionId = 3, @AccountId = @PA;
SET @Case = N'N2 unread count: seeker 2, poster 1';
SELECT @Got = STRING_AGG(CONCAT(Result, N':', [Count]), N',') WITHIN GROUP (ORDER BY Seq) FROM @C; DELETE FROM @C;
SET @Ok = CASE WHEN @Got = N'1:2,1:1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- N3 mark one read: another account's notice -1 (left unread), an unknown id -1, the own one 1, again 1 (ReadAt kept), an already read one 1
INSERT INTO @R (Result) EXEC JobPortal.usp_Notice_Manage @ActionId = 1, @AccountId = @S1, @Id = @NP;
INSERT INTO @R (Result) EXEC JobPortal.usp_Notice_Manage @ActionId = 1, @AccountId = @S1, @Id = -1;
INSERT INTO @R (Result) EXEC JobPortal.usp_Notice_Manage @ActionId = 1, @AccountId = @S1, @Id = @NS3;
DECLARE @Read datetime2(3) = (SELECT ReadAt FROM JobPortal.Notice WHERE Id = @NS3);
INSERT INTO @R (Result) EXEC JobPortal.usp_Notice_Manage @ActionId = 1, @AccountId = @S1, @Id = @NS3;
INSERT INTO @R (Result) EXEC JobPortal.usp_Notice_Manage @ActionId = 1, @AccountId = @S1, @Id = @NS8;
SET @Case = N'N3 mark one: -1, -1, 1, 1, 1; the poster''s notice untouched; ReadAt kept';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT CASE WHEN ReadAt IS NULL THEN N'unread' ELSE N'read' END FROM JobPortal.Notice WHERE Id = @NP), N'|',
                     CASE WHEN (SELECT ReadAt FROM JobPortal.Notice WHERE Id = @NS3) = @Read AND @Read IS NOT NULL THEN N'kept' ELSE N'changed' END) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-1,1,1,1|unread|kept' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- N4 the list of the seeker (newest first; unread only) runs; printed
PRINT N'-- N4 all notices of the seeker (kind 4, 3, 8, newest first)';
EXEC JobPortal.usp_Notice_Manage @ActionId = 4, @AccountId = @S1, @PageNumber = 1, @PageSize = 20;
PRINT N'-- N4 unread notices of the seeker (kind 4 only)';
EXEC JobPortal.usp_Notice_Manage @ActionId = 4, @AccountId = @S1, @UnreadOnly = 1, @PageNumber = 1, @PageSize = 20;
SET @Pass += 1; PRINT N'PASS N4 the list runs (result sets above, read in TEST.md)';

-- N5 mark all: only the account's own unread notices
INSERT INTO @R (Result) EXEC JobPortal.usp_Notice_Manage @ActionId = 2, @AccountId = @S1;
SET @Case = N'N5 mark all: 1; the seeker has none unread, the poster still 1';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N','), N'|', (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @S1 AND ReadAt IS NULL), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @PA AND ReadAt IS NULL)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'1|0|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- N6 deleting the recipient account needs its notices deleted first (Notice.AccountId does not cascade, 718); the notices of a job are deleted before it
SET @Case = N'N6 account delete with notices is refused (547); after the notices are deleted it works';
SET XACT_ABORT OFF;        -- the refused delete must end only its statement, not the test transaction
BEGIN TRY
    DELETE FROM JobPortal.Account WHERE Id = @GX;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET XACT_ABORT ON;
DELETE FROM JobPortal.Notice WHERE AccountId = @GX;
DELETE FROM JobPortal.Account WHERE Id = @GX;
SET @Got = CONCAT(@Got, N'|', (SELECT COUNT(1) FROM JobPortal.Account WHERE Id = @GX));
SET @Ok = CASE WHEN @Got = N'547|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- N7 an unknown ActionId THROWs 50001
SET @Case = N'N7 unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_Notice_Manage @ActionId = 5, @AccountId = @S1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
