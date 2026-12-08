-- Setup of the two-session tests of script 729 (Job Portal JP6, PHASE.md D6-8, D6-14; cases W1 to W3 of TEST.md). Committed fictional rows (e-mails at
-- example.invalid, a job titled "JP6 W ...", organization ids 990661 to 990669): seeker 1 with three due alerts (due first), seeker 2 with one due alert, one new
-- job everyone may see; the lease row free. Run before the pairs db-test-729-race{1,2,3}-session-{a,b}.sql; db-test-729-race-cleanup.sql removes everything.
-- Run: sqlcmd -C -I -b -i db-test-729-race-setup.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Acc TABLE (Id int PRIMARY KEY); INSERT INTO @Acc SELECT Id FROM JobPortal.Account WHERE Email LIKE N'jp6-w-%@example.invalid';
DELETE FROM JobPortal.Notice WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.JobAlertSent WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP6 W %');
DELETE FROM JobPortal.JobAlert WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP6 W %');
DELETE FROM JobPortal.Job WHERE Title LIKE N'JP6 W %';
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Acc);

DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = 'JobPortalWorker';
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-w-s1@example.invalid', 3, 990671, N'Wes', N'One', 3, 1, 990661, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-w-s2@example.invalid', 3, 990672, N'Wyn', N'Two', 3, 1, 990661, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-w-pa@example.invalid', 3, 990673, N'Ann', N'Poster', 3, 4, 990662, N'JP6 Org', 1, 1, @Now);
DECLARE @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-w-s1@example.invalid'), @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-w-s2@example.invalid'),
        @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-w-pa@example.invalid');
INSERT INTO JobPortal.JobAlert (AccountId, Name, Frequency, WatermarkAt, NextRunAt, CreatedAt)
VALUES (@S1, N'W1', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -3, @Now), DATEADD(DAY, -1, @Now)),
       (@S1, N'W2', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -3, @Now), DATEADD(DAY, -1, @Now)),
       (@S1, N'W3', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -3, @Now), DATEADD(DAY, -1, @Now)),
       (@S2, N'W4', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now));
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990662, 3, 990662, N'JP6 Org', N'JP6 W Verger', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT Id, 0, 0 FROM JobPortal.Job WHERE Title = N'JP6 W Verger';
DECLARE @Msg nvarchar(300) = CONCAT(N'Setup done: due alerts of the test ', (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE AccountId IN (@S1, @S2) AND NextRunAt <= SYSUTCDATETIME()),
             N', other due alerts in the database ', (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE AccountId NOT IN (@S1, @S2) AND IsPaused = 0 AND NextRunAt <= SYSUTCDATETIME()));
PRINT @Msg;
