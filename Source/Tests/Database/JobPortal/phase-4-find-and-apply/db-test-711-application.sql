-- Database test of script 711 (Job Portal JP4: JobPortal.usp_Application_Manage).
-- Cases A1 to A16 of .claude/phases/JobPortal/phase-4-find-and-apply/TEST.md. Fictional rows (e-mails at example.invalid, titles "JP4 ...", organization ids
-- 990421 and 990422) inside one transaction that is rolled back at the end. No file is written: the stored names are fictional (the API writes and removes the
-- files, e2e-phase4.ps1). The reads (ActionIds 3, 4 and 5) return several result sets of different shapes, which INSERT ... EXEC cannot capture: they are run
-- and printed (read in TEST.md). The form lock against a concurrent form save in another session: db-test-711-form-lock-session-a.sql / -b.sql.
-- Run: sqlcmd -C -I -b -i db-test-711-application.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Dio int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int, ResumeRecorded bit);
DECLARE @F TABLE (Result int);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp4-a-poster@example.invalid', 3, 990421, N'JP4', N'Poster', 3, 4, 990421, N'JP4 Org A', 1, 1, SYSUTCDATETIME()),
       (N'jp4-a-seeker@example.invalid', 3, 990422, N'JP4', N'Seeker', 3, 1, 990422, N'JP4 Seekers A', 1, 1, SYSUTCDATETIME()),
       (N'jp4-a-other@example.invalid', 3, 990423, N'JP4', N'Other', 3, 1, 990422, N'JP4 Seekers A', 0, 1, SYSUTCDATETIME()),
       (N'jp4-a-gone@example.invalid', 3, 990424, N'JP4', N'Gone', 3, 1, 990422, N'JP4 Seekers A', 1, 0, SYSUTCDATETIME());
DECLARE @AP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-a-poster@example.invalid'),
        @A1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-a-seeker@example.invalid'),
        @A2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-a-other@example.invalid'),
        @AX int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-a-gone@example.invalid');
INSERT INTO JobPortal.Profile (AccountId, Headline, About) VALUES (@A1, N'JP4 Headline', N'JP4 About');

-- jobs: J1 Easy Apply (résumé Required, cover letter Required) with the nine question kinds; J2 on the employer's website; J3 hidden (diocese audience);
-- J4 Closed; J6 Easy Apply with résumé and cover letter Hidden and no question
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, CreatedBy)
VALUES (3, 990421, 3, 990421, N'JP4 Org A', N'JP4 A J1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, NULL, 1, 1, @AP),
       (3, 990421, 3, 990421, N'JP4 Org A', N'JP4 A J2', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -20, @Now), 2, N'https://example.invalid/apply', 1, 2, @AP),
       (3, 990421, 3, 990421, N'JP4 Org A', N'JP4 A J3', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -30, @Now), 1, NULL, 2, 2, @AP),
       (3, 990421, 3, 990421, N'JP4 Org A', N'JP4 A J4', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 3, DATEADD(MINUTE, -40, @Now), 1, NULL, 2, 2, @AP),
       (3, 990421, 3, 990421, N'JP4 Org A', N'JP4 A J6', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -60, @Now), 1, NULL, 3, 3, @AP);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 A J1'), @J2 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 A J2'),
        @J3 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 A J3'), @J4 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 A J4'),
        @J6 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP AND Title = N'JP4 A J6');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT Id, 0, 0 FROM JobPortal.Job WHERE CreatedBy = @AP AND Id <> @J3;
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J3, 1, @Dio);

INSERT INTO JobPortal.JobQuestion (JobId, SortOrder, Kind, Text, HelpText, IsRequired)
VALUES (@J1, 1, 1, N'Short', NULL, 1), (@J1, 2, 2, N'Long', NULL, 0), (@J1, 3, 3, N'Yes or no', NULL, 1), (@J1, 4, 4, N'Single', NULL, 0), (@J1, 5, 5, N'Multiple', NULL, 0),
       (@J1, 6, 6, N'Number', NULL, 0), (@J1, 7, 7, N'Date', NULL, 0), (@J1, 8, 8, N'File', NULL, 1), (@J1, 9, 9, N'Link', NULL, 0);
DECLARE @Q1 int, @Q2 int, @Q3 int, @Q4 int, @Q5 int, @Q6 int, @Q7 int, @Q8 int, @Q9 int;
SELECT @Q1 = MAX(CASE WHEN SortOrder = 1 THEN Id END), @Q2 = MAX(CASE WHEN SortOrder = 2 THEN Id END), @Q3 = MAX(CASE WHEN SortOrder = 3 THEN Id END),
       @Q4 = MAX(CASE WHEN SortOrder = 4 THEN Id END), @Q5 = MAX(CASE WHEN SortOrder = 5 THEN Id END), @Q6 = MAX(CASE WHEN SortOrder = 6 THEN Id END),
       @Q7 = MAX(CASE WHEN SortOrder = 7 THEN Id END), @Q8 = MAX(CASE WHEN SortOrder = 8 THEN Id END), @Q9 = MAX(CASE WHEN SortOrder = 9 THEN Id END)
FROM JobPortal.JobQuestion WHERE JobId = @J1;
INSERT INTO JobPortal.JobQuestion (JobId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@J3, 1, 1, N'Other job', NULL, 0);
DECLARE @QX int = (SELECT Id FROM JobPortal.JobQuestion WHERE JobId = @J3);
INSERT INTO JobPortal.JobQuestionOption (QuestionId, SortOrder, Text, IsScreenOut)
VALUES (@Q3, 1, N'Yes', 0), (@Q3, 2, N'No', 1), (@Q4, 1, N'A', 0), (@Q4, 2, N'B', 0), (@Q5, 1, N'M1', 0), (@Q5, 2, N'M2', 0), (@Q5, 3, N'M3', 0);
DECLARE @Yes int = (SELECT Id FROM JobPortal.JobQuestionOption WHERE QuestionId = @Q3 AND SortOrder = 1), @No int = (SELECT Id FROM JobPortal.JobQuestionOption WHERE QuestionId = @Q3 AND SortOrder = 2),
        @OA int = (SELECT Id FROM JobPortal.JobQuestionOption WHERE QuestionId = @Q4 AND SortOrder = 1),
        @M1 int = (SELECT Id FROM JobPortal.JobQuestionOption WHERE QuestionId = @Q5 AND SortOrder = 1), @M3 int = (SELECT Id FROM JobPortal.JobQuestionOption WHERE QuestionId = @Q5 AND SortOrder = 3);

-- the inputs as the API builds them (System.Text.Json, PascalCase)
DECLARE @Good nvarchar(max) = CONCAT(N'[{"QuestionId":', @Q1, N',"Value":"Hello","OptionIds":[]},{"QuestionId":', @Q3, N',"Value":null,"OptionIds":[', @Yes,
        N']},{"QuestionId":', @Q5, N',"Value":null,"OptionIds":[', @M1, N',', @M3, N']},{"QuestionId":', @Q6, N',"Value":"12.5","OptionIds":[]},{"QuestionId":', @Q7,
        N',"Value":"2026-01-31","OptionIds":[]},{"QuestionId":', @Q9, N',"Value":"https://example.invalid/x","OptionIds":[]}]');
DECLARE @Files nvarchar(max) = CONCAT(N'[{"Kind":1,"QuestionId":null,"FileName":"jp4a-r.pdf","DisplayName":"cv.pdf","FileType":"pdf","SizeBytes":1000},',
        N'{"Kind":2,"QuestionId":', @Q8, N',"FileName":"jp4a-f.pdf","DisplayName":"cert.pdf","FileType":"pdf","SizeBytes":500}]');
DECLARE @FileOnly nvarchar(max) = CONCAT(N'[{"Kind":2,"QuestionId":', @Q8, N',"FileName":"jp4a-f.pdf","DisplayName":"cert.pdf","FileType":"pdf","SizeBytes":500}]');
DECLARE @Base nvarchar(max) = CONCAT(N'{"QuestionId":', @Q1, N',"Value":"Hello","OptionIds":[]},{"QuestionId":', @Q3, N',"Value":null,"OptionIds":[', @Yes, N']}');

-- A1 not a current Job Seeker (the poster, an inactive seeker, unknown): -2 on apply and withdraw; the form stays unlocked
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @AP, @JobId = @J1, @CoverLetter = N'x', @Answers = @Good, @Files = @Files;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @AX, @JobId = @J1, @CoverLetter = N'x', @Answers = @Good, @Files = @Files;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 2, @AccountId = -1, @Id = 1;
SET @Case = N'A1 not a seeker: -2 x3, no application, form not locked';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-2,-2,-2' AND NOT EXISTS (SELECT 1 FROM JobPortal.Application WHERE JobId = @J1) AND (SELECT FormLockedAt FROM JobPortal.Job WHERE Id = @J1) IS NULL THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A2 not found: the hidden J3, the external J2, the Closed J4, an unknown id: -1; the form stays unlocked, the outer transaction intact
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J3, @Files = @Files;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J2, @Files = @Files;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J4, @Files = @Files;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = 999999999, @Files = @Files;
SET @Case = N'A2 hidden, external, Closed, unknown: -1 x4, no form locked, outer transaction intact';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-1,-1,-1' AND NOT EXISTS (SELECT 1 FROM JobPortal.Job WHERE CreatedBy = @AP AND FormLockedAt IS NOT NULL) AND @@TRANCOUNT = 1 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A3 the answer checks, each alone: -3, and the form stays unlocked after every refusal (the FormLockedAt set at step (b) is put back)
DECLARE @Bad TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Label nvarchar(100), Answers nvarchar(max), Files nvarchar(max));
INSERT INTO @Bad (Label, Answers, Files)
VALUES (N'required short text missing', CONCAT(N'[{"QuestionId":', @Q3, N',"Value":null,"OptionIds":[', @Yes, N']}]'), @Files),
       (N'required yes / no missing', CONCAT(N'[{"QuestionId":', @Q1, N',"Value":"Hello","OptionIds":[]}]'), @Files),
       (N'required yes / no blank', CONCAT(N'[', @Base, N',{"QuestionId":', @Q3, N',"Value":null,"OptionIds":[]}]'), @Files),
       (N'required file missing', CONCAT(N'[', @Base, N']'), N'[{"Kind":1,"QuestionId":null,"FileName":"r.pdf","DisplayName":"cv.pdf","FileType":"pdf","SizeBytes":1}]'),
       (N'unknown question', CONCAT(N'[', @Base, N',{"QuestionId":999999999,"Value":"x","OptionIds":[]}]'), @Files),
       (N'question of another job', CONCAT(N'[', @Base, N',{"QuestionId":', @QX, N',"Value":"x","OptionIds":[]}]'), @Files),
       (N'question twice', CONCAT(N'[', @Base, N',{"QuestionId":', @Q1, N',"Value":"Again","OptionIds":[]}]'), @Files),
       (N'short text 301', CONCAT(N'[{"QuestionId":', @Q1, N',"Value":"', REPLICATE(N's', 301), N'","OptionIds":[]},{"QuestionId":', @Q3, N',"Value":null,"OptionIds":[', @Yes, N']}]'), @Files),
       (N'long text 4001', CONCAT(N'[', @Base, N',{"QuestionId":', @Q2, N',"Value":"', REPLICATE(CAST(N'l' AS nvarchar(max)), 4001), N'","OptionIds":[]}]'), @Files),
       (N'yes / no two options', CONCAT(N'[{"QuestionId":', @Q1, N',"Value":"Hello","OptionIds":[]},{"QuestionId":', @Q3, N',"Value":null,"OptionIds":[', @Yes, N',', @No, N']}]'), @Files),
       (N'single choice two options', CONCAT(N'[', @Base, N',{"QuestionId":', @Q4, N',"Value":null,"OptionIds":[', @OA, N',', @OA + 1, N']}]'), @Files),
       (N'option of another question', CONCAT(N'[', @Base, N',{"QuestionId":', @Q4, N',"Value":null,"OptionIds":[', @M1, N']}]'), @Files),
       (N'option repeated', CONCAT(N'[', @Base, N',{"QuestionId":', @Q5, N',"Value":null,"OptionIds":[', @M1, N',', @M1, N']}]'), @Files),
       (N'text on a choice', CONCAT(N'[', @Base, N',{"QuestionId":', @Q4, N',"Value":"A","OptionIds":[', @OA, N']}]'), @Files),
       (N'options on a text', CONCAT(N'[', @Base, N',{"QuestionId":', @Q2, N',"Value":"x","OptionIds":[', @OA, N']}]'), @Files),
       (N'number not a number', CONCAT(N'[', @Base, N',{"QuestionId":', @Q6, N',"Value":"abc","OptionIds":[]}]'), @Files),
       (N'date 2026-13-01', CONCAT(N'[', @Base, N',{"QuestionId":', @Q7, N',"Value":"2026-13-01","OptionIds":[]}]'), @Files),
       (N'date 31/01/2026', CONCAT(N'[', @Base, N',{"QuestionId":', @Q7, N',"Value":"31/01/2026","OptionIds":[]}]'), @Files),
       (N'link http', CONCAT(N'[', @Base, N',{"QuestionId":', @Q9, N',"Value":"http://example.invalid","OptionIds":[]}]'), @Files),
       (N'link with a space', CONCAT(N'[', @Base, N',{"QuestionId":', @Q9, N',"Value":"https://a b","OptionIds":[]}]'), @Files),
       (N'link 501', CONCAT(N'[', @Base, N',{"QuestionId":', @Q9, N',"Value":"https://', REPLICATE(N'k', 493), N'","OptionIds":[]}]'), @Files),
       (N'value on a file question', CONCAT(N'[', @Base, N',{"QuestionId":', @Q8, N',"Value":"x","OptionIds":[]}]'), @Files),
       (N'file for a text question', CONCAT(N'[', @Base, N']'), CONCAT(N'[{"Kind":2,"QuestionId":', @Q1, N',"FileName":"f.pdf","DisplayName":"f.pdf","FileType":"pdf","SizeBytes":1},',
                                                                     N'{"Kind":2,"QuestionId":', @Q8, N',"FileName":"g.pdf","DisplayName":"g.pdf","FileType":"pdf","SizeBytes":1},',
                                                                     N'{"Kind":1,"QuestionId":null,"FileName":"r.pdf","DisplayName":"cv.pdf","FileType":"pdf","SizeBytes":1}]')),
       (N'file type exe', CONCAT(N'[', @Base, N']'), REPLACE(@Files, N'"FileType":"pdf","SizeBytes":500', N'"FileType":"exe","SizeBytes":500')),
       (N'file over 5 MB', CONCAT(N'[', @Base, N']'), REPLACE(@Files, N'"SizeBytes":500', N'"SizeBytes":5242881')),
       (N'two résumé files', CONCAT(N'[', @Base, N']'), REPLACE(@Files, N'"Kind":2', N'"Kind":1,"X":1')),
       (N'malformed JSON', N'[{', @Files),
       (N'entry not an object', N'[1]', @Files),
       (N'not an array', CONCAT(N'{"QuestionId":', @Q1, N'}'), @Files),
       (N'option id not a number', CONCAT(N'[', @Base, N',{"QuestionId":', @Q4, N',"Value":null,"OptionIds":["x"]}]'), @Files);
DECLARE @k int = 1, @n int = (SELECT COUNT(1) FROM @Bad), @Ans nvarchar(max), @Fil nvarchar(max), @Codes nvarchar(max) = N'', @Wrong nvarchar(max) = N'';
WHILE @k <= @n
BEGIN
    SELECT @Ans = Answers, @Fil = Files FROM @Bad WHERE Seq = @k;
    INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J1, @CoverLetter = N'Dear poster', @Answers = @Ans, @Files = @Fil;
    IF (SELECT Result FROM @R WHERE Seq = (SELECT MAX(Seq) FROM @R)) <> -3 OR (SELECT FormLockedAt FROM JobPortal.Job WHERE Id = @J1) IS NOT NULL
        SET @Wrong += CONCAT((SELECT Label FROM @Bad WHERE Seq = @k), N' = ', (SELECT Result FROM @R WHERE Seq = (SELECT MAX(Seq) FROM @R)), N'; ');
    SET @k += 1;
END
SET @Case = CONCAT(N'A3 the answer and file checks: -3 x', @n, N', each with the form unlocked again and no application');
SELECT @Got = CONCAT(COUNT(1), N' refusals ', @Wrong) FROM @R WHERE Result = -3;
SET @Ok = CASE WHEN @Wrong = N'' AND (SELECT COUNT(1) FROM @R) = @n AND NOT EXISTS (SELECT 1 FROM JobPortal.Application WHERE JobId = @J1) AND @@TRANCOUNT = 1 THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A4 the modes: résumé Required without one -4; cover letter Required blank -5 (and a 4,001 cover letter -3)
DECLARE @Cl4001 nvarchar(max) = REPLICATE(CAST(N'c' AS nvarchar(max)), 4001);
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J1, @CoverLetter = N'Dear poster', @Answers = @Good, @Files = @FileOnly;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J1, @CoverLetter = N'   ', @Answers = @Good, @Files = @Files;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J1, @CoverLetter = @Cl4001, @Answers = @Good, @Files = @Files;
SET @Case = N'A4 modes: no résumé -4, blank cover letter -5, cover letter 4,001 -3; form unlocked';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-4,-5,-3' AND (SELECT FormLockedAt FROM JobPortal.Job WHERE Id = @J1) IS NULL THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A5 the apply form (ActionId 3) of J1 before applying; of the hidden J3 and the external J2: empty
PRINT N'A5 ActionId 3 of J1 (expected: the job with modes 1/1 and HasApplied 0, nine questions, seven options without IsScreenOut, no résumé, eight completeness items, headline and about done):';
EXEC JobPortal.usp_Application_Manage @ActionId = 3, @AccountId = @A1, @JobId = @J1;
PRINT N'A5 ActionId 3 of J3 hidden and J2 external (expected: empty result sets):';
EXEC JobPortal.usp_Application_Manage @ActionId = 3, @AccountId = @A1, @JobId = @J3;
EXEC JobPortal.usp_Application_Manage @ActionId = 3, @AccountId = @A1, @JobId = @J2;
SET @Pass += 1; PRINT N'PASS A5 the apply form runs (result sets above, read in TEST.md)';

-- A6 apply: the new id with ResumeRecorded 1; the rows; the form locked; the snapshot built from the stored profile
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J1, @CoverLetter = N'  Dear poster  ', @Answers = @Good, @Files = @Files;
DECLARE @App1 int = (SELECT Result FROM @R);
SET @Case = N'A6 apply: id, ResumeRecorded 1, status 1, cover letter trimmed, 7 answers (one a file), 3 options, 2 files, 1 history row, snapshot, form locked';
SELECT @Got = CONCAT(N'rec ', ResumeRecorded, N' st ', a.Status, N' nq ', CAST(a.IsNotQualified AS int), N' cl [', a.CoverLetter, N'] ans ',
                     (SELECT COUNT(1) FROM JobPortal.ApplicationAnswer WHERE ApplicationId = @App1), N' opt ', (SELECT COUNT(1) FROM JobPortal.ApplicationAnswerOption WHERE ApplicationId = @App1),
                     N' files ', (SELECT COUNT(1) FROM JobPortal.ApplicationFile WHERE ApplicationId = @App1), N' hist ', (SELECT COUNT(1) FROM JobPortal.ApplicationHistory WHERE ApplicationId = @App1),
                     N' num ', (SELECT CAST(NumberValue AS nvarchar(30)) FROM JobPortal.ApplicationAnswer WHERE ApplicationId = @App1 AND QuestionId = @Q6),
                     N' date ', (SELECT CONVERT(char(10), DateValue, 23) FROM JobPortal.ApplicationAnswer WHERE ApplicationId = @App1 AND QuestionId = @Q7),
                     N' snap ', JSON_VALUE(a.ProfileSnapshot, N'$.Headline'))
FROM @R AS r JOIN JobPortal.Application AS a ON a.Id = r.Result;
SET @Ok = CASE WHEN @App1 > 0 AND @Got = N'rec 1 st 1 nq 0 cl [Dear poster] ans 7 opt 3 files 2 hist 1 num 12.5000 date 2026-01-31 snap JP4 Headline'
                AND (SELECT FormLockedAt FROM JobPortal.Job WHERE Id = @J1) IS NOT NULL THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A7 the duplicate apply: -6; FormLockedAt unchanged (set by the first application only)
DECLARE @LockedAt datetime2(3) = (SELECT FormLockedAt FROM JobPortal.Job WHERE Id = @J1);
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J1, @CoverLetter = N'Again', @Answers = @Good, @Files = @Files;
SET @Case = N'A7 duplicate apply -6, one application, FormLockedAt unchanged';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') FROM @R;
SET @Ok = CASE WHEN @Got = N'-6' AND (SELECT COUNT(1) FROM JobPortal.Application WHERE JobId = @J1 AND AccountId = @A1) = 1
                AND (SELECT FormLockedAt FROM JobPortal.Job WHERE Id = @J1) = @LockedAt THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A8 the form is locked for the poster: removing the questions (usp_JobForm_Manage 2 with an empty set) -7, the questions kept
INSERT INTO @F (Result) EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @AP, @Id = @J1, @Questions = N'[]';
SET @Case = N'A8 form save after the first application -7, nine questions kept';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') FROM @F;
SET @Ok = CASE WHEN @Got = N'-7' AND (SELECT COUNT(1) FROM JobPortal.JobQuestion WHERE JobId = @J1) = 9 THEN 1 ELSE 0 END;
DELETE FROM @F;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A9 a minor (A2, IsAdult 0) may apply (JP-D16); a screen-out answer marks IsNotQualified; optional questions left out
DECLARE @NoAns nvarchar(max) = CONCAT(N'[{"QuestionId":', @Q1, N',"Value":"Hi","OptionIds":[]},{"QuestionId":', @Q3, N',"Value":null,"OptionIds":[', @No, N']}]');
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A2, @JobId = @J1, @CoverLetter = N'Hi', @Answers = @NoAns, @Files = @Files;
DECLARE @App2 int = (SELECT Result FROM @R);
SET @Case = N'A9 minor applies; screen-out "No" -> IsNotQualified 1; 3 answers (two + the file)';
SELECT @Got = CONCAT(N'nq ', CAST(IsNotQualified AS int), N' ans ', (SELECT COUNT(1) FROM JobPortal.ApplicationAnswer WHERE ApplicationId = @App2)) FROM JobPortal.Application WHERE Id = @App2;
SET @Ok = CASE WHEN @App2 > 0 AND @Got = N'nq 1 ans 3' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A10 Hidden modes (J6): the résumé and the cover letter sent are not stored, ResumeRecorded 0 (the API removes its copy); no question, answers null
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J6, @CoverLetter = N'Ignored',
     @Files = N'[{"Kind":1,"QuestionId":null,"FileName":"jp4a-h.pdf","DisplayName":"cv.pdf","FileType":"pdf","SizeBytes":10}]';
DECLARE @App6 int = (SELECT Result FROM @R);
SET @Case = N'A10 Hidden modes: id, ResumeRecorded 0, no file row, cover letter NULL, J6 form locked';
SELECT @Got = CONCAT(N'rec ', r.ResumeRecorded, N' files ', (SELECT COUNT(1) FROM JobPortal.ApplicationFile WHERE ApplicationId = @App6), N' cl ', ISNULL(a.CoverLetter, N'null'))
FROM @R AS r JOIN JobPortal.Application AS a ON a.Id = r.Result;
SET @Ok = CASE WHEN @App6 > 0 AND @Got = N'rec 0 files 0 cl null' AND (SELECT FormLockedAt FROM JobPortal.Job WHERE Id = @J6) IS NOT NULL THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A11 my application (ActionId 4): own -> printed; another account's -> empty sets
PRINT N'A11 ActionId 4 of the own application (expected: header with ResumeName cv.pdf, CanWithdraw 1; 1 history row; 7 answers (number 12.5, date 2026-01-31, file cert.pdf); options Yes, M1, M3):';
EXEC JobPortal.usp_Application_Manage @ActionId = 4, @AccountId = @A1, @Id = @App1;
PRINT N'A11 ActionId 4 of another account''s application (expected: empty result sets):';
EXEC JobPortal.usp_Application_Manage @ActionId = 4, @AccountId = @A1, @Id = @App2;
SET @Pass += 1; PRINT N'PASS A11 my application runs (result sets above, read in TEST.md)';

-- A12 withdraw: another account's -1, unknown -1; own 1 (status 5, 2 history rows); again -7; a Selected (3) application -7
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 2, @AccountId = @A1, @Id = @App2;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 2, @AccountId = @A1, @Id = 999999999;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 2, @AccountId = @A1, @Id = @App1;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 2, @AccountId = @A1, @Id = @App1;
UPDATE JobPortal.Application SET Status = 3 WHERE Id = @App2;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 2, @AccountId = @A2, @Id = @App2;
UPDATE JobPortal.Application SET Status = 2 WHERE Id = @App2;
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 2, @AccountId = @A2, @Id = @App2;
SET @Case = N'A12 withdraw: other -1, unknown -1, own 1, again -7, Selected -7, Shortlisted 1; status 5 with 2 history rows';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R;
SET @Ok = CASE WHEN @Got = N'-1,-1,1,-7,-7,1' AND (SELECT Status FROM JobPortal.Application WHERE Id = @App1) = 5
                AND (SELECT STRING_AGG(CONCAT(Status, N''), N',') WITHIN GROUP (ORDER BY Id) FROM JobPortal.ApplicationHistory WHERE ApplicationId = @App1) = N'1,5' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A13 apply again after the withdrawal: -6 (one application per job and account)
INSERT INTO @R (Result, ResumeRecorded) EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J1, @CoverLetter = N'Again', @Answers = @Good, @Files = @Files;
SET @Case = N'A13 apply after withdrawing -6';
SELECT @Got = STRING_AGG(CONCAT(Result, N''), N',') FROM @R;
SET @Ok = CASE WHEN @Got = N'-6' THEN 1 ELSE 0 END;
DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A14 My Applications (ActionId 5): both kinds, newest first; the status filter leaves the external rows out; readable after the job closed
INSERT INTO JobPortal.ExternalApply (AccountId, JobId, FirstClickAt, LastClickAt, ClickCount, AppliedAt) VALUES (@A1, @J2, @Now, @Now, 1, DATEADD(MINUTE, 1, @Now));
UPDATE JobPortal.Job SET Status = 3 WHERE Id = @J1;
PRINT N'A14 ActionId 5 (expected: kind 2 J2 first, then J6 and J1 (status 5); TotalCount 3):';
EXEC JobPortal.usp_Application_Manage @ActionId = 5, @AccountId = @A1, @PageNumber = 1, @PageSize = 20;
PRINT N'A14 ActionId 5 status 5 (expected: J1 only; TotalCount 1):';
EXEC JobPortal.usp_Application_Manage @ActionId = 5, @AccountId = @A1, @Status = 5, @PageNumber = 1, @PageSize = 20;
PRINT N'A14 ActionId 5 of the poster (expected: no row, TotalCount 0):';
EXEC JobPortal.usp_Application_Manage @ActionId = 5, @AccountId = @AP, @PageNumber = 1, @PageSize = 20;
SET @Pass += 1; PRINT N'PASS A14 My Applications runs (result sets above, read in TEST.md)';

-- A15 deleting an account removes its applications with their answers, options, files and history (cascades; ChangedBy is the same account)
SET @Case = N'A15 account delete cascades its applications';
BEGIN TRY
    DELETE FROM JobPortal.Profile WHERE AccountId = @A2;
    DELETE FROM JobPortal.Account WHERE Id = @A2;
    SET @Got = CONCAT(N'left ', (SELECT COUNT(1) FROM JobPortal.Application WHERE Id = @App2) + (SELECT COUNT(1) FROM JobPortal.ApplicationHistory WHERE ApplicationId = @App2)
                    + (SELECT COUNT(1) FROM JobPortal.ApplicationAnswer WHERE ApplicationId = @App2) + (SELECT COUNT(1) FROM JobPortal.ApplicationFile WHERE ApplicationId = @App2));
END TRY
BEGIN CATCH
    SET @Got = CONCAT(N'error ', ERROR_NUMBER(), N' ', ERROR_MESSAGE());
END CATCH
SET @Ok = CASE WHEN @Got = N'left 0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- A16 an unknown ActionId THROWs 50001
SET @Case = N'A16 unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_Application_Manage @ActionId = 6, @AccountId = @A1;
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
