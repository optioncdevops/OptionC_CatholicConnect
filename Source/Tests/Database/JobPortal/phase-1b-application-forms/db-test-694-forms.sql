-- Database test of script 694 (Job Portal phase JP1b, application forms: JobPortal.usp_JobForm_Manage, usp_FormTemplate_Manage, usp_Job_Manage 9).
-- Cases H1 to H20 of .claude/phases/JobPortal/phase-1b-application-forms/TEST.md, then a plan check of the template list on 3,000 rolled-back templates.
-- Fictional rows (e-mails at example.invalid, jobs and templates named "JP1B ...") are created inside one transaction that is rolled back at the end, so nothing
-- stays. The two THROW cases come last: a THROW inside the transaction dooms it, so it is rolled back there.
-- Run: sqlcmd -C -I -b -i db-test-694-forms.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(200), @Ok bit;
DECLARE @R TABLE (Result int);
DECLARE @J nvarchar(max), @K nvarchar(max), @Before nvarchar(max), @After nvarchar(max);
DECLARE @Parish int, @Diocese int, @Parish2 int, @Diocese2 int;
SELECT TOP (1) @Parish = Id, @Diocese = DioceseId FROM dbo.Parish WHERE IsDeleted = 0 AND VicariateId IS NOT NULL ORDER BY Id;
SELECT TOP (1) @Parish2 = Id, @Diocese2 = DioceseId FROM dbo.Parish WHERE IsDeleted = 0 AND VicariateId IS NOT NULL AND Id <> @Parish ORDER BY Id;

-- two parish Admins (Parish Posters) of two parishes
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@Diocese, @Parish, N'jp1b-forms@example.invalid', 0x00, N'Forms', N'Poster', 1, 1, 0, 0),
       (@Diocese2, @Parish2, N'jp1b-other@example.invalid', 0x00, N'Other', N'Poster', 1, 1, 0, 0);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, ParishId, IsAdult, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, u.PrimaryRoleId, 3, u.DioceseId, u.ParishId, 1, SYSUTCDATETIME()
FROM dbo.UserDetails AS u WHERE u.Email IN (N'jp1b-forms@example.invalid', N'jp1b-other@example.invalid');
DECLARE @P int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp1b-forms@example.invalid');
DECLARE @P2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp1b-other@example.invalid');
DECLARE @Category int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Closing date = DATEADD(DAY, 30, CAST(SYSUTCDATETIME() AS date));
DECLARE @Job int, @Closed int, @Other int, @Copy int, @T1 int, @T2 int, @T3 int;

INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @P, @HiringKind = 2, @HiringId = @Parish, @Title = N'JP1B Organist', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>Play.</p>', @WorkplaceTypeId = 1, @Location = N'Somewhere', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @Job = Result FROM @R; DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @P, @HiringKind = 2, @HiringId = @Parish, @Title = N'JP1B Closed', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>Closed.</p>', @WorkplaceTypeId = 1, @Location = N'Somewhere', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @Closed = Result FROM @R; DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @P, @HiringKind = 2, @HiringId = @Parish, @Title = N'JP1B Rules', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>Rules.</p>', @WorkplaceTypeId = 1, @Location = N'Somewhere', @ClosingDate = @Closing,
     @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @Other = Result FROM @R; DELETE FROM @R;

-- H1 save a form of every kind (the Yes / No option texts are the server's, an empty help text is stored as NULL)
SET @J = N'[{"Id":null,"Kind":1,"Text":" Why this job? ","HelpText":"  ","IsRequired":true,"Options":[]},
{"Kind":2,"Text":"Experience","HelpText":"A few lines","IsRequired":false,"Options":[]},
{"Kind":3,"Text":"Are you 18 or older?","IsRequired":true,"Options":[{"Text":"x","IsScreenOut":false},{"Text":"y","IsScreenOut":true}]},
{"Kind":4,"Text":"Shift","IsRequired":true,"Options":[{"Id":null,"Text":"Day","IsScreenOut":false},{"Text":" Night ","IsScreenOut":false}]},
{"Kind":5,"Text":"Instruments","IsRequired":false,"Options":[{"Text":"Organ","IsScreenOut":false},{"Text":"Piano","IsScreenOut":false},{"Text":"None","IsScreenOut":true}]},
{"Kind":6,"Text":"Years of practice","IsRequired":false,"Options":[]},
{"Kind":7,"Text":"Earliest start","IsRequired":false},
{"Kind":8,"Text":"Certificate","IsRequired":false,"Options":[]},
{"Kind":9,"Text":"Recording link","IsRequired":false,"Options":null}]';
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @Case = N'H1 save every kind: 1, 9 questions in order, 7 options, Yes / No texts, help text trimmed';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = 1
                AND (SELECT STRING_AGG(CONCAT(SortOrder, N':', Kind), N',') WITHIN GROUP (ORDER BY SortOrder) FROM JobPortal.JobQuestion WHERE JobId = @Job) = N'1:1,2:2,3:3,4:4,5:5,6:6,7:7,8:8,9:9'
                AND (SELECT COUNT(1) FROM JobPortal.JobQuestionOption AS o JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId WHERE q.JobId = @Job) = 7
                AND (SELECT STRING_AGG(CONCAT(o.Text, N'/', CAST(o.IsScreenOut AS int)), N',') WITHIN GROUP (ORDER BY o.SortOrder) FROM JobPortal.JobQuestionOption AS o JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId WHERE q.JobId = @Job AND q.Kind = 3) = N'Yes/0,No/1'
                AND EXISTS (SELECT 1 FROM JobPortal.JobQuestion WHERE JobId = @Job AND SortOrder = 1 AND Text = N'Why this job?' AND HelpText IS NULL AND IsRequired = 1)
                AND EXISTS (SELECT 1 FROM JobPortal.JobQuestionOption AS o JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId WHERE q.JobId = @Job AND o.Text = N'Night') THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- H2 get the form (ActionId 1): three result sets, run once
PRINT N'H2 ActionId 1 result sets:';
EXEC JobPortal.usp_JobForm_Manage @ActionId = 1, @AccountId = @P, @Id = @Job;
SET @Pass += 1; PRINT N'PASS H2 get the form runs (job row, 9 questions, 7 options above)';

-- H3 replace keeps ids: the set sent back with its ids, the first text changed, questions 5 to 9 removed, one new question added at the top
SELECT @Before = STRING_AGG(CAST(Id AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY SortOrder) FROM JobPortal.JobQuestion WHERE JobId = @Job AND SortOrder <= 4;
SET @J = (SELECT q.Id, q.Kind, q.Text, q.HelpText, q.IsRequired,
                 JSON_QUERY((SELECT o.Id, o.Text, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o WHERE o.QuestionId = q.Id ORDER BY o.SortOrder FOR JSON PATH)) AS Options
          FROM JobPortal.JobQuestion AS q WHERE q.JobId = @Job AND q.SortOrder <= 4 ORDER BY q.SortOrder FOR JSON PATH, INCLUDE_NULL_VALUES);
SET @J = JSON_MODIFY(@J, N'$[0].Text', N'Why do you want this job?');
SET @J = JSON_MODIFY(@J, N'append $', JSON_QUERY(N'{"Kind":1,"Text":"Nickname","IsRequired":false,"Options":[]}'));
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SELECT @After = STRING_AGG(CAST(Id AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY SortOrder) FROM JobPortal.JobQuestion WHERE JobId = @Job AND SortOrder <= 4;
SET @Case = N'H3 replace keeps ids: 1, ids of the kept questions unchanged, 5 questions, text changed, options of removed questions gone';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = 1 AND @Before = @After
                AND (SELECT COUNT(1) FROM JobPortal.JobQuestion WHERE JobId = @Job) = 5
                AND EXISTS (SELECT 1 FROM JobPortal.JobQuestion WHERE JobId = @Job AND SortOrder = 1 AND Text = N'Why do you want this job?')
                AND (SELECT COUNT(1) FROM JobPortal.JobQuestionOption AS o JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId WHERE q.JobId = @Job) = 4 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- H4 another unit's poster: -1, nothing written
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P2, @Id = @Job, @Questions = N'[]';
SET @Case = N'H4 other unit: -1, the form unchanged';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = -1 AND (SELECT COUNT(1) FROM JobPortal.JobQuestion WHERE JobId = @Job) = 5 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- H5 a Closed job (published, then closed by hand): -4
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @P, @Id = @Closed;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 7, @AccountId = @P, @Id = @Closed;
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Closed, @Questions = N'[{"Kind":1,"Text":"Q","IsRequired":false,"Options":[]}]';
SET @Case = N'H5 Closed job: publish 1, close 1, save form -4';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'1,1,-4' AND NOT EXISTS (SELECT 1 FROM JobPortal.JobQuestion WHERE JobId = @Closed) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- the locked form (JP4 sets FormLockedAt when the first application arrives); @K is the current set with its ids
UPDATE JobPortal.Job SET FormLockedAt = SYSUTCDATETIME() WHERE Id = @Job;
SET @K = (SELECT q.Id, q.Kind, q.Text, q.HelpText, q.IsRequired,
                 JSON_QUERY((SELECT o.Id, o.Text, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o WHERE o.QuestionId = q.Id ORDER BY o.SortOrder FOR JSON PATH)) AS Options
          FROM JobPortal.JobQuestion AS q WHERE q.JobId = @Job ORDER BY q.SortOrder FOR JSON PATH, INCLUDE_NULL_VALUES);

-- H6 locked: unchanged + a new optional question = 1
SET @J = JSON_MODIFY(@K, N'append $', JSON_QUERY(N'{"Kind":2,"Text":"Anything else?","IsRequired":false,"Options":[]}'));
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @Case = N'H6 locked: unchanged + new optional question 1';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = 1 AND (SELECT COUNT(1) FROM JobPortal.JobQuestion WHERE JobId = @Job) = 6 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END
SET @K = (SELECT q.Id, q.Kind, q.Text, q.HelpText, q.IsRequired,
                 JSON_QUERY((SELECT o.Id, o.Text, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o WHERE o.QuestionId = q.Id ORDER BY o.SortOrder FOR JSON PATH)) AS Options
          FROM JobPortal.JobQuestion AS q WHERE q.JobId = @Job ORDER BY q.SortOrder FOR JSON PATH, INCLUDE_NULL_VALUES);

-- H7 to H11 locked refusals: changed text, changed case of a text, removed question, new required question, changed screen-out of an option
SET @J = JSON_MODIFY(@K, N'$[1].Text', N'Experience in detail');
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @J = JSON_MODIFY(@K, N'$[1].Text', N'EXPERIENCE');
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
-- the first five of the six questions: the sixth is removed
SET @J = (SELECT q.Id, q.Kind, q.Text, q.HelpText, q.IsRequired,
                 JSON_QUERY((SELECT o.Id, o.Text, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o WHERE o.QuestionId = q.Id ORDER BY o.SortOrder FOR JSON PATH)) AS Options
          FROM JobPortal.JobQuestion AS q WHERE q.JobId = @Job AND q.SortOrder <= 5 ORDER BY q.SortOrder FOR JSON PATH, INCLUDE_NULL_VALUES);
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @J = JSON_MODIFY(@K, N'append $', JSON_QUERY(N'{"Kind":1,"Text":"Required later","IsRequired":true,"Options":[]}'));
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @J = JSON_MODIFY(@K, N'$[3].Options[0].IsScreenOut', CAST(1 AS bit));
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @Case = N'H7-H11 locked: changed text -7, changed case -7, removed question -7, new required -7, changed screen-out -7';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'-7,-7,-7,-7,-7' AND (SELECT COUNT(1) FROM JobPortal.JobQuestion WHERE JobId = @Job) = 6 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- H12 locked: the same questions in another order = 1
SET @J = (SELECT q.Id, q.Kind, q.Text, q.HelpText, q.IsRequired,
                 JSON_QUERY((SELECT o.Id, o.Text, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o WHERE o.QuestionId = q.Id ORDER BY o.SortOrder FOR JSON PATH)) AS Options
          FROM JobPortal.JobQuestion AS q WHERE q.JobId = @Job ORDER BY q.SortOrder DESC FOR JSON PATH, INCLUDE_NULL_VALUES);
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Job, @Questions = @J;
SET @Case = N'H12 locked: reordered 1';
SET @Ok = CASE WHEN (SELECT Result FROM @R) = 1 AND EXISTS (SELECT 1 FROM JobPortal.JobQuestion WHERE JobId = @Job AND SortOrder = 1 AND Text = N'Anything else?') THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- H13 invalid question sets: every rule refused with -6 (on the unlocked job @Other), nothing written
DECLARE @Bad TABLE (N int IDENTITY(1, 1) PRIMARY KEY, Questions nvarchar(max) NULL);
INSERT INTO @Bad (Questions) VALUES
    (NULL), (N'not json'), (N'{"Kind":1}'), (N'[1, 2]'),
    (N'[{"Kind":0,"Text":"Q","IsRequired":false,"Options":[]}]'),
    (N'[{"Kind":10,"Text":"Q","IsRequired":false,"Options":[]}]'),
    (N'[{"Kind":"abc","Text":"Q","IsRequired":false,"Options":[]}]'),
    (N'[{"Kind":1,"Text":"   ","IsRequired":false,"Options":[]}]'),
    (N'[{"Kind":1,"Text":"' + REPLICATE(N'a', 301) + N'","IsRequired":false,"Options":[]}]'),
    (N'[{"Kind":1,"Text":"Q","HelpText":"' + REPLICATE(N'a', 501) + N'","IsRequired":false,"Options":[]}]'),
    (N'[{"Kind":1,"Text":"Q","IsRequired":false,"Options":[{"Text":"A","IsScreenOut":false}]}]'),
    (N'[{"Kind":3,"Text":"Q","IsRequired":false,"Options":[{"Text":"Yes","IsScreenOut":false}]}]'),
    (N'[{"Kind":3,"Text":"Q","IsRequired":false,"Options":[{"Text":"Yes","IsScreenOut":true},{"Text":"No","IsScreenOut":true}]}]'),
    (N'[{"Kind":4,"Text":"Q","IsRequired":false,"Options":[{"Text":"A","IsScreenOut":false}]}]'),
    (N'[{"Kind":5,"Text":"Q","IsRequired":false,"Options":[{"Text":"Day","IsScreenOut":false},{"Text":"day","IsScreenOut":false}]}]'),
    (N'[{"Kind":4,"Text":"Q","IsRequired":false,"Options":[{"Text":"A","IsScreenOut":false},{"Text":"","IsScreenOut":false}]}]'),
    (N'[{"Kind":4,"Text":"Q","IsRequired":false,"Options":[{"Text":"A","IsScreenOut":false},{"Text":"' + REPLICATE(N'b', 151) + N'","IsScreenOut":false}]}]'),
    (N'[{"Kind":4,"Text":"Q","IsRequired":false,"Options":{"Text":"A"}}]'),
    (N'[{"Kind":4,"Text":"Q","IsRequired":false,"Options":"A"}]'),
    (N'[{"Id":"x","Kind":1,"Text":"Q","IsRequired":false,"Options":[]}]'),
    (N'[{"Id":' + CAST((SELECT TOP (1) Id FROM JobPortal.JobQuestion WHERE JobId = @Job) AS nvarchar(20)) + N',"Kind":1,"Text":"Q","IsRequired":false,"Options":[]}]');
INSERT INTO @Bad (Questions)
SELECT N'[' + STRING_AGG(CAST(N'{"Kind":1,"Text":"Q","IsRequired":false,"Options":[]}' AS nvarchar(max)), N',') + N']' FROM (SELECT TOP (21) 1 AS x FROM sys.all_objects) AS n;
INSERT INTO @Bad (Questions)
SELECT N'[{"Kind":4,"Text":"Q","IsRequired":false,"Options":[' + STRING_AGG(CAST(CONCAT(N'{"Text":"O', n.i, N'","IsScreenOut":false}') AS nvarchar(max)), N',') + N']}]'
FROM (SELECT TOP (21) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects) AS n;
DECLARE @N int = 1, @BadCount int = (SELECT COUNT(1) FROM @Bad), @BadSet nvarchar(max);
WHILE @N <= @BadCount        -- a test loop over the cases, not production code
BEGIN
    SELECT @BadSet = Questions FROM @Bad WHERE N = @N;
    INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Other, @Questions = @BadSet;
    SET @N += 1;
END
SET @Case = CONCAT(N'H13 invalid question sets: all ', @BadCount, N' refused with -6, nothing written');
SET @Ok = CASE WHEN (SELECT COUNT(1) FROM @R WHERE Result = -6) = @BadCount AND (SELECT COUNT(1) FROM @R) = @BadCount
                AND NOT EXISTS (SELECT 1 FROM JobPortal.JobQuestion WHERE JobId = @Other) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- H14 an empty set clears the form of an unlocked job
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Other, @Questions = N'[{"Kind":1,"Text":"Q","IsRequired":false,"Options":[]}]';
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @P, @Id = @Other, @Questions = N'[]';
SET @Case = N'H14 unlocked: save 1, empty set 1, no question left';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'1,1' AND NOT EXISTS (SELECT 1 FROM JobPortal.JobQuestion WHERE JobId = @Other) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- H15 duplicate copies the form (new rows, same texts and options), unlocked
DECLARE @R4 TABLE (Result int, F1 nvarchar(150) NULL, F2 nvarchar(150) NULL, F3 nvarchar(150) NULL);
INSERT INTO @R4 EXEC JobPortal.usp_Job_Manage @ActionId = 9, @AccountId = @P, @Id = @Job;
SELECT @Copy = Result FROM @R4;
SET @Case = N'H15 duplicate: the copy has the same questions and options under new ids, FormLockedAt NULL';
SET @Ok = CASE WHEN @Copy > @Job
                AND EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Copy AND FormLockedAt IS NULL AND Status = 1)
                AND (SELECT STRING_AGG(CONCAT(SortOrder, Kind, Text, IsRequired), N'|') WITHIN GROUP (ORDER BY SortOrder) FROM JobPortal.JobQuestion WHERE JobId = @Copy)
                  = (SELECT STRING_AGG(CONCAT(SortOrder, Kind, Text, IsRequired), N'|') WITHIN GROUP (ORDER BY SortOrder) FROM JobPortal.JobQuestion WHERE JobId = @Job)
                AND (SELECT STRING_AGG(CONCAT(q.SortOrder, o.SortOrder, o.Text, o.IsScreenOut), N'|') WITHIN GROUP (ORDER BY q.SortOrder, o.SortOrder) FROM JobPortal.JobQuestionOption AS o JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId WHERE q.JobId = @Copy)
                  = (SELECT STRING_AGG(CONCAT(q.SortOrder, o.SortOrder, o.Text, o.IsScreenOut), N'|') WITHIN GROUP (ORDER BY q.SortOrder, o.SortOrder) FROM JobPortal.JobQuestionOption AS o JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId WHERE q.JobId = @Job)
                AND NOT EXISTS (SELECT 1 FROM JobPortal.JobQuestion AS a JOIN JobPortal.JobQuestion AS b ON b.Id = a.Id WHERE a.JobId = @Copy AND b.JobId = @Job)
                AND (SELECT COUNT(1) FROM JobPortal.JobQuestion WHERE JobId = @Copy) = 6 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- H16 template insert (ids sent are ignored) and get
SET @J = N'[{"Id":999999,"Kind":4,"Text":"Shift","IsRequired":true,"Options":[{"Id":5,"Text":"Day","IsScreenOut":false},{"Text":"Night","IsScreenOut":true}]},{"Kind":1,"Text":"Why?","IsRequired":false,"Options":[]}]';
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P, @Name = N' JP1B Music Form ', @ResumeMode = 1, @CoverLetterMode = 3, @Questions = @J;
SELECT @T1 = Result FROM @R; DELETE FROM @R;
SET @Case = N'H16 template insert: new id, name trimmed, modes, 2 questions, 2 options';
SET @Ok = CASE WHEN @T1 > 0 AND EXISTS (SELECT 1 FROM JobPortal.FormTemplate WHERE Id = @T1 AND Name = N'JP1B Music Form' AND ResumeMode = 1 AND CoverLetterMode = 3 AND UnitKind = 2 AND UnitId = @Parish AND CreatedBy = @P)
                AND (SELECT COUNT(1) FROM JobPortal.FormTemplateQuestion WHERE TemplateId = @T1) = 2
                AND (SELECT COUNT(1) FROM JobPortal.FormTemplateOption AS o JOIN JobPortal.FormTemplateQuestion AS q ON q.Id = o.QuestionId WHERE q.TemplateId = @T1) = 2
                AND NOT EXISTS (SELECT 1 FROM JobPortal.FormTemplateQuestion WHERE Id = 999999 AND TemplateId = @T1) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END
PRINT N'H16 ActionId 4 result sets:';
EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 4, @AccountId = @P, @Id = @T1;

-- H17 template update replaces the questions; the name taken by another live template of the unit -8 (insert and update, any letter case)
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 2, @AccountId = @P, @Id = @T1, @Name = N'JP1B Choir Form', @ResumeMode = 2, @CoverLetterMode = 2, @Questions = N'[{"Kind":6,"Text":"Years","IsRequired":true,"Options":[]}]';
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P, @Name = N'JP1B Other Form', @ResumeMode = 1, @CoverLetterMode = 2, @Questions = N'[]';
SELECT TOP (1) @T2 = Result FROM @R WHERE Result > 1;
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P, @Name = N'jp1b choir form', @ResumeMode = 1, @CoverLetterMode = 2, @Questions = N'[]';
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 2, @AccountId = @P, @Id = @T2, @Name = N'JP1B Choir Form', @ResumeMode = 1, @CoverLetterMode = 2, @Questions = N'[]';
SET @Case = N'H17 template update 1 (questions replaced), name taken on insert -8 and on update -8';
SET @Ok = CASE WHEN (SELECT STRING_AGG(CASE WHEN Result > 1 THEN 0 ELSE Result END, ',') FROM @R) = N'1,0,-8,-8'
                AND EXISTS (SELECT 1 FROM JobPortal.FormTemplate WHERE Id = @T1 AND Name = N'JP1B Choir Form' AND ResumeMode = 2 AND UpdatedBy = @P AND UpdatedAt IS NOT NULL)
                AND (SELECT STRING_AGG(Text, N',') FROM JobPortal.FormTemplateQuestion WHERE TemplateId = @T1) = N'Years'
                AND NOT EXISTS (SELECT 1 FROM JobPortal.FormTemplateOption AS o JOIN JobPortal.FormTemplateQuestion AS q ON q.Id = o.QuestionId WHERE q.TemplateId = @T1) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- H18 another unit's poster: update -1, delete -1, the same name is free in its own unit
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 2, @AccountId = @P2, @Id = @T1, @Name = N'Taken over', @ResumeMode = 1, @CoverLetterMode = 2, @Questions = N'[]';
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 3, @AccountId = @P2, @Id = @T1;
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P2, @Name = N'JP1B Choir Form', @ResumeMode = 1, @CoverLetterMode = 2, @Questions = N'[]';
SET @Case = N'H18 other unit: update -1, delete -1, own template of the same name created';
SET @Ok = CASE WHEN (SELECT STRING_AGG(CASE WHEN Result > 1 THEN 0 ELSE Result END, ',') FROM @R) = N'-1,-1,0'
                AND EXISTS (SELECT 1 FROM JobPortal.FormTemplate WHERE Id = @T1 AND Name = N'JP1B Choir Form' AND IsDeleted = 0) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- H19 template rules: empty name -6, mode 0 -6, invalid question set -6; Seeker-less account (not a Poster) -2
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P, @Name = N'  ', @ResumeMode = 1, @CoverLetterMode = 2, @Questions = N'[]';
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P, @Name = N'JP1B Mode', @ResumeMode = 0, @CoverLetterMode = 2, @Questions = N'[]';
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P, @Name = N'JP1B Bad', @ResumeMode = 1, @CoverLetterMode = 2, @Questions = N'[{"Kind":4,"Text":"Q","IsRequired":false,"Options":[]}]';
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = -1, @Name = N'JP1B None', @ResumeMode = 1, @CoverLetterMode = 2, @Questions = N'[]';
INSERT INTO @R EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = -1, @Id = @Job, @Questions = N'[]';
SET @Case = N'H19 template rules: empty name -6, mode 0 -6, choice without options -6; no Poster: template -2, job form -2';
SET @Ok = CASE WHEN (SELECT STRING_AGG(Result, ',') FROM @R) = N'-6,-6,-6,-2,-2' AND NOT EXISTS (SELECT 1 FROM JobPortal.FormTemplate WHERE Name IN (N'JP1B Mode', N'JP1B Bad', N'JP1B None')) THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- H20 template delete (soft) 1, again -1, the name is free again
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 3, @AccountId = @P, @Id = @T1;
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 3, @AccountId = @P, @Id = @T1;
INSERT INTO @R EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 1, @AccountId = @P, @Name = N'JP1B Choir Form', @ResumeMode = 1, @CoverLetterMode = 2, @Questions = N'[]';
SELECT TOP (1) @T3 = Result FROM @R WHERE Result > 1;
SET @Case = N'H20 template delete 1, delete again -1, the name reused';
SET @Ok = CASE WHEN (SELECT STRING_AGG(CASE WHEN Result > 1 THEN 0 ELSE Result END, ',') FROM @R) = N'1,-1,0'
                AND EXISTS (SELECT 1 FROM JobPortal.FormTemplate WHERE Id = @T1 AND IsDeleted = 1 AND UpdatedBy = @P) AND @T3 > @T1 THEN 1 ELSE 0 END; DELETE FROM @R;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case; END

-- Plan check of usp_FormTemplate_Manage 5 (the list): 3,000 templates, 150 of the poster's parish, the rest over 29 other parishes' ids; 3 questions each
;WITH n AS (SELECT TOP (3000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO JobPortal.FormTemplate (UnitKind, UnitId, Name, ResumeMode, CoverLetterMode, CreatedBy, UpdatedAt)
SELECT 2, CASE WHEN i % 20 = 0 THEN @Parish ELSE 1000000 + i % 29 END, CONCAT(N'Plan Form ', i), 1, 2, @P, CASE WHEN i % 3 = 0 THEN DATEADD(MINUTE, i, SYSUTCDATETIME()) END
FROM n;
INSERT INTO JobPortal.FormTemplateQuestion (TemplateId, SortOrder, Kind, Text, IsRequired)
SELECT t.Id, s.SortOrder, 1, N'Question', 0 FROM JobPortal.FormTemplate AS t CROSS JOIN (VALUES (CAST(1 AS tinyint)), (2), (3)) AS s (SortOrder) WHERE t.Name LIKE N'Plan Form %';
DECLARE @PlanAll int = (SELECT COUNT(1) FROM JobPortal.FormTemplate WHERE Name LIKE N'Plan Form %'),
        @PlanOwn int = (SELECT COUNT(1) FROM JobPortal.FormTemplate WHERE Name LIKE N'Plan Form %' AND UnitId = @Parish);
PRINT CONCAT(N'Plan rows: ', @PlanAll, N' templates (', @PlanOwn, N' of the poster''s parish)');
DECLARE @Start datetime2(7);
SET STATISTICS IO ON;
SET @Start = SYSDATETIME();
EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 5, @AccountId = @P, @PageNumber = 1, @PageSize = 5;
PRINT CONCAT(N'Default list (Name asc), page 1 of 5: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
SET @Start = SYSDATETIME();
EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 5, @AccountId = @P, @PageNumber = 2, @PageSize = 5, @Search = N'Plan Form 1', @SortBy = 'UpdatedAt', @SortDescending = 1;
PRINT CONCAT(N'Search "Plan Form 1", sort by UpdatedAt desc, page 2 of 5: ', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms');
SET STATISTICS IO OFF;

-- H21, H22 an unknown ActionId THROWs (the THROW dooms the transaction, so it is rolled back after the first)
BEGIN TRY
    EXEC JobPortal.usp_JobForm_Manage @ActionId = 3, @AccountId = @P;
    SET @Fail += 1; PRINT N'FAIL H21 usp_JobForm_Manage unknown ActionId THROWs';
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 50001 BEGIN SET @Pass += 1; PRINT N'PASS H21 usp_JobForm_Manage unknown ActionId THROWs 50001'; END
    ELSE BEGIN SET @Fail += 1; PRINT N'FAIL H21 usp_JobForm_Manage unknown ActionId: ' + ERROR_MESSAGE(); END
END CATCH
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
BEGIN TRY
    EXEC JobPortal.usp_FormTemplate_Manage @ActionId = 6, @AccountId = -1;
    SET @Fail += 1; PRINT N'FAIL H22 usp_FormTemplate_Manage unknown ActionId THROWs';
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 50001 BEGIN SET @Pass += 1; PRINT N'PASS H22 usp_FormTemplate_Manage unknown ActionId THROWs 50001'; END
    ELSE BEGIN SET @Fail += 1; PRINT N'FAIL H22 usp_FormTemplate_Manage unknown ActionId: ' + ERROR_MESSAGE(); END
END CATCH

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
PRINT CONCAT(N'db-test-694: ', @Pass, N' passed, ', @Fail, N' failed (rolled back).');
IF @Fail > 0 THROW 50000, N'db-test-694 failed.', 1;
