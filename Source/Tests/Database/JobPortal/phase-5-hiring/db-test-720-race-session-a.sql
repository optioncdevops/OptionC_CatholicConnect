-- Two-session check of script 726 (Job Portal JP5, PHASE.md D5-16: the per-account message limit), session A. Case R6 of
-- .claude/phases/JobPortal/phase-5-hiring/TEST.md; rows of db-test-race-setup.sql (run after the 719 and 721 pairs, before db-test-race-cleanup.sql).
-- R6: poster 1 sends a message on App2 with @PerAccountMax 1 inside an open transaction and holds it (the account row lock and the message) for 10 seconds,
-- then commits. Session B (db-test-720-race-session-b.sql), started at the same moment, sends as the same poster on App3 (another application, so the
-- per-application lock does not serialize the two) during the hold: it must wait for the account row and then answer -9.
SET NOCOUNT ON;
DECLARE @Msg nvarchar(max);
SET XACT_ABORT ON;
DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-pa1@example.invalid'), @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-s2@example.invalid');
DECLARE @App2 int = (SELECT a.Id FROM JobPortal.Application AS a WHERE a.AccountId = @S2);
DECLARE @R TABLE (Result int);

BEGIN TRANSACTION;
INSERT INTO @R EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App2, @Body = N'R6 first', @PerAccountMax = 1;
SET @Msg = CONCAT(N'R6 session A: send result ', CASE WHEN (SELECT MAX(Result) FROM @R) > 0 THEN N'new id' ELSE CONCAT((SELECT MAX(Result) FROM @R), N'') END,
                  N'; holding the account row for 10 seconds');
PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;
PRINT N'Session A: done.';
