-- 711_JobPortal_Application_Manage.sql
-- Job Portal, phase JP4 find and apply (2026-12-07, .claude/phases/JobPortal/phase-4-find-and-apply/PHASE.md D4-8, D4-10 to D4-12; JP-D13, JP-D16, JP-D19, JP-D20;
-- PHASES.md open item 12): Easy Apply and My Applications, the seeker side of an application.
--
-- JobPortal.usp_Application_Manage, @ActionId in ascending order with no gap. 1, 2, 4 and 5 keep the default meanings of rule 0.25 (insert, update, get by id,
-- list); 3 is the apply form instead of a delete (a seeker never deletes an application: it is withdrawn, 2), recorded in backend-api-standards
-- references/known-deviations.md. Every action starts with JobPortal.fn_SeekerAccount (704): not a current Job Seeker = -2 (the reads return empty result sets).
--   1 (DefaultNumber.One)    apply to @JobId (Easy Apply). Inputs built by the API: @CoverLetter (plain text), @Answers (a JSON array of
--                            {"QuestionId": n, "Value": "..." | null, "OptionIds": [n, ...]}), @Files (a JSON array of the files the API stored already:
--                            {"Kind": 1 the résumé copy | 2 a file answer, "QuestionId": n | null, "FileName", "DisplayName", "FileType", "SizeBytes"}).
--                            The shapes are checked first (lengths before ISJSON / OPENJSON; any failure -3). The profile snapshot (JSON: the account and place
--                            names, the summary, experiences, education, certifications, skills, languages and the badges the seeker shows) is built here
--                            from the stored profile, never from the request. Then, in ONE transaction and in this order (PHASES open item 12):
--                              (a) lock the JobPortal.Job row (UPDLOCK, HOLDLOCK; usp_JobForm_Manage 2 takes the same lock, so a form save waits);
--                              (b) set Job.FormLockedAt when it is NULL (remembered, so a refusal below puts it back to NULL in the same transaction:
--                                  a refused or failed apply never locks a form);
--                              (c) re-check: the job is visible to the seeker (fn_VisibleJob: Open, not deleted, in the audience) and its ApplyMethod is 1,
--                                  else -1; the seeker has no application to it (also not a withdrawn one), else -6;
--                              (d) read the job's question and option ids and check the answers by id, never by position: each answer names a question of
--                                  this job once; short text 1 to 300, long text 1 to 4,000, Yes / No and single choice exactly one option of that question,
--                                  multiple choice one or more options of that question, number a decimal(19,4), date 'yyyy-MM-dd', link an https address up to
--                                  500, file exactly one file (kind 2) and no value; an answer with no value and no option is "not answered"; every required
--                                  question answered; a file only for a File question of this job. Any failure -3;
--                              (e) the résumé and cover letter follow the job's modes: Required (1) must be given (-4 résumé, -5 cover letter), Optional (2) as
--                                  sent, Hidden (3) not stored (ResumeRecorded 0 tells the API to remove the copy it stored);
--                              (f) insert Application (status 1, IsNotQualified when any chosen option is screen-out), the answers, the options, the files and
--                                  the first ApplicationHistory row (1 Applied by the applicant). The unique index UX_Application_JobId_AccountId is the last guard.
--                            Result = the new application id with ResumeRecorded, or a refusal with ResumeRecorded 0.
--   2 (DefaultNumber.Two)    withdraw the application @Id of the seeker: only while its status is 1 Applied or 2 Shortlisted (-7 otherwise; another account's or
--                            an unknown id -1); status 5 Withdrawn and a history row, under the application row lock. Result 1
--   3 (DefaultNumber.Three)  the apply form of @JobId (only a visible job with ApplyMethod 1; no rows otherwise): (1) the job (JobId, Title, HiringName,
--                            ResumeMode, CoverLetterMode, HasApplied), (2) its questions (Id, Kind, Text, HelpText, IsRequired) in order, (3) their options
--                            (QuestionId, Id, Text; IsScreenOut is never answered), (4) the seeker's résumés (the usp_Resume_Manage 5 list), (5) the profile
--                            completeness items (Code, IsDone; the rule of usp_Profile_Manage 1)
--   4 (DefaultNumber.Four)   one application of the seeker (@Id; another account's or unknown: no rows). Not limited by fn_VisibleJob: an application stays the
--                            seeker's record after the job closes or leaves the audience (D4-1). (1) the application (Id, JobId, JobTitle, HiringName, Status,
--                            ViewedByEmployer, AppliedAt, CoverLetter, ResumeName, CanWithdraw), (2) the history (Status, At), (3) the answers (QuestionId,
--                            QuestionText, Kind, Value as text, FileName = the display name of a file answer), (4) the chosen options (QuestionId, Text).
--                            IsNotQualified, the snapshot and the stored file names are never answered
--   5 (DefaultNumber.Five)   My Applications: one page, newest first (AppliedAt descending, then kind, then job id descending), then the total count, of both kinds:
--                            1 an application in Job Portal (ApplicationId, Status, ViewedByEmployer = FirstViewedAt is set), 2 an external job marked
--                            "I applied" (JobPortal.ExternalApply.AppliedAt). @Status (1 to 5) filters the applications and leaves the external rows out
--   any other value: THROW 50001.
-- Result codes (JobPortal Infrastructure enum SeekerJobStatus): a positive id or 1 done, -1 not found, -2 not a current Job Seeker, -3 the answers (or a value)
-- break a rule, -4 the résumé is required, -5 the cover letter is required, -6 already applied, -7 the application can no longer be withdrawn. A refusal inside
-- the transaction COMMITs (after undoing its own FormLockedAt) and never ROLLBACKs (safe under INSERT ... EXEC, Msg 3915).
-- Indexes relied on: PK_Job (the lock), fn_VisibleJob's (707), UX_Application_JobId_AccountId (the duplicate check), IX_JobQuestion_JobId,
-- IX_JobQuestionOption_QuestionId, PK_Application (withdraw, get), IX_Application_AccountId_AppliedAt (the list), IX_ExternalApply_AccountId_AppliedAt (the list,
-- kind 2), IX_ApplicationHistory_ApplicationId, PK_ApplicationAnswer, PK_ApplicationAnswerOption, IX_ApplicationFile_ApplicationId, IX_Resume_AccountId.
-- Plan check (rule 0.28.8): My Applications at 100,000 rows in Source/Tests/Database/JobPortal/phase-4-find-and-apply/db-plan-709-find-jobs.sql.
-- Depends on: 694 (JobQuestion, JobQuestionOption, Job.FormLockedAt), 703, 704 (fn_SeekerAccount, fn_AccountBadge), 707 (fn_VisibleJob), 708 (tables).
-- Check: db-test-711-application.sql (also the two-session form-lock check) in the same folder. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Application_Manage
    @ActionId    int,
    @AccountId   int,
    @Id          int           = NULL,
    @JobId       int           = NULL,
    @CoverLetter nvarchar(max) = NULL,
    @Answers     nvarchar(max) = NULL,
    @Files       nvarchar(max) = NULL,
    @Status      tinyint       = NULL,
    @PageNumber  int           = 1,
    @PageSize    int           = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Bad bit = 0, @Refusal int, @Found int, @Method tinyint, @ResumeMode tinyint, @CoverLetterMode tinyint, @LockedHere int = 0,
            @NewId int, @OldStatus tinyint, @Snapshot nvarchar(max), @ResumeRecorded bit = 0, @JobOk bit = 0,
            @AnswersMaxLength int = 600000,      -- characters of @Answers: 20 answers of 4,000 characters even escaped as \uXXXX fit; refused before ISJSON or OPENJSON
            @FilesMaxLength int = 20000,         -- characters of @Files: 21 file rows fit many times over
            @CoverLetterMax int = 4000,          -- API ApplicationLimits.CoverLetterMaxLength
            @ShortTextMax int = 300,             -- API ApplicationLimits.ShortTextMaxLength
            @LongTextMax int = 4000,             -- API ApplicationLimits.LongTextMaxLength
            @LinkMax int = 500,                  -- API ApplicationLimits.LinkMaxLength
            @OptionsMax int = 20,                -- options of one answer (FormLimits.OptionsMax)
            @AnswersMax int = 20,                -- answers of one application (FormLimits.QuestionsMax)
            @MaxBytes int = 5242880,             -- API ResumeLimits.MaxBytes (5 MB): every stored file
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @A TABLE (Position int NOT NULL PRIMARY KEY, QuestionText nvarchar(max) NULL, QuestionId int NULL, Value nvarchar(max) NULL, OptionIds nvarchar(max) NULL, Kind tinyint NULL, IsBlank bit NOT NULL DEFAULT (0));
    DECLARE @AO TABLE (Position int NOT NULL, OptionPosition int NOT NULL, OptionId int NULL, PRIMARY KEY (Position, OptionPosition));
    DECLARE @F TABLE (Position int NOT NULL PRIMARY KEY, Kind int NULL, QuestionId int NULL, FileName nvarchar(max) NULL, DisplayName nvarchar(max) NULL, FileType nvarchar(max) NULL, SizeBytes int NULL);
    DECLARE @Q TABLE (Id int NOT NULL PRIMARY KEY, Kind tinyint NOT NULL, IsRequired bit NOT NULL);
    DECLARE @QO TABLE (Id int NOT NULL PRIMARY KEY, QuestionId int NOT NULL, IsScreenOut bit NOT NULL);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId IN (1, 2) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result, CAST(0 AS bit) AS ResumeRecorded;
        RETURN;
    END

    IF @ActionId = 1        -- apply
    BEGIN
        -- the shapes: lengths first, each in its own IF, before ISJSON or OPENJSON read the text
        SET @CoverLetter = NULLIF(TRIM(@Ws FROM @CoverLetter), N'');
        IF LEN(@CoverLetter) > @CoverLetterMax OR DATALENGTH(@Answers) / 2 > @AnswersMaxLength OR DATALENGTH(@Files) / 2 > @FilesMaxLength
            SET @Bad = 1;
        ELSE IF (@Answers IS NOT NULL AND (ISJSON(@Answers) = 0 OR LEFT(LTRIM(@Answers), 1) <> N'['))
             OR (@Files IS NOT NULL AND (ISJSON(@Files) = 0 OR LEFT(LTRIM(@Files), 1) <> N'['))
            SET @Bad = 1;
        ELSE IF EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@Answers, N'[]')) WHERE type <> 5) OR EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@Files, N'[]')) WHERE type <> 5)
            SET @Bad = 1;        -- every entry must be an object
        ELSE
        BEGIN
            INSERT INTO @A (Position, QuestionText, Value, OptionIds)
            SELECT CAST(j.[key] AS int), x.QuestionId, NULLIF(TRIM(@Ws FROM x.Value), N''), x.OptionIds
            FROM OPENJSON(ISNULL(@Answers, N'[]')) AS j
            CROSS APPLY OPENJSON(j.value) WITH (QuestionId nvarchar(max) '$.QuestionId', Value nvarchar(max) '$.Value', OptionIds nvarchar(max) '$.OptionIds' AS JSON) AS x;
            UPDATE @A SET QuestionId = TRY_CONVERT(int, QuestionText);

            IF EXISTS (SELECT 1 FROM @A WHERE OptionIds IS NOT NULL AND LEFT(LTRIM(OptionIds), 1) <> N'[')
                SET @Bad = 1;
            ELSE
                INSERT INTO @AO (Position, OptionPosition, OptionId)
                SELECT a.Position, CAST(o.[key] AS int), CASE WHEN o.type = 2 THEN TRY_CONVERT(int, o.value) END
                FROM @A AS a
                CROSS APPLY OPENJSON(ISNULL(a.OptionIds, N'[]')) AS o;

            INSERT INTO @F (Position, Kind, QuestionId, FileName, DisplayName, FileType, SizeBytes)
            SELECT CAST(j.[key] AS int), TRY_CONVERT(int, x.Kind), TRY_CONVERT(int, x.QuestionId), NULLIF(TRIM(@Ws FROM x.FileName), N''),
                   NULLIF(TRIM(@Ws FROM x.DisplayName), N''), x.FileType, TRY_CONVERT(int, x.SizeBytes)
            FROM OPENJSON(ISNULL(@Files, N'[]')) AS j
            CROSS APPLY OPENJSON(j.value) WITH (Kind nvarchar(max) '$.Kind', QuestionId nvarchar(max) '$.QuestionId', FileName nvarchar(max) '$.FileName',
                                                DisplayName nvarchar(max) '$.DisplayName', FileType nvarchar(max) '$.FileType', SizeBytes nvarchar(max) '$.SizeBytes') AS x;

            IF @Bad = 0 AND (
                   (SELECT COUNT(1) FROM @A) > @AnswersMax
                OR EXISTS (SELECT 1 FROM @A WHERE QuestionId IS NULL OR QuestionId <= 0 OR LEN(Value) > @LongTextMax)
                OR EXISTS (SELECT 1 FROM @A GROUP BY QuestionId HAVING COUNT(1) > 1)
                OR EXISTS (SELECT 1 FROM @AO WHERE OptionId IS NULL OR OptionId <= 0)
                OR EXISTS (SELECT 1 FROM @AO GROUP BY Position HAVING COUNT(1) > @OptionsMax OR COUNT(DISTINCT OptionId) <> COUNT(1))
                OR EXISTS (SELECT 1 FROM @F WHERE Kind IS NULL OR Kind NOT IN (1, 2) OR (Kind = 1 AND QuestionId IS NOT NULL) OR (Kind = 2 AND (QuestionId IS NULL OR QuestionId <= 0))
                                              OR FileName IS NULL OR LEN(FileName) > 100 OR DisplayName IS NULL OR LEN(DisplayName) > 255
                                              OR ISNULL(FileType, N'') NOT IN (N'pdf', N'doc', N'docx') OR SizeBytes IS NULL OR SizeBytes NOT BETWEEN 1 AND @MaxBytes)
                OR (SELECT COUNT(1) FROM @F WHERE Kind = 1) > 1
                OR EXISTS (SELECT 1 FROM @F WHERE Kind = 2 GROUP BY QuestionId HAVING COUNT(1) > 1))
                SET @Bad = 1;
            -- an answer with no value and no option is "not answered"
            UPDATE a SET IsBlank = 1 FROM @A AS a WHERE a.Value IS NULL AND NOT EXISTS (SELECT 1 FROM @AO AS o WHERE o.Position = a.Position);
        END

        -- the profile snapshot, from the stored profile and the shown badges (before the transaction: the badge sources are read here, not under the job lock)
        SET @Snapshot =
            (SELECT c.FirstName, c.LastName, c.Email, c.DioceseName, c.VicariateName, c.ParishName, c.OrganizationName, p.Headline, p.About,
                    (SELECT e.Title, e.Organization, e.Location, CONVERT(char(10), e.StartMonth, 23) AS StartMonth, CONVERT(char(10), e.EndMonth, 23) AS EndMonth, e.Description
                     FROM JobPortal.ProfileExperience AS e WHERE e.AccountId = c.AccountId ORDER BY e.SortOrder FOR JSON PATH) AS Experiences,
                    (SELECT ed.School, ed.Qualification, ed.Field, l.Name AS EducationLevel, CAST(ed.StartYear AS int) AS StartYear, CAST(ed.EndYear AS int) AS EndYear
                     FROM JobPortal.ProfileEducation AS ed LEFT JOIN JobPortal.EducationLevel AS l ON l.Id = ed.EducationLevelId
                     WHERE ed.AccountId = c.AccountId ORDER BY ed.SortOrder FOR JSON PATH) AS Education,
                    (SELECT ce.Name, ce.Issuer, CONVERT(char(10), ce.IssuedMonth, 23) AS IssuedMonth, CONVERT(char(10), ce.ExpiresMonth, 23) AS ExpiresMonth, ce.Link, ce.Description
                     FROM JobPortal.ProfileCertification AS ce WHERE ce.AccountId = c.AccountId ORDER BY ce.SortOrder FOR JSON PATH) AS Certifications,
                    (SELECT k.Name FROM JobPortal.ProfileSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.AccountId = c.AccountId ORDER BY s.SortOrder FOR JSON PATH) AS Skills,
                    (SELECT pl.Name, ll.Name AS Level FROM JobPortal.ProfileLanguage AS pl JOIN JobPortal.LanguageLevel AS ll ON ll.Id = pl.LevelId
                     WHERE pl.AccountId = c.AccountId ORDER BY pl.SortOrder FOR JSON PATH) AS Languages,
                    (SELECT CAST(b.Kind AS int) AS Kind, b.Label FROM JobPortal.fn_AccountBadge(c.AccountId) AS b
                     JOIN JobPortal.ProfileBadge AS pb ON pb.AccountId = c.AccountId AND pb.Kind = b.Kind AND pb.SourceId = b.SourceId AND pb.IsShown = 1
                     ORDER BY b.Kind, b.Label FOR JSON PATH) AS Badges
             FROM JobPortal.fn_AccountCurrent() AS c
             LEFT JOIN JobPortal.Profile AS p ON p.AccountId = c.AccountId
             WHERE c.AccountId = @SeekerId
             FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES);

        BEGIN TRY
            BEGIN TRANSACTION;
            -- (a) the job row lock, the same lock usp_JobForm_Manage 2 takes
            SELECT @Found = Id, @Method = ApplyMethod, @ResumeMode = ResumeMode, @CoverLetterMode = CoverLetterMode
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @JobId;
            -- (b) the form is locked before its questions are read
            UPDATE JobPortal.Job SET FormLockedAt = @Now WHERE Id = @Found AND FormLockedAt IS NULL;
            SET @LockedHere = @@ROWCOUNT;

            -- (c) visible, Open, apply method 1; not applied yet
            SET @Refusal = CASE WHEN @Found IS NULL OR @Method <> 1 OR NOT EXISTS (SELECT 1 FROM JobPortal.fn_VisibleJob(@SeekerId) AS v WHERE v.JobId = @Found) THEN -1
                                WHEN EXISTS (SELECT 1 FROM JobPortal.Application WHERE JobId = @Found AND AccountId = @SeekerId) THEN -6
                                WHEN @Bad = 1 THEN -3 END;

            -- (d) the question and option ids of the job, read under the lock, and the answers checked against them
            IF @Refusal IS NULL
            BEGIN
                INSERT INTO @Q (Id, Kind, IsRequired) SELECT q.Id, q.Kind, q.IsRequired FROM JobPortal.JobQuestion AS q WHERE q.JobId = @Found;
                INSERT INTO @QO (Id, QuestionId, IsScreenOut)
                SELECT o.Id, o.QuestionId, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o JOIN @Q AS q ON q.Id = o.QuestionId;
                UPDATE a SET Kind = q.Kind FROM @A AS a JOIN @Q AS q ON q.Id = a.QuestionId;

                SET @Refusal =
                    CASE WHEN EXISTS (SELECT 1 FROM @A WHERE Kind IS NULL) THEN -3                                        -- not a question of this job
                         WHEN EXISTS (SELECT 1 FROM @A AS a WHERE a.Kind = 8 AND a.IsBlank = 0) THEN -3                   -- a File question takes a file only
                         WHEN EXISTS (SELECT 1 FROM @A AS a WHERE a.IsBlank = 0 AND a.Kind NOT IN (3, 4, 5, 8)
                                                               AND EXISTS (SELECT 1 FROM @AO AS o WHERE o.Position = a.Position)) THEN -3        -- options on a kind without options
                         WHEN EXISTS (SELECT 1 FROM @A AS a WHERE a.IsBlank = 0 AND a.Kind IN (3, 4, 5) AND a.Value IS NOT NULL) THEN -3       -- a text on a choice
                         WHEN EXISTS (SELECT 1 FROM @A AS a WHERE a.IsBlank = 0 AND (
                                         (a.Kind = 1 AND (a.Value IS NULL OR LEN(a.Value) > @ShortTextMax))
                                      OR (a.Kind = 2 AND (a.Value IS NULL OR LEN(a.Value) > @LongTextMax))
                                      OR (a.Kind = 6 AND TRY_CONVERT(decimal(19, 4), a.Value) IS NULL)
                                      OR (a.Kind = 7 AND (LEN(a.Value) <> 10 OR TRY_CONVERT(date, a.Value, 23) IS NULL))
                                      OR (a.Kind = 9 AND (a.Value IS NULL OR LEN(a.Value) > @LinkMax OR a.Value NOT LIKE N'https://_%' OR a.Value LIKE N'% %'))
                                      OR (a.Kind IN (3, 4) AND (SELECT COUNT(1) FROM @AO AS o WHERE o.Position = a.Position) <> 1)
                                      OR (a.Kind = 5 AND (SELECT COUNT(1) FROM @AO AS o WHERE o.Position = a.Position) < 1))) THEN -3
                         -- every chosen option is an option of that same question
                         WHEN EXISTS (SELECT 1 FROM @AO AS o JOIN @A AS a ON a.Position = o.Position
                                      WHERE NOT EXISTS (SELECT 1 FROM @QO AS qo WHERE qo.Id = o.OptionId AND qo.QuestionId = a.QuestionId)) THEN -3
                         -- a file only for a File question of this job
                         WHEN EXISTS (SELECT 1 FROM @F AS f WHERE f.Kind = 2 AND NOT EXISTS (SELECT 1 FROM @Q AS q WHERE q.Id = f.QuestionId AND q.Kind = 8)) THEN -3
                         -- every required question answered
                         WHEN EXISTS (SELECT 1 FROM @Q AS q WHERE q.IsRequired = 1 AND q.Kind <> 8
                                                             AND NOT EXISTS (SELECT 1 FROM @A AS a WHERE a.QuestionId = q.Id AND a.IsBlank = 0)) THEN -3
                         WHEN EXISTS (SELECT 1 FROM @Q AS q WHERE q.IsRequired = 1 AND q.Kind = 8
                                                             AND NOT EXISTS (SELECT 1 FROM @F AS f WHERE f.Kind = 2 AND f.QuestionId = q.Id)) THEN -3
                         -- (e) the modes
                         WHEN @ResumeMode = 1 AND NOT EXISTS (SELECT 1 FROM @F WHERE Kind = 1) THEN -4
                         WHEN @CoverLetterMode = 1 AND @CoverLetter IS NULL THEN -5
                    END;
            END

            IF @Refusal IS NOT NULL
            BEGIN
                IF @LockedHere = 1
                    UPDATE JobPortal.Job SET FormLockedAt = NULL WHERE Id = @Found;        -- a refused apply leaves the form as it was
                COMMIT TRANSACTION;        -- nothing else was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result, CAST(0 AS bit) AS ResumeRecorded;
                RETURN;
            END

            -- (f) the application, its answers, options, files and the first history row
            SET @ResumeRecorded = CASE WHEN @ResumeMode <> 3 AND EXISTS (SELECT 1 FROM @F WHERE Kind = 1) THEN 1 ELSE 0 END;
            INSERT INTO JobPortal.Application (JobId, AccountId, Status, CoverLetter, IsNotQualified, ProfileSnapshot, AppliedAt, StatusChangedAt)
            VALUES (@Found, @SeekerId, 1, CASE WHEN @CoverLetterMode <> 3 THEN @CoverLetter END,
                    CASE WHEN EXISTS (SELECT 1 FROM @AO AS o JOIN @QO AS qo ON qo.Id = o.OptionId WHERE qo.IsScreenOut = 1) THEN 1 ELSE 0 END,
                    ISNULL(@Snapshot, N'{}'), @Now, @Now);
            SET @NewId = SCOPE_IDENTITY();

            INSERT INTO JobPortal.ApplicationAnswer (ApplicationId, QuestionId, TextValue, NumberValue, DateValue)
            SELECT @NewId, a.QuestionId,
                   CASE WHEN a.Kind IN (1, 2, 9) THEN a.Value END,
                   CASE WHEN a.Kind = 6 THEN TRY_CONVERT(decimal(19, 4), a.Value) END,
                   CASE WHEN a.Kind = 7 THEN TRY_CONVERT(date, a.Value, 23) END
            FROM @A AS a
            WHERE a.IsBlank = 0
            UNION ALL
            SELECT @NewId, f.QuestionId, NULL, NULL, NULL FROM @F AS f WHERE f.Kind = 2;

            INSERT INTO JobPortal.ApplicationAnswerOption (ApplicationId, QuestionId, OptionId)
            SELECT @NewId, a.QuestionId, o.OptionId FROM @AO AS o JOIN @A AS a ON a.Position = o.Position;

            INSERT INTO JobPortal.ApplicationFile (ApplicationId, Kind, QuestionId, FileName, DisplayName, FileType, SizeBytes)
            SELECT @NewId, CAST(f.Kind AS tinyint), f.QuestionId, f.FileName, f.DisplayName, f.FileType, f.SizeBytes
            FROM @F AS f
            WHERE f.Kind = 2 OR @ResumeRecorded = 1;

            INSERT INTO JobPortal.ApplicationHistory (ApplicationId, Status, ChangedAt, ChangedBy) VALUES (@NewId, 1, @Now, @SeekerId);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result, @ResumeRecorded AS ResumeRecorded;
    END
    ELSE IF @ActionId = 2        -- withdraw while Applied or Shortlisted
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @OldStatus = Status FROM JobPortal.Application WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND AccountId = @SeekerId;
            SET @Refusal = CASE WHEN @OldStatus IS NULL THEN -1 WHEN @OldStatus NOT IN (1, 2) THEN -7 END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result, CAST(0 AS bit) AS ResumeRecorded;
                RETURN;
            END

            UPDATE JobPortal.Application SET Status = 5, StatusChangedAt = @Now WHERE Id = @Id;
            INSERT INTO JobPortal.ApplicationHistory (ApplicationId, Status, ChangedAt, ChangedBy) VALUES (@Id, 5, @Now, @SeekerId);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, CAST(0 AS bit) AS ResumeRecorded;
    END
    ELSE IF @ActionId = 3        -- the apply form of a visible Easy Apply job
    BEGIN
        SELECT @Found = j.Id
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE v.JobId = @JobId AND j.ApplyMethod = 1;
        SET @JobOk = CASE WHEN @Found IS NULL THEN 0 ELSE 1 END;

        SELECT j.Id AS JobId, j.Title, j.HiringName, CAST(j.ResumeMode AS int) AS ResumeMode, CAST(j.CoverLetterMode AS int) AS CoverLetterMode,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = j.Id AND a.AccountId = @SeekerId) THEN 1 ELSE 0 END AS bit) AS HasApplied
        FROM JobPortal.Job AS j
        WHERE j.Id = @Found;
        SELECT q.Id, CAST(q.Kind AS int) AS Kind, q.Text, q.HelpText, q.IsRequired FROM JobPortal.JobQuestion AS q WHERE q.JobId = @Found ORDER BY q.SortOrder, q.Id;
        SELECT o.QuestionId, o.Id, o.Text
        FROM JobPortal.JobQuestionOption AS o
        JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId
        WHERE q.JobId = @Found
        ORDER BY q.SortOrder, o.SortOrder, o.Id;
        SELECT r.Id, r.Name, r.FileType, r.SizeBytes, r.IsDefault, r.UploadedAt
        FROM JobPortal.Resume AS r
        WHERE r.AccountId = @SeekerId AND @JobOk = 1
        ORDER BY r.IsDefault DESC, r.UploadedAt DESC, r.Id DESC;
        SELECT c.Code, CAST(c.IsDone AS bit) AS IsDone
        FROM (SELECT @SeekerId AS AccountId) AS s
        CROSS APPLY (VALUES
            (1, N'headline', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.Headline IS NOT NULL) THEN 1 ELSE 0 END),
            (2, N'about', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.About IS NOT NULL) THEN 1 ELSE 0 END),
            (3, N'experience', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileExperience AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (4, N'education', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileEducation AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (5, N'skills', CASE WHEN (SELECT COUNT(1) FROM JobPortal.ProfileSkill AS k WHERE k.AccountId = s.AccountId) >= 3 THEN 1 ELSE 0 END),
            (6, N'languages', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileLanguage AS l WHERE l.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (7, N'resume', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Resume AS r WHERE r.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (8, N'preferences', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Preference AS p WHERE p.AccountId = s.AccountId) THEN 1 ELSE 0 END)
        ) AS c (SortOrder, Code, IsDone)
        WHERE s.AccountId IS NOT NULL AND @JobOk = 1
        ORDER BY c.SortOrder;
    END
    ELSE IF @ActionId = 4        -- one application of the seeker (its own record, also after the job closed)
    BEGIN
        SELECT @Found = a.Id FROM JobPortal.Application AS a WHERE a.Id = @Id AND a.AccountId = @SeekerId;

        SELECT a.Id, a.JobId, j.Title AS JobTitle, j.HiringName, CAST(a.Status AS int) AS Status,
               CAST(CASE WHEN a.FirstViewedAt IS NULL THEN 0 ELSE 1 END AS bit) AS ViewedByEmployer, a.AppliedAt, a.CoverLetter,
               (SELECT f.DisplayName FROM JobPortal.ApplicationFile AS f WHERE f.ApplicationId = a.Id AND f.Kind = 1) AS ResumeName,
               CAST(CASE WHEN a.Status IN (1, 2) THEN 1 ELSE 0 END AS bit) AS CanWithdraw
        FROM JobPortal.Application AS a
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        WHERE a.Id = @Found;
        SELECT CAST(h.Status AS int) AS Status, h.ChangedAt AS At FROM JobPortal.ApplicationHistory AS h WHERE h.ApplicationId = @Found ORDER BY h.ChangedAt, h.Id;
        SELECT q.Id AS QuestionId, q.Text AS QuestionText, CAST(q.Kind AS int) AS Kind,
               COALESCE(aa.TextValue, FORMAT(aa.NumberValue, 'G29', 'en-US'), CONVERT(nvarchar(10), aa.DateValue, 23)) AS Value,
               (SELECT f.DisplayName FROM JobPortal.ApplicationFile AS f WHERE f.ApplicationId = aa.ApplicationId AND f.QuestionId = aa.QuestionId) AS FileName
        FROM JobPortal.ApplicationAnswer AS aa
        JOIN JobPortal.JobQuestion AS q ON q.Id = aa.QuestionId
        WHERE aa.ApplicationId = @Found
        ORDER BY q.SortOrder, q.Id;
        SELECT ao.QuestionId, o.Text
        FROM JobPortal.ApplicationAnswerOption AS ao
        JOIN JobPortal.JobQuestionOption AS o ON o.Id = ao.OptionId
        WHERE ao.ApplicationId = @Found
        ORDER BY ao.QuestionId, o.SortOrder, o.Id;
    END
    ELSE IF @ActionId = 5        -- My Applications: both kinds, one page, then the total count
    BEGIN
        SELECT x.Kind, x.ApplicationId, x.JobId, j.Title AS JobTitle, j.HiringName, x.Status, x.AppliedAt, x.ViewedByEmployer
        FROM (SELECT 1 AS Kind, a.Id AS ApplicationId, a.JobId, CAST(a.Status AS int) AS Status, a.AppliedAt,
                     CAST(CASE WHEN a.FirstViewedAt IS NULL THEN 0 ELSE 1 END AS bit) AS ViewedByEmployer
              FROM JobPortal.Application AS a
              WHERE a.AccountId = @SeekerId AND (@Status IS NULL OR a.Status = @Status)
              UNION ALL
              SELECT 2, NULL, e.JobId, NULL, e.AppliedAt, NULL
              FROM JobPortal.ExternalApply AS e
              WHERE e.AccountId = @SeekerId AND e.AppliedAt IS NOT NULL AND @Status IS NULL) AS x
        JOIN JobPortal.Job AS j ON j.Id = x.JobId
        ORDER BY x.AppliedAt DESC, x.Kind, x.JobId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT (SELECT COUNT(1) FROM JobPortal.Application AS a WHERE a.AccountId = @SeekerId AND (@Status IS NULL OR a.Status = @Status))
             + (SELECT COUNT(1) FROM JobPortal.ExternalApply AS e WHERE e.AccountId = @SeekerId AND e.AppliedAt IS NOT NULL AND @Status IS NULL) AS TotalCount
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Application_Manage: unknown @ActionId.', 1;
END
GO
