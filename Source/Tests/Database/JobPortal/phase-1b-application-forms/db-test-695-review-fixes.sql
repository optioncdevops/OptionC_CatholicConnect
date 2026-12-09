-- Database test of script 695 (Job Portal phase JP1b security review fixes: the length refusal before OPENJSON and the whitespace trim).
-- Cases R1 to R7 of .claude/phases/JobPortal/phase-1b-application-forms/TEST.md. Fictional rows (e-mails at example.invalid, jobs and templates named
-- "JP1B ...") are created inside one transaction that is rolled back at the end, so nothing stays.
-- Run: sqlcmd -C -I -b -i db-test-695-review-fixes.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(200), @Ok bit;
DECLARE @R TABLE (Result int);
DECLARE @J nvarchar(max), @Valid nvarchar(max), @Start datetime2(7), @Ms int;
DECLARE @Limit int = 600000;        -- @QuestionsMaxLength of usp_JobForm_Manage and usp_FormTemplate_Manage (695)
DECLARE @Parish int, @Diocese int;
SELECT TOP (1) @Parish = Id, @Diocese = DioceseId FROM dbo.Parish WHERE IsDeleted = 0 AND VicariateId IS NOT NULL ORDER BY Id;

INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@Diocese, @Parish, N'jp1b-fixes@example.invalid', 0x00, N'Fixes', N'Poster', 1, 1, 0, 0);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, ParishId, IsAdult, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, u.PrimaryRoleId, 3, u.DioceseId, u.ParishId, 1, SYSUTCDATETIME()
FROM dbo.UserDetails AS u WHERE u.Email = N'jp1b-fixes@example.invalid';
DECLARE @P int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp1b-fixes@example.invalid');
DECLARE @Category int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Closing date = DATEADD(DAY, 30, CAST(SYSUTCDATETIME() AS date));
DECLARE @Job int, @T1 int, @Name nvarchar(100), @Blank nvarchar(100);

INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @P, @HiringKind = 2, @HiringId = @Parish, @Title = N'JP1B Fixes', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>Play.</p>', @WorkplaceTypeId = 1, @Location = N'Somewhere', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @Job = Result FROM @R; DELETE FROM @R;

-- R1 a valid set padded with JSON whitespace to exactly the limit is still read; one character more is refused with -6 before any parse, nothing written
SET @Valid = N'[{"Kind":1,"Text":"Why this job?","IsRequired":false,"Options":[]}]';
SET @J = @Valid + REPLICATE(CAST(N' ' AS nvarchar(max)), @Limit - LEN(@Valid));
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @J = @J + N' ';
SET @Start = SYSDATETIME();
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME());
SET @Case = CONCAT(N'R1 job form: ', @Limit, N' characters 1, ', @Limit + 1, N' characters -6 (', @Ms, N' ms), the saved question kept');
SET @Ok = CASE WHEN (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N',') FROM @R) = N'1,-6'
                AND (SELECT COUNT(1) FROM JobPortal.JobQuestion WHERE JobId = @Job) = 1 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- R2 a 2,000,000-character text inside one question: -6 at once
SET @J = N'[{"Kind":1,"Text":"' + REPLICATE(CAST(N'a' AS nvarchar(max)), 2000000) + N'","IsRequired":false,"Options":[]}]';
SET @Start = SYSDATETIME();
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME());
SET @Case = CONCAT(N'R2 job form: a 2,000,000-character text -6 (', @Ms, N' ms)');
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -6 AND (SELECT Text FROM JobPortal.JobQuestion WHERE JobId = @Job) = N'Why this job?' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- R3 the job form trims tab, line feed, carriage return and space from the question, help and option texts
SET @J = N'[{"Kind":1,"Text":"\t\r\n Why this job? \n","HelpText":"\t\r\n ","IsRequired":true,"Options":[]},
{"Kind":4,"Text":"Shift\t","IsRequired":false,"Options":[{"Text":"\tDay\r\n","IsScreenOut":false},{"Text":"Night","IsScreenOut":false}]}]';
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @Case = N'R3 job form trim: texts without tab, CR, LF or space at the ends, a help text of whitespace NULL';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = 1
                AND EXISTS (SELECT 1 FROM JobPortal.JobQuestion WHERE JobId = @Job AND SortOrder = 1 AND Text = N'Why this job?' AND HelpText IS NULL)
                AND EXISTS (SELECT 1 FROM JobPortal.JobQuestion WHERE JobId = @Job AND SortOrder = 2 AND Text = N'Shift')
                AND (SELECT STRING_AGG(o.Text, N',') WITHIN GROUP (ORDER BY o.SortOrder) FROM JobPortal.JobQuestionOption AS o JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId
                     WHERE q.JobId = @Job) = N'Day,Night' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- R4 an option text of whitespace only (tab, line feed) is empty after the trim: -6
SET @J = N'[{"Kind":4,"Text":"Shift","IsRequired":false,"Options":[{"Text":"\t\n","IsScreenOut":false},{"Text":"Night","IsScreenOut":false}]}]';
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @Case = N'R4 job form: an option text of tab and line feed only -6';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -6 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- R5 template insert: the name and the texts trimmed of the same four characters
SET @Name = NCHAR(9) + N'JP1B Trimmed' + NCHAR(13) + NCHAR(10);
SET @J = N'[{"Kind":2,"Text":"\tTell us more\r\n","IsRequired":false,"Options":[]}]';
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P, @Name = @Name, @ResumeMode = 1, @CoverLetterMode = 2, @Questions = @J;
SELECT @T1 = Result FROM @R; DELETE FROM @R;
SET @Case = N'R5 template insert trim: name and question text without tab, CR or LF';
SET @Ok = CASE WHEN @T1 > 0 AND EXISTS (SELECT 1 FROM JobPortal.FormTemplate WHERE Id = @T1 AND Name = N'JP1B Trimmed')
                AND EXISTS (SELECT 1 FROM JobPortal.FormTemplateQuestion WHERE TemplateId = @T1 AND Text = N'Tell us more') THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- R6 template insert and update over the limit: -6, nothing written or changed
SET @J = N'[]' + REPLICATE(CAST(N' ' AS nvarchar(max)), @Limit - 1);
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P, @Name = N'JP1B Too Long', @ResumeMode = 1, @CoverLetterMode = 2, @Questions = @J;
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 2, @AccountId = @P, @Id = @T1, @Name = N'JP1B Changed', @ResumeMode = 1, @CoverLetterMode = 2, @Questions = @J;
SET @Case = N'R6 template over the limit: insert -6, update -6, nothing written';
SET @Ok = CASE WHEN (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N',') FROM @R) = N'-6,-6'
                AND NOT EXISTS (SELECT 1 FROM JobPortal.FormTemplate WHERE Name IN (N'JP1B Too Long', N'JP1B Changed'))
                AND (SELECT COUNT(1) FROM JobPortal.FormTemplateQuestion WHERE TemplateId = @T1) = 1 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- R7 a name that is only whitespace (tab, line feed) is empty after the trim: -6; the same name with other whitespace around is taken: -8
SET @Blank = NCHAR(9) + NCHAR(10);
SET @Name = N' JP1B Trimmed' + NCHAR(9);
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P, @Name = @Blank, @ResumeMode = 1, @CoverLetterMode = 2, @Questions = N'[]';
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P, @Name = @Name, @ResumeMode = 1, @CoverLetterMode = 2, @Questions = N'[]';
SET @Case = N'R7 template name: whitespace only -6, the trimmed name taken -8';
SET @Ok = CASE WHEN (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N',') FROM @R) = N'-6,-8' THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
PRINT CONCAT(N'db-test-695: ', @Pass, N' passed, ', @Fail, N' failed (rolled back).');
IF @Fail > 0 THROW 50000, N'db-test-695 failed.', 1;
