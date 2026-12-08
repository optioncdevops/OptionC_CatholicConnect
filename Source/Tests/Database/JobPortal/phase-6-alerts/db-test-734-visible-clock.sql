-- Database test of script 734 (JobPortal.fn_VisibleJob compares PublishAt with the clock rounded to the millisecond). Cases C1 to C3 of
-- .claude/phases/JobPortal/phase-6-alerts/TEST.md. Everything runs inside one transaction that is rolled back.
--   C1 a job whose PublishAt is "now" rounded UP to the millisecond (the way usp_Job_Manage 6 stores a publish) is visible at once, in the same clock step;
--      the test waits for moments whose sub-millisecond part rounds up and checks 20 of them; it also counts how often the comparison of 707
--      (PublishAt <= SYSUTCDATETIME(), unrounded) would have hidden the job at that moment (the defect: E6-14)
--   C2 a job published 1 second in the future (scheduled) is not visible
--   C3 an alert run (usp_AlertRun_Manage 3) whose @Now equals the job's PublishAt sends it (the candidate bound and the visibility agree)
-- Run: sqlcmd -C -I -b -i db-test-734-visible-clock.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Msg nvarchar(1000);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-c-poster@example.invalid', 3, 995500, N'Clock', N'Poster', 3, 4, 995500, N'Clock Org', 1, 1, @Now),
       (N'jp6-c-s@example.invalid', 3, 995501, N'Clock', N'Seeker', 3, 1, 995500, N'Clock Org', 1, 1, @Now);
DECLARE @Poster int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-c-poster@example.invalid'), @S int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-c-s@example.invalid');
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate, Status, PublishAt, CreatedBy)
VALUES (3, 995500, 3, 995500, N'Clock Org', N'JP6 C job', @Cat, 1, N'<p>x</p>', 1, N'Somewhere', DATEADD(DAY, 30, @Today), 1, NULL, @Poster);
DECLARE @J int = SCOPE_IDENTITY();
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J, 0, 0);

-- C1
DECLARE @k int = 0, @Seen int = 0, @OldHidden int = 0, @Raw datetime2(7), @Stored datetime2(3), @Visible int, @Old int, @Guard int;
WHILE @k < 20
BEGIN
    SET @Guard = 0;
    WHILE 1 = 1        -- a moment whose sub-millisecond part rounds up (at least 0.5 ms), as half of all publishes are
    BEGIN
        SET @Raw = SYSUTCDATETIME();
        SET @Guard += 1;
        IF DATEPART(MICROSECOND, @Raw) % 1000 >= 500 OR @Guard > 1000000 BREAK;
    END
    SET @Stored = @Raw;        -- rounded, as usp_Job_Manage stores it
    UPDATE JobPortal.Job SET Status = 2, PublishAt = @Stored WHERE Id = @J;
    SELECT @Visible = COUNT(1) FROM JobPortal.fn_VisibleJob(@S) AS v WHERE v.JobId = @J;
    SELECT @Old = COUNT(1) FROM JobPortal.Job AS j WHERE j.Id = @J AND j.PublishAt <= SYSUTCDATETIME();
    SELECT @Seen += @Visible, @OldHidden += 1 - @Old, @k += 1;
    UPDATE JobPortal.Job SET Status = 1, PublishAt = NULL WHERE Id = @J;
END
SET @Msg = CONCAT(CASE WHEN @Seen = 20 THEN N'PASS' ELSE N'FAIL' END, N' C1 a job published at a moment rounded up is visible at once: ', @Seen,
                  N' of 20 (the 707 comparison would have hidden it in ', @OldHidden, N' of them)');
PRINT @Msg; IF @Seen = 20 SET @Pass += 1 ELSE SET @Fail += 1;

-- C2
UPDATE JobPortal.Job SET Status = 2, PublishAt = DATEADD(SECOND, 1, SYSUTCDATETIME()) WHERE Id = @J;
SELECT @Visible = COUNT(1) FROM JobPortal.fn_VisibleJob(@S) AS v WHERE v.JobId = @J;
SET @Msg = CONCAT(CASE WHEN @Visible = 0 THEN N'PASS' ELSE N'FAIL' END, N' C2 a job published 1 second in the future is not visible: ', @Visible);
PRINT @Msg; IF @Visible = 0 SET @Pass += 1 ELSE SET @Fail += 1;

-- C3: an alert whose run @Now equals the job's PublishAt (published in the same clock step as the run) gets it
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = 'JobPortalWorker';
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(YEAR, 1, @Now) WHERE NextRunAt <= DATEADD(DAY, 30, @Now);        -- other alerts stay out (rolled back)
INSERT INTO JobPortal.JobAlert (AccountId, Name, Frequency, WatermarkAt, NextRunAt, CreatedAt) VALUES (@S, N'JP6 C', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now));
DECLARE @B TABLE (Result int, AlertsClaimed int, AlertsRun int, AlertsFailed int, JobsSent int, NoticesWritten int, NoticesRaised int, FailedAccountId int, FailedErrorNumber int);
SET @Guard = 0;
WHILE 1 = 1
BEGIN
    SET @Raw = SYSUTCDATETIME();
    SET @Guard += 1;
    IF DATEPART(MICROSECOND, @Raw) % 1000 >= 500 OR @Guard > 1000000 BREAK;
END
SET @Stored = @Raw;
UPDATE JobPortal.Job SET Status = 2, PublishAt = @Stored WHERE Id = @J;
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = 'JobPortalWorker', @Holder = 'C3', @LeaseMinutes = 10, @BatchSize = 200, @JobsPerRunMax = 100;
DECLARE @Sent int = (SELECT COUNT(1) FROM JobPortal.JobAlertSent AS s JOIN JobPortal.JobAlert AS a ON a.Id = s.JobAlertId WHERE a.AccountId = @S AND s.JobId = @J);
SET @Msg = CONCAT(CASE WHEN @Sent = 1 THEN N'PASS' ELSE N'FAIL' END, N' C3 an alert run in the clock step of the publish sends the job: sent ', @Sent,
                  N' (claimed ', (SELECT AlertsClaimed FROM @B), N')');
PRINT @Msg; IF @Sent = 1 SET @Pass += 1 ELSE SET @Fail += 1;

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
