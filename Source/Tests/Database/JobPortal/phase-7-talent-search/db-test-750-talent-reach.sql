-- Database test of scripts 750 to 752 (Job Portal JP7): the talent reach matrix (D7-2, D7-3, D7-8, D7-16).
-- Cases M1 and M2 of .claude/phases/JobPortal/phase-7-talent-search/TEST.md. Fictional rows (e-mails at example.invalid, organization ids 990701 to 990799) and
-- every change to existing dbo rows (one parish marked deleted) happen inside one transaction that is rolled back at the end.
--   Posters: DP a Diocese Poster of D1, PP a Parish Poster of P1 (in D1), OP an Organization Poster, PX a Parish Poster of a parish that is no longer live.
--   People: same parish (P1), same deanery (P2, the vicariate of P1), same diocese (P3, another vicariate of D1), another diocese (P4 in D2), a Place I Would Work
--   inside (home P4, would work at P1), a Place I Would Work outside (no home, would work in D2), no place at all, a minor (IsAdult 0), a stale-adult minor
--   (source 1, IsAdult 1, parish record born 10 years ago), a stale-adult parishioner (source 2, IsAdult 1, born 10 years ago; source 2 with no birth date
--   cannot be built: Parish.Member.DateOfBirth is NOT NULL here, the function still refuses it), Open to Work off, not current (inactive), a Poster account with
--   Open to Work, a person who blocked DP's unit, an adult of source 1 (the control of the minor check).
-- M1: the listed pairs of fn_TalentReach equal the hand-written list (with Reach). M4 (757): the pool reach of the search adds only the stale-adult minors. M2: for every hidden pair the profile (usp_TalentSearch_Manage 3), the invite
-- form (usp_Invitation_Manage 4) and the invite (usp_Invitation_Manage 1) answer -1, the same answer.
-- Run: sqlcmd -C -I -b -i db-test-750-talent-reach.sql against optionccom_parish (password from SQLCMDPASSWORD).

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(300), @Ok bit, @Got nvarchar(max), @Expected nvarchar(max);
DECLARE @Now datetime2(3) = SYSUTCDATETIME();
DECLARE @P1 int, @V1 int, @D1 int, @P2 int, @P3 int, @V3 int, @P4 int, @V4 int, @D2 int, @PDead int, @Family int, @U1 int, @U2 int, @M1 int, @M2 int;

SELECT TOP (1) @P1 = p.Id, @V1 = p.VicariateId, @D1 = p.DioceseId
FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NOT NULL
  AND EXISTS (SELECT 1 FROM dbo.Parish AS q WHERE q.VicariateId = p.VicariateId AND q.Id <> p.Id AND q.IsDeleted = 0 AND q.MainParishId IS NULL)
  AND EXISTS (SELECT 1 FROM dbo.Parish AS q WHERE q.DioceseId = p.DioceseId AND ISNULL(q.VicariateId, 0) <> p.VicariateId AND q.IsDeleted = 0 AND q.MainParishId IS NULL)
ORDER BY p.Id;
SELECT TOP (1) @P2 = q.Id FROM dbo.Parish AS q WHERE q.VicariateId = @V1 AND q.Id <> @P1 AND q.IsDeleted = 0 AND q.MainParishId IS NULL ORDER BY q.Id;
SELECT TOP (1) @P3 = q.Id, @V3 = q.VicariateId FROM dbo.Parish AS q WHERE q.DioceseId = @D1 AND ISNULL(q.VicariateId, 0) <> @V1 AND q.IsDeleted = 0 AND q.MainParishId IS NULL ORDER BY q.Id;
SELECT TOP (1) @P4 = p.Id, @V4 = p.VicariateId, @D2 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.DioceseId <> @D1 ORDER BY p.Id;
SELECT TOP (1) @PDead = p.Id FROM dbo.Parish AS p WHERE p.IsDeleted = 0 AND p.DioceseId NOT IN (@D1, @D2) ORDER BY p.Id DESC;
UPDATE dbo.Parish SET IsDeleted = 1 WHERE Id = @PDead;        -- rolled back

-- parish-site users and their member rows: U1 a stale-adult minor, U2 an adult (both source 1)
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@D1, @P1, N'jp7-m-u1@example.invalid', 0x00, N'Mina', N'Stale', 10, 1, 0, 0),
       (@D1, @P1, N'jp7-m-u2@example.invalid', 0x00, N'Ada', N'Adult', 10, 1, 0, 0);
SELECT @U1 = Id FROM dbo.UserDetails WHERE Email = N'jp7-m-u1@example.invalid';
SELECT @U2 = Id FROM dbo.UserDetails WHERE Email = N'jp7-m-u2@example.invalid';
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, IsActive, IsDeleted)
SELECT TOP (1) @P1, N'JP7TEST', N'JP7 Family', N'0000000000', N'jp7-family@example.invalid', N'Test Street', N'Test City', N'00000', f.CountryId, 1, 0 FROM Parish.Family AS f;
SET @Family = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsActive, IsArchived, IsDeleted)
SELECT TOP (1) @P1, @Family, @U1, N'JP7TEST1', N'Mina', N'Stale', DATEADD(YEAR, -10, CAST(SYSUTCDATETIME() AS date)), m.Gender, m.EthnicityId, m.RelationshipTypeId, N'0000000000', m.BloodGroupId, 1, 0, 0 FROM Parish.Member AS m;
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsActive, IsArchived, IsDeleted)
SELECT TOP (1) @P1, @Family, @U2, N'JP7TEST2', N'Ada', N'Adult', '1990-01-01', m.Gender, m.EthnicityId, m.RelationshipTypeId, N'0000000000', m.BloodGroupId, 1, 0, 0 FROM Parish.Member AS m;
-- a parishioner with no sign-in row (source 2) born 10 years ago
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, Email, IsActive, IsArchived, IsDeleted)
SELECT TOP (1) @P1, @Family, N'JP7TEST3', N'Kid', N'Parishioner', DATEADD(YEAR, -10, CAST(SYSUTCDATETIME() AS date)), m.Gender, m.EthnicityId, m.RelationshipTypeId, N'0000000000', m.BloodGroupId, N'jp7-m-kid@example.invalid', 1, 0, 0 FROM Parish.Member AS m;
SET @M2 = SCOPE_IDENTITY();

DECLARE @People TABLE (Tag varchar(20) NOT NULL PRIMARY KEY, Id int NULL);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-m-dp@example.invalid', 3, 990701, N'Dan', N'Diocese', 2, 2, @D1, NULL, NULL, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-pp@example.invalid', 3, 990702, N'Pam', N'Parish', 2, 3, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-op@example.invalid', 3, 990703, N'Otto', N'Org', 2, 4, NULL, NULL, NULL, 990703, N'JP7 Org', 1, 1, @Now),
       (N'jp7-m-px@example.invalid', 3, 990704, N'Pia', N'Gone', 2, 3, NULL, NULL, @PDead, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-sameparish@example.invalid', 3, 990711, N'Sam', N'Parish', 3, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-samedeanery@example.invalid', 3, 990712, N'Sid', N'Deanery', 3, 1, @D1, @V1, @P2, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-samediocese@example.invalid', 3, 990713, N'Sue', N'Diocese', 3, 1, @D1, @V3, @P3, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-otherdiocese@example.invalid', 3, 990714, N'Oli', N'Other', 3, 1, @D2, @V4, @P4, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-wouldin@example.invalid', 3, 990715, N'Wil', N'Inside', 3, 1, @D2, @V4, @P4, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-wouldout@example.invalid', 3, 990716, N'Wes', N'Outside', 3, 1, NULL, NULL, NULL, 990799, N'JP7 Seekers', 1, 1, @Now),
       (N'jp7-m-noplace@example.invalid', 3, 990717, N'Nia', N'Nowhere', 3, 1, NULL, NULL, NULL, 990799, N'JP7 Seekers', 1, 1, @Now),
       (N'jp7-m-minor@example.invalid', 3, 990718, N'Max', N'Minor', 3, 1, @D1, @V1, @P1, NULL, NULL, 0, 1, @Now),
       (N'jp7-m-u1@example.invalid', 1, @U1, N'Mina', N'Stale', 10, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-kid@example.invalid', 2, @M2, N'Kid', N'Parishioner', NULL, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-off@example.invalid', 3, 990719, N'Ole', N'Off', 3, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-inactive@example.invalid', 3, 990720, N'Ina', N'Inactive', 3, 1, @D1, @V1, @P1, NULL, NULL, 1, 0, @Now),
       (N'jp7-m-poster@example.invalid', 3, 990721, N'Pat', N'Poster', 2, 4, NULL, NULL, NULL, 990721, N'JP7 Other Org', 1, 1, @Now),
       (N'jp7-m-block@example.invalid', 3, 990722, N'Bea', N'Blocker', 3, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now),
       (N'jp7-m-u2@example.invalid', 1, @U2, N'Ada', N'Adult', 10, 1, @D1, @V1, @P1, NULL, NULL, 1, 1, @Now);
INSERT INTO @People (Tag, Id)
SELECT v.Tag, a.Id FROM (VALUES ('DP', N'jp7-m-dp'), ('PP', N'jp7-m-pp'), ('OP', N'jp7-m-op'), ('PX', N'jp7-m-px'), ('sameparish', N'jp7-m-sameparish'),
                               ('samedeanery', N'jp7-m-samedeanery'), ('samediocese', N'jp7-m-samediocese'), ('otherdiocese', N'jp7-m-otherdiocese'),
                               ('wouldin', N'jp7-m-wouldin'), ('wouldout', N'jp7-m-wouldout'), ('noplace', N'jp7-m-noplace'), ('minor', N'jp7-m-minor'),
                               ('staleminor', N'jp7-m-u1'), ('kid2', N'jp7-m-kid'), ('off', N'jp7-m-off'), ('inactive', N'jp7-m-inactive'),
                               ('posteracct', N'jp7-m-poster'), ('block', N'jp7-m-block'), ('adult1', N'jp7-m-u2')) AS v (Tag, Prefix)
JOIN JobPortal.Account AS a ON a.Email = v.Prefix + N'@example.invalid';

-- Open to Work for every person (and the Poster account), off for one; Places I Would Work; the block of DP's unit
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt)
SELECT p.Id, CASE WHEN p.Tag = 'off' THEN 0 ELSE 1 END, @Now FROM @People AS p WHERE p.Tag NOT IN ('DP', 'PP', 'OP', 'PX');
INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId)
SELECT Id, 3, @P1 FROM @People WHERE Tag = 'wouldin'
UNION ALL SELECT Id, 1, @D2 FROM @People WHERE Tag = 'wouldout';
INSERT INTO JobPortal.InvitationBlock (SeekerAccountId, UnitKind, UnitId, UnitName, BlockedAt)
SELECT Id, 1, @D1, N'JP7 Diocese', @Now FROM @People WHERE Tag = 'block';

-- M1 the listed pairs equal the hand-written list
SET @Expected = N'DP:adult1=1,DP:otherdiocese=1,DP:samedeanery=1,DP:samediocese=1,DP:sameparish=1,DP:wouldin=1,DP:wouldout=2,'
              + N'OP:adult1=1,OP:block=1,OP:otherdiocese=1,OP:samedeanery=1,OP:samediocese=1,OP:sameparish=1,OP:wouldin=1,OP:wouldout=2,'
              + N'PP:adult1=1,PP:block=1,PP:samedeanery=1,PP:samediocese=1,PP:sameparish=1,PP:wouldin=2';
SELECT @Got = STRING_AGG(CONCAT(po.Tag, N':', pe.Tag, N'=', r.Reach), N',') WITHIN GROUP (ORDER BY po.Tag, pe.Tag)
FROM @People AS po
CROSS APPLY JobPortal.fn_TalentReach(po.Id, NULL, NULL) AS r
JOIN @People AS pe ON pe.Id = r.AccountId
WHERE po.Tag IN ('DP', 'PP', 'OP', 'PX');
SET @Case = N'M1 reach matrix: listed pairs (poster:person=reach) equal the hand-written list (PX, minors, Open to Work off, inactive, Poster, no place never listed)';
SET @Ok = CASE WHEN @Got = @Expected THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M1b the place filters: DP with D2 (home in D2, or would work in D2), PP with its own deanery, PP with another diocese (not allowed: no row)
SELECT @Got = CONCAT((SELECT STRING_AGG(CONCAT(pe.Tag, N'=', r.Reach), N',') WITHIN GROUP (ORDER BY pe.Tag)
                      FROM JobPortal.fn_TalentReach((SELECT Id FROM @People WHERE Tag = 'DP'), 1, @D2) AS r JOIN @People AS pe ON pe.Id = r.AccountId), N'|',
                     (SELECT STRING_AGG(CONCAT(pe.Tag, N'=', r.Reach), N',') WITHIN GROUP (ORDER BY pe.Tag)
                      FROM JobPortal.fn_TalentReach((SELECT Id FROM @People WHERE Tag = 'PP'), 2, @V1) AS r JOIN @People AS pe ON pe.Id = r.AccountId), N'|',
                     (SELECT COUNT(1) FROM JobPortal.fn_TalentReach((SELECT Id FROM @People WHERE Tag = 'PP'), 1, @D2)));
SET @Case = N'M1b place filters: DP x D2, PP x its deanery (would work at P1 inside it), PP x another diocese refused (no row)';
SET @Ok = CASE WHEN @Got = N'otherdiocese=1,wouldin=1,wouldout=2|adult1=1,block=1,samedeanery=1,sameparish=1,wouldin=2|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M2 every hidden pair: profile, invite form and invite all answer -1
DECLARE @R TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Result int);
DECLARE @Poster int, @Person int, @PosterTag varchar(20), @PersonTag varchar(20), @Bad nvarchar(max) = N'', @Pairs int = 0;
DECLARE pairs CURSOR LOCAL FAST_FORWARD FOR
    SELECT po.Id, po.Tag, pe.Id, pe.Tag FROM @People AS po CROSS JOIN @People AS pe
    WHERE po.Tag IN ('DP', 'PP', 'OP', 'PX') AND pe.Tag NOT IN ('DP', 'PP', 'OP', 'PX')
      AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_TalentReach(po.Id, NULL, NULL) AS r WHERE r.AccountId = pe.Id);
OPEN pairs; FETCH NEXT FROM pairs INTO @Poster, @PosterTag, @Person, @PersonTag;
WHILE @@FETCH_STATUS = 0
BEGIN
    DELETE FROM @R;
    INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @Poster, @Id = @Person;
    INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 4, @AccountId = @Poster, @SeekerId = @Person;
    INSERT INTO @R (Result) EXEC JobPortal.usp_Invitation_Manage @ActionId = 1, @AccountId = @Poster, @SeekerId = @Person, @JobId = 1;
    SET @Pairs += 1;
    IF (SELECT STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R) <> N'-1,-1,-1'
        SET @Bad += CONCAT(@PosterTag, N':', @PersonTag, N'=', (SELECT STRING_AGG(CONCAT(Result, N''), N',') WITHIN GROUP (ORDER BY Seq) FROM @R), N' ');
    FETCH NEXT FROM pairs INTO @Poster, @PosterTag, @Person, @PersonTag;
END
CLOSE pairs; DEALLOCATE pairs;
SET @Case = CONCAT(N'M2 every hidden pair (', @Pairs, N'): profile, invite form and invite answer -1, -1, -1; no TalentView or Invitation written');
SET @Ok = CASE WHEN @Bad = N'' AND @Pairs = 39
                    AND NOT EXISTS (SELECT 1 FROM JobPortal.TalentView AS v JOIN @People AS p ON p.Id = v.PosterAccountId)
                    AND NOT EXISTS (SELECT 1 FROM JobPortal.Invitation AS i JOIN @People AS p ON p.Id = i.InvitedBy) THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Bad; END

-- M3 fn_TalentAccount: the stale-adult minors are refused live, the adult of source 1 is listed
SELECT @Got = STRING_AGG(CAST(p.Tag AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY p.Tag) FROM @People AS p JOIN JobPortal.fn_TalentAccount() AS t ON t.AccountId = p.Id;
SET @Case = N'M3 fn_TalentAccount lists the Open to Work adults only (live birth date check of sources 1 and 2)';
SET @Ok = CASE WHEN @Got = N'adult1,block,noplace,otherdiocese,samedeanery,samediocese,sameparish,wouldin,wouldout' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

-- M4 (script 757, the speed pass): the pool reach (fn_TalentPoolReach, the candidates of the search) equals the live reach (fn_TalentReach) plus only the people
-- whose stored flags look listed but whose live check fails (the stale-adult minors of sources 1 and 2); every pool row that passes the live check is a live row
SELECT @Got = STRING_AGG(CONCAT(po.Tag, N':', pe.Tag), N',') WITHIN GROUP (ORDER BY po.Tag, pe.Tag)
FROM @People AS po
CROSS APPLY JobPortal.fn_TalentPoolReach(po.Id, NULL, NULL) AS r
JOIN @People AS pe ON pe.Id = r.AccountId
WHERE po.Tag IN ('DP', 'PP', 'OP', 'PX') AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_TalentReach(po.Id, NULL, NULL) AS l WHERE l.AccountId = r.AccountId AND l.Reach = r.Reach);
SET @Got = CONCAT(@Got, N'|', (SELECT COUNT(1) FROM @People AS po CROSS APPLY JobPortal.fn_TalentReach(po.Id, NULL, NULL) AS l
                               WHERE po.Tag IN ('DP', 'PP', 'OP', 'PX') AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_TalentPoolReach(po.Id, NULL, NULL) AS r WHERE r.AccountId = l.AccountId AND r.Reach = l.Reach)));
SET @Case = N'M4 pool reach = live reach + the stale-adult minors only (which the live check of every shown row drops); no live row missing from the pool';
SET @Ok = CASE WHEN @Got = N'DP:kid2,DP:staleminor,OP:kid2,OP:staleminor,PP:kid2,PP:staleminor|0' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + ISNULL(@Got, N''); END

ROLLBACK TRANSACTION;
PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @Fail > 0 THROW 50000, N'db-test-750-talent-reach failed.', 1;
