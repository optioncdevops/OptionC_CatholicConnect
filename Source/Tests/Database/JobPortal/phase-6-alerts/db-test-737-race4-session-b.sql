-- W4 session B (two-session test of script 737, S2): 2 seconds after session A holds its application row, one batch of usp_AlertRun_Manage 3 (holder XB). It
-- reads the new jobs and the current accounts, then waits for A in its visible-set statement; A then closes Close and makes Y inactive and commits. The write
-- transaction filters the matches again: X gets Keep and Apply, never Close; Y gets nothing (736 sent 6: Keep, Close and Apply to both). B then removes every
-- test row and frees the lease row. Needs db-test-737-race4-session-a.sql started first.

SET NOCOUNT ON;
SET XACT_ABORT ON;
WAITFOR DELAY '00:00:02';
DECLARE @Start datetime2(3) = SYSUTCDATETIME(), @Msg nvarchar(600), @Waited int, @Got nvarchar(400);
DECLARE @B TABLE (Result int, AlertsClaimed int, AlertsRun int, AlertsFailed int, JobsSent int, NoticesWritten int, NoticesRaised int, FailedAccountId int, FailedErrorNumber int);
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = 'JobPortalWorker', @Holder = 'XB', @LeaseMinutes = 10, @BatchSize = 200;
SET @Waited = DATEDIFF(MILLISECOND, @Start, SYSUTCDATETIME());
UPDATE JobPortal.JobLease SET LeaseUntil = SYSUTCDATETIME() WHERE Name = 'JobPortalWorker' AND Holder = 'XB';
SET @Got = CONCAT((SELECT CONCAT(AlertsClaimed, N':', AlertsRun, N':', AlertsFailed, N':', JobsSent) FROM @B), N'|',
                  (SELECT STRING_AGG(CONCAT(a.Name, N'-', REPLACE(j.Title, N'JP6 X ', N'')), N',') WITHIN GROUP (ORDER BY a.Name, j.Title)
                   FROM JobPortal.JobAlertSent AS s JOIN JobPortal.JobAlert AS a ON a.Id = s.JobAlertId JOIN JobPortal.Job AS j ON j.Id = s.JobId
                   WHERE j.Title LIKE N'JP6 X %'), N'|',
                  (SELECT STRING_AGG(CONCAT(a.Name, N'-', n.[Count]), N',') FROM JobPortal.Notice AS n JOIN JobPortal.JobAlert AS a ON a.Id = n.JobAlertId
                   JOIN JobPortal.Account AS c ON c.Id = a.AccountId WHERE c.Email LIKE N'jp6-x-%@example.invalid' AND n.Kind = 9));
SET @Msg = CONCAT(CASE WHEN @Got = N'2:2:0:2|X-Apply,X-Keep|X-2' AND @Waited >= 4000 THEN N'PASS' ELSE N'FAIL' END,
                  N' W4 the write re-checks the matches: a job closed and an account no longer current while the batch waited are not sent (claimed:run:failed:sent|sent|notices) ',
                  @Got, N', waited ', @Waited, N' ms');
PRINT @Msg;

DECLARE @Acc TABLE (Id int PRIMARY KEY); INSERT INTO @Acc SELECT Id FROM JobPortal.Account WHERE Email LIKE N'jp6-x-%@example.invalid';
DELETE FROM JobPortal.Notice WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.JobAlertSent WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP6 X %');
DELETE FROM JobPortal.JobAlert WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.Application WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP6 X %');
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP6 X %');
DELETE FROM JobPortal.Job WHERE Title LIKE N'JP6 X %';
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Acc);
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = 'JobPortalWorker';
SET @Msg = CONCAT(N'W4 clean-up done: rows left ', (SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp6-x-%@example.invalid') + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'JP6 X %'));
PRINT @Msg;
