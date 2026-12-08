-- Database test of script 717 (Job Portal JP4 review fix: a link answer of JobPortal.usp_Application_Manage ActionId 1 refuses control characters).
-- Cases L1 to L3 of .claude/phases/JobPortal/phase-4-find-and-apply/TEST.md. Fictional rows (e-mails at example.invalid, titles "JP4 L ...", organization ids
-- 990431 and 990432) inside one transaction that is rolled back at the end. No file is written (the job hides the résumé and the cover letter, no file question).
-- Run: sqlcmd -C -I -b -i db-test-717-link-answer.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int, ResumeRecorded bit);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp4-l-poster@example.invalid', 3, 990431, N'JP4', N'Poster', 3, 4, 990431, N'JP4 Org L', 1, 1, SYSUTCDATETIME()),
       (N'jp4-l-seeker@example.invalid', 3, 990432, N'JP4', N'Seeker', 3, 1, 990432, N'JP4 Seekers L', 1, 1, SYSUTCDATETIME());
DECLARE @AP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-l-poster@example.invalid'),
        @A1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-l-seeker@example.invalid');

-- one Easy Apply job for everyone, résumé and cover letter Hidden (3), one optional Link question (kind 9)
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, CreatedBy)
VALUES (3, 990431, 3, 990431, N'JP4 Org L', N'JP4 L J1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, NULL, 3, 3, @AP);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 L J1');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J1, 0, 0);
INSERT INTO JobPortal.JobQuestion (JobId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@J1, 1, 9, N'Link', NULL, 0);
DECLARE @Q9 int = (SELECT Id FROM JobPortal.JobQuestion WHERE JobId = @J1);

-- L1 a link with a control character, sent as the API's JSON escapes (OPENJSON decodes them): -3 each, the form unlocked again, no application
-- (a tab, CR, LF or space at either end is trimmed by the 711 rules before the check, so only a character inside the link is refused)
DECLARE @Bad TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Label nvarchar(100), Link nvarchar(200));
INSERT INTO @Bad (Label, Link)
VALUES (N'NUL', N'https://example.invalid/a\u0000b'), (N'tab', N'https://example.invalid/a\tb'), (N'LF', N'https://example.invalid/a\nb'),
       (N'CR', N'https://example.invalid/a\rb'), (N'CR LF inside', N'https://example.invalid/a\r\nb'), (N'unit separator 31', N'https://example.invalid/a\u001fb'),
       (N'bell 7 in the host', N'https://exa\u0007mple.invalid/'),
       (N'711 rule kept: http', N'http://example.invalid/'), (N'711 rule kept: space', N'https://example.invalid/a b');
DECLARE @k int = 1, @n int = (SELECT COUNT(1) FROM @Bad), @Ans nvarchar(max), @Wrong nvarchar(max) = N'';
WHILE @k <= @n
BEGIN
    SELECT @Ans = CONCAT(N'[{"QuestionId":', @Q9, N',"Value":"', Link, N'","OptionIds":[]}]') FROM @Bad WHERE Seq = @k;
    INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J1, @CoverLetter = NULL, @Answers = @Ans, @Files = N'[]';
    IF (SELECT Result FROM @R WHERE Seq = (SELECT MAX(Seq) FROM @R)) <> -3 OR (SELECT FormLockedAt FROM JobPortal.Job WHERE Id = @J1) IS NOT NULL
        SET @Wrong += CONCAT((SELECT Label FROM @Bad WHERE Seq = @k), N' = ', (SELECT Result FROM @R WHERE Seq = (SELECT MAX(Seq) FROM @R)), N'; ');
    SET @k += 1;
END
SET @Case = CONCAT(N'L1 a link with a control character (and the 711 http / space rules): -3 x', @n, N', form unlocked, no application');
SELECT @Got = CONCAT(COUNT(1), N' refusals ', @Wrong) FROM @R WHERE Result = -3;
SET @Ok = CASE WHEN @Wrong = N'' AND (SELECT COUNT(1) FROM @R) = @n AND NOT EXISTS (SELECT 1 FROM JobPortal.Application WHERE JobId = @J1) AND @@TRANCOUNT = 1 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- L2 a clean link (with a non-ASCII character and an encoded space): applied, the value stored as sent, the form locked
SET @Ans = CONCAT(N'[{"QuestionId":', @Q9, N',"Value":"https://example.invalid/caf\u00e9?q=a%20b","OptionIds":[]}]');
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J1, @CoverLetter = NULL, @Answers = @Ans, @Files = N'[]';
DECLARE @App int = (SELECT Result FROM @R);
SET @Case = N'L2 a clean link: a new id, the link stored unchanged, the form locked';
SELECT @Got = CONCAT(N'id ', CASE WHEN @App > 0 THEN N'ok' ELSE CONCAT(@App, N'') END, N' value ', (SELECT TextValue FROM JobPortal.ApplicationAnswer WHERE ApplicationId = @App AND QuestionId = @Q9),
                     N' locked ', CASE WHEN (SELECT FormLockedAt FROM JobPortal.Job WHERE Id = @J1) IS NULL THEN 0 ELSE 1 END);
SET @Ok = CASE WHEN @Got = CONCAT(N'id ok value https://example.invalid/caf', NCHAR(233), N'?q=a%20b locked 1') THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- L3 the 711 ActionIds still answer as before: a second apply is -6 (already applied)
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J1, @CoverLetter = NULL, @Answers = @Ans, @Files = N'[]';
SET @Case = N'L3 a second apply: -6';
SELECT @Got = CONCAT(Result, N'') FROM @R;
SET @Ok = CASE WHEN @Got = N'-6' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
