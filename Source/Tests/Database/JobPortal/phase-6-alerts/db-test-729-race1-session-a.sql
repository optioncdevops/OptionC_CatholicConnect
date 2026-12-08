-- W1 session A (two-session test of script 729, D6-8 point 2): another runner holds seeker 1's three due alerts: the same change as the claim of
-- usp_AlertRun_Manage 3 (NextRunAt moved to the claim's expiry) on exactly those rows (found by the account through UX_JobAlert_AccountId_Name), in an open
-- transaction held 10 seconds, then rolled back so they stay due for W3. (A copy of the claim's own TOP ... ORDER BY statement inside an open transaction
-- would also keep the U lock of the next key it read ahead; the real claim autocommits, so that lock never outlives it.) Start it, then within 2 seconds
-- db-test-729-race1-session-b.sql. Needs db-test-729-race-setup.sql first.

SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Msg nvarchar(400);
DECLARE @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-w-s1@example.invalid');
DECLARE @Claim TABLE (AlertId int PRIMARY KEY, AccountId int, OldNextRunAt datetime2(3));
BEGIN TRANSACTION;
UPDATE a SET NextRunAt = DATEADD(MINUTE, 10, @Now)
OUTPUT inserted.Id, inserted.AccountId, deleted.NextRunAt INTO @Claim (AlertId, AccountId, OldNextRunAt)
FROM JobPortal.JobAlert AS a WITH (ROWLOCK)
WHERE a.AccountId = @S1 AND a.IsPaused = 0 AND a.NextRunAt <= @Now;
SET @Msg = CONCAT(N'W1 A claimed ', (SELECT COUNT(1) FROM @Claim), N' alerts (', (SELECT STRING_AGG(a.Name, N',') FROM JobPortal.JobAlert AS a JOIN @Claim AS c ON c.AlertId = a.Id), N'); holding 10 s');
PRINT @Msg;
WAITFOR DELAY '00:00:10';
ROLLBACK TRANSACTION;
PRINT N'W1 A rolled back (the three alerts are due again)';
