-- Clean-up of the two-session tests of script 729 (see db-test-729-race-setup.sql): removes every test row and frees the lease row.
-- Run: sqlcmd -C -I -b -i db-test-729-race-cleanup.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Acc TABLE (Id int PRIMARY KEY); INSERT INTO @Acc SELECT Id FROM JobPortal.Account WHERE Email LIKE N'jp6-w-%@example.invalid';
DELETE FROM JobPortal.Notice WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.JobAlertSent WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP6 W %');
DELETE FROM JobPortal.JobAlert WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N'JP6 W %');
DELETE FROM JobPortal.Job WHERE Title LIKE N'JP6 W %';
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Acc);
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = 'JobPortalWorker';
DECLARE @Msg nvarchar(200) = CONCAT(N'Clean-up done: rows left ', (SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp6-w-%@example.invalid') + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'JP6 W %'));
PRINT @Msg;
