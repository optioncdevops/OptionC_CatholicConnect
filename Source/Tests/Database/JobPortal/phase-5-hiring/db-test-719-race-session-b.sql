-- Two-session check of D5-6 (Job Portal JP5), session B; start together with db-test-719-race-session-a.sql.
-- R1: 3 seconds in, poster 2 (same unit) sends Not Selected with the same expected status (Applied) while session A holds the row: the call waits for A's commit
--     and answers -4 (the application changed): two posters cannot both apply a change based on the same stale status.
-- R2: 13 seconds in, while the seeker's withdraw holds the row, poster 2 selects (expected Shortlisted): the call waits and answers -4 (the status is now
--     Withdrawn); no Selected history row is written. PASS needs the expected code and a wait of at least 2 seconds.
SET NOCOUNT ON;
DECLARE @Msg nvarchar(max);
-- the ids are read without waiting on session A's row locks (as db-test-711-form-lock-session-b.sql); the procedures' UPDLOCK, HOLDLOCK reads still wait
SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
DECLARE @PA2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-pa2@example.invalid'), @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-s1@example.invalid');
DECLARE @App1 int = (SELECT a.Id FROM JobPortal.Application AS a WHERE a.AccountId = @S1);
DECLARE @R TABLE (Seq int IDENTITY(1, 1), Result int);
DECLARE @Start datetime2(7), @Ms int, @Got int;

WAITFOR DELAY '00:00:03';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA2, @Id = @App1, @ExpectedStatus = 1, @Status = 4;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME());
SET @Got = (SELECT Result FROM @R WHERE Seq = 1);
SET @Msg = CONCAT(CASE WHEN @Got = -4 AND @Ms >= 2000 AND (SELECT Status FROM JobPortal.Application WHERE Id = @App1) = 2 THEN N'PASS' ELSE N'FAIL' END,
             N' R1 two status changes with the same expected status: the second waited ', @Ms, N' ms and answered ', @Got, N'; status ', (SELECT Status FROM JobPortal.Application WHERE Id = @App1));
PRINT @Msg;

WAITFOR DELAY '00:00:09';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA2, @Id = @App1, @ExpectedStatus = 2, @Status = 3;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME());
SET @Got = (SELECT Result FROM @R WHERE Seq = 2);
SET @Msg = CONCAT(CASE WHEN @Got = -4 AND @Ms >= 2000 AND (SELECT Status FROM JobPortal.Application WHERE Id = @App1) = 5
                   AND NOT EXISTS (SELECT 1 FROM JobPortal.ApplicationHistory WHERE ApplicationId = @App1 AND Status = 3) THEN N'PASS' ELSE N'FAIL' END,
             N' R2 a select against the seeker''s withdraw: it waited ', @Ms, N' ms and answered ', @Got, N'; status ', (SELECT Status FROM JobPortal.Application WHERE Id = @App1));
PRINT @Msg;
