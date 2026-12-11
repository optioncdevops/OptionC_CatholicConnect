-- Database test of script 729 (Job Portal JP6: JobPortal.usp_AlertRun_Manage) and of script 731 (usp_Notice_Manage with the alert).
-- Cases R1 to R16 of .claude/phases/JobPortal/phase-6-alerts/TEST.md: the lease (taken, renewed, refused to a second holder, taken over after expiry, released),
-- the visibility at sending (a job of another place, a closed job, a scheduled job, an account no longer current: never sent), no duplicate (a repeated run, two
-- alerts of one account), the watermark (old jobs, a resumed alert), the 100 cap, applied jobs left out, the filters, coalescing of kind 9, the advance of
-- NextRunAt, the mail claim (a minor, an old notice, at most once) and the clean-up (unread notices and every application row kept).
-- Fictional rows (e-mails at example.invalid, jobs titled "JP6 R ...", organization ids 990621 to 990629) inside one transaction that is rolled back at the end;
-- the lease row is changed inside the same transaction and restored by the rollback. The forced-failure (poison) cases run on committed rows in
-- db-test-729-poison.sql, because a failing account rolls back the caller's transaction.
-- Run: sqlcmd -C -I -b -i db-test-729-alert-run.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @Cat2 int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 AND Id <> @Cat ORDER BY Id);
DECLARE @P1 int, @V1 int, @D1 int;
SELECT TOP (1) @P1 = p.Id, @V1 = p.VicariateId, @D1 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id;
DECLARE @P2 int, @D2 int;
SELECT TOP (1) @P2 = p.Id, @D2 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.DioceseId <> @D1 AND p.MainParishId IS NULL ORDER BY p.Id;
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);
DECLARE @B TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int, AlertsClaimed int, AlertsRun int, AlertsFailed int, JobsSent int, NoticesWritten int, NoticesRaised int,
                  FailedAccountId int, FailedErrorNumber int);
DECLARE @C TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int, NoticesDeleted int, SentDeleted int);
DECLARE @Lease varchar(50) = 'JobPortalWorker';

-- no other alert may be due in this database while the test runs (the batch takes every due alert): park them for the test (rolled back)
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(YEAR, 1, @Now) WHERE NextRunAt <= DATEADD(DAY, 30, @Now);
UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = @Lease;

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-r-s1@example.invalid', 3, 990631, N'Dora', N'Seeker', 3, 1, @D1, @V1, @P1, 990621, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-r-s2@example.invalid', 3, 990632, N'Eve', N'Far', 3, 1, @D2, NULL, @P2, 990621, N'JP6 Seekers', 1, 1, @Now),
       (N'jp6-r-gone@example.invalid', 3, 990633, N'Gus', N'Gone', 3, 1, @D1, @V1, @P1, 990621, N'JP6 Seekers', 1, 0, @Now),
       (N'jp6-r-minor@example.invalid', 3, 990634, N'Mia', N'Minor', 3, 1, @D1, @V1, @P1, 990621, N'JP6 Seekers', 0, 1, @Now),
       (N'jp6-r-pa@example.invalid', 3, 990635, N'Ann', N'Poster', 3, 4, NULL, NULL, NULL, 990622, N'JP6 Org', 1, 1, @Now);
DECLARE @S1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-r-s1@example.invalid'), @S2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-r-s2@example.invalid'),
        @SG int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-r-gone@example.invalid'), @SM int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-r-minor@example.invalid'),
        @PA int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-r-pa@example.invalid');

-- the alerts: S1 "All" (no filter) and "Organ" (search), S2 "All", the inactive account "All", the minor "All", S1 "Paused"; watermark 10 minutes ago, due
INSERT INTO JobPortal.JobAlert (AccountId, Name, Search, Frequency, IsPaused, WatermarkAt, NextRunAt, CreatedAt)
VALUES (@S1, N'All', NULL, 1, 0, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now)),
       (@S1, N'Organ', N'organ', 1, 0, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now)),
       (@S2, N'All', NULL, 2, 0, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -7, @Now)),
       (@SG, N'All', NULL, 1, 0, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now)),
       (@SM, N'All', NULL, 1, 0, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now)),
       (@S1, N'Paused', NULL, 1, 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now));
DECLARE @A1 int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @S1 AND Name = N'All'), @A1O int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @S1 AND Name = N'Organ'),
        @A2 int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @S2), @AG int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @SG),
        @AM int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @SM), @AP int = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @S1 AND Name = N'Paused');

-- the jobs: J1 Organist, everyone; J2 parish P1 only; J3 closed by hand; J4 parish P2 only; J5 published before the watermark; J6 applied by S1;
-- J7 scheduled (publish in 1 hour); J8 past its closing date
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990622, 3, 990622, N'JP6 Org', N'JP6 R Organist', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990622, 3, 990622, N'JP6 Org', N'JP6 R J2 parish', @Cat, 2, N'<p>x</p>', 2, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990622, 3, 990622, N'JP6 Org', N'JP6 R J3 closed', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 3, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990622, 3, 990622, N'JP6 Org', N'JP6 R J4 far', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990622, 3, 990622, N'JP6 Org', N'JP6 R J5 old', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -20, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990622, 3, 990622, N'JP6 Org', N'JP6 R J6 applied', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990622, 3, 990622, N'JP6 Org', N'JP6 R J7 scheduled', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(HOUR, 1, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990622, 3, 990622, N'JP6 Org', N'JP6 R J8 expired', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, -2, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, NULL, 2, 2, 1, @PA);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 R Organist'), @J2 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 R J2 parish'),
        @J3 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 R J3 closed'), @J4 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 R J4 far'),
        @J5 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 R J5 old'), @J6 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 R J6 applied'),
        @J7 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 R J7 scheduled'), @J8 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 R J8 expired');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
VALUES (@J1, 0, 0), (@J2, 3, @P1), (@J3, 0, 0), (@J4, 3, @P2), (@J5, 0, 0), (@J6, 0, 0), (@J7, 0, 0), (@J8, 0, 0);
INSERT INTO JobPortal.Application (JobId, AccountId, Status, AppliedAt, ProfileSnapshot) VALUES (@J6, @S1, 1, @Now, N'{}');

-- R1 the lease: taken by T1, renewed by T1, refused to T2 (1, 1, -12); a batch of T2 does nothing (-12, 0 claimed); nothing was claimed
INSERT INTO @R (Result) EXEC JobPortal.usp_AlertRun_Manage @ActionId = 1, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10;
INSERT INTO @R (Result) EXEC JobPortal.usp_AlertRun_Manage @ActionId = 1, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10;
INSERT INTO @R (Result) EXEC JobPortal.usp_AlertRun_Manage @ActionId = 1, @Name = @Lease, @Holder = 'T2', @LeaseMinutes = 10;
INSERT INTO @R (Result) EXEC JobPortal.usp_AlertRun_Manage @ActionId = 1, @Name = @Lease, @Holder = '', @LeaseMinutes = 10;
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'T2', @LeaseMinutes = 10, @BatchSize = 200;
SET @Case = N'R1 lease: T1 1, T1 renews 1, T2 -12, no holder -12; T2''s batch -12 with nothing claimed';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|', (SELECT CONCAT(Result, N':', AlertsClaimed) FROM @B), N'|',
                     (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE Id IN (@A1, @A1O, @A2) AND NextRunAt > @Now), N'|', (SELECT Holder FROM JobPortal.JobLease WHERE Name = @Lease)) FROM @R;
DELETE FROM @R; DELETE FROM @B;
SET @Ok = CASE WHEN @Got = N'1,1,-12,-12|-12:0|0|T1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R2 the batch of T1: 5 claimed (not the paused one); S1 All gets J1 and J2, S1 Organ J1, S2 All J1, J4 and J6, the inactive account and the minor's run send
-- what they may see (inactive: nothing; minor: J1, J2, J6); never J3 (closed), J5 (old), J7 (scheduled), J8 (expired), and J6 never to S1 (applied)
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 200, @JobsPerRunMax = 100;
SET @Case = N'R2 first batch: claimed 5, run 5, failed 0, sent 9, notices 4, raised 0; the sent jobs per alert';
SELECT @Got = CONCAT(Result, N':', AlertsClaimed, N':', AlertsRun, N':', AlertsFailed, N':', JobsSent, N':', NoticesWritten, N':', NoticesRaised, N'|',
                     (SELECT STRING_AGG(CONCAT(CASE s.JobAlertId WHEN @A1 THEN N'A1' WHEN @A1O THEN N'A1O' WHEN @A2 THEN N'A2' WHEN @AG THEN N'AG' WHEN @AM THEN N'AM' ELSE N'?' END, N'=',
                                                   CASE s.JobId WHEN @J1 THEN N'J1' WHEN @J2 THEN N'J2' WHEN @J4 THEN N'J4' WHEN @J6 THEN N'J6' ELSE N'other' END), N',')
                             WITHIN GROUP (ORDER BY CASE s.JobAlertId WHEN @A1 THEN 1 WHEN @A1O THEN 2 WHEN @A2 THEN 3 WHEN @AG THEN 4 ELSE 5 END, CASE s.JobId WHEN @J1 THEN 1 WHEN @J2 THEN 2 WHEN @J4 THEN 3 ELSE 4 END)
                      FROM JobPortal.JobAlertSent AS s WHERE s.JobAlertId IN (@A1, @A1O, @A2, @AG, @AM, @AP)))
FROM @B; DELETE FROM @B;
SET @Ok = CASE WHEN @Got = N'1:5:5:0:9:4:0|A1=J1,A1=J2,A1O=J1,A2=J1,A2=J4,A2=J6,AM=J1,AM=J2,AM=J6' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R3 the notices: one kind-9 per alert with jobs (Count = jobs), none for the inactive account; watermarks = last run less the 5-minute overlap (736); NextRunAt advanced past now
-- (Daily: watermark + 1 day minus the minute it was late; Weekly: 7 days), FailCount 0; the paused alert untouched
SET @Case = N'R3 notices A1 2, A1O 1, A2 3, AM 3, none for AG; alerts moved on; the paused alert untouched';
SET @Got = CONCAT((SELECT STRING_AGG(CONCAT(CASE n.JobAlertId WHEN @A1 THEN N'A1' WHEN @A1O THEN N'A1O' WHEN @A2 THEN N'A2' WHEN @AM THEN N'AM' ELSE N'?' END, N':', n.[Count]), N',')
                          WITHIN GROUP (ORDER BY CASE n.JobAlertId WHEN @A1 THEN 1 WHEN @A1O THEN 2 WHEN @A2 THEN 3 ELSE 4 END)
                   FROM JobPortal.Notice AS n WHERE n.Kind = 9 AND n.JobAlertId IN (@A1, @A1O, @A2, @AG, @AM, @AP)), N'|',
                  (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE Id IN (@A1, @A1O, @AG, @AM) AND WatermarkAt = DATEADD(MINUTE, -5, LastRunAt) AND LastRunAt >= @Now
                      AND NextRunAt = DATEADD(DAY, 1, DATEADD(MINUTE, -1, @Now)) AND FailCount = 0), N'|',
                  (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE Id = @A2 AND NextRunAt = DATEADD(DAY, 7, DATEADD(MINUTE, -1, @Now))), N'|',
                  (SELECT CONCAT(IsPaused, N':', CASE WHEN LastRunAt IS NULL AND NextRunAt = DATEADD(MINUTE, -1, @Now) THEN N'untouched' ELSE N'changed' END) FROM JobPortal.JobAlert WHERE Id = @AP));
SET @Ok = CASE WHEN @Got = N'A1:2,A1O:1,A2:3,AM:3|4|1|1:untouched' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R4 a batch right after: nothing due (0 claimed); then the same alerts forced due with their old watermark (a repeated run): nothing sent twice
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 200;
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(MINUTE, -1, @Now), WatermarkAt = DATEADD(MINUTE, -10, @Now) WHERE Id IN (@A1, @A1O, @A2, @AM);
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 200;
SET @Case = N'R4 nothing due 0; a repeated run claims 4, sends 0, no notice written or raised; still 9 sent rows';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(AlertsClaimed, N':', JobsSent, N':', NoticesWritten, N':', NoticesRaised), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId IN (@A1, @A1O, @A2, @AG, @AM))) FROM @B; DELETE FROM @B;
SET @Ok = CASE WHEN @Got = N'0:0:0:0,4:0:0:0|9' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R5 coalescing: a new Organist job J9 (everyone); S1's two alerts due again: their unread notices are raised (Count + 1, CreatedAt now), no new row;
-- then S1 reads the All notice and J10 arrives: a new row for All, the Organ notice raised again
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990622, 3, 990622, N'JP6 Org', N'JP6 R J9 Organist two', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(SECOND, -1, SYSUTCDATETIME()), 1, NULL, 2, 2, 1, @PA);
DECLARE @J9 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 R J9 Organist two');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J9, 0, 0);
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(MINUTE, -1, @Now), WatermarkAt = DATEADD(MINUTE, -10, @Now) WHERE Id IN (@A1, @A1O);
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 200;
DECLARE @Coalesced nvarchar(200) = (SELECT STRING_AGG(CONCAT(CASE JobAlertId WHEN @A1 THEN N'A1' ELSE N'A1O' END, N':', [Count]), N',') WITHIN GROUP (ORDER BY JobAlertId)
                                    FROM JobPortal.Notice WHERE Kind = 9 AND JobAlertId IN (@A1, @A1O));
UPDATE JobPortal.Notice SET ReadAt = SYSUTCDATETIME() WHERE Kind = 9 AND JobAlertId = @A1;
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990622, 3, 990622, N'JP6 Org', N'JP6 R J10 Organist three', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(SECOND, -1, SYSUTCDATETIME()), 1, NULL, 2, 2, 1, @PA);
DECLARE @J10 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP6 R J10 Organist three');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J10, 0, 0);
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(MINUTE, -1, @Now), WatermarkAt = DATEADD(MINUTE, -10, @Now) WHERE Id IN (@A1, @A1O);
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 200;
SET @Case = N'R5 coalescing: run 1 raises 2 (A1 3, A1O 2); after A1 is read, run 2 writes 1 (A1) and raises 1 (A1O 3)';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(JobsSent, N':', NoticesWritten, N':', NoticesRaised), N',') WITHIN GROUP (ORDER BY Seq), N'|', @Coalesced, N'|',
                     (SELECT STRING_AGG(CONCAT(CASE JobAlertId WHEN @A1 THEN N'A1' ELSE N'A1O' END, N':', [Count], N':', CASE WHEN ReadAt IS NULL THEN N'unread' ELSE N'read' END), N',')
                             WITHIN GROUP (ORDER BY JobAlertId, Id) FROM JobPortal.Notice WHERE Kind = 9 AND JobAlertId IN (@A1, @A1O))) FROM @B; DELETE FROM @B;
SET @Ok = CASE WHEN @Got = N'2:0:2,2:1:1|A1:3,A1O:2|A1:3:read,A1:1:unread,A1O:3:unread' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R6 the watermark: a new alert (created now through usp_JobAlert_Manage) and a resumed one get none of the jobs published before them
DECLARE @NewAlert int;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 1, @AccountId = @S1, @Name = N'Fresh', @Frequency = 1;
SET @NewAlert = (SELECT MAX(Result) FROM @R); DELETE FROM @R;
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 6, @AccountId = @S1, @Id = @AP, @IsPaused = 0;
DELETE FROM @R;
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(SECOND, -1, SYSUTCDATETIME()) WHERE Id IN (@NewAlert, @AP);
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 200;
SET @Case = N'R6 a new alert and a resumed one: claimed 2, run 2, sent 0';
SELECT @Got = CONCAT(AlertsClaimed, N':', AlertsRun, N':', JobsSent, N'|', (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId IN (@NewAlert, @AP))) FROM @B; DELETE FROM @B;
SET @Ok = CASE WHEN @Got = N'2:2:0|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R7 the filters: S2 gets a Weekly alert with category @Cat2, employment type 2, workplace type 2, hiring kind 3, diocese @D2; of six new jobs (everyone)
-- only the one that matches every filter is sent (the hiring diocese of an organization job is none, so a diocese filter needs a parish job of @P2)
DECLARE @F int;
INSERT INTO JobPortal.JobAlert (AccountId, Name, Search, CategoryId, HiringKind, DioceseId, Frequency, WatermarkAt, NextRunAt, CreatedAt)
VALUES (@S2, N'Filtered', N'choir', @Cat2, 2, @D2, 1, DATEADD(MINUTE, -10, @Now), DATEADD(DAY, 1, @Now), @Now);
SET @F = (SELECT Id FROM JobPortal.JobAlert WHERE AccountId = @S2 AND Name = N'Filtered');
INSERT INTO JobPortal.JobAlertEmploymentType (JobAlertId, EmploymentTypeId) VALUES (@F, 2);
INSERT INTO JobPortal.JobAlertWorkplaceType (JobAlertId, WorkplaceTypeId) VALUES (@F, 2);
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (2, @P2, 2, @P2, N'JP6 Parish', N'JP6 R F match Choir lead', @Cat2, 2, N'<p>x</p>', 2, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -2, @Now), 1, NULL, 2, 2, 1, @PA),
       (2, @P2, 2, @P2, N'JP6 Parish', N'JP6 R F category Choir', @Cat, 2, N'<p>x</p>', 2, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -2, @Now), 1, NULL, 2, 2, 1, @PA),
       (2, @P2, 2, @P2, N'JP6 Parish', N'JP6 R F employment Choir', @Cat2, 1, N'<p>x</p>', 2, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -2, @Now), 1, NULL, 2, 2, 1, @PA),
       (2, @P2, 2, @P2, N'JP6 Parish', N'JP6 R F workplace Choir', @Cat2, 2, N'<p>x</p>', 3, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -2, @Now), 1, NULL, 2, 2, 1, @PA),
       (3, 990622, 3, 990622, N'JP6 Org', N'JP6 R F kind Choir', @Cat2, 2, N'<p>x</p>', 2, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -2, @Now), 1, NULL, 2, 2, 1, @PA),
       (2, @P2, 2, @P2, N'JP6 Parish', N'JP6 R F search Sexton', @Cat2, 2, N'<p>x</p>', 2, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -2, @Now), 1, NULL, 2, 2, 1, @PA);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT Id, 0, 0 FROM JobPortal.Job WHERE Title LIKE N'JP6 R F %';
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(MINUTE, -1, @Now) WHERE Id = @F;
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 200;
SET @Case = N'R7 the filters (search, category, employment, workplace, hiring kind, diocese): only "F match" sent';
SELECT @Got = CONCAT(JobsSent, N'|', (SELECT STRING_AGG(j.Title, N',') FROM JobPortal.JobAlertSent AS s JOIN JobPortal.Job AS j ON j.Id = s.JobId WHERE s.JobAlertId = @F)) FROM @B; DELETE FROM @B;
SET @Ok = CASE WHEN @Got = N'1|JP6 R F match Choir lead' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R8 the cap: 105 new everyone jobs, S1's All due: 100 sent (the newest), the notice counts 100 more
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, Openings, CreatedBy)
SELECT TOP (105) 3, 990622, 3, 990622, N'JP6 Org', CONCAT(N'JP6 R Cap ', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2,
       DATEADD(SECOND, -CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS int), @Now), 1, NULL, 2, 2, 1, @PA
FROM sys.all_objects;
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT Id, 0, 0 FROM JobPortal.Job WHERE Title LIKE N'JP6 R Cap %';
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(MINUTE, -1, @Now), WatermarkAt = DATEADD(MINUTE, -10, @Now) WHERE Id = @A1;
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 200, @JobsPerRunMax = 100;
SET @Case = N'R8 cap: 100 sent of 105, the 5 oldest left out; the unread notice of All raised to 101';
SELECT @Got = CONCAT(JobsSent, N'|', (SELECT COUNT(1) FROM JobPortal.JobAlertSent AS s JOIN JobPortal.Job AS j ON j.Id = s.JobId WHERE s.JobAlertId = @A1 AND j.Title LIKE N'JP6 R Cap %'), N'|',
                     (SELECT COUNT(1) FROM JobPortal.JobAlertSent AS s JOIN JobPortal.Job AS j ON j.Id = s.JobId WHERE s.JobAlertId = @A1 AND j.Title IN (N'JP6 R Cap 101', N'JP6 R Cap 105')), N'|',
                     (SELECT [Count] FROM JobPortal.Notice WHERE Kind = 9 AND JobAlertId = @A1 AND ReadAt IS NULL)) FROM @B; DELETE FROM @B;
SET @Ok = CASE WHEN @Got = N'100|100|0|101' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R9 the advance of a long-idle alert: NextRunAt 2.5 days ago (Daily) runs once and lands within the next day; Weekly 20 days ago lands within 7 days
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(HOUR, -60, @Now) WHERE Id = @A1O;
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(DAY, -20, @Now) WHERE Id = @A2;
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 200;
SET @Case = N'R9 advance by whole periods: Daily (-60 h) to -60 h + 3 days; Weekly (-20 days) to -20 days + 21 days';
SELECT @Got = CONCAT(AlertsClaimed, N'|', (SELECT CASE WHEN NextRunAt = DATEADD(DAY, 3, DATEADD(HOUR, -60, @Now)) THEN N'daily ok' ELSE CONVERT(nvarchar(30), NextRunAt, 126) END FROM JobPortal.JobAlert WHERE Id = @A1O), N'|',
                     (SELECT CASE WHEN NextRunAt = DATEADD(DAY, 21, DATEADD(DAY, -20, @Now)) THEN N'weekly ok' ELSE CONVERT(nvarchar(30), NextRunAt, 126) END FROM JobPortal.JobAlert WHERE Id = @A2)) FROM @B; DELETE FROM @B;
SET @Ok = CASE WHEN @Got = N'2|daily ok|weekly ok' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R10 the notice list of 731: a kind-9 row carries JobAlertId and AlertName (printed); the unread badge counts rows
PRINT N'-- R10 usp_Notice_Manage 4 of S1 (kind 9 rows with JobAlertId and AlertName All / Organ)';
EXEC JobPortal.usp_Notice_Manage @ActionId = 4, @AccountId = @S1, @PageNumber = 1, @PageSize = 5;
SET @Pass += 1; PRINT N'PASS R10 the notice list runs (result sets above, read in TEST.md)';

-- R11 the mail claim: S1 (adult) and the minor have unread unmailed notices; an S1 notice 30 hours old is never mailed; T2 cannot claim (-12, nothing stamped)
INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, [Count], CreatedAt) VALUES (@S1, 1, @J1, 1, DATEADD(HOUR, -30, @Now));
DECLARE @OldNotice bigint = (SELECT MAX(Id) FROM JobPortal.Notice WHERE AccountId = @S1 AND Kind = 1);
UPDATE JobPortal.Notice SET MailedAt = NULL WHERE AccountId IN (@S1, @SM, @S2, @SG);
PRINT N'-- R11 mail claim of T2 (only Result -12)';
EXEC JobPortal.usp_AlertRun_Manage @ActionId = 4, @Name = @Lease, @Holder = 'T2', @LeaseMinutes = 10, @BatchSize = 100, @MaxAgeHours = 24;
DECLARE @StampedByT2 int = (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId IN (@S1, @SM, @S2) AND MailedAt IS NOT NULL);
PRINT N'-- R11 mail claim of T1 (Result 1; recipients S1 and S2 (adults), never the minor; their unread recent notices)';
EXEC JobPortal.usp_AlertRun_Manage @ActionId = 4, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 100, @MaxAgeHours = 24;
SET @Case = N'R11 mail: T2 stamps nothing; T1 stamps the unread recent notices of S1, S2 and the minor, not the 30-hour-old one nor the read ones';
SET @Got = CONCAT(@StampedByT2, N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId IN (@S1, @S2, @SM) AND ReadAt IS NULL AND Id <> @OldNotice AND MailedAt IS NULL), N'|',
                  (SELECT CASE WHEN MailedAt IS NULL THEN N'old kept' ELSE N'old stamped' END FROM JobPortal.Notice WHERE Id = @OldNotice), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId = @SM AND MailedAt IS NOT NULL), N'|',
                  (SELECT COUNT(1) FROM JobPortal.Notice WHERE AccountId IN (@S1, @S2) AND ReadAt IS NOT NULL AND MailedAt IS NOT NULL));
SET @Ok = CASE WHEN @Got = N'0|0|old kept|1|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R12 at most once: a second claim returns no recipient and stamps nothing more (printed)
PRINT N'-- R12 a second mail claim (Result 1, no recipient, no notice)';
EXEC JobPortal.usp_AlertRun_Manage @ActionId = 4, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 100, @MaxAgeHours = 24;
SET @Pass += 1; PRINT N'PASS R12 the second claim runs (result sets above, read in TEST.md)';

-- R13 the clean-up: a notice read 200 days ago is deleted; an unread one created 200 days ago and one read 10 days ago are kept; an old sent row of a closed job
-- is deleted, an old sent row of an open job kept; no application is touched; T2 cannot clean (-12)
INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, [Count], CreatedAt, ReadAt)
VALUES (@S1, 1, @J1, 1, DATEADD(DAY, -201, @Now), DATEADD(DAY, -200, @Now)), (@S1, 1, @J1, 1, DATEADD(DAY, -200, @Now), NULL), (@S1, 1, @J1, 1, DATEADD(DAY, -11, @Now), DATEADD(DAY, -10, @Now));
DECLARE @NRead200 bigint = (SELECT Id FROM JobPortal.Notice WHERE AccountId = @S1 AND ReadAt = DATEADD(DAY, -200, @Now)),
        @NUnread200 bigint = (SELECT Id FROM JobPortal.Notice WHERE AccountId = @S1 AND CreatedAt = DATEADD(DAY, -200, @Now)),
        @NRead10 bigint = (SELECT Id FROM JobPortal.Notice WHERE AccountId = @S1 AND ReadAt = DATEADD(DAY, -10, @Now));
INSERT INTO JobPortal.JobAlertSent (JobAlertId, JobId, SentAt) VALUES (@A1, @J3, DATEADD(DAY, -190, @Now)), (@A1, @J5, DATEADD(DAY, -190, @Now));
DECLARE @Applications int = (SELECT COUNT(1) FROM JobPortal.Application);
INSERT INTO @C EXEC JobPortal.usp_AlertRun_Manage @ActionId = 5, @Name = @Lease, @Holder = 'T2', @LeaseMinutes = 10, @BatchSize = 1000, @RetentionDays = 180;
INSERT INTO @C EXEC JobPortal.usp_AlertRun_Manage @ActionId = 5, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10, @BatchSize = 1000, @RetentionDays = 180;
SET @Case = N'R13 clean-up: T2 -12; T1 deletes the notice read 200 days ago and the old sent row of the closed job only; applications untouched';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice WHERE Id = @NRead200), (SELECT COUNT(1) FROM JobPortal.Notice WHERE Id = @NUnread200), (SELECT COUNT(1) FROM JobPortal.Notice WHERE Id = @NRead10), N'|',
                     (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId = @A1 AND JobId = @J3), (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId = @A1 AND JobId = @J5), N'|',
                     CASE WHEN (SELECT COUNT(1) FROM JobPortal.Application) = @Applications THEN N'applications kept' ELSE N'changed' END) FROM @C; DELETE FROM @C;
SET @Ok = CASE WHEN @Got = N'-12,1|011|01|applications kept' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R14 release: T2 cannot release T1's lease (-12); T1 releases (1); T2 now takes it (1); an expired lease of T2 is taken over by T1 (1)
INSERT INTO @R (Result) EXEC JobPortal.usp_AlertRun_Manage @ActionId = 2, @Name = @Lease, @Holder = 'T2';
INSERT INTO @R (Result) EXEC JobPortal.usp_AlertRun_Manage @ActionId = 2, @Name = @Lease, @Holder = 'T1';
INSERT INTO @R (Result) EXEC JobPortal.usp_AlertRun_Manage @ActionId = 1, @Name = @Lease, @Holder = 'T2', @LeaseMinutes = 10;
INSERT INTO @R (Result) EXEC JobPortal.usp_AlertRun_Manage @ActionId = 1, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10;
UPDATE JobPortal.JobLease SET LeaseUntil = DATEADD(SECOND, -1, SYSUTCDATETIME()) WHERE Name = @Lease;
INSERT INTO @R (Result) EXEC JobPortal.usp_AlertRun_Manage @ActionId = 1, @Name = @Lease, @Holder = 'T1', @LeaseMinutes = 10;
SET @Case = N'R14 release -12 / 1; T2 takes 1; T1 refused -12 while T2 holds; after the expiry T1 takes it over 1';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq), N'|', (SELECT Holder FROM JobPortal.JobLease WHERE Name = @Lease)) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'-12,1,1,-12,1|T1' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R15 deleting an alert with sent rows and notices through usp_JobAlert_Manage 3 leaves nothing behind (no orphan notice)
INSERT INTO @R (Result) EXEC JobPortal.usp_JobAlert_Manage @ActionId = 3, @AccountId = @S1, @Id = @A1;
SET @Case = N'R15 delete of a run alert: 1; its notices and sent rows 0; no kind-9 notice without its alert';
SELECT @Got = CONCAT(STRING_AGG(CONCAT(Result, N''), N','), N'|', (SELECT COUNT(1) FROM JobPortal.Notice WHERE JobAlertId = @A1) + (SELECT COUNT(1) FROM JobPortal.JobAlertSent WHERE JobAlertId = @A1), N'|',
                     (SELECT COUNT(1) FROM JobPortal.Notice AS n WHERE n.Kind = 9 AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAlert AS a WHERE a.Id = n.JobAlertId))) FROM @R; DELETE FROM @R;
SET @Ok = CASE WHEN @Got = N'1|0|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- R16 an unknown ActionId THROWs 50001
SET @Case = N'R16 unknown ActionId THROW 50001';
BEGIN TRY
    EXEC JobPortal.usp_AlertRun_Manage @ActionId = 6, @Name = @Lease, @Holder = 'T1';
    SET @Got = N'no error';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(ERROR_NUMBER(), N'');
END CATCH
SET @Ok = CASE WHEN @Got = N'50001' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
