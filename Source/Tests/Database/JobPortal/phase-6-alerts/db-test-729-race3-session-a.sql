-- W3 session A (two-session test of script 729, D6-14): runs a whole alert batch (holder WA, which holds the lease since W2) inside an open transaction:
-- seeker 1's three alerts are claimed and run, their sent rows and notices written but not committed; holds 10 seconds, then commits.
-- Start it, then within 2 seconds db-test-729-race3-session-b.sql.

SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Msg nvarchar(400);
DECLARE @B TABLE (Result int, AlertsClaimed int, AlertsRun int, AlertsFailed int, JobsSent int, NoticesWritten int, NoticesRaised int, FailedAccountId int, FailedErrorNumber int);
BEGIN TRANSACTION;
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = 'JobPortalWorker', @Holder = 'WA', @LeaseMinutes = 10, @BatchSize = 200;
SET @Msg = CONCAT(N'W3 A ran a batch in an open transaction: result:claimed:sent:notices ', (SELECT CONCAT(Result, N':', AlertsClaimed, N':', JobsSent, N':', NoticesWritten) FROM @B), N'; holding 10 s');
PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;
PRINT N'W3 A committed';
