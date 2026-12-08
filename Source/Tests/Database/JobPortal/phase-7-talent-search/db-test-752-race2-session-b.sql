-- Two-session check of D7-13 (Job Portal JP7), pair 2, session B; start together with db-test-752-race2-session-a.sql. Each call is made 3 seconds into its
-- slot, while session A holds its locks; PASS needs the expected code and a wait of at least 2 seconds.
--   W4a PA2 invites RS6 (who is blocking unit 990791 in A) to RJ2: waits on the person's account row, then answers -1 (the block hides the person).
--   W4b RS7 answers its RJ1 invitation Not Interested with the block while A's invite to RJ2 is open: waits, then 1; both rows stay (serialised).
--   W5  PA1 withdraws RS8's invitation while A answers it Not Interested: waits, then -8 (no longer Pending).
--   W6  PA4 opens the profile of RS10 at a cap of 1 while A's opening is open: waits on the poster's row, then -10.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @T0 datetime2 = SYSDATETIME(), @Msg nvarchar(max), @Start datetime2(7), @Ms int, @Got int;
DECLARE @R TABLE (Seq int IDENTITY (1, 1), Result int);
DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa1@example.invalid'), @PA2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa2@example.invalid'),
        @PA4 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa4@example.invalid'),
        @RS6 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s6@example.invalid'), @RS7 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s7@example.invalid'),
        @RS8 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s8@example.invalid'), @RS10 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s10@example.invalid');
DECLARE @RJ1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 R J1' AND CreatedBy = @PA1), @RJ2 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 R J2' AND CreatedBy = @PA1);
DECLARE @I7 int = (SELECT Id FROM JobPortal.Invitation WHERE SeekerAccountId = @RS7 AND JobId = @RJ1), @I8 int = (SELECT Id FROM JobPortal.Invitation WHERE SeekerAccountId = @RS8 AND JobId = @RJ1);

-- W4 order a
WHILE SYSDATETIME() < DATEADD(SECOND, 3, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @PA2, @SeekerId = @RS6, @JobId = @RJ2;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 1);
SET @Msg = CONCAT(CASE WHEN @Got = -1 AND @Ms >= 2000 AND NOT EXISTS (SELECT 1 FROM JobPortal.Invitation WHERE SeekerAccountId = @RS6 AND JobId = @RJ2) THEN N'PASS' ELSE N'FAIL' END,
                  N' W4a an invite while the person blocks the unit: it waited ', @Ms, N' ms and answered ', @Got);
PRINT @Msg;

-- W4 order b
WHILE SYSDATETIME() < DATEADD(SECOND, 18, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 2, @AccountId = @RS7, @Id = @I7, @BlockEmployer = 1;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 2);
SET @Msg = CONCAT(CASE WHEN @Got = 1 AND @Ms >= 2000 AND EXISTS (SELECT 1 FROM JobPortal.Invitation WHERE SeekerAccountId = @RS7 AND JobId = @RJ2 AND Status = 1)
                        AND EXISTS (SELECT 1 FROM JobPortal.InvitationBlock WHERE SeekerAccountId = @RS7 AND UnitKind = 3 AND UnitId = 990791) THEN N'PASS' ELSE N'FAIL' END,
                  N' W4b a block while an invite of the person is open: it waited ', @Ms, N' ms and answered ', @Got, N'; the invite came first and stays, the block is stored');
PRINT @Msg;

-- W5
WHILE SYSDATETIME() < DATEADD(SECOND, 33, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 3, @AccountId = @PA1, @Id = @I8;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 3);
SET @Msg = CONCAT(CASE WHEN @Got = -8 AND @Ms >= 2000 AND (SELECT Status FROM JobPortal.Invitation WHERE Id = @I8) = 2 THEN N'PASS' ELSE N'FAIL' END,
                  N' W5 a withdraw against Not Interested: it waited ', @Ms, N' ms and answered ', @Got, N'; status ', (SELECT Status FROM JobPortal.Invitation WHERE Id = @I8));
PRINT @Msg;

-- W6
WHILE SYSDATETIME() < DATEADD(SECOND, 48, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @PA4, @Id = @RS10, @ViewsMax = 1;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 4);
SET @Msg = CONCAT(CASE WHEN @Got = -10 AND @Ms >= 2000 AND (SELECT COUNT(1) FROM JobPortal.TalentView WHERE PosterAccountId = @PA4) = 1 THEN N'PASS' ELSE N'FAIL' END,
                  N' W6 two profile openings at a cap of 1: the second waited ', @Ms, N' ms and answered ', @Got, N'; views ', (SELECT COUNT(1) FROM JobPortal.TalentView WHERE PosterAccountId = @PA4));
PRINT @Msg;
