-- Clean-up of the two-session check W7 (Job Portal JP7, script 762): removes every row of db-test-762-race-setup.sql and of the sessions, views before accounts.
-- Run after the sessions, also after a failure. Run: sqlcmd -C -I -b -i db-test-762-race-cleanup.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Accounts TABLE (Id int PRIMARY KEY);
INSERT INTO @Accounts (Id) SELECT Id FROM JobPortal.Account WHERE Email LIKE N'jp7-u-%@example.invalid';

DELETE v FROM @Accounts AS a JOIN JobPortal.TalentView AS v ON v.PosterAccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Preference AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Account AS x ON x.Id = a.Id;

DECLARE @Msg nvarchar(400) = CONCAT(N'Clean-up: rows left ', (SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp7-u-%@example.invalid'));
PRINT @Msg;
