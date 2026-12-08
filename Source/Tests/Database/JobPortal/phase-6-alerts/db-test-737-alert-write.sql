-- Database test of script 737 (Job Portal JP6 review fixes of JobPortal.usp_AlertRun_Manage). Cases G1 to G3 of .claude/phases/JobPortal/phase-6-alerts/TEST.md.
--   G1 (S1) a job already in JobAlertSent for an alert whose matching does not look it up (LastRunAt NULL) is skipped, not a failed account: no poison, the
--      other new job sent, the notice counts 1. Committed rows (as db-test-729-poison.sql: under 736 the duplicate rolled the batch back, and the procedure's
--      ROLLBACK would end an outer transaction), removed at the start and at the end; the lease row is restored at the end.
--   G2 (S2, single session) the sent rows of a batch are the Open jobs of current accounts only: a closed, a deleted, a draft, a scheduled and a past-closing job
--      and an account no longer current get nothing (the interleaving between the matching and the write is db-test-737-race4-session-a/-b.sql).
--   G3 (S6) the mail claim of a poster never names a minor applicant: ApplicantName is empty for an account stored as not adult, for a source-1 account whose
--      parish record says under 18 now and for a source-2 parishioner born 12 years ago (Parish.Member.DateOfBirth is NOT NULL in this database, so the
--      "no birth date" branch cannot be built); an adult's name is kept. Inside a transaction that is rolled back (the parish birth dates are changed for the
--      test only); the result sets are printed and read (an INSERT ... EXEC cannot take three result sets).
-- Fictional rows: e-mails at example.invalid, jobs titled "JP6 G ...", organization ids 990681 to 990689.
-- Run: sqlcmd -C -I -b -i db-test-737-alert-write.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max), @Msg nvarchar(600);
DECLARE @Lease varchar(50) = 'JobPortalWorker';
DECLARE @Cleanup nvarchar(max) = N'
DECLARE @Acc TABLE (Id int PRIMARY KEY); INSERT INTO @Acc SELECT Id FROM JobPortal.Account WHERE Email LIKE N''jp6-g-%@example.invalid'';
DELETE FROM JobPortal.Notice WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.JobAlertSent WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N''JP6 G %'');
DELETE FROM JobPortal.JobAlert WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.Application WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N''JP6 G %'');
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N''JP6 G %'');
DELETE FROM JobPortal.Job WHERE Title LIKE N''JP6 G %'';
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Acc);';
EXEC sys.sp_executesql @Cleanup;

DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @OtherDue int = (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE IsPaused = 0 AND NextRunAt <= @Now);
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = @Lease;

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-g-dup@example.invalid', 3, 990691, N'Dan', N'Duplicate', 3, 1, 990681, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-g-gone@example.invalid', 3, 990692, N'Gil', N'Gone', 3, 1, 990681, N'JP6 Seekers', 1, 0, @Now),
       (N'jp6-g-pa@example.invalid', 3, 990693, N'Ann', N'Poster', 3, 4, 990682, N'JP6 Org', 1, 1, @Now);
DECLARE @SD int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-g-dup@example.invalid'), @SG int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-g-gone@example.invalid'),
        @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-g-pa@example.invalid');
INSERT INTO JobPortal.JobAlert (AccountId, Name, Frequency, WatermarkAt, NextRunAt, CreatedAt)
VALUES (@SD, N'Dup', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now)),
       (@SG, N'Gone', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now));
DECLARE @AD int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @SD), @AG int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @SG);

-- the jobs, every one Everyone: J1 and J2 Open (J1 already sent to Dup); then a closed, a deleted, a draft, a scheduled and a past-closing job
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, IsDeleted, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990682, 3, 990682, N'JP6 Org', N'JP6 G J1 sent', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 0, 1, NULL, 2, 2, 1, @PA),
       (3, 990682, 3, 990682, N'JP6 Org', N'JP6 G J2 new', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -4, @Now), 0, 1, NULL, 2, 2, 1, @PA),
       (3, 990682, 3, 990682, N'JP6 Org', N'JP6 G J3 closed', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 3, DATEADD(MINUTE, -5, @Now), 0, 1, NULL, 2, 2, 1, @PA),
       (3, 990682, 3, 990682, N'JP6 Org', N'JP6 G J4 deleted', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, 1, NULL, 2, 2, 1, @PA),
       (3, 990682, 3, 990682, N'JP6 Org', N'JP6 G J5 draft', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 1, NULL, 0, 1, NULL, 2, 2, 1, @PA),
       (3, 990682, 3, 990682, N'JP6 Org', N'JP6 G J6 scheduled', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(HOUR, 1, @Now), 0, 1, NULL, 2, 2, 1, @PA),
       (3, 990682, 3, 990682, N'JP6 Org', N'JP6 G J7 expired', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, -2, @Today), 2, DATEADD(MINUTE, -5, @Now), 0, 1, NULL, 2, 2, 1, @PA);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT Id, 0, 0 FROM JobPortal.Job WHERE Title LIKE N'JP6 G %';
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 G J1 sent'), @J2 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 G J2 new');
INSERT INTO JobPortal.JobAlertSent (JobAlertId, JobId, SentAt) VALUES (@AD, @J1, DATEADD(MINUTE, -2, @Now));

-- G1 / G2 one batch: Dup gets J2 only (J1 skipped as already sent, not a failure); the account no longer current and the five jobs that are not Open: nothing
PRINT N'-- G1 the batch row (AlertsFailed 0, FailedAccountId NULL, JobsSent 1)';
EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'G1', @LeaseMinutes = 10, @BatchSize = 200;
SET @Case = N'G1 a job already sent is skipped, not a failure: Dup FailCount 0, run (LastRunAt set), sent J1 + J2, its notice Count 1';
SET @Got = CONCAT((SELECT CONCAT(FailCount, N':', IsPaused, N':', CASE WHEN LastRunAt IS NULL THEN N'not run' ELSE N'run' END) FROM JobPortal.JobAlert WHERE Id = @AD), N'|',
                  (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId = @AD AND JobId IN (@J1, @J2)), N'|',
                  (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId = @AD), N'|',
                  (SELECT STRING_AGG(CONVERT(nvarchar(20), [Count]), N',') FROM JobPortal.Notice WHERE JobAlertId = @AD AND Kind = 9));
SET @Ok = CASE WHEN @Got = N'0:0:run|2|2|1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

SET @Case = N'G2 only Open jobs of current accounts are sent: nothing of the closed, deleted, draft, scheduled or past-closing job; the account no longer current 0';
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.JobAlertSent AS s JOIN JobPortal.Job AS j ON j.Id = s.JobId WHERE j.Title LIKE N'JP6 G J[3-7] %'), N'|',
                  (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId = @AG), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice WHERE JobAlertId = @AG));
SET @Ok = CASE WHEN @Got = N'0|0|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

EXEC sys.sp_executesql @Cleanup;
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = @Lease;

-- G3 the mail claim of a poster, rolled back: four withdrawals of the poster's job, by an adult (named), an account stored as not adult, a source-1 account
-- whose parish record says 10 years old, a source-2 parishioner born 12 years ago (each empty)
BEGIN TRANSACTION;
SET @Now = SYSUTCDATETIME();
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = @Lease;
UPDATE JobPortal.Notice SET MailedAt = @Now WHERE MailedAt IS NULL;        -- only the test's notices are claimed (rolled back)
DECLARE @U1 int, @M1 int, @M2 int;
SELECT TOP (1) @U1 = m.UserId, @M1 = m.Id FROM Parish.Member AS m
WHERE m.UserId IS NOT NULL AND m.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM JobPortal.Account AS a WHERE a.SourceKind = 1 AND a.SourceId = m.UserId) ORDER BY m.Id;
SELECT TOP (1) @M2 = m.Id FROM Parish.Member AS m
WHERE m.Id <> @M1 AND (m.UserId IS NULL OR m.UserId <> @U1) AND NOT EXISTS (SELECT 1 FROM JobPortal.Account AS a WHERE a.SourceKind = 2 AND a.SourceId = m.Id)
ORDER BY CASE WHEN m.UserId IS NULL THEN 0 ELSE 1 END, m.Id;        -- a parishioner without a sign-in row first (the live rule reads the member by its id)
UPDATE Parish.Member SET DateOfBirth = DATEADD(YEAR, -10, @Today) WHERE UserId = @U1 AND IsDeleted = 0;
UPDATE Parish.Member SET DateOfBirth = DATEADD(YEAR, -12, @Today) WHERE Id = @M2;        -- DateOfBirth is NOT NULL in this database: born 12 years ago
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-g-adult@example.invalid', 3, 990694, N'Ada', N'Adult', 3, 1, 990681, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-g-minor@example.invalid', 3, 990695, N'Mia', N'Minor', 3, 1, 990681, N'JP6 Seekers', 0, 1, @Now),
       (N'jp6-g-live1@example.invalid', 1, @U1, N'Lou', N'LiveOne', 10, 1, NULL, NULL, 1, 1, @Now),
       (N'jp6-g-live2@example.invalid', 2, @M2, N'Lia', N'LiveTwo', 10, 1, NULL, NULL, 1, 1, @Now),
       (N'jp6-g-pa@example.invalid', 3, 990693, N'Ann', N'Poster', 3, 4, 990682, N'JP6 Org', 1, 1, @Now);
SET @PA = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-g-pa@example.invalid');
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990682, 3, 990682, N'JP6 Org', N'JP6 G Mail', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA);
DECLARE @JM int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 G Mail');
INSERT INTO JobPortal.Application (JobId, AccountId, Status, AppliedAt, ProfileSnapshot)
SELECT @JM, a.Id, 1, @Now, CONCAT(N'{"FirstName":"', a.FirstName, N'","LastName":"', a.LastName, N'"}')
FROM JobPortal.Account AS a WHERE a.Email IN (N'jp6-g-adult@example.invalid', N'jp6-g-minor@example.invalid', N'jp6-g-live1@example.invalid', N'jp6-g-live2@example.invalid');
INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, [Count], CreatedAt)
SELECT @PA, 2, @JM, ap.Id, 1, @Now FROM JobPortal.Application AS ap WHERE ap.JobId = @JM;
SET @Msg = CONCAT(N'-- G3 the mail claim (Result 1; recipient the poster; four kind-2 notices: ApplicantName "Ada Adult" and three empty; source-1 member found ',
                  CASE WHEN @U1 IS NULL THEN N'no' ELSE N'yes' END, N', source-2 member found ', CASE WHEN @M2 IS NULL THEN N'no' ELSE N'yes' END, N')');
PRINT @Msg;
EXEC JobPortal.usp_AlertRun_Manage @ActionId = 4, @Name = @Lease, @Holder = 'G3', @LeaseMinutes = 10, @BatchSize = 100, @MaxAgeHours = 24;
SET @Pass += 1; PRINT N'PASS G3 the mail claim runs (result sets above, read in TEST.md: only "Ada Adult" is named)';
ROLLBACK TRANSACTION;

SET @Case = N'GC clean-up: no test row left';
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp6-g-%@example.invalid') + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'JP6 G %'), N'|', @OtherDue);
SET @Ok = CASE WHEN @Got LIKE N'0|%' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case + N' (other due alerts in the database at the start: ' + CONVERT(nvarchar(10), @OtherDue) + N')'; END
ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
