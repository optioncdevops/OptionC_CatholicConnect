-- Two-session check of script 711 (Job Portal JP4, PHASES.md open item 12), session B: the poster's form save waits on the job row an apply holds.
-- Case A17 of .claude/phases/JobPortal/phase-4-find-and-apply/TEST.md; start db-test-711-form-lock-session-a.sql first. Session A's rows are uncommitted, so this
-- session reads their ids with READ UNCOMMITTED (no shared locks) and then runs usp_JobForm_Manage 2, whose UPDLOCK, HOLDLOCK read of the JobPortal.Job row is
-- still taken at any isolation level and must wait: with LOCK_TIMEOUT 4000 it ends in error 1222 (PASS). Nothing is written by this session.

SET NOCOUNT ON;
SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;

DECLARE @AP int, @J1 int, @Got nvarchar(400), @Start datetime2(7);
DECLARE @R TABLE (Result int);
SELECT @AP = Id FROM JobPortal.Account WHERE Email = N'jp4-l-poster@example.invalid';
SELECT @J1 = Id FROM JobPortal.Job WHERE CreatedBy = @AP;

IF @J1 IS NULL
    PRINT N'FAIL A17 session B: session A''s job not found (start session A first)';
ELSE
BEGIN
    SET LOCK_TIMEOUT 4000;
    SET @Start = SYSDATETIME();
    BEGIN TRY
        -- run directly, not under INSERT ... EXEC: the procedure's CATCH rolls back, which INSERT ... EXEC would turn into Msg 3915 and hide the 1222
        EXEC JobPortal.usp_JobForm_Manage @ActionId = 2, @AccountId = @AP, @Id = @J1,
             @Questions = N'[{"Id":null,"Kind":2,"Text":"Changed","HelpText":null,"IsRequired":true,"Options":[]}]';
        SET @Got = N'no wait';
    END TRY
    BEGIN CATCH
        SET @Got = CONCAT(N'error ', ERROR_NUMBER());
    END CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT CONCAT(CASE WHEN @Got = N'error 1222' THEN N'PASS' ELSE N'FAIL' END, N' A17 session B: the form save waited on the apply''s job row lock (', @Got, N' after ',
                 DATEDIFF(MILLISECOND, @Start, SYSDATETIME()), N' ms)');
END
