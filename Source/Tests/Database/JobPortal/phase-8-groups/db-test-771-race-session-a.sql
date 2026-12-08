-- Two-session check of D8-13 (Job Portal JP8), session A; rows of db-test-771-race-setup.sql. Start together with db-test-771-race-session-b.sql.
-- Each slot is 15 seconds from the start: session A acts at the start of the slot and holds its transaction for 10 seconds; session B calls 3 seconds in.
--   W1a (slot 0, one second in) the poster saves the Clergy group on the Draft RJ1 and holds (the Job row lock and the new group row).
--   W1b (slot 1) the poster publishes the Draft RJ3 and holds (the Job row lock).
--   W2a (slot 2) the poster saves the Clergy group on the Open RJ2 and holds.
--   W2b (slot 3) the poster invites RS2 to the Open RJ4 (no group) and holds (the HOLDLOCK read of RJ4's group rows, 774).
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @T0 datetime2 = SYSDATETIME(), @Msg nvarchar(max);
DECLARE @R TABLE (Seq int IDENTITY (1, 1), Result int);
DECLARE @RP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-r-rp@example.invalid'), @RS2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-r-s2@example.invalid');
DECLARE @RJ1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 R J1' AND CreatedBy = @RP), @RJ2 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 R J2' AND CreatedBy = @RP),
        @RJ3 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 R J3' AND CreatedBy = @RP), @RJ4 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 R J4' AND CreatedBy = @RP);

-- W1a (one second in: session B reads the job ids first, by title, which would otherwise wait on this session's job row)
WAITFOR DELAY '00:00:01';
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @RP, @Id = @RJ1, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]', @Groups = N'[{"GroupKind":1,"GroupId":0}]';
SET @Msg = CONCAT(N'W1a session A: save groups ', (SELECT Result FROM @R WHERE Seq = 1), N' at ', CONVERT(varchar(12), SYSDATETIME(), 114), N'; holding for 10 seconds'); PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

-- W1b
WHILE SYSDATETIME() < DATEADD(SECOND, 15, @T0) WAITFOR DELAY '00:00:00.100';
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @RP, @Id = @RJ3;
SET @Msg = CONCAT(N'W1b session A: publish ', (SELECT Result FROM @R WHERE Seq = 2), N' at ', CONVERT(varchar(12), SYSDATETIME(), 114), N'; holding for 10 seconds'); PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

-- W2a
WHILE SYSDATETIME() < DATEADD(SECOND, 30, @T0) WAITFOR DELAY '00:00:00.100';
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @RP, @Id = @RJ2, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]', @Groups = N'[{"GroupKind":1,"GroupId":0}]';
SET @Msg = CONCAT(N'W2a session A: save groups ', (SELECT Result FROM @R WHERE Seq = 3), N' at ', CONVERT(varchar(12), SYSDATETIME(), 114), N'; holding for 10 seconds'); PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;

-- W2b
WHILE SYSDATETIME() < DATEADD(SECOND, 45, @T0) WAITFOR DELAY '00:00:00.100';
BEGIN TRANSACTION;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @RP, @SeekerId = @RS2, @JobId = @RJ4;
SET @Msg = CONCAT(N'W2b session A: invite ', CASE WHEN (SELECT Result FROM @R WHERE Seq = 4) > 0 THEN N'id' ELSE CONVERT(nvarchar(10), (SELECT Result FROM @R WHERE Seq = 4)) END, N' at ', CONVERT(varchar(12), SYSDATETIME(), 114), N'; holding for 10 seconds'); PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;
PRINT N'Session A: done.';
