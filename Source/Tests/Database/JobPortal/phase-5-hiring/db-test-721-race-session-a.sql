-- Two-session check of D5-10 (Job Portal JP5), session A. Cases R3 to R5 of .claude/phases/JobPortal/phase-5-hiring/TEST.md; rows of db-test-race-setup.sql.
-- R3: seeker 2 accepts the proposal of App2 and holds the Interview row for 10 seconds. R4: four seconds later poster 1 cancels the proposal of App3 and holds it
-- for 10 seconds. R5: four seconds later poster 1 proposes an interview on App4 and holds the Application row for 10 seconds. Each then commits.
SET NOCOUNT ON;
DECLARE @Msg nvarchar(max);
SET XACT_ABORT ON;
DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-pa1@example.invalid'),
        @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-s2@example.invalid'), @S3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-s3@example.invalid'),
        @S4 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-s4@example.invalid');
DECLARE @I2 int = (SELECT i.Id FROM JobPortal.Interview AS i JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId WHERE a.AccountId = @S2 AND i.Status = 1),
        @I3 int = (SELECT i.Id FROM JobPortal.Interview AS i JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId WHERE a.AccountId = @S3 AND i.Status = 1),
        @App4 int = (SELECT Id FROM JobPortal.Application WHERE AccountId = @S4), @In3 datetime2(0) = DATEADD(DAY, 3, SYSUTCDATETIME());
DECLARE @R TABLE (Seq int IDENTITY(1, 1), Result int);

BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @S2, @Id = @I2, @Answer = 2;
SET @Msg = CONCAT(N'R3 session A: accept result ', (SELECT Result FROM @R WHERE Seq = 1), N'; holding the interview for 10 seconds');
PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

WAITFOR DELAY '00:00:04';
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 3, @AccountId = @PA1, @Id = @I3;
SET @Msg = CONCAT(N'R4 session A: cancel result ', (SELECT Result FROM @R WHERE Seq = 2), N'; holding the interview for 10 seconds');
PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

WAITFOR DELAY '00:00:04';
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App4, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call A';
SET @Msg = CONCAT(N'R5 session A: propose result ', (SELECT Result FROM @R WHERE Seq = 3), N'; holding the application for 10 seconds');
PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;
PRINT N'Session A: done.';
