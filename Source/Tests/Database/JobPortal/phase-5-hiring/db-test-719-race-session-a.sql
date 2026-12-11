-- Two-session check of D5-6 (Job Portal JP5), session A. Cases R1 and R2 of .claude/phases/JobPortal/phase-5-hiring/TEST.md; rows of db-test-race-setup.sql.
-- R1: poster 1 shortlists App1 (expected Applied) inside an open transaction and holds the Application row lock for 10 seconds, then commits.
-- R2: four seconds later the seeker withdraws App1 (now Shortlisted, usp_Application_Manage 2 takes the same row lock) and holds it for 10 seconds, then commits.
-- Session B (db-test-719-race-session-b.sql), started at the same moment, tries the conflicting change during each hold and must wait, then see the new status.
SET NOCOUNT ON;
DECLARE @Msg nvarchar(max);
SET XACT_ABORT ON;
DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-pa1@example.invalid'), @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-s1@example.invalid');
DECLARE @App1 int = (SELECT a.Id FROM JobPortal.Application AS a WHERE a.AccountId = @S1);
DECLARE @R TABLE (Result int);
DECLARE @RR TABLE (Result int, ResumeRecorded bit);

BEGIN TRANSACTION;
INSERT INTO @R EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App1, @ExpectedStatus = 1, @Status = 2;
SET @Msg = CONCAT(N'R1 session A: shortlist result ', (SELECT MAX(Result) FROM @R), N'; holding the row for 10 seconds');
PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

WAITFOR DELAY '00:00:04';
BEGIN TRANSACTION;
INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 2, @AccountId = @S1, @Id = @App1;
SET @Msg = CONCAT(N'R2 session A: withdraw result ', (SELECT MAX(Result) FROM @RR), N'; holding the row for 10 seconds');
PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;
PRINT N'Session A: done.';
