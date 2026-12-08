-- W4 session A (two-session test of script 737, S2; case W4 of .claude/phases/JobPortal/phase-6-alerts/TEST.md): a job closed and an account that stops being
-- current between the matching and the write transaction of a batch are not sent. Session A writes committed fictional rows (e-mails jp6-x-*@example.invalid,
-- jobs "JP6 X ...", organization ids 990701 to 990709; removed first): seekers X and Y, one due alert each with no filter, three Everyone jobs Keep, Close and
-- Apply. Then, in an open transaction, it inserts an application of X to Apply: session B's batch reads the new jobs and the current accounts, then waits on
-- that row in its visible-set statement (the applied-jobs check). After 8 seconds A closes Close, makes Y inactive, removes the application and commits, so B
-- goes on with matches that are no longer true. Start A, then B (db-test-737-race4-session-b.sql, which waits 2 seconds first) at once; B removes the rows.
-- Run: sqlcmd -C -I -b -i db-test-737-race4-session-a.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Acc TABLE (Id int PRIMARY KEY); INSERT INTO @Acc SELECT Id FROM JobPortal.Account WHERE Email LIKE N'jp6-x-%@example.invalid';
DELETE FROM JobPortal.Notice WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.JobAlertSent WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP6 X %');
DELETE FROM JobPortal.JobAlert WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.Application WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP6 X %');
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP6 X %');
DELETE FROM JobPortal.Job WHERE Title LIKE N'JP6 X %';
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Acc);

DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date), @Msg nvarchar(400);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = 'JobPortalWorker';
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-x-sx@example.invalid', 3, 990711, N'Xan', N'Stay', 3, 1, 990701, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-x-sy@example.invalid', 3, 990712, N'Yul', N'Leave', 3, 1, 990701, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-x-pa@example.invalid', 3, 990713, N'Ann', N'Poster', 3, 4, 990702, N'JP6 Org', 1, 1, @Now);
DECLARE @SX int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-x-sx@example.invalid'), @SY int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-x-sy@example.invalid'),
        @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-x-pa@example.invalid');
INSERT INTO JobPortal.JobAlert (AccountId, Name, Frequency, WatermarkAt, NextRunAt, CreatedAt)
VALUES (@SX, N'X', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now)),
       (@SY, N'Y', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now));
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990702, 3, 990702, N'JP6 Org', N'JP6 X Keep', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990702, 3, 990702, N'JP6 Org', N'JP6 X Close', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990702, 3, 990702, N'JP6 Org', N'JP6 X Apply', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT Id, 0, 0 FROM JobPortal.Job WHERE Title LIKE N'JP6 X %';
SET @Msg = CONCAT(N'W4 A setup done: due alerts of the test ', (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE AccountId IN (@SX, @SY) AND NextRunAt <= SYSUTCDATETIME()),
                  N', other due alerts in the database ', (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE AccountId NOT IN (@SX, @SY) AND IsPaused = 0 AND NextRunAt <= SYSUTCDATETIME()));
PRINT @Msg;

BEGIN TRANSACTION;
INSERT INTO JobPortal.Application (JobId, AccountId, Status, AppliedAt, ProfileSnapshot)
SELECT Id, @SX, 1, @Now, N'{}' FROM JobPortal.Job WHERE Title = N'JP6 X Apply';
PRINT N'W4 A holds an uncommitted application of X to Apply; 8 s';
WAITFOR DELAY '00:00:08';
UPDATE JobPortal.Job SET Status = 3 WHERE Title = N'JP6 X Close';
UPDATE JobPortal.Account SET IsActive = 0 WHERE Id = @SY;
DELETE FROM JobPortal.Application WHERE AccountId = @SX AND JobId IN (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 X Apply');
COMMIT TRANSACTION;
PRINT N'W4 A committed: Close closed, Y inactive, the application removed';
