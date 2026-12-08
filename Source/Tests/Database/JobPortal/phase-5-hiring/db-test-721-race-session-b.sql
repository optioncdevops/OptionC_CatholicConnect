-- Two-session check of D5-10 (Job Portal JP5), session B; start together with db-test-721-race-session-a.sql.
-- R3 (3 s in): the same seeker accepts the same proposal again (a double click in two tabs): waits, then -8; one Accepted answer.
-- R4 (19 s in): seeker 3 accepts the proposal of App3 while poster 1's cancel holds it: waits, then -8; the interview stays Cancelled (never accepted and
--     cancelled at once). R5 (33 s in): poster 2 proposes on App4 while poster 1's proposal holds the application: waits, then -7; one Proposed row.
SET NOCOUNT ON;
DECLARE @Msg nvarchar(max);
-- the ids are read without waiting on session A's row locks (as db-test-711-form-lock-session-b.sql); the procedures' UPDLOCK, HOLDLOCK reads still wait
SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
DECLARE @PA2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-pa2@example.invalid'),
        @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-s2@example.invalid'), @S3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-s3@example.invalid'),
        @S4 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-s4@example.invalid');
DECLARE @I2 int = (SELECT i.Id FROM JobPortal.Interview AS i JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId WHERE a.AccountId = @S2),
        @I3 int = (SELECT i.Id FROM JobPortal.Interview AS i JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId WHERE a.AccountId = @S3),
        @App4 int = (SELECT Id FROM JobPortal.Application WHERE AccountId = @S4), @In3 datetime2(0) = DATEADD(DAY, 3, SYSUTCDATETIME());
DECLARE @R TABLE (Seq int IDENTITY(1, 1), Result int);
DECLARE @Start datetime2(7), @Ms int, @Got int;

WAITFOR DELAY '00:00:03';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @S2, @Id = @I2, @Answer = 2;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 1);
SET @Msg = CONCAT(CASE WHEN @Got = -8 AND @Ms >= 2000 AND (SELECT Status FROM JobPortal.Interview WHERE Id = @I2) = 2 THEN N'PASS' ELSE N'FAIL' END,
             N' R3 accept against accept: the second waited ', @Ms, N' ms and answered ', @Got, N'; interview status ', (SELECT Status FROM JobPortal.Interview WHERE Id = @I2));
PRINT @Msg;

WAITFOR DELAY '00:00:09';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 2, @AccountId = @S3, @Id = @I3, @Answer = 2;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 2);
SET @Msg = CONCAT(CASE WHEN @Got = -8 AND @Ms >= 2000 AND (SELECT Status FROM JobPortal.Interview WHERE Id = @I3) = 4 THEN N'PASS' ELSE N'FAIL' END,
             N' R4 accept against cancel: the accept waited ', @Ms, N' ms and answered ', @Got, N'; interview status ',
             (SELECT Status FROM JobPortal.Interview WHERE Id = @I3));
PRINT @Msg;

WAITFOR DELAY '00:00:09';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA2, @Id = @App4, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call B';
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 3);
SET @Msg = CONCAT(CASE WHEN @Got = -7 AND @Ms >= 2000 AND (SELECT COUNT(1) FROM JobPortal.Interview WHERE ApplicationId = @App4 AND Status = 1) = 1 THEN N'PASS' ELSE N'FAIL' END,
             N' R5 two proposals: the second waited ', @Ms, N' ms and answered ', @Got, N'; Proposed rows ', (SELECT COUNT(1) FROM JobPortal.Interview WHERE ApplicationId = @App4 AND Status = 1));
PRINT @Msg;
