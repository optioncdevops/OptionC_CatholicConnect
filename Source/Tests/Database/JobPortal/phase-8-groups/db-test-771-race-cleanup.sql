-- Clean-up of the two-session checks W1 and W2 (Job Portal JP8): removes every row of db-test-771-race-setup.sql and of the sessions, in the order the foreign
-- keys need (notices, invitations, group rows, audience history and audience before the jobs; preferences before the accounts). Run after the sessions, also
-- after a failure. Run: sqlcmd -C -I -b -i db-test-771-race-cleanup.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Accounts TABLE (Id int PRIMARY KEY);
INSERT INTO @Accounts (Id) SELECT Id FROM JobPortal.Account WHERE Email LIKE N'jp8-r-%@example.invalid';
DECLARE @Jobs TABLE (Id int PRIMARY KEY);
INSERT INTO @Jobs (Id) SELECT j.Id FROM @Accounts AS a JOIN JobPortal.Job AS j ON j.CreatedBy = a.Id;

DELETE n FROM @Accounts AS a JOIN JobPortal.Notice AS n ON n.AccountId = a.Id;
DELETE n FROM @Jobs AS j JOIN JobPortal.Notice AS n ON n.JobId = j.Id;
DELETE v FROM @Accounts AS a JOIN JobPortal.TalentView AS v ON v.PosterAccountId = a.Id;
DELETE i FROM @Jobs AS j JOIN JobPortal.Invitation AS i ON i.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.JobAudienceGroup AS x ON x.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.JobAudienceHistory AS x ON x.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.JobAudience AS x ON x.JobId = j.Id;
DELETE x FROM @Jobs AS j JOIN JobPortal.Job AS x ON x.Id = j.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Preference AS x ON x.AccountId = a.Id;
DELETE x FROM @Accounts AS a JOIN JobPortal.Account AS x ON x.Id = a.Id;

DECLARE @Msg nvarchar(400) = CONCAT(N'Clean-up: rows left ', (SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp8-r-%@example.invalid') + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'JP8 R J%'));
PRINT @Msg;
