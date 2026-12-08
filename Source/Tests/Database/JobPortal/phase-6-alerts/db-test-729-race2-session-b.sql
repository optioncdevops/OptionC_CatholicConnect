-- W2 session B (two-session test of script 729): a second runner (holder WB) asks for the lease while A takes it: its statement waits for A, then finds the
-- lease held and is refused (-12); its batch is refused too (-12, nothing claimed).

SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Start datetime2(3) = SYSUTCDATETIME(), @Msg nvarchar(600), @Waited int;
DECLARE @R TABLE (Result int);
DECLARE @B TABLE (Result int, AlertsClaimed int, AlertsRun int, AlertsFailed int, JobsSent int, NoticesWritten int, NoticesRaised int, FailedAccountId int, FailedErrorNumber int);
INSERT INTO @R EXEC JobPortal.usp_AlertRun_Manage @ActionId = 1, @Name = 'JobPortalWorker', @Holder = 'WB', @LeaseMinutes = 10;
SET @Waited = DATEDIFF(MILLISECOND, @Start, SYSUTCDATETIME());
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = 'JobPortalWorker', @Holder = 'WB', @LeaseMinutes = 10, @BatchSize = 200;
SET @Msg = CONCAT(CASE WHEN (SELECT Result FROM @R) = -12 AND (SELECT CONCAT(Result, N':', AlertsClaimed) FROM @B) = N'-12:0' AND (SELECT Holder FROM JobPortal.JobLease WHERE Name = 'JobPortalWorker') = 'WA'
                       THEN N'PASS' ELSE N'FAIL' END,
                  N' W2 B''s lease refused after waiting for A: ', (SELECT Result FROM @R), N', its batch ', (SELECT CONCAT(Result, N':', AlertsClaimed) FROM @B), N', holder ',
                  (SELECT Holder FROM JobPortal.JobLease WHERE Name = 'JobPortalWorker'), N', waited ', @Waited, N' ms');
PRINT @Msg;
