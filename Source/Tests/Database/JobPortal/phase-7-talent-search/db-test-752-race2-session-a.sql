-- Two-session check of D7-13 (Job Portal JP7), pair 2, session A; rows of db-test-752-race-setup.sql (after pair 1). Start together with
-- db-test-752-race2-session-b.sql. Each slot is 15 seconds from the start: session A takes its locks at the start of the slot and holds them for 10 seconds.
--   W4a (slot 0) RS6 answers its invitation (RJ1) Not Interested with the block of unit 990791 and holds.
--   W4b (slot 1) poster PA2 invites RS7 to RJ2 and holds.
--   W5  (slot 2) RS8 answers its invitation Not Interested and holds.
--   W6  (slot 3) poster PA4 opens the profile of RS9 at a cap of 1 and holds its account row.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @T0 datetime2 = SYSDATETIME(), @Msg nvarchar(max);
DECLARE @R TABLE (Seq int IDENTITY (1, 1), Result int);
DECLARE @PA2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa2@example.invalid'), @PA4 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa4@example.invalid'),
        @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa1@example.invalid'),
        @RS6 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s6@example.invalid'), @RS7 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s7@example.invalid'),
        @RS8 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s8@example.invalid'), @RS9 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s9@example.invalid');
DECLARE @RJ1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 R J1' AND CreatedBy = @PA1), @RJ2 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 R J2' AND CreatedBy = @PA1);
DECLARE @I6 int = (SELECT Id FROM JobPortal.Invitation WHERE SeekerAccountId = @RS6 AND JobId = @RJ1), @I8 int = (SELECT Id FROM JobPortal.Invitation WHERE SeekerAccountId = @RS8 AND JobId = @RJ1);

-- W4 order a
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @RS6, @Id = @I6, @BlockEmployer = 1;
SET @Msg = CONCAT(N'W4a session A: Not Interested with the block ', (SELECT Result FROM @R WHERE Seq = 1), N'; holding for 10 seconds'); PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

-- W4 order b
WHILE SYSDATETIME() < DATEADD(SECOND, 15, @T0) WAITFOR DELAY '00:00:00.100';
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @PA2, @SeekerId = @RS7, @JobId = @RJ2;
SET @Msg = CONCAT(N'W4b session A: invite ', (SELECT Result FROM @R WHERE Seq = 2), N'; holding for 10 seconds'); PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

-- W5
WHILE SYSDATETIME() < DATEADD(SECOND, 30, @T0) WAITFOR DELAY '00:00:00.100';
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @RS8, @Id = @I8, @BlockEmployer = 0;
SET @Msg = CONCAT(N'W5 session A: Not Interested ', (SELECT Result FROM @R WHERE Seq = 3), N'; holding for 10 seconds'); PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

-- W6 (the profile answers several result sets: printed, not captured)
WHILE SYSDATETIME() < DATEADD(SECOND, 45, @T0) WAITFOR DELAY '00:00:00.100';
BEGIN TRANSACTION;
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @PA4, @Id = @RS9, @ViewsMax = 1;
PRINT N'W6 session A: profile opened at a cap of 1; holding for 10 seconds';
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;
PRINT N'Session A: done.';
