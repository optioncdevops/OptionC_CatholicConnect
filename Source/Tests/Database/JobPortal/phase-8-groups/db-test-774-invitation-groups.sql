-- Database test of script 774 (Job Portal phase JP8 groups, D8-11: no membership inference through invitations) and of the unchanged talent reach (V11).
-- Cases of .claude/phases/JobPortal/phase-8-groups/TEST.md:
--   G-I2  usp_Invitation_Manage 1: a group-limited job answers -15 (TalentStatus.GroupLimitedJob; the design's -14 was already TooManyUnitProfiles) for a
--         member and a non-member alike, after -4 (a job of another unit) and before -5 (cannot see); a job without groups is unchanged (invite id, -5).
--   G-I3  a Pending invitation to a job that later gets groups keeps its row and status; the person's view follows fn_VisibleJob (out of the group: hidden).
--   V11   talent reach unchanged: fn_TalentReach and fn_TalentPoolReach of the poster list the same people before and after every job of the unit gets groups.
-- G-I1 (the invite form's Reason 4 for every person) answers several result sets, which INSERT ... EXEC cannot read: e2e-phase8.ps1 E8-05 checks it.
-- Fictional rows only (e-mails at example.invalid, organization ids 998951 to 998953, jobs titled "JP8 I ..."), inside one transaction that is rolled back.
-- Run: sqlcmd -C -I -b -i db-test-774-invitation-groups.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(1000), @Got nvarchar(4000), @Ok bit;
DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @P1 int, @V1 int, @D1 int;
SELECT TOP (1) @P1 = p.Id, @V1 = p.VicariateId, @D1 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NOT NULL ORDER BY p.Id;

-- people: a Pastor (Clergy) and a Seminarian (no group) with sign-in rows in P1, open to work; two organization posters
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId)
VALUES (@D1, @P1, N'jp8-i-pastor@example.invalid', 0x00, N'JP8', N'Pastor', 6), (@D1, @P1, N'jp8-i-sem@example.invalid', 0x00, N'JP8', N'Sem', 35);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, IsAdult, IsActive, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, u.PrimaryRoleId, 1, @D1, @V1, @P1, 1, 1, @Now FROM dbo.UserDetails AS u WHERE u.Email LIKE N'jp8-i-%@example.invalid';
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp8-i-op@example.invalid', 3, 998951, N'JP8', N'Org', 2, 4, 998951, N'JP8 I Org', 1, 1, @Now),
       (N'jp8-i-oq@example.invalid', 3, 998953, N'JP8', N'Other', 2, 4, 998953, N'JP8 I Other', 1, 1, @Now);
DECLARE @SP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-i-pastor@example.invalid'), @SS int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-i-sem@example.invalid'),
        @OP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-i-op@example.invalid'), @OQ int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-i-oq@example.invalid');
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) VALUES (@SP, 1, @Now), (@SS, 1, @Now);

-- jobs: JG Everyone + Clergy, JN and JN2 Everyone (no group), JX Everyone + Clergy of the other unit
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
SELECT 3, v.Owner, 3, v.Owner, N'JP8 I Org', v.Title, @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, 2, 2, 1,
       CASE WHEN v.Owner = 998951 THEN @OP ELSE @OQ END
FROM (VALUES (998951, N'JP8 I JG'), (998951, N'JP8 I JN'), (998951, N'JP8 I JN2'), (998953, N'JP8 I JX')) AS v (Owner, Title);
DECLARE @JG int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 I JG'), @JN int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 I JN'),
        @JN2 int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 I JN2'), @JX int = (SELECT Id FROM JobPortal.Job WHERE Title = N'JP8 I JX');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT Id, 0, 0 FROM JobPortal.Job WHERE Title LIKE N'JP8 I J%';
INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId) VALUES (@JG, 1, 0), (@JX, 1, 0);

-- V11 (before): the reach of the poster
DECLARE @ReachBefore TABLE (AccountId int PRIMARY KEY, Reach tinyint);
DECLARE @PoolBefore TABLE (AccountId int PRIMARY KEY);
INSERT INTO @ReachBefore SELECT r.AccountId, r.Reach FROM JobPortal.fn_TalentReach(@OP, NULL, NULL) AS r;
INSERT INTO @PoolBefore SELECT DISTINCT r.AccountId FROM JobPortal.fn_TalentPoolReach(@OP, NULL, NULL) AS r;

-- G-I2 the invite: JG for the Pastor (a member: sees it) and the Seminarian (not a member) both -15; JX (another unit's, limited) -4 first; JN (no group)
-- for the Seminarian: an invitation
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @SP, @JobId = @JG;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @SS, @JobId = @JG;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @SS, @JobId = @JX;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @SS, @JobId = @JN;
SET @Got = CONCAT((SELECT STRING_AGG(CASE WHEN Result > 0 THEN N'id' ELSE CONVERT(nvarchar(10), Result) END, N',') WITHIN GROUP (ORDER BY Seq) FROM @R), N' | ',
                  (SELECT COUNT(1) FROM JobPortal.Invitation WHERE UnitId = 998951 AND JobId = @JG), N' ',
                  (SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@SP) WHERE JobId = @JG), (SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@SS) WHERE JobId = @JG));
SET @Case = N'G-I2 invite to a group-limited job: member -15, non-member -15 (the same answer); another unit''s -4 first; a job without groups: an invitation (member sees JG 1, non-member 0)';
SET @Ok = CASE WHEN @Got = N'-15,-15,-4,id | 0 10' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END
DELETE FROM @R;

-- G-I2b a job without groups is unchanged: JN2 moved to another diocese answers -5 to a person who cannot see it by its place
UPDATE JobPortal.JobAudience SET PlaceKind = 1, PlaceId = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 AND Id <> @D1 ORDER BY Id) WHERE JobId = @JN2;
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @SP, @JobId = @JN2;
INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId) VALUES (@JN2, 1, 0);        -- now limited too: -15 before -5
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @SP, @JobId = @JN2;
SET @Got = (SELECT STRING_AGG(Result, N',') WITHIN GROUP (ORDER BY Seq) FROM @R);
SET @Case = N'G-I2b the order: a job the person cannot see by its place -5; the same job limited to groups -15 (before -5)';
IF @Got = N'-5,-15' BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END
DELETE FROM @R;

-- G-I3 the Seminarian's Pending invitation to JN; JN then gets the Clergy group: the row and status stay, the job is hidden from the Seminarian, a second
-- invite of the Pastor to JN is now -15
INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId) VALUES (@JN, 1, 0);
INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @OP, @SeekerId = @SP, @JobId = @JN;
SET @Got = CONCAT((SELECT STRING_AGG(CONCAT(Status, N':', CASE WHEN WithdrawnAt IS NULL THEN N'live' ELSE N'withdrawn' END), N',') FROM JobPortal.Invitation WHERE JobId = @JN AND SeekerAccountId = @SS), N' | ',
                  (SELECT COUNT(1) FROM JobPortal.fn_VisibleJob(@SS) WHERE JobId = @JN), N' | ', (SELECT MAX(Result) FROM @R));
SET @Case = N'G-I3 a Pending invitation keeps its row and status after the job gets groups; the non-member no longer sees the job; a new invite -15';
IF @Got = N'1:live | 0 | -15' BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END
DELETE FROM @R;

-- V11 (after): every job of the unit is limited to groups now; the reach lists the same people
DECLARE @ReachAfter TABLE (AccountId int PRIMARY KEY, Reach tinyint);
DECLARE @PoolAfter TABLE (AccountId int PRIMARY KEY);
INSERT INTO @ReachAfter SELECT r.AccountId, r.Reach FROM JobPortal.fn_TalentReach(@OP, NULL, NULL) AS r;
INSERT INTO @PoolAfter SELECT DISTINCT r.AccountId FROM JobPortal.fn_TalentPoolReach(@OP, NULL, NULL) AS r;
SET @Got = CONCAT((SELECT COUNT(1) FROM @ReachBefore), N'/', (SELECT COUNT(1) FROM @ReachAfter), N' diff ',
                  (SELECT COUNT(1) FROM (SELECT AccountId, Reach FROM @ReachBefore EXCEPT SELECT AccountId, Reach FROM @ReachAfter
                                         UNION ALL SELECT AccountId, Reach FROM @ReachAfter EXCEPT SELECT AccountId, Reach FROM @ReachBefore) AS d), N' | pool ',
                  (SELECT COUNT(1) FROM @PoolBefore), N'/', (SELECT COUNT(1) FROM @PoolAfter), N' diff ',
                  (SELECT COUNT(1) FROM (SELECT AccountId FROM @PoolBefore EXCEPT SELECT AccountId FROM @PoolAfter
                                         UNION ALL SELECT AccountId FROM @PoolAfter EXCEPT SELECT AccountId FROM @PoolBefore) AS d), N' | both in reach ',
                  (SELECT COUNT(1) FROM @ReachAfter WHERE AccountId IN (@SP, @SS)));
SET @Case = N'V11 talent reach unchanged by groups (fn_TalentReach and fn_TalentPoolReach of the poster, before / after; the member and the non-member both in reach)';
SET @Ok = CASE WHEN @Got LIKE N'%/% diff 0 | pool %/% diff 0 | both in reach 2' AND (SELECT COUNT(1) FROM @ReachBefore) > 0 THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case + N': ' + @Got; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
ROLLBACK TRANSACTION;
