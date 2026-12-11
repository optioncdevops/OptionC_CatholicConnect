-- Two-session check of D7-13 (Job Portal JP7), pair 1, session B; start together with db-test-752-race1-session-a.sql. Each call is made 3 seconds into its
-- slot, while session A holds its locks; PASS needs the expected code and a wait of at least 2 seconds.
--   W1  a second poster of the same unit (PA2) invites RS1 to RJ1: waits for A's commit, answers -7 (already invited); one invitation, one notice.
--   W2  PA3 invites RS3 to RJ3 at a per-poster limit of 1: waits (the unit's lock), answers -9.
--   W3a PA1 invites RS4 (whose Open to Work A is turning off) to RJ2: waits on the Preference row, then answers -1 (no longer listed); no invitation.
--   W3b RS5 turns Open to Work off while A's invitation of RS5 is open: waits, then saves (1); the invitation stays (the person may answer Not Interested).
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @T0 datetime2 = SYSDATETIME(), @Msg nvarchar(max), @Start datetime2(7), @Ms int, @Got int;
DECLARE @R TABLE (Seq int IDENTITY (1, 1), Result int);
DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa1@example.invalid'), @PA2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa2@example.invalid'),
        @PA3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa3@example.invalid'),
        @RS1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s1@example.invalid'), @RS3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s3@example.invalid'),
        @RS4 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s4@example.invalid'), @RS5 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-s5@example.invalid');
DECLARE @RJ1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 R J1' AND CreatedBy = @PA1), @RJ2 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 R J2' AND CreatedBy = @PA1),
        @RJ3 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 R J3' AND CreatedBy = @PA3);

-- W1
WHILE SYSDATETIME() < DATEADD(SECOND, 3, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @PA2, @SeekerId = @RS1, @JobId = @RJ1;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 1);
SET @Msg = CONCAT(CASE WHEN @Got = -7 AND @Ms >= 2000 AND (SELECT COUNT(1) FROM JobPortal.Invitation WHERE JobId = @RJ1 AND SeekerAccountId = @RS1) = 1
                        AND (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @RS1 AND Kind = 10 AND JobId = @RJ1) = 1 THEN N'PASS' ELSE N'FAIL' END,
                  N' W1 two posters of one unit invite one person to one job: the second waited ', @Ms, N' ms and answered ', @Got, N'; invitations ',
                  (SELECT COUNT(1) FROM JobPortal.Invitation WHERE JobId = @RJ1 AND SeekerAccountId = @RS1), N', notices ', (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @RS1 AND Kind = 10));
PRINT @Msg;

-- W2
WHILE SYSDATETIME() < DATEADD(SECOND, 18, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @PA3, @SeekerId = @RS3, @JobId = @RJ3, @PerPosterMax = 1;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 2);
SET @Msg = CONCAT(CASE WHEN @Got = -9 AND @Ms >= 2000 AND (SELECT COUNT(1) FROM JobPortal.Invitation WHERE InvitedBy = @PA3) = 1 THEN N'PASS' ELSE N'FAIL' END,
                  N' W2 two invitations at a per-poster limit of 1: the second waited ', @Ms, N' ms and answered ', @Got, N'; invitations of the poster ', (SELECT COUNT(1) FROM JobPortal.Invitation WHERE InvitedBy = @PA3));
PRINT @Msg;

-- W3 order a
WHILE SYSDATETIME() < DATEADD(SECOND, 33, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @PA1, @SeekerId = @RS4, @JobId = @RJ2;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 3);
SET @Msg = CONCAT(CASE WHEN @Got = -1 AND @Ms >= 2000 AND NOT EXISTS (SELECT 1 FROM JobPortal.Invitation WHERE SeekerAccountId = @RS4) THEN N'PASS' ELSE N'FAIL' END,
                  N' W3a an invite while the person turns Open to Work off: it waited ', @Ms, N' ms and answered ', @Got, N'; invitations of the person ', (SELECT COUNT(1) FROM JobPortal.Invitation WHERE SeekerAccountId = @RS4));
PRINT @Msg;

-- W3 order b
WHILE SYSDATETIME() < DATEADD(SECOND, 48, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Preference_Manage @ActionId = 2, @AccountId = @RS5, @OpenToWork = 0, @EmploymentTypeIds = N'[]', @WorkplaceTypeIds = N'[]', @Places = N'[]';
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 4);
SET @Msg = CONCAT(CASE WHEN @Got = 1 AND @Ms >= 2000 AND (SELECT Status FROM JobPortal.Invitation WHERE SeekerAccountId = @RS5 AND JobId = @RJ1) = 1
                        AND (SELECT OpenToWork FROM JobPortal.Preference WHERE AccountId = @RS5) = 0 THEN N'PASS' ELSE N'FAIL' END,
                  N' W3b Open to Work off while an invite of the person is open: the save waited ', @Ms, N' ms and answered ', @Got, N'; the invitation stays Pending: ',
                  (SELECT Status FROM JobPortal.Invitation WHERE SeekerAccountId = @RS5 AND JobId = @RJ1));
PRINT @Msg;
