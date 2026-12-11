-- W1 session B (two-session test of script 729): while session A holds the claim of seeker 1's alerts, a whole batch of usp_AlertRun_Manage 3 (holder WB; the
-- lease is free) claims only seeker 2's alert: READPAST skips the rows A holds instead of waiting, and none of seeker 1's alerts is run twice.

SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Start datetime2(3) = SYSUTCDATETIME(), @Msg nvarchar(600), @Waited int, @Got nvarchar(400);
DECLARE @B TABLE (Result int, AlertsClaimed int, AlertsRun int, AlertsFailed int, JobsSent int, NoticesWritten int, NoticesRaised int, FailedAccountId int, FailedErrorNumber int);
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = 'JobPortalWorker', @Holder = 'WB', @LeaseMinutes = 10, @BatchSize = 200;
SET @Waited = DATEDIFF(MILLISECOND, @Start, SYSUTCDATETIME());
UPDATE JobPortal.JobLease SET LeaseUntil = SYSUTCDATETIME() WHERE Name = 'JobPortalWorker' AND Holder = 'WB';
SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;        -- only to read the test's own ids while A holds its locks
SET @Got = CONCAT((SELECT CONCAT(AlertsClaimed, N':', JobsSent) FROM @B), N'|',
                  (SELECT STRING_AGG(a.Name, N',') FROM JobPortal.JobAlertSent AS s JOIN JobPortal.JobAlert AS a ON a.Id = s.JobAlertId JOIN JobPortal.Account AS c ON c.Id = a.AccountId
                   WHERE c.Email LIKE N'jp6-w-%@example.invalid'));
SET @Msg = CONCAT(CASE WHEN @Got = N'1:1|W4' AND @Waited < 2000 THEN N'PASS' ELSE N'FAIL' END,
                  N' W1 B''s batch skipped the three claimed alerts (READPAST) and ran seeker 2''s only: claimed:sent ', @Got, N', waited ', @Waited, N' ms');
PRINT @Msg;
