-- W3 session B (two-session test of script 729): seeker 1 deletes alert W2 while A's run of it is open: the delete waits on the alert row A holds, then deletes
-- the notice A wrote and the alert; no notice is left without its alert and the other two alerts keep theirs.

SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Start datetime2(3), @Msg nvarchar(600), @Waited int, @S1 int, @W2 int, @Got nvarchar(400);
DECLARE @R TABLE (Result int);
SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;        -- only to read the test's own ids while A holds its locks
SELECT @S1 = Id FROM JobPortal.Account WHERE Email = N'jp6-w-s1@example.invalid';
SELECT @W2 = Id FROM JobPortal.JobAlert WHERE AccountId = @S1 AND Name = N'W2';
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
SET @Start = SYSUTCDATETIME();
INSERT INTO @R EXEC JobPortal.usp_JobAlert_Manage @ActionId = 3, @AccountId = @S1, @Id = @W2;
SET @Waited = DATEDIFF(MILLISECOND, @Start, SYSUTCDATETIME());
SET @Got = CONCAT((SELECT Result FROM @R), N'|', (SELECT COUNT(1) FROM JobPortal.Notice WHERE JobAlertId = @W2), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice AS n JOIN JobPortal.JobAlert AS a ON a.Id = n.JobAlertId WHERE a.AccountId = @S1 AND n.Kind = 9), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice AS n WHERE n.AccountId = @S1 AND n.Kind = 9 AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAlert AS a WHERE a.Id = n.JobAlertId)));
SET @Msg = CONCAT(CASE WHEN @Got = N'1|0|2|0' AND @Waited >= 5000 THEN N'PASS' ELSE N'FAIL' END,
                  N' W3 B''s delete waited for A''s run, then removed the alert and the notice A wrote (result|its notices|other notices|orphans) ', @Got, N', waited ', @Waited, N' ms');
PRINT @Msg;
