-- Database test of script 736 (JobPortal.usp_AlertRun_Manage 3 matches the jobs of a whole batch set-based, with the visibility rule written for a set of
-- accounts). Cases V1 to V3 of .claude/phases/JobPortal/phase-6-alerts/TEST.md: the jobs an alert run sends are exactly the jobs JobPortal.fn_VisibleJob shows
-- the account (D6-1), over the whole matrix of the rule: audience Everyone, the seeker's diocese, vicariate and parish, another vicariate of that diocese, and
-- another diocese and one of its parishes, each with and without OpenToMovers; a seeker who would work in the other diocese (the movers' part), a seeker of the other diocese, a seeker who is no longer current.
-- Added for the review of 736 (cases V4 and V5, 2026-12-07, run against 737): a minor (IsAdult 0); a seeker of the other diocese who would work in a parish
-- (P1) and a vicariate (V1b) of the first one; a seeker whose Places I Would Work are also the own diocese and parish; three source-1 accounts read from
-- dbo.UserDetails (one current, one whose user row is locked, one whose parish changed: what fn_AccountCurrent checks); a draft, a closed, a deleted, a
-- scheduled and a past-closing Everyone job.
-- Added in JP8 (case V6, 2026-12-07, run against 773): four Everyone jobs limited to groups (Clergy, Religious, Staff, Clergy + Staff) and one diocese job
-- limited to Staff and open to movers; the source-1 accounts are made Pastor (6) and Staff (7) and one keeps a role in no group, so accounts in, out of and
-- between groups are in the batch; V3 then proves the run's copy of the group term (773) equals fn_VisibleJob (772).
-- Every seeker has one alert with no filter. Everything runs inside one transaction that is rolled back (the lock of the user row included).
-- Run: sqlcmd -C -I -b -i db-test-736-alert-visible.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Msg nvarchar(1000);
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @P1 int, @V1 int, @D1 int, @P2 int, @D2 int, @V1b int;
SELECT TOP (1) @P1 = p.Id, @V1 = p.VicariateId, @D1 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id;
SELECT TOP (1) @P2 = p.Id, @D2 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.DioceseId <> @D1 ORDER BY p.Id;
SELECT TOP (1) @V1b = v.Id FROM dbo.Vicariate AS v WHERE v.DioceseId = @D1 AND v.Id <> @V1 AND v.IsDeleted = 0 ORDER BY v.Id;

UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = 'JobPortalWorker';
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(YEAR, 1, @Now) WHERE NextRunAt <= DATEADD(DAY, 30, @Now);        -- other alerts stay out (rolled back)

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-v-poster@example.invalid', 3, 995600, N'Vis', N'Poster', 3, 4, NULL, NULL, NULL, 995600, N'Vis Org', 1, 1, @Now),
       (N'jp6-v-mover@example.invalid', 3, 995601, N'Vis', N'Mover', 3, 1, @D1, @V1, @P1, 995600, N'Vis Org', 1, 1, @Now),
       (N'jp6-v-far@example.invalid', 3, 995602, N'Vis', N'Far', 3, 1, @D2, (SELECT VicariateId FROM dbo.Parish WHERE Id = @P2), @P2, 995600, N'Vis Org', 1, 1, @Now),
       (N'jp6-v-gone@example.invalid', 3, 995603, N'Vis', N'Gone', 3, 1, @D1, @V1, @P1, 995600, N'Vis Org', 1, 0, @Now);
DECLARE @Poster int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-v-poster@example.invalid');
DECLARE @Seeker TABLE (Id int PRIMARY KEY);
INSERT INTO @Seeker SELECT Id FROM JobPortal.Account WHERE Email IN (N'jp6-v-mover@example.invalid', N'jp6-v-far@example.invalid', N'jp6-v-gone@example.invalid');
INSERT INTO JobPortal.Preference (AccountId) SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-v-mover@example.invalid';
INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId) SELECT Id, 1, @D2 FROM JobPortal.Account WHERE Email = N'jp6-v-mover@example.invalid';
-- V4 / V5 seekers: a minor of P1; a seeker of P2 who would work in parish P1 and vicariate V1b; a seeker of P1 whose places are the own diocese and parish
DECLARE @V2 int = (SELECT VicariateId FROM dbo.Parish WHERE Id = @P2);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp6-v-minor@example.invalid', 3, 995604, N'Vis', N'Minor', 3, 1, @D1, @V1, @P1, 995600, N'Vis Org', 0, 1, @Now),
       (N'jp6-v-mover2@example.invalid', 3, 995605, N'Vis', N'MoverTwo', 3, 1, @D2, @V2, @P2, 995600, N'Vis Org', 1, 1, @Now),
       (N'jp6-v-ownmover@example.invalid', 3, 995606, N'Vis', N'OwnMover', 3, 1, @D1, @V1, @P1, 995600, N'Vis Org', 1, 1, @Now);
INSERT INTO JobPortal.Preference (AccountId) SELECT Id FROM JobPortal.Account WHERE Email IN (N'jp6-v-mover2@example.invalid', N'jp6-v-ownmover@example.invalid');
INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId)
SELECT a.Id, x.PlaceKind, x.PlaceId FROM JobPortal.Account AS a
JOIN (VALUES (N'jp6-v-mover2@example.invalid', CAST(3 AS tinyint), @P1), (N'jp6-v-mover2@example.invalid', CAST(2 AS tinyint), @V1b),
             (N'jp6-v-ownmover@example.invalid', CAST(1 AS tinyint), @D1), (N'jp6-v-ownmover@example.invalid', CAST(3 AS tinyint), @P1)) AS x (Email, PlaceKind, PlaceId) ON x.Email = a.Email;
-- three source-1 accounts copied from live user rows that have no account yet (the e-mail of the user row: fn_AccountCurrent compares it); then the second
-- user row is locked and the third account's parish differs from its user row (rolled back)
DECLARE @User TABLE (n int PRIMARY KEY, UserId int, Email nvarchar(255), RoleId int, ParishId int, VicariateId int, DioceseId int);
INSERT INTO @User (n, UserId, Email, RoleId, ParishId, VicariateId, DioceseId)
SELECT TOP (3) ROW_NUMBER() OVER (ORDER BY u.Id), u.Id, u.Email, u.PrimaryRoleId, u.ParishId, p.VicariateId, p.DioceseId
FROM dbo.UserDetails AS u
JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.Email IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM JobPortal.Account AS a WHERE a.SourceKind = 1 AND a.SourceId = u.Id)
  AND NOT EXISTS (SELECT 1 FROM JobPortal.Account AS a WHERE a.Email = u.Email)
ORDER BY u.Id;
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, IsAdult, IsActive, LastSignInAt)
SELECT u.Email, 1, u.UserId, N'Vis', CONCAT(N'Source', u.n), u.RoleId, 1,
       CASE WHEN u.n = 3 THEN CASE WHEN u.ParishId = @P1 THEN @D2 ELSE @D1 END ELSE u.DioceseId END,
       CASE WHEN u.n = 3 THEN CASE WHEN u.ParishId = @P1 THEN @V2 ELSE @V1 END ELSE u.VicariateId END,
       CASE WHEN u.n = 3 THEN CASE WHEN u.ParishId = @P1 THEN @P2 ELSE @P1 END ELSE u.ParishId END, 1, 1, @Now
FROM @User AS u;
UPDATE dbo.UserDetails SET IsLocked = 1 WHERE Id = (SELECT UserId FROM @User WHERE n = 2);
DECLARE @Src1 int = (SELECT a.Id FROM JobPortal.Account AS a JOIN @User AS u ON u.n = 1 AND a.SourceKind = 1 AND a.SourceId = u.UserId),
        @Locked int = (SELECT a.Id FROM JobPortal.Account AS a JOIN @User AS u ON u.n = 2 AND a.SourceKind = 1 AND a.SourceId = u.UserId),
        @Moved int = (SELECT a.Id FROM JobPortal.Account AS a JOIN @User AS u ON u.n = 3 AND a.SourceKind = 1 AND a.SourceId = u.UserId);
INSERT INTO @Seeker SELECT Id FROM JobPortal.Account WHERE Email IN (N'jp6-v-minor@example.invalid', N'jp6-v-mover2@example.invalid', N'jp6-v-ownmover@example.invalid')
UNION SELECT Id FROM JobPortal.Account WHERE Id IN (@Src1, @Locked, @Moved);

INSERT INTO JobPortal.JobAlert (AccountId, Name, Frequency, WatermarkAt, NextRunAt, CreatedAt)
SELECT Id, N'JP6 V All', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now) FROM @Seeker;

-- 14 jobs: 7 audiences x OpenToMovers 0 / 1, all published 5 minutes ago and open
DECLARE @Place TABLE (k int PRIMARY KEY, PlaceKind tinyint, PlaceId int);
INSERT INTO @Place VALUES (0, 0, 0), (1, 1, @D1), (2, 2, @V1), (3, 3, @P1), (4, 1, @D2), (5, 3, @P2), (6, 2, @V1b);
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, OpenToMovers, CreatedBy)
SELECT 3, 995600, 3, 995600, N'Vis Org', CONCAT(N'JP6 V ', p.k, N' ', m.m), @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), m.m, @Poster
FROM @Place AS p CROSS JOIN (VALUES (0), (1)) AS m (m);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT j.Id, p.PlaceKind, p.PlaceId FROM JobPortal.Job AS j JOIN @Place AS p ON j.Title LIKE CONCAT(N'JP6 V ', p.k, N' %') WHERE j.CreatedBy = @Poster;
-- V5 five Everyone jobs that are not Open: a draft, a closed, a deleted, a scheduled and a past-closing one
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, IsDeleted, OpenToMovers, CreatedBy)
VALUES (3, 995600, 3, 995600, N'Vis Org', N'JP6 V X draft', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 1, NULL, 0, 1, @Poster),
       (3, 995600, 3, 995600, N'Vis Org', N'JP6 V X closed', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 3, DATEADD(MINUTE, -5, @Now), 0, 1, @Poster),
       (3, 995600, 3, 995600, N'Vis Org', N'JP6 V X deleted', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), 1, 1, @Poster),
       (3, 995600, 3, 995600, N'Vis Org', N'JP6 V X scheduled', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(HOUR, 1, @Now), 0, 1, @Poster),
       (3, 995600, 3, 995600, N'Vis Org', N'JP6 V X expired', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, -2, @Today), 2, DATEADD(MINUTE, -5, @Now), 0, 1, @Poster);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT j.Id, 0, 0 FROM JobPortal.Job AS j WHERE j.CreatedBy = @Poster AND j.Title LIKE N'JP6 V X %';

-- V6 (JP8): group-limited jobs; the current source-1 account a Pastor, the moved one a Staff (not current: no group), the locked one keeps its role
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, OpenToMovers, CreatedBy)
SELECT 3, 995600, 3, 995600, N'Vis Org', CONCAT(N'JP6 V G ', g.k), @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), g.m, @Poster
FROM (VALUES (1, 0), (2, 0), (3, 0), (4, 0), (5, 1)) AS g (k, m);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
SELECT j.Id, CASE WHEN j.Title = N'JP6 V G 5' THEN 1 ELSE 0 END, CASE WHEN j.Title = N'JP6 V G 5' THEN @D2 ELSE 0 END FROM JobPortal.Job AS j WHERE j.CreatedBy = @Poster AND j.Title LIKE N'JP6 V G %';
INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
SELECT j.Id, g.GroupKind, 0 FROM JobPortal.Job AS j
JOIN (VALUES (N'JP6 V G 1', 1), (N'JP6 V G 2', 2), (N'JP6 V G 3', 3), (N'JP6 V G 4', 1), (N'JP6 V G 4', 3), (N'JP6 V G 5', 3)) AS g (Title, GroupKind) ON g.Title = j.Title
WHERE j.CreatedBy = @Poster;
UPDATE dbo.UserDetails SET PrimaryRoleId = 6 WHERE Id = (SELECT UserId FROM @User WHERE n = 1);
UPDATE JobPortal.Account SET SourceRoleId = 6 WHERE Id = @Src1;

DECLARE @B TABLE (Result int, AlertsClaimed int, AlertsRun int, AlertsFailed int, JobsSent int, NoticesWritten int, NoticesRaised int, FailedAccountId int, FailedErrorNumber int);
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = 'JobPortalWorker', @Holder = 'V', @LeaseMinutes = 10, @BatchSize = 200, @JobsPerRunMax = 100;

DECLARE @Expected TABLE (AccountId int, JobId int, PRIMARY KEY (AccountId, JobId));
DECLARE @Actual TABLE (AccountId int, JobId int, PRIMARY KEY (AccountId, JobId));
INSERT INTO @Expected SELECT s.Id, v.JobId FROM @Seeker AS s CROSS APPLY JobPortal.fn_VisibleJob(s.Id) AS v JOIN JobPortal.Job AS j ON j.Id = v.JobId WHERE j.CreatedBy = @Poster;
INSERT INTO @Actual SELECT a.AccountId, x.JobId FROM JobPortal.JobAlertSent AS x JOIN JobPortal.JobAlert AS a ON a.Id = x.JobAlertId JOIN @Seeker AS s ON s.Id = a.AccountId;
DECLARE @Diff int = (SELECT COUNT(1) FROM (SELECT AccountId, JobId FROM @Expected EXCEPT SELECT AccountId, JobId FROM @Actual
                                           UNION ALL SELECT AccountId, JobId FROM @Actual EXCEPT SELECT AccountId, JobId FROM @Expected) AS d);
DECLARE @Mover int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-v-mover@example.invalid'), @Far int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-v-far@example.invalid'),
        @Gone int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-v-gone@example.invalid');
DECLARE @Got nvarchar(200) = CONCAT((SELECT COUNT(1) FROM @Actual WHERE AccountId = @Mover), N'|', (SELECT COUNT(1) FROM @Actual WHERE AccountId = @Far), N'|',
                                    (SELECT COUNT(1) FROM @Actual WHERE AccountId = @Gone), N'|', @Diff);

-- V1: the seeker of P1 who would work in D2: Everyone (2), own D1 / V1 / P1 (6), of D2 and P2 only the 2 jobs open to movers, not the other vicariate: 10
SET @Msg = CONCAT(CASE WHEN @Got LIKE N'10|%' THEN N'PASS' ELSE N'FAIL' END, N' V1 the mover: Everyone, the own places and the other diocese''s jobs open to movers (mover|far|gone|diff) ', @Got);
PRINT @Msg; IF @Got LIKE N'10|%' SET @Pass += 1 ELSE SET @Fail += 1;
-- V2: the seeker of P2: Everyone (2), D2 / P2 (4): 6; the account that is no longer current: 0
SET @Msg = CONCAT(CASE WHEN @Got LIKE N'10|6|0|%' THEN N'PASS' ELSE N'FAIL' END, N' V2 the seeker of the other diocese 6, the account no longer current 0: ', @Got);
PRINT @Msg; IF @Got LIKE N'10|6|0|%' SET @Pass += 1 ELSE SET @Fail += 1;
-- V3: the run sends exactly what fn_VisibleJob shows (no pair more, no pair less)
SET @Msg = CONCAT(CASE WHEN @Diff = 0 AND (SELECT COUNT(1) FROM @Expected) > 16 THEN N'PASS' ELSE N'FAIL' END, N' V3 the sent pairs equal the pairs of fn_VisibleJob: ',
                  (SELECT COUNT(1) FROM @Expected), N' expected, ', @Diff, N' different');
PRINT @Msg; IF @Diff = 0 AND (SELECT COUNT(1) FROM @Expected) > 16 SET @Pass += 1 ELSE SET @Fail += 1;
-- V4 per account, run and function agree, and every case is a real one: the minor, the parish / vicariate mover and the own-place mover get jobs; the
-- source-1 account that is current gets jobs; the locked and the moved one get none (fn_AccountCurrent)
DECLARE @Minor int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-v-minor@example.invalid'), @Mover2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-v-mover2@example.invalid'),
        @OwnMover int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp6-v-ownmover@example.invalid');
SET @Got = CONCAT((SELECT COUNT(1) FROM @Actual WHERE AccountId = @Minor), N'/', (SELECT COUNT(1) FROM @Expected WHERE AccountId = @Minor), N'|',
                  (SELECT COUNT(1) FROM @Actual WHERE AccountId = @Mover2), N'/', (SELECT COUNT(1) FROM @Expected WHERE AccountId = @Mover2), N'|',
                  (SELECT COUNT(1) FROM @Actual WHERE AccountId = @OwnMover), N'/', (SELECT COUNT(1) FROM @Expected WHERE AccountId = @OwnMover), N'|',
                  (SELECT COUNT(1) FROM @Actual WHERE AccountId = @Src1), N'/', (SELECT COUNT(1) FROM @Expected WHERE AccountId = @Src1), N'|',
                  (SELECT COUNT(1) FROM @Actual WHERE AccountId = @Locked), N'/', (SELECT COUNT(1) FROM @Expected WHERE AccountId = @Locked), N'|',
                  (SELECT COUNT(1) FROM @Actual WHERE AccountId = @Moved), N'/', (SELECT COUNT(1) FROM @Expected WHERE AccountId = @Moved), N'|',
                  CASE WHEN @Src1 IS NULL OR @Locked IS NULL OR @Moved IS NULL THEN N'source-1 rows missing' ELSE N'source-1 rows found' END);
DECLARE @V4 bit = CASE WHEN @Diff = 0
                        AND (SELECT COUNT(1) FROM @Actual WHERE AccountId = @Minor) > 0 AND (SELECT COUNT(1) FROM @Actual WHERE AccountId = @Mover2) > 6
                        AND (SELECT COUNT(1) FROM @Actual WHERE AccountId = @OwnMover) > 0 AND (SELECT COUNT(1) FROM @Actual WHERE AccountId = @Src1) > 0
                        AND (SELECT COUNT(1) FROM @Actual WHERE AccountId IN (@Locked, @Moved)) = 0 AND (SELECT COUNT(1) FROM @Expected WHERE AccountId IN (@Locked, @Moved)) = 0
                        AND @Got LIKE N'%source-1 rows found' THEN 1 ELSE 0 END;
SET @Msg = CONCAT(CASE WHEN @V4 = 1 THEN N'PASS' ELSE N'FAIL' END,
                  N' V4 sent/fn_VisibleJob per account (minor|parish+vicariate mover|own-place mover|source 1 current|locked|parish changed): ', @Got);
PRINT @Msg; IF @V4 = 1 SET @Pass += 1 ELSE SET @Fail += 1;
-- V5 no job that is not Open is sent to anyone
SET @Got = CONVERT(nvarchar(20), (SELECT COUNT(1) FROM @Actual AS a JOIN JobPortal.Job AS j ON j.Id = a.JobId WHERE j.Title LIKE N'JP6 V X %'));
SET @Msg = CONCAT(CASE WHEN @Got = N'0' THEN N'PASS' ELSE N'FAIL' END, N' V5 the draft, closed, deleted, scheduled and past-closing jobs are sent to nobody: ', @Got);
PRINT @Msg; IF @Got = N'0' SET @Pass += 1 ELSE SET @Fail += 1;

-- V6 (JP8): the group-limited jobs are in the run, the Pastor gets the Clergy jobs and nobody else gets a group-limited job (V3 holds with them)
SET @Got = CONCAT((SELECT COUNT(1) FROM @Actual AS a JOIN JobPortal.Job AS j ON j.Id = a.JobId WHERE j.Title LIKE N'JP6 V G %' AND a.AccountId = @Src1), N'|',
                  (SELECT COUNT(1) FROM @Actual AS a JOIN JobPortal.Job AS j ON j.Id = a.JobId WHERE j.Title LIKE N'JP6 V G %' AND a.AccountId <> @Src1), N'|',
                  (SELECT COUNT(1) FROM @Expected AS a JOIN JobPortal.Job AS j ON j.Id = a.JobId WHERE j.Title LIKE N'JP6 V G %'), N'|', @Diff);
SET @Msg = CONCAT(CASE WHEN @Got = N'2|0|2|0' THEN N'PASS' ELSE N'FAIL' END, N' V6 group-limited jobs (Pastor sent|others sent|fn_VisibleJob pairs|diff): ', @Got);
PRINT @Msg; IF @Got = N'2|0|2|0' SET @Pass += 1 ELSE SET @Fail += 1;

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
