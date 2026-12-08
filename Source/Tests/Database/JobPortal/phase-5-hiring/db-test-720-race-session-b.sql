-- Two-session check of script 726 (Job Portal JP5, PHASE.md D5-16: the per-account message limit), session B; start together with
-- db-test-720-race-session-a.sql.
-- R6: 3 seconds in, while session A holds poster 1's first message (not committed) and the account row, poster 1 sends on App3 with @PerAccountMax 1: the call
-- waits for the account row lock, then counts session A's committed message and answers -9; poster 1 has exactly one message. PASS needs -9, a wait of at
-- least 2 seconds and one message of poster 1.
SET NOCOUNT ON;
DECLARE @Msg nvarchar(max);
-- the ids are read without waiting on session A's row locks (as db-test-719-race-session-b.sql); the procedure's UPDLOCK, HOLDLOCK reads still wait
SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-pa1@example.invalid'), @S3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-s3@example.invalid');
DECLARE @App3 int = (SELECT a.Id FROM JobPortal.Application AS a WHERE a.AccountId = @S3);
DECLARE @R TABLE (Result int);
DECLARE @Start datetime2(7), @Ms int, @Got int;

WAITFOR DELAY '00:00:03';
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_ApplicationMessage_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App3, @Body = N'R6 second', @PerAccountMax = 1;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME());
SET @Got = (SELECT MAX(Result) FROM @R);
SET @Msg = CONCAT(CASE WHEN @Got = -9 AND @Ms >= 2000 AND (SELECT COUNT(1) FROM JobPortal.ApplicationMessage WHERE SenderAccountId = @PA1) = 1 THEN N'PASS' ELSE N'FAIL' END,
             N' R6 two sends of one account on two applications with a per-account limit of 1: the second waited ', @Ms, N' ms and answered ',
             CASE WHEN @Got > 0 THEN N'a new id' ELSE CONCAT(@Got, N'') END, N'; messages of the poster ',
             (SELECT COUNT(1) FROM JobPortal.ApplicationMessage WHERE SenderAccountId = @PA1));
PRINT @Msg;
