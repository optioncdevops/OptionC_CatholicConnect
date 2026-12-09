-- Two-session check of D7-13 (Job Portal JP7), pair 1, session A; rows of db-test-752-race-setup.sql. Start together with db-test-752-race1-session-b.sql.
-- Each slot is 15 seconds from the start: session A takes its locks at the start of the slot and holds them for 10 seconds; session B calls 3 seconds in.
--   W1  (slot 0) poster PA1 invites RS1 to RJ1 and holds the unit's lock, the person's rows and the new rows.
--   W2  (slot 1) poster PA3 invites RS2 to RJ3 with a per-poster limit of 1 and holds.
--   W3a (slot 2) RS4 saves the preferences with Open to Work off (usp_Preference_Manage 2) and holds the Preference row.
--   W3b (slot 3) poster PA1 invites RS5 to RJ1 and holds (the Preference row of RS5 among them).
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @T0 datetime2 = SYSDATETIME(), @Msg nvarchar(max);
DECLARE @R TABLE (Seq int IDENTITY (1, 1), Result int);
DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa1@example.invalid'), @PA3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa3@example.invalid'),
        @RS1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s1@example.invalid'), @RS2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s2@example.invalid'),
        @RS4 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s4@example.invalid'), @RS5 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s5@example.invalid');
DECLARE @RJ1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 R J1' AND CreatedBy = @PA1), @RJ3 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 R J3' AND CreatedBy = @PA3);

-- W1
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @PA1, @SeekerId = @RS1, @JobId = @RJ1;
SET @Msg = CONCAT(N'W1 session A: invite ', (SELECT Result FROM @R WHERE Seq = 1), N'; holding for 10 seconds'); PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

-- W2
WHILE SYSDATETIME() < DATEADD(SECOND, 15, @T0) WAITFOR DELAY '00:00:00.100';
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @PA3, @SeekerId = @RS2, @JobId = @RJ3, @PerPosterMax = 1;
SET @Msg = CONCAT(N'W2 session A: invite at a per-poster limit of 1: ', (SELECT Result FROM @R WHERE Seq = 2), N'; holding for 10 seconds'); PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

-- W3 order a
WHILE SYSDATETIME() < DATEADD(SECOND, 30, @T0) WAITFOR DELAY '00:00:00.100';
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @RS4, @OpenToWork = 0, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = N'[]';
SET @Msg = CONCAT(N'W3a session A: Open to Work off: ', (SELECT Result FROM @R WHERE Seq = 3), N'; holding for 10 seconds'); PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

-- W3 order b
WHILE SYSDATETIME() < DATEADD(SECOND, 45, @T0) WAITFOR DELAY '00:00:00.100';
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @PA1, @SeekerId = @RS5, @JobId = @RJ1;
SET @Msg = CONCAT(N'W3b session A: invite ', (SELECT Result FROM @R WHERE Seq = 4), N'; holding for 10 seconds'); PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;
PRINT N'Session A: done.';
