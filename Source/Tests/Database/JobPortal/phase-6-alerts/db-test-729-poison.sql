-- Database test of script 729 (Job Portal JP6: JobPortal.usp_AlertRun_Manage 3), the poison rule of PHASE.md D6-9.
-- Cases P1 to P4 of .claude/phases/JobPortal/phase-6-alerts/TEST.md. A failure inside one account must roll back that account's transaction only, so this test
-- runs on committed rows (no outer transaction: the procedure's ROLLBACK would end it, and INSERT ... EXEC cannot hold a ROLLBACK, so the batch rows are printed
-- and the checks read the tables). The failure is forced without a test hook: the unread kind-9 notice of the poisoned alert holds Count = 2,147,483,647, so
-- raising it overflows (error 8115) inside the account's transaction. Fictional rows (e-mails at example.invalid, jobs titled "JP6 P ...", organization ids
-- 990641 to 990649) are removed at the start and at the end; the lease row is restored at the end.
-- Run: sqlcmd -C -I -b -i db-test-729-poison.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max), @i int;
DECLARE @Lease varchar(50) = 'JobPortalWorker';
DECLARE @Cleanup nvarchar(max) = N'
DECLARE @Acc TABLE (Id int PRIMARY KEY); INSERT INTO @Acc SELECT Id FROM JobPortal.Account WHERE Email LIKE N''jp6-p-%@example.invalid'';
DELETE FROM JobPortal.Notice WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.JobAlertSent WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N''JP6 P %'');
DELETE FROM JobPortal.JobAlert WHERE AccountId IN (SELECT Id FROM @Acc);
DELETE FROM JobPortal.JobAudience WHERE JobId IN (SELECT Id FROM JobPortal.Job WHERE Title LIKE N''JP6 P %'');
DELETE FROM JobPortal.Job WHERE Title LIKE N''JP6 P %'';
DELETE FROM JobPortal.Account WHERE Id IN (SELECT Id FROM @Acc);';
EXEC sys.sp_executesql @Cleanup;

DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @OtherDue int = (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE IsPaused = 0 AND NextRunAt <= @Now);
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = @Lease;

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-p-bad@example.invalid', 3, 990651, N'Pat', N'Poisoned', 3, 1, 990641, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-p-good@example.invalid', 3, 990652, N'Hal', N'Healthy', 3, 1, 990641, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-p-pa@example.invalid', 3, 990653, N'Ann', N'Poster', 3, 4, 990642, N'JP6 Org', 1, 1, @Now);
DECLARE @SB int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-p-bad@example.invalid'), @SH int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-p-good@example.invalid'),
        @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-p-pa@example.invalid');
INSERT INTO JobPortal.JobAlert (AccountId, Name, Frequency, WatermarkAt, NextRunAt, CreatedAt)
VALUES (@SB, N'Bad', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now)),
       (@SH, N'Good', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now));
DECLARE @AB int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @SB), @AH int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @SH);
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990642, 3, 990642, N'JP6 Org', N'JP6 P Sacristan', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA);
DECLARE @J int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 P Sacristan');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J, 0, 0);
INSERT INTO JobPortal.Notice (AccountId, Kind, JobAlertId, [Count], CreatedAt) VALUES (@SB, 9, @AB, 2147483647, DATEADD(HOUR, -1, @Now));

-- P1 the first batch: the poisoned account fails (8115, printed in FailedErrorNumber), the other account's run commits; nothing of the failed one is kept
PRINT N'-- P1 the batch row (AlertsFailed 1, FailedAccountId = the poisoned account, FailedErrorNumber 8115; the healthy alert sent 1 job)';
EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'P1', @LeaseMinutes = 10, @BatchSize = 200, @FailMax = 5, @RetryMinutes = 60;
SET @Case = N'P1 one account fails, the batch goes on: Bad FailCount 1, NextRunAt now + 60 min, no sent row, watermark kept; Good sent 1 with its notice';
SET @Got = CONCAT((SELECT CONCAT(FailCount, N':', IsPaused, PausedBySystem, N':',
                                 CASE WHEN NextRunAt BETWEEN DATEADD(MINUTE, 59, @Now) AND DATEADD(MINUTE, 61, SYSUTCDATETIME()) THEN N'+60' ELSE N'bad next' END, N':',
                                 CASE WHEN WatermarkAt = DATEADD(MINUTE, -10, @Now) AND LastRunAt IS NULL THEN N'kept' ELSE N'moved' END)
                   FROM JobPortal.JobAlert WHERE Id = @AB), N'|',
                  (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId = @AB), N'|',
                  (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId = @AH), (SELECT COUNT(1) FROM JobPortal.Notice WHERE JobAlertId = @AH AND Kind = 9), N'|',
                  (SELECT [Count] FROM JobPortal.Notice WHERE JobAlertId = @AB));
SET @Ok = CASE WHEN @Got = N'1:00:+60:kept|0|11|2147483647' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P2 four more failures in a row (forced due each time): at the fifth the alert is paused by the system
SET @i = 2;
WHILE @i <= 5
BEGIN
    UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(SECOND, -1, SYSUTCDATETIME()) WHERE Id = @AB;
    EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'P1', @LeaseMinutes = 10, @BatchSize = 200, @FailMax = 5, @RetryMinutes = 60;
    IF @i = 4
        SET @Got = (SELECT CONCAT(FailCount, N':', IsPaused, PausedBySystem) FROM JobPortal.JobAlert WHERE Id = @AB);
    SET @i += 1;
END
SET @Case = N'P2 after 4 failures still active (4:00); after the 5th paused by the system (5:11); still no sent row';
SET @Got = CONCAT(@Got, N'|', (SELECT CONCAT(FailCount, N':', IsPaused, PausedBySystem) FROM JobPortal.JobAlert WHERE Id = @AB), N'|', (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId = @AB));
SET @Ok = CASE WHEN @Got = N'4:00|5:11|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P3 a system-paused alert is not claimed again (even when its NextRunAt is past)
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(SECOND, -1, SYSUTCDATETIME()) WHERE Id = @AB;
PRINT N'-- P3 the batch row (AlertsClaimed 0 unless other alerts of this database are due)';
EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'P1', @LeaseMinutes = 10, @BatchSize = 200, @FailMax = 5, @RetryMinutes = 60;
SET @Case = N'P3 the paused alert is left alone: FailCount 5, LastRunAt NULL';
SET @Got = (SELECT CONCAT(FailCount, N':', ISNULL(CONVERT(nvarchar(30), LastRunAt, 126), N'never')) FROM JobPortal.JobAlert WHERE Id = @AB);
SET @Ok = CASE WHEN @Got = N'5:never' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- P4 Resume (usp_JobAlert_Manage 6) clears the system pause and the fail count
DECLARE @R TABLE (Result int);
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 6, @AccountId = @SB, @Id = @AB, @IsPaused = 0;
SET @Case = N'P4 Resume: 1; 0:00 (FailCount, IsPaused, PausedBySystem)';
SET @Got = CONCAT((SELECT Result FROM @R), N'|', (SELECT CONCAT(FailCount, N':', IsPaused, PausedBySystem) FROM JobPortal.JobAlert WHERE Id = @AB));
SET @Ok = CASE WHEN @Got = N'1|0:00' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

EXEC sys.sp_executesql @Cleanup;
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = @Lease;
SET @Case = N'PC clean-up: no test row left';
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp6-p-%@example.invalid') + (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'JP6 P %'), N'|', @OtherDue);
SET @Ok = CASE WHEN @Got LIKE N'0|%' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case + N' (other due alerts in the database at the start: ' + CONVERT(nvarchar(10), @OtherDue) + N')'; END
ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
