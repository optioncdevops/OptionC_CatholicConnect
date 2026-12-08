-- Two-session check of D8-13 (Job Portal JP8), session B; start together with db-test-771-race-session-a.sql. Each call is made 3 seconds into its slot, while
-- session A holds its transaction; PASS needs the expected result, a wait of at least 2 seconds and no deadlock.
--   W1a publish RJ1 while A saves its groups: waits, publishes (1); the Open job holds the Clergy group (never Open without the stored groups).
--   W1b save the Clergy group on RJ3 while A publishes it: waits, saves (1); RJ3 is Open with the group, and the change of the Open job is logged.
--   W2a invite RS1 to RJ2 while A saves RJ2's groups: waits, then -15 (the invite sees the groups); no invitation.
--   W2b save the Clergy group on RJ4 while A's invite of RS2 to RJ4 is open: waits, saves (1); the invitation was written before the groups and stays.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @T0 datetime2 = SYSDATETIME(), @Msg nvarchar(max), @Start datetime2(7), @Ms int, @Got int;
DECLARE @R TABLE (Seq int IDENTITY (1, 1), Result int);
DECLARE @RP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-r-rp@example.invalid'), @RS1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-r-s1@example.invalid'),
        @RS2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-r-s2@example.invalid');
DECLARE @RJ1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 R J1' AND CreatedBy = @RP), @RJ2 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 R J2' AND CreatedBy = @RP),
        @RJ3 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 R J3' AND CreatedBy = @RP), @RJ4 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 R J4' AND CreatedBy = @RP);

-- W1a
WHILE SYSDATETIME() < DATEADD(SECOND, 3, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @RP, @Id = @RJ1;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 1); PRINT CONCAT(N'W1a session B: called at ', CONVERT(varchar(12), @Start, 114));
SET @Msg = CONCAT(CASE WHEN @Got = 1 AND @Ms >= 2000 AND (SELECT Status FROM JobPortal.Job WHERE Id = @RJ1) = 2
                        AND (SELECT COUNT(1) FROM JobPortal.JobAudienceGroup WHERE JobId = @RJ1) = 1 THEN N'PASS' ELSE N'FAIL' END,
                  N' W1a publish while the groups are saved: waited ', @Ms, N' ms and answered ', @Got, N'; the Open job holds ', (SELECT COUNT(1) FROM JobPortal.JobAudienceGroup WHERE JobId = @RJ1), N' group');
PRINT @Msg;

-- W1b
WHILE SYSDATETIME() < DATEADD(SECOND, 18, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @RP, @Id = @RJ3, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]', @Groups = N'[{"GroupKind":1,"GroupId":0}]';
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 2);
SET @Msg = CONCAT(CASE WHEN @Got = 1 AND @Ms >= 2000 AND (SELECT Status FROM JobPortal.Job WHERE Id = @RJ3) = 2 AND (SELECT COUNT(1) FROM JobPortal.JobAudienceGroup WHERE JobId = @RJ3) = 1
                        AND (SELECT COUNT(1) FROM JobPortal.JobAudienceHistory WHERE JobId = @RJ3 AND NewGroups = N'[{"GroupKind":1,"GroupId":0}]') = 1 THEN N'PASS' ELSE N'FAIL' END,
                  N' W1b save groups while the job is published: waited ', @Ms, N' ms and answered ', @Got, N'; Open with ', (SELECT COUNT(1) FROM JobPortal.JobAudienceGroup WHERE JobId = @RJ3),
                  N' group, history rows ', (SELECT COUNT(1) FROM JobPortal.JobAudienceHistory WHERE JobId = @RJ3));
PRINT @Msg;

-- W2a
WHILE SYSDATETIME() < DATEADD(SECOND, 33, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @RP, @SeekerId = @RS1, @JobId = @RJ2;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 3);
SET @Msg = CONCAT(CASE WHEN @Got = -15 AND @Ms >= 2000 AND NOT EXISTS (SELECT 1 FROM JobPortal.Invitation WHERE JobId = @RJ2) THEN N'PASS' ELSE N'FAIL' END,
                  N' W2a invite while the job''s groups are saved: waited ', @Ms, N' ms and answered ', @Got, N'; invitations of the job ', (SELECT COUNT(1) FROM JobPortal.Invitation WHERE JobId = @RJ2));
PRINT @Msg;

-- W2b
WHILE SYSDATETIME() < DATEADD(SECOND, 48, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @RP, @Id = @RJ4, @OpenToMovers = 0, @Places = N'[{"PlaceKind":0,"PlaceId":0}]', @Groups = N'[{"GroupKind":1,"GroupId":0}]';
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 4);
SET @Msg = CONCAT(CASE WHEN @Got = 1 AND @Ms >= 2000 AND (SELECT COUNT(1) FROM JobPortal.Invitation WHERE JobId = @RJ4 AND SeekerAccountId = @RS2 AND Status = 1) = 1
                        AND (SELECT COUNT(1) FROM JobPortal.JobAudienceGroup WHERE JobId = @RJ4) = 1 THEN N'PASS' ELSE N'FAIL' END,
                  N' W2b save groups while an invite of the job is open: waited ', @Ms, N' ms and answered ', @Got, N'; the invitation written before the groups stays: ',
                  (SELECT COUNT(1) FROM JobPortal.Invitation WHERE JobId = @RJ4 AND SeekerAccountId = @RS2));
PRINT @Msg;
