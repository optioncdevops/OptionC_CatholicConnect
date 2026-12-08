-- Removes the rows of db-test-race-setup.sql (Job Portal JP5 two-session checks). Safe to run more than once.
SET NOCOUNT ON;
DECLARE @Msg nvarchar(max);
SET XACT_ABORT ON;
DECLARE @Accounts TABLE (Id int);
INSERT INTO @Accounts SELECT Id FROM JobPortal.Account WHERE Email LIKE N'jp5-r-%@example.invalid';
DECLARE @Jobs TABLE (Id int);
INSERT INTO @Jobs SELECT Id FROM JobPortal.Job WHERE Title = N'JP5 R J1' AND CreatedBy IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.Notice WHERE AccountId IN (SELECT Id FROM @Accounts) OR JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Application WHERE JobId IN (SELECT Id FROM @Jobs) OR AccountId IN (SELECT Id FROM @Accounts);
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Job WHERE Id IN (SELECT Id FROM @Jobs);
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Accounts);
SET @Msg = CONCAT(N'Race clean-up: rows left ', (SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp5-r-%@example.invalid') + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title = N'JP5 R J1'));
PRINT @Msg;
