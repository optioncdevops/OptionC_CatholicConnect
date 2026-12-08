-- Database test of scripts 770, 772 and 773 (Job Portal phase JP8 groups): the visibility rule with groups. Cases of .claude/phases/JobPortal/phase-8-groups/TEST.md:
--   G-M  fn_AccountGroup: each source and live condition of D8-2 (role kinds of a current source-1 account only; ministry Status 1 and dates; congregation
--        through the user and through its dbo.ReligiousPerson, MemberStatus 6 Left not, a withdrawn presence not; source 2 and 3 in no group; a source-3
--        organization role id equal to a dbo.Role id never a member; an account no longer current in no group).
--   V8   the visibility matrix with groups: 13 jobs x 13 seekers, the visible pairs equal the hand-written list (28 pairs).
--        Source 2 (a parishioner without sign-in) is not in the matrix: the development database holds no live Parish.Member without a user row
--        (checked 2026-12-07: 0 rows), and a member row cannot be built here without a family; fn_AccountGroup reads only SourceKind = 1 accounts
--        (its Me CTE), so a source-2 account is in no group by construction (G-M checks the source-3 account with a role id that is a dbo.Role id).
--   V8b  every job WITHOUT groups (all of the database, not only this test's) is seen exactly as the 734 rule (written out here) shows it, by every seeker.
--   V9a  a saved group-limited job (usp_SavedJob_Manage): a non-member cannot save it (-1); a saved row stays when the member leaves the group, is hidden from
--        Saved Jobs, and comes back when the person joins again (JP-D15).
--   V10  the alert run's copy of the rule (usp_AlertRun_Manage 3, 773) sends exactly the pairs fn_VisibleJob shows, with group-limited jobs and accounts in,
--        out of and between groups (the 736 check extended).
-- Fictional rows only (e-mails at example.invalid, users, a religious person, ministries and congregations named "JP8 ..."), created inside one transaction
-- that is rolled back. Run: sqlcmd -C -I -b -i db-test-772-visible-groups.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Msg nvarchar(4000), @Got nvarchar(4000), @Ok bit;
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @MgmtRole int = (SELECT TOP (1) Id FROM dbo.ManagementRole ORDER BY Id), @Designation int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id),
        @Country int = (SELECT TOP (1) Id FROM dbo.Country ORDER BY Id);
DECLARE @P1 int, @V1 int, @D1 int, @P2 int, @D2 int, @V2 int;
SELECT TOP (1) @P1 = p.Id, @V1 = p.VicariateId, @D1 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL AND p.MainParishId IS NULL ORDER BY p.Id;
SELECT TOP (1) @P2 = p.Id, @V2 = p.VicariateId, @D2 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.DioceseId <> @D1 ORDER BY p.Id;

UPDATE JobPortal.JobLease SET Holder = NULL, LeaseUntil = '2000-01-01', AcquiredAt = NULL WHERE Name = 'JobPortalWorker';
UPDATE JobPortal.JobAlert SET NextRunAt = DATEADD(YEAR, 1, @Now) WHERE NextRunAt <= DATEADD(DAY, 30, @Now);        -- other alerts stay out (rolled back)

-- the people: sign-in users of P1 with their roles (Code = the name used in the expected list)
DECLARE @Person TABLE (Code varchar(20) PRIMARY KEY, RoleId int, IsAdult bit, UserId int NULL, AccountId int NULL);
INSERT INTO @Person (Code, RoleId, IsAdult) VALUES
    ('Pastor', 6, 1), ('Bishop', 4, 1), ('Sem', 35, 1), ('RelW', 9, 1), ('RelM', 8, 1), ('Staff', 7, 1), ('MPast', 35, 1), ('MInactive', 35, 1),
    ('CWithdrawn', 35, 1), ('Changed', 6, 1), ('Admin', 1, 1), ('MinorStaff', 7, 0);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId)
SELECT @D1, @P1, CONCAT('jp8-v-', LOWER(p.Code), '@example.invalid'), 0x00, N'JP8', p.Code, p.RoleId FROM @Person AS p;
UPDATE p SET UserId = u.Id FROM @Person AS p JOIN dbo.UserDetails AS u ON u.Email = CONCAT('jp8-v-', LOWER(p.Code), '@example.invalid');
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT('jp8-v-', LOWER(p.Code), '@example.invalid'), 1, p.UserId, N'JP8', p.Code, p.RoleId, 1, @D1, @V1, @P1, p.IsAdult, 1, @Now FROM @Person AS p;
UPDATE p SET AccountId = a.Id FROM @Person AS p JOIN JobPortal.Account AS a ON a.SourceKind = 1 AND a.SourceId = p.UserId;
-- a parishioner without sign-in (source 2, a live member of another diocese without an account) and an organization user (source 3) with role id 6
DECLARE @MemberId int, @MemberEmail nvarchar(255), @MemberParish int;
SELECT TOP (1) @MemberId = m.Id, @MemberEmail = m.Email, @MemberParish = m.ParishId
FROM Parish.Member AS m JOIN dbo.Parish AS p ON p.Id = m.ParishId AND p.IsDeleted = 0 AND p.DioceseId NOT IN (@D1, @D2)
WHERE m.UserId IS NULL AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND m.Email IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM JobPortal.Account AS a WHERE a.Email = m.Email)
ORDER BY m.Id;
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, IsAdult, IsActive, LastSignInAt)
SELECT @MemberEmail, 2, @MemberId, N'JP8', N'Src2', NULL, 1, p.DioceseId, p.VicariateId, p.Id, 1, 1, @Now FROM dbo.Parish AS p WHERE p.Id = @MemberParish;
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp8-v-src3@example.invalid', 3, 998801, N'JP8', N'Src3', 6, 1, 998800, N'JP8 Org', 1, 1, @Now),
       (N'jp8-v-poster@example.invalid', 3, 998800, N'JP8', N'Poster', 3, 4, 998800, N'JP8 Org', 1, 1, @Now);
INSERT INTO @Person (Code, RoleId, IsAdult, AccountId) SELECT 'Src2', 0, 1, Id FROM JobPortal.Account WHERE SourceKind = 2 AND SourceId = @MemberId;
INSERT INTO @Person (Code, RoleId, IsAdult, AccountId) SELECT 'Src3', 6, 1, Id FROM JobPortal.Account WHERE Email = N'jp8-v-src3@example.invalid';
DECLARE @Poster int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-v-poster@example.invalid');
-- movers: Pastor and Staff would work in D2
INSERT INTO JobPortal.Preference (AccountId) SELECT AccountId FROM @Person WHERE Code IN ('Pastor', 'Staff');
INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId) SELECT AccountId, 1, @D2 FROM @Person WHERE Code IN ('Pastor', 'Staff');
-- the role of "Changed" changes after the sign-in (fn_AccountCurrent: not current)
UPDATE dbo.UserDetails SET PrimaryRoleId = 7 WHERE Id = (SELECT UserId FROM @Person WHERE Code = 'Changed');

-- ministry bodies of D1: M1 live (Staff Status 1; MPast Status 3 exit with DateTo yesterday; MInactive Status 2), M2 deleted (Staff a member)
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive, IsDeleted) VALUES (@D1, 2, N'JP8 Council M1', '2020-01-01', 1, 0), (@D1, 1, N'JP8 Association M2', '2020-01-01', 1, 1);
DECLARE @M1 int = (SELECT Id FROM Diocese.Ministry WHERE DioceseId = @D1 AND Name = N'JP8 Council M1'), @M2 int = (SELECT Id FROM Diocese.Ministry WHERE DioceseId = @D1 AND Name = N'JP8 Association M2');
INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, DateTo, Status, IsDeleted)
SELECT @M1, UserId, @MgmtRole, '2024-01-01', NULL, 1, 0 FROM @Person WHERE Code = 'Staff'
UNION ALL SELECT @M1, UserId, @MgmtRole, '2024-01-01', DATEADD(DAY, -1, @Today), 3, 0 FROM @Person WHERE Code = 'MPast'
UNION ALL SELECT @M1, UserId, @MgmtRole, '2024-01-01', NULL, 2, 0 FROM @Person WHERE Code = 'MInactive'
UNION ALL SELECT @M2, UserId, @MgmtRole, '2024-01-01', NULL, 1, 0 FROM @Person WHERE Code = 'Staff';
-- congregations: C1 live with a presence in D1 (active) and in D2 (withdrawn, Status 2); C3 inactive with a presence in D1
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, IsDeleted)
VALUES (1, N'JP8 Sisters C1', N'JPC1', 1, 1, 1, 0), (1, N'JP8 Brothers C3', N'JPC3', 1, 1, 0, 0);
DECLARE @C1 int = (SELECT Id FROM dbo.Congregation WHERE Name = N'JP8 Sisters C1' AND IsDeleted = 0), @C3 int = (SELECT Id FROM dbo.Congregation WHERE Name = N'JP8 Brothers C3' AND IsDeleted = 0);
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, WithdrawnOn, IsDeleted) VALUES (@D1, @C1, 1, NULL, 0), (@D2, @C1, 2, DATEADD(DAY, -1, @Today), 0), (@D1, @C3, 1, NULL, 0);
DECLARE @PR1 int = (SELECT Id FROM dbo.CongregationPresence WHERE CongregationId = @C1 AND DioceseId = @D1), @PR2 int = (SELECT Id FROM dbo.CongregationPresence WHERE CongregationId = @C1 AND DioceseId = @D2),
        @PR3 int = (SELECT Id FROM dbo.CongregationPresence WHERE CongregationId = @C3);
-- RelW is a member of C1 through her religious person; Sem of the inactive C3; RelM's membership is Left (6); CWithdrawn through the user, in the withdrawn presence
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId, UserId)
SELECT 9, @D1, N'JP8', N'RelW', '1980-01-01', @Designation, N'0000000000', N'jp8-v-relw-rp@example.invalid', N'Street 1', N'Town', N'00000', @Country, UserId FROM @Person WHERE Code = 'RelW';
DECLARE @RpW int = (SELECT Id FROM dbo.ReligiousPerson WHERE Email = N'jp8-v-relw-rp@example.invalid');
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, UserId, MemberStatus, IsDeleted) VALUES (@PR1, @RpW, NULL, 1, 0);
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, UserId, MemberStatus, IsDeleted)
SELECT @PR1, NULL, UserId, 6, 0 FROM @Person WHERE Code = 'RelM'
UNION ALL SELECT @PR2, NULL, UserId, 1, 0 FROM @Person WHERE Code = 'CWithdrawn'
UNION ALL SELECT @PR3, NULL, UserId, 1, 0 FROM @Person WHERE Code = 'Sem';        -- the inactive congregation C3 (one live membership per person: UX_CongregationMember_PersonKey)

-- G-M: fn_AccountGroup per person (kind:id, sorted)
DECLARE @Member TABLE (Code varchar(20), GroupKind tinyint, GroupId int);
INSERT INTO @Member SELECT p.Code, g.GroupKind, g.GroupId FROM @Person AS p CROSS APPLY JobPortal.fn_AccountGroup(p.AccountId) AS g;
SET @Got = (SELECT STRING_AGG(CONCAT(p.Code, '=', ISNULL(x.G, '-')), ' ') WITHIN GROUP (ORDER BY p.Code)
            FROM @Person AS p
            OUTER APPLY (SELECT STRING_AGG(CONCAT(m.GroupKind, ':', CASE WHEN m.GroupId = 0 THEN '0' WHEN m.GroupId = @M1 THEN 'M1' WHEN m.GroupId = @M2 THEN 'M2'
                                                                       WHEN m.GroupId = @C1 THEN 'C1' WHEN m.GroupId = @C3 THEN 'C3' ELSE 'other' END), ',')
                                WITHIN GROUP (ORDER BY m.GroupKind, m.GroupId) AS G
                         FROM @Member AS m WHERE m.Code = p.Code) AS x);
DECLARE @ExpectedM nvarchar(4000) = N'Admin=- Bishop=1:0 Changed=- CWithdrawn=- MInactive=- MinorStaff=3:0 MPast=- Pastor=1:0 RelM=2:0 RelW=2:0,5:C1 Sem=- Src3=- Staff=3:0,4:M1';
SET @Ok = CASE WHEN @Got = @ExpectedM THEN 1 ELSE 0 END;
SET @Msg = CONCAT(CASE WHEN @Ok = 1 THEN N'PASS' ELSE N'FAIL' END, N' G-M fn_AccountGroup per person: ', @Got, CASE WHEN @Ok = 0 THEN CONCAT(N' expected ', @ExpectedM) END);
PRINT @Msg; IF @Ok = 1 SET @Pass += 1 ELSE SET @Fail += 1;

-- the jobs (all Open, published 5 minutes ago, by the organization poster); Code, audience place, OpenToMovers, groups
DECLARE @JobDef TABLE (Code varchar(20) PRIMARY KEY, PlaceKind tinyint, PlaceId int, Movers bit, JobId int NULL);
INSERT INTO @JobDef (Code, PlaceKind, PlaceId, Movers) VALUES
    ('J0', 0, 0, 0), ('J1', 1, @D1, 0), ('J2', 0, 0, 0), ('J3', 0, 0, 0), ('J4', 0, 0, 0), ('J5', 0, 0, 0), ('J6', 0, 0, 0), ('J7', 0, 0, 0),
    ('J8', 3, @P2, 0), ('J9', 1, @D2, 1), ('J11', 0, 0, 0), ('J12', 0, 0, 0), ('J13', 1, @D2, 1);
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, OpenToMovers, CreatedBy)
SELECT 3, 998800, 3, 998800, N'JP8 Org', CONCAT(N'JP8 V ', d.Code), @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -5, @Now), d.Movers, @Poster
FROM @JobDef AS d;
UPDATE d SET JobId = j.Id FROM @JobDef AS d JOIN JobPortal.Job AS j ON j.Title = CONCAT(N'JP8 V ', d.Code) AND j.CreatedBy = @Poster;
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT JobId, PlaceKind, PlaceId FROM @JobDef;
-- J1 D1 + Clergy; J2 Religious (the kind made inactive below: it still narrows); J3 Staff; J4 M1; J5 C1; J6 Clergy + C1; J7 Clergy; J8 P2 + Staff;
-- J9 D2 open to movers + M1; J11 M2 (deleted); J12 C3 (inactive); J13 D2 open to movers, no group (control of the movers)
INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
SELECT d.JobId, g.GroupKind, g.GroupId FROM @JobDef AS d
JOIN (VALUES ('J1', 1, 0), ('J2', 2, 0), ('J3', 3, 0), ('J4', 4, @M1), ('J5', 5, @C1), ('J6', 1, 0), ('J6', 5, @C1), ('J7', 1, 0), ('J8', 3, 0), ('J9', 4, @M1),
             ('J11', 4, @M2), ('J12', 5, @C3)) AS g (Code, GroupKind, GroupId) ON g.Code = d.Code;
UPDATE JobPortal.AudienceGroupKind SET IsActive = 0 WHERE Id = 2;        -- G-S / V8: an inactive kind still narrows (rolled back)

-- V8: the visible pairs of this test's jobs equal the hand-written list
DECLARE @Expected TABLE (Code varchar(20), Job varchar(20), PRIMARY KEY (Code, Job));
INSERT INTO @Expected (Code, Job)
SELECT p.Code, 'J0' FROM @Person AS p WHERE p.Code <> 'Changed'        -- no group: everyone current
UNION ALL SELECT x.Code, x.Job FROM (VALUES ('Pastor', 'J1'), ('Bishop', 'J1'), ('RelW', 'J2'), ('RelM', 'J2'), ('Staff', 'J3'), ('MinorStaff', 'J3'), ('Staff', 'J4'),
                                            ('RelW', 'J5'), ('Pastor', 'J6'), ('Bishop', 'J6'), ('RelW', 'J6'), ('Pastor', 'J7'), ('Bishop', 'J7'), ('Staff', 'J9'),
                                            ('Pastor', 'J13'), ('Staff', 'J13')) AS x (Code, Job);
DECLARE @Actual TABLE (Code varchar(20), Job varchar(20), PRIMARY KEY (Code, Job));
INSERT INTO @Actual (Code, Job) SELECT p.Code, d.Code FROM @Person AS p CROSS APPLY JobPortal.fn_VisibleJob(p.AccountId) AS v JOIN @JobDef AS d ON d.JobId = v.JobId;
SET @Got = CONCAT((SELECT STRING_AGG(CONCAT('missing ', Code, '/', Job), '; ') FROM (SELECT Code, Job FROM @Expected EXCEPT SELECT Code, Job FROM @Actual) AS m),
                  (SELECT STRING_AGG(CONCAT('extra ', Code, '/', Job), '; ') FROM (SELECT Code, Job FROM @Actual EXCEPT SELECT Code, Job FROM @Expected) AS e));
SET @Ok = CASE WHEN @Got = N'' AND (SELECT COUNT(1) FROM @Expected) = 28 THEN 1 ELSE 0 END;
SET @Msg = CONCAT(CASE WHEN @Ok = 1 THEN N'PASS' ELSE N'FAIL' END, N' V8 visibility matrix with groups: 13 jobs x 13 seekers, exactly the expected ', (SELECT COUNT(1) FROM @Expected),
                  N' pairs (', (SELECT COUNT(1) FROM @Actual), N' visible) ', @Got);
PRINT @Msg; IF @Ok = 1 SET @Pass += 1 ELSE SET @Fail += 1;

-- V8b: every job without groups (the whole database) is seen as the 734 rule shows it, by every seeker of this test and by 200 other current accounts
DECLARE @Seer TABLE (AccountId int PRIMARY KEY);
INSERT INTO @Seer SELECT AccountId FROM @Person;
INSERT INTO @Seer SELECT TOP (200) a.AccountId FROM JobPortal.fn_AccountCurrent() AS a WHERE NOT EXISTS (SELECT 1 FROM @Person AS p WHERE p.AccountId = a.AccountId) ORDER BY a.AccountId;
DECLARE @Old TABLE (AccountId int, JobId int, PRIMARY KEY (AccountId, JobId));
DECLARE @New TABLE (AccountId int, JobId int, PRIMARY KEY (AccountId, JobId));
INSERT INTO @Old (AccountId, JobId)        -- the 734 body, written out
SELECT s.AccountId, j.Id
FROM @Seer AS s
JOIN JobPortal.Job AS j ON j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= CAST(SYSUTCDATETIME() AS datetime2(3)) AND j.ClosingDate >= CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date)
WHERE j.Id IN (SELECT au.JobId FROM JobPortal.fn_AccountCurrent() AS a
               CROSS APPLY (VALUES (CAST(0 AS tinyint), 0), (CAST(1 AS tinyint), a.DioceseId), (CAST(2 AS tinyint), a.VicariateId), (CAST(3 AS tinyint), a.ParishId)) AS p (PlaceKind, PlaceId)
               JOIN JobPortal.JobAudience AS au ON au.PlaceKind = p.PlaceKind AND au.PlaceId = p.PlaceId
               WHERE a.AccountId = s.AccountId
               UNION ALL
               SELECT au.JobId FROM JobPortal.fn_AccountCurrent() AS a
               JOIN JobPortal.PreferencePlace AS pp ON pp.AccountId = a.AccountId
               CROSS APPLY JobPortal.fn_PlaceOverlap(pp.PlaceKind, pp.PlaceId) AS o
               JOIN JobPortal.JobAudience AS au ON au.PlaceKind = o.PlaceKind AND au.PlaceId = o.PlaceId
               JOIN JobPortal.Job AS m ON m.Id = au.JobId AND m.OpenToMovers = 1
               WHERE a.AccountId = s.AccountId)
  AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = j.Id);
INSERT INTO @New (AccountId, JobId)
SELECT s.AccountId, v.JobId FROM @Seer AS s CROSS APPLY JobPortal.fn_VisibleJob(s.AccountId) AS v
WHERE NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = v.JobId);
DECLARE @Diff int = (SELECT COUNT(1) FROM (SELECT AccountId, JobId FROM @Old EXCEPT SELECT AccountId, JobId FROM @New
                                           UNION ALL SELECT AccountId, JobId FROM @New EXCEPT SELECT AccountId, JobId FROM @Old) AS d);
SET @Ok = CASE WHEN @Diff = 0 AND (SELECT COUNT(1) FROM @Old) > 0 THEN 1 ELSE 0 END;
SET @Msg = CONCAT(CASE WHEN @Ok = 1 THEN N'PASS' ELSE N'FAIL' END, N' V8b jobs without groups: fn_VisibleJob equals the 734 rule for ', (SELECT COUNT(1) FROM @Seer), N' accounts, ',
                  (SELECT COUNT(1) FROM @Old), N' pairs, ', @Diff, N' different');
PRINT @Msg; IF @Ok = 1 SET @Pass += 1 ELSE SET @Fail += 1;

-- V9a: Saved Jobs and a group-limited job (J4, M1 only)
DECLARE @J4 int = (SELECT JobId FROM @JobDef WHERE Code = 'J4'), @StaffAcc int = (SELECT AccountId FROM @Person WHERE Code = 'Staff'), @SemAcc int = (SELECT AccountId FROM @Person WHERE Code = 'Sem');
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @SemAcc, @Id = @J4;
INSERT INTO @R (Result) EXEC JobPortal.usp_SavedJob_Manage @ActionId = 1, @AccountId = @StaffAcc, @Id = @J4;
DECLARE @VisibleSaved TABLE (Step int, n int);
INSERT INTO @VisibleSaved SELECT 1, COUNT(1) FROM JobPortal.SavedJob AS s JOIN JobPortal.fn_VisibleJob(@StaffAcc) AS v ON v.JobId = s.JobId WHERE s.AccountId = @StaffAcc AND s.JobId = @J4;
UPDATE Diocese.MinistryMember SET Status = 2 WHERE MinistryId = @M1 AND UserId = (SELECT UserId FROM @Person WHERE Code = 'Staff');        -- leaves M1
INSERT INTO @VisibleSaved SELECT 2, COUNT(1) FROM JobPortal.SavedJob AS s JOIN JobPortal.fn_VisibleJob(@StaffAcc) AS v ON v.JobId = s.JobId WHERE s.AccountId = @StaffAcc AND s.JobId = @J4;
INSERT INTO @VisibleSaved SELECT 3, COUNT(1) FROM JobPortal.SavedJob AS s WHERE s.AccountId = @StaffAcc AND s.JobId = @J4;
UPDATE Diocese.MinistryMember SET Status = 1 WHERE MinistryId = @M1 AND UserId = (SELECT UserId FROM @Person WHERE Code = 'Staff');        -- joins again
INSERT INTO @VisibleSaved SELECT 4, COUNT(1) FROM JobPortal.SavedJob AS s JOIN JobPortal.fn_VisibleJob(@StaffAcc) AS v ON v.JobId = s.JobId WHERE s.AccountId = @StaffAcc AND s.JobId = @J4;
SET @Got = CONCAT((SELECT STRING_AGG(Result, ',') WITHIN GROUP (ORDER BY Seq) FROM @R), ' | ', (SELECT STRING_AGG(n, ',') WITHIN GROUP (ORDER BY Step) FROM @VisibleSaved));
SET @Ok = CASE WHEN @Got = N'-1,1 | 1,0,1,1' THEN 1 ELSE 0 END;
SET @Msg = CONCAT(CASE WHEN @Ok = 1 THEN N'PASS' ELSE N'FAIL' END, N' V9a save: non-member -1, member 1 | listed, hidden after leaving, row kept, back after joining: ', @Got);
PRINT @Msg; IF @Ok = 1 SET @Pass += 1 ELSE SET @Fail += 1;

-- V10: the alert run's copy equals fn_VisibleJob (every seeker has one alert with no filter); groups of the batch: accounts in, out of and between groups
INSERT INTO JobPortal.JobAlert (AccountId, Name, Frequency, WatermarkAt, NextRunAt, CreatedAt)
SELECT AccountId, N'JP8 V All', 1, DATEADD(MINUTE, -10, @Now), DATEADD(MINUTE, -1, @Now), DATEADD(DAY, -1, @Now) FROM @Person;
DECLARE @B TABLE (Result int, AlertsClaimed int, AlertsRun int, AlertsFailed int, JobsSent int, NoticesWritten int, NoticesRaised int, FailedAccountId int, FailedErrorNumber int);
INSERT INTO @B EXEC JobPortal.usp_AlertRun_Manage @ActionId = 3, @Name = 'JobPortalWorker', @Holder = 'V8', @LeaseMinutes = 10, @BatchSize = 200, @JobsPerRunMax = 100;
DECLARE @ExpectedRun TABLE (AccountId int, JobId int, PRIMARY KEY (AccountId, JobId));
DECLARE @ActualRun TABLE (AccountId int, JobId int, PRIMARY KEY (AccountId, JobId));
INSERT INTO @ExpectedRun SELECT p.AccountId, v.JobId FROM @Person AS p CROSS APPLY JobPortal.fn_VisibleJob(p.AccountId) AS v JOIN @JobDef AS d ON d.JobId = v.JobId;
INSERT INTO @ActualRun SELECT a.AccountId, x.JobId FROM JobPortal.JobAlertSent AS x JOIN JobPortal.JobAlert AS a ON a.Id = x.JobAlertId JOIN @Person AS p ON p.AccountId = a.AccountId;
SET @Diff = (SELECT COUNT(1) FROM (SELECT AccountId, JobId FROM @ExpectedRun EXCEPT SELECT AccountId, JobId FROM @ActualRun
                                   UNION ALL SELECT AccountId, JobId FROM @ActualRun EXCEPT SELECT AccountId, JobId FROM @ExpectedRun) AS d);
SET @Got = CONCAT((SELECT COUNT(1) FROM @ExpectedRun), N' expected, ', (SELECT COUNT(1) FROM @ActualRun), N' sent, ', @Diff, N' different, group-limited pairs sent ',
                  (SELECT COUNT(1) FROM @ActualRun AS a WHERE EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = a.JobId)),
                  N', batch result ', (SELECT TOP (1) Result FROM @B), N' failed ', (SELECT TOP (1) AlertsFailed FROM @B));
SET @Ok = CASE WHEN @Diff = 0 AND (SELECT COUNT(1) FROM @ExpectedRun) = 28 AND (SELECT TOP (1) AlertsFailed FROM @B) = 0 THEN 1 ELSE 0 END;
SET @Msg = CONCAT(CASE WHEN @Ok = 1 THEN N'PASS' ELSE N'FAIL' END, N' V10 the alert run sends exactly the pairs of fn_VisibleJob with groups: ', @Got);
PRINT @Msg; IF @Ok = 1 SET @Pass += 1 ELSE SET @Fail += 1;

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
