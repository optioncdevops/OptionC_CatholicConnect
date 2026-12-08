-- Plan check of Talent Search (scripts 750, 751, 753 to 759: JobPortal.fn_TalentReach, fn_TalentPoolReach, usp_TalentSearch_Manage) on rolled-back data (rule 0.28, not waived for Job Portal;
-- PHASE.md D7-15). Cases Q1 to Q4 of .claude/phases/JobPortal/phase-7-talent-search/TEST.md. Two data sets, each in its own transaction that is rolled back:
--   W, the worst case of the design: 100,000 Open to Work adults (half parish-site users of source 1 with their dbo.UserDetails row, half source 3), homes
--      spread over the live main parishes (every tenth has no home), 3 to 10 skills each from the 150 of the list, 0 to 5 Places I Would Work (parishes and
--      dioceses), 0 to 2 wanted employment types and 0 or 1 workplace type, a profile with a headline; plus 20,000 minors (10,000 with IsAdult 0, 10,000
--      stale adults of source 1 whose parish record says 10 years old) and 20,000 adults with Open to Work off: none of the 40,000 may be listed.
--   R, the realistic platform the owner expects (about 10,000 records, 2026-12-07): the same shapes with 10,000 Open to Work adults, 2,000 minors and 2,000
--      with Open to Work off.
-- Posters: DP a Diocese Poster of the diocese with the most homes, PP a Parish Poster of a parish of that diocese, OP an Organization Poster.
-- Measured (ms), each three times (the first right after the data, so its plans are compiled cold); the warm figure is the best of runs 2 and 3. Targets (warm):
-- the search under 500 ms on the worst case (a Diocese or Organization Poster with no filter) and under 200 ms with a place or skill filter; the profile under
-- 100 ms. The data line prints how many people each poster reaches and checks that no minor or Open to Work off person is reached.
-- Run: sqlcmd -C -I -b -i db-plan-751-talent-search.sql against optionccom_parish (the result sets are printed; read the PLAN lines).

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ===== W: 100000 Open to Work adults
BEGIN TRANSACTION;

DECLARE @N int = 100000, @Msg nvarchar(4000), @Start datetime2(7), @i int, @Ms int;
DECLARE @Bucket TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Name nvarchar(200), Ms int);
DECLARE @Now datetime2(3) = SYSUTCDATETIME();

SELECT ROW_NUMBER() OVER (ORDER BY p.Id) - 1 AS k, p.Id AS ParishId, p.VicariateId, p.DioceseId INTO #Pl
FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL;
CREATE UNIQUE CLUSTERED INDEX CX_Pl ON #Pl (k);
DECLARE @PlN int = (SELECT COUNT(1) FROM #Pl);
SELECT ROW_NUMBER() OVER (ORDER BY s.Id) - 1 AS k, s.Id INTO #Sk FROM JobPortal.Skill AS s;
CREATE UNIQUE CLUSTERED INDEX CX_Sk ON #Sk (k);
DECLARE @SkN int = (SELECT COUNT(1) FROM #Sk);

-- the people: i 1..@N Open to Work adults, then @N/5 minors (half IsAdult 0, half stale source 1), then @N/5 with Open to Work off
;WITH n AS (SELECT TOP (@N + @N / 5 * 2) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
SELECT n.i,
       CASE WHEN n.i <= @N THEN CASE WHEN n.i % 2 = 0 AND n.i % 10 <> 0 THEN 1 ELSE 3 END
            WHEN n.i <= @N + @N / 10 THEN 3 WHEN n.i <= @N + @N / 5 THEN 1 ELSE 3 END AS SourceKind,
       CASE WHEN n.i <= @N THEN 1 WHEN n.i <= @N + @N / 10 THEN 2 WHEN n.i <= @N + @N / 5 THEN 3 ELSE 4 END AS Grp,        -- 1 adult, 2 minor, 3 stale minor, 4 off
       CASE WHEN n.i % 10 = 0 AND n.i <= @N THEN NULL ELSE (n.i * 7919) % @PlN END AS Pk
INTO #P FROM n;
CREATE UNIQUE CLUSTERED INDEX CX_P ON #P (i);

INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
SELECT pl.DioceseId, pl.ParishId, CONCAT(N'jp7-plan-W-', p.i, N'@example.invalid'), 0x00, CONCAT(N'First', p.i), CONCAT(N'Last', p.i % 977), 10, 1, 0, 0
FROM #P AS p JOIN #Pl AS pl ON pl.k = p.Pk WHERE p.SourceKind = 1;

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp7-plan-W-', p.i, N'@example.invalid'), p.SourceKind, CASE WHEN p.SourceKind = 1 THEN u.Id ELSE 9970000 + p.i END,
       CONCAT(N'First', p.i), CONCAT(N'Last', p.i % 977), 10, 1, pl.DioceseId, pl.VicariateId, pl.ParishId,
       CASE WHEN p.SourceKind = 3 THEN 997999 END, CASE WHEN p.SourceKind = 3 THEN N'JP7 Plan Seekers' END,
       CASE WHEN p.Grp = 2 THEN 0 ELSE 1 END, 1, @Now
FROM #P AS p
LEFT JOIN #Pl AS pl ON pl.k = p.Pk
LEFT JOIN dbo.UserDetails AS u ON p.SourceKind = 1 AND u.Email = CONCAT(N'jp7-plan-W-', p.i, N'@example.invalid');

SELECT p.i, p.Grp, a.Id AS AccountId, a.SourceId INTO #A FROM #P AS p JOIN JobPortal.Account AS a ON a.Email = CONCAT(N'jp7-plan-W-', p.i, N'@example.invalid');
CREATE UNIQUE CLUSTERED INDEX CX_A ON #A (i);

-- the stale minors: a live member row of the user, born 10 years ago
DECLARE @Family int = (SELECT TOP (1) Id FROM Parish.Family ORDER BY Id);
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsActive, IsArchived, IsDeleted)
SELECT f.ParishId, @Family, a.SourceId, CONCAT(N'JP7PW', a.i), N'Kid', N'Plan', DATEADD(YEAR, -10, CAST(@Now AS date)), m.Gender, m.EthnicityId, m.RelationshipTypeId, N'0000000000', m.BloodGroupId, 1, 0, 0
FROM #A AS a CROSS JOIN (SELECT TOP (1) Gender, EthnicityId, RelationshipTypeId, BloodGroupId FROM Parish.Member) AS m CROSS JOIN (SELECT ParishId FROM Parish.Family WHERE Id = @Family) AS f
WHERE a.Grp = 3;

INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt, UpdatedAt)
SELECT a.AccountId, CASE WHEN a.Grp = 4 THEN 0 ELSE 1 END, DATEADD(MINUTE, -a.i, @Now), CASE WHEN a.i % 3 = 0 THEN DATEADD(SECOND, -a.i, @Now) END FROM #A AS a;
INSERT INTO JobPortal.Profile (AccountId, Headline, About, CreatedAt, UpdatedAt)
SELECT a.AccountId, CONCAT(N'Headline ', CASE a.i % 4 WHEN 0 THEN N'Organist ' WHEN 1 THEN N'Teacher ' WHEN 2 THEN N'Accountant ' ELSE N'Caretaker ' END, a.i), N'About me.',
       DATEADD(MINUTE, -a.i, @Now), CASE WHEN a.i % 2 = 0 THEN DATEADD(SECOND, -a.i * 3, @Now) END
FROM #A AS a;
-- 3 to 10 skills each
;WITH s AS (SELECT TOP (10) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS o FROM sys.all_columns)
INSERT INTO JobPortal.ProfileSkill (AccountId, SkillId, SortOrder)
SELECT a.AccountId, sk.Id, s.o FROM #A AS a JOIN s ON s.o <= 3 + a.i % 8 JOIN #Sk AS sk ON sk.k = (a.i * 13 + s.o * 17) % @SkN;
-- 0 to 5 Places I Would Work: parishes (odd o) and dioceses (even o)
;WITH s AS (SELECT TOP (5) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS o FROM sys.all_columns)
INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId)
SELECT DISTINCT a.AccountId, CASE WHEN s.o % 2 = 1 THEN 3 ELSE 1 END, CASE WHEN s.o % 2 = 1 THEN pl.ParishId ELSE pl.DioceseId END
FROM #A AS a JOIN s ON s.o <= a.i % 6 JOIN #Pl AS pl ON pl.k = (a.i * 31 + s.o * 4567) % @PlN;
INSERT INTO JobPortal.PreferenceEmploymentType (AccountId, EmploymentTypeId)
SELECT a.AccountId, 1 + a.i % 6 FROM #A AS a WHERE a.i % 3 <> 0
UNION SELECT a.AccountId, 1 + (a.i + 2) % 6 FROM #A AS a WHERE a.i % 3 = 1;
INSERT INTO JobPortal.PreferenceWorkplaceType (AccountId, WorkplaceTypeId) SELECT a.AccountId, 1 + a.i % 3 FROM #A AS a WHERE a.i % 2 = 0;

-- the posters: DP of the diocese with the most homes, PP of a parish of it, OP an organization
DECLARE @BigD int = (SELECT TOP (1) a.DioceseId FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp7-plan-W-%' AND a.DioceseId IS NOT NULL
                                         AND EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.DioceseId = a.DioceseId AND p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NOT NULL)
                      GROUP BY a.DioceseId ORDER BY COUNT(1) DESC, a.DioceseId);
DECLARE @PPar int, @PVic int;
SELECT TOP (1) @PPar = p.Id, @PVic = p.VicariateId FROM dbo.Parish AS p WHERE p.DioceseId = @BigD AND p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NOT NULL
ORDER BY (SELECT COUNT(1) FROM JobPortal.Account AS a WHERE a.VicariateId = p.VicariateId) DESC, p.Id;
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-plan-W-dp@example.invalid', 3, 9969001, N'Plan', N'Diocese', 2, 2, @BigD, NULL, NULL, NULL, NULL, 1, 1, @Now),
       (N'jp7-plan-W-pp@example.invalid', 3, 9969002, N'Plan', N'Parish', 2, 3, @BigD, @PVic, @PPar, NULL, NULL, 1, 1, @Now),
       (N'jp7-plan-W-op@example.invalid', 3, 9969003, N'Plan', N'Org', 2, 4, NULL, NULL, NULL, 9969003, N'JP7 Plan Org', 1, 1, @Now);
DECLARE @DP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-plan-W-dp@example.invalid'),
        @PP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-plan-W-pp@example.invalid'),
        @OP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-plan-W-op@example.invalid');
DECLARE @Skills nvarchar(100) = (SELECT CONCAT(N'[', STRING_AGG(CONCAT(Id, N''), N','), N']') FROM (SELECT TOP (5) Id FROM #Sk ORDER BY k) AS x);
DECLARE @OneSkill nvarchar(100) = (SELECT CONCAT(N'[', Id, N']') FROM #Sk WHERE k = 7);
DECLARE @Target int = (SELECT TOP (1) a.AccountId FROM #A AS a JOIN JobPortal.Account AS ac ON ac.Id = a.AccountId WHERE a.Grp = 1 AND ac.DioceseId = @BigD ORDER BY a.i);
-- a poster who opened many people: @N old TalentView rows (older than the 24-hour window, younger than 180 days) and 150 inside the window
INSERT INTO JobPortal.TalentView (PosterAccountId, SeekerAccountId, FirstViewedAt, LastViewedAt, ViewCount)
SELECT @DP, a.AccountId, DATEADD(DAY, -2 - a.i % 170, @Now), CASE WHEN a.i <= 150 THEN DATEADD(MINUTE, -a.i, @Now) ELSE DATEADD(DAY, -2 - a.i % 170, @Now) END, 1
FROM #A AS a WHERE a.Grp = 1 AND a.AccountId <> @Target;

UPDATE STATISTICS JobPortal.Account; UPDATE STATISTICS JobPortal.Preference; UPDATE STATISTICS JobPortal.ProfileSkill; UPDATE STATISTICS JobPortal.PreferencePlace;
UPDATE STATISTICS JobPortal.Profile; UPDATE STATISTICS JobPortal.TalentView; UPDATE STATISTICS dbo.UserDetails; UPDATE STATISTICS Parish.Member;
SET @Msg = CONCAT(N'PLAN W data: people ', (SELECT COUNT(1) FROM #A), N', reached by DP ', (SELECT COUNT(1) FROM JobPortal.fn_TalentReach(@DP, NULL, NULL)),
                  N', by OP ', (SELECT COUNT(1) FROM JobPortal.fn_TalentReach(@OP, NULL, NULL)), N', by PP ', (SELECT COUNT(1) FROM JobPortal.fn_TalentReach(@PP, NULL, NULL)),
                  N', minors or off reached ', (SELECT COUNT(1) FROM JobPortal.fn_TalentReach(@OP, NULL, NULL) AS r JOIN #A AS a ON a.AccountId = r.AccountId WHERE a.Grp <> 1),
                  N', skills ', (SELECT COUNT(1) FROM JobPortal.ProfileSkill AS s JOIN #A AS a ON a.AccountId = s.AccountId),
                  N', places ', (SELECT COUNT(1) FROM JobPortal.PreferencePlace AS s JOIN #A AS a ON a.AccountId = s.AccountId),
                  N', views of DP ', (SELECT COUNT(1) FROM JobPortal.TalentView WHERE PosterAccountId = @DP));
PRINT @Msg;

SET @i = 1;
WHILE @i <= 3
BEGIN
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @DP, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1a DP no filter, best match, page 1', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1b OP no filter, best match, page 1', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PageNumber = 50, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1c OP no filter, page 50', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SortBy = '2', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1d OP no filter, recently updated', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SortBy = '3', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1e OP no filter, name', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @Search = N'organist', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1f OP keywords (no other filter)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @EmploymentTypeIds = N'[1,2]', @WorkplaceTypeIds = N'[3]', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1g OP types only', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PlaceKind = 1, @PlaceId = @BigD, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q2a OP diocese filter', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PlaceKind = 2, @PlaceId = @PVic, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q2b OP deanery filter', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PlaceKind = 3, @PlaceId = @PPar, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q2c OP parish filter', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SkillIds = @Skills, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q2d OP 5 skills', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SkillIds = @OneSkill, @Search = N'teacher', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q2e OP 1 skill + keywords', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @PP, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q3a PP no filter (its diocese)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @PP, @PlaceKind = 3, @PlaceId = @PPar, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q3b PP own parish filter', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @PP, @SkillIds = @Skills, @SortBy = '3', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q3c PP 5 skills, name', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @PP, @Search = N'last12', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q3d PP keywords', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @DP, @Id = @Target;
    INSERT INTO @Bucket VALUES (N'Q4a profile (DP, with the view record and the cap count)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 1, @AccountId = @PP;
    INSERT INTO @Bucket VALUES (N'Q4b filters (PP)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @i += 1;
END

PRINT N'PLAN ===== W timings (ms): first run, then runs 2 and 3';
DECLARE @Line nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR
    SELECT CONCAT(N'PLAN W ', Name, N': ', STRING_AGG(CONCAT(Ms, N''), N' / ') WITHIN GROUP (ORDER BY Seq)) FROM @Bucket GROUP BY Name ORDER BY MIN(Seq);
OPEN c; FETCH NEXT FROM c INTO @Line;
WHILE @@FETCH_STATUS = 0 BEGIN PRINT @Line; FETCH NEXT FROM c INTO @Line; END
CLOSE c; DEALLOCATE c;

ROLLBACK TRANSACTION;
GO

-- ===== R: 10000 Open to Work adults
BEGIN TRANSACTION;

DECLARE @N int = 10000, @Msg nvarchar(4000), @Start datetime2(7), @i int, @Ms int;
DECLARE @Bucket TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Name nvarchar(200), Ms int);
DECLARE @Now datetime2(3) = SYSUTCDATETIME();

SELECT ROW_NUMBER() OVER (ORDER BY p.Id) - 1 AS k, p.Id AS ParishId, p.VicariateId, p.DioceseId INTO #Pl
FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL;
CREATE UNIQUE CLUSTERED INDEX CX_Pl ON #Pl (k);
DECLARE @PlN int = (SELECT COUNT(1) FROM #Pl);
SELECT ROW_NUMBER() OVER (ORDER BY s.Id) - 1 AS k, s.Id INTO #Sk FROM JobPortal.Skill AS s;
CREATE UNIQUE CLUSTERED INDEX CX_Sk ON #Sk (k);
DECLARE @SkN int = (SELECT COUNT(1) FROM #Sk);

-- the people: i 1..@N Open to Work adults, then @N/5 minors (half IsAdult 0, half stale source 1), then @N/5 with Open to Work off
;WITH n AS (SELECT TOP (@N + @N / 5 * 2) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
SELECT n.i,
       CASE WHEN n.i <= @N THEN CASE WHEN n.i % 2 = 0 AND n.i % 10 <> 0 THEN 1 ELSE 3 END
            WHEN n.i <= @N + @N / 10 THEN 3 WHEN n.i <= @N + @N / 5 THEN 1 ELSE 3 END AS SourceKind,
       CASE WHEN n.i <= @N THEN 1 WHEN n.i <= @N + @N / 10 THEN 2 WHEN n.i <= @N + @N / 5 THEN 3 ELSE 4 END AS Grp,        -- 1 adult, 2 minor, 3 stale minor, 4 off
       CASE WHEN n.i % 10 = 0 AND n.i <= @N THEN NULL ELSE (n.i * 7919) % @PlN END AS Pk
INTO #P FROM n;
CREATE UNIQUE CLUSTERED INDEX CX_P ON #P (i);

INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
SELECT pl.DioceseId, pl.ParishId, CONCAT(N'jp7-plan-R-', p.i, N'@example.invalid'), 0x00, CONCAT(N'First', p.i), CONCAT(N'Last', p.i % 977), 10, 1, 0, 0
FROM #P AS p JOIN #Pl AS pl ON pl.k = p.Pk WHERE p.SourceKind = 1;

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp7-plan-R-', p.i, N'@example.invalid'), p.SourceKind, CASE WHEN p.SourceKind = 1 THEN u.Id ELSE 9970000 + p.i END,
       CONCAT(N'First', p.i), CONCAT(N'Last', p.i % 977), 10, 1, pl.DioceseId, pl.VicariateId, pl.ParishId,
       CASE WHEN p.SourceKind = 3 THEN 997999 END, CASE WHEN p.SourceKind = 3 THEN N'JP7 Plan Seekers' END,
       CASE WHEN p.Grp = 2 THEN 0 ELSE 1 END, 1, @Now
FROM #P AS p
LEFT JOIN #Pl AS pl ON pl.k = p.Pk
LEFT JOIN dbo.UserDetails AS u ON p.SourceKind = 1 AND u.Email = CONCAT(N'jp7-plan-R-', p.i, N'@example.invalid');

SELECT p.i, p.Grp, a.Id AS AccountId, a.SourceId INTO #A FROM #P AS p JOIN JobPortal.Account AS a ON a.Email = CONCAT(N'jp7-plan-R-', p.i, N'@example.invalid');
CREATE UNIQUE CLUSTERED INDEX CX_A ON #A (i);

-- the stale minors: a live member row of the user, born 10 years ago
DECLARE @Family int = (SELECT TOP (1) Id FROM Parish.Family ORDER BY Id);
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsActive, IsArchived, IsDeleted)
SELECT f.ParishId, @Family, a.SourceId, CONCAT(N'JP7PR', a.i), N'Kid', N'Plan', DATEADD(YEAR, -10, CAST(@Now AS date)), m.Gender, m.EthnicityId, m.RelationshipTypeId, N'0000000000', m.BloodGroupId, 1, 0, 0
FROM #A AS a CROSS JOIN (SELECT TOP (1) Gender, EthnicityId, RelationshipTypeId, BloodGroupId FROM Parish.Member) AS m CROSS JOIN (SELECT ParishId FROM Parish.Family WHERE Id = @Family) AS f
WHERE a.Grp = 3;

INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt, UpdatedAt)
SELECT a.AccountId, CASE WHEN a.Grp = 4 THEN 0 ELSE 1 END, DATEADD(MINUTE, -a.i, @Now), CASE WHEN a.i % 3 = 0 THEN DATEADD(SECOND, -a.i, @Now) END FROM #A AS a;
INSERT INTO JobPortal.Profile (AccountId, Headline, About, CreatedAt, UpdatedAt)
SELECT a.AccountId, CONCAT(N'Headline ', CASE a.i % 4 WHEN 0 THEN N'Organist ' WHEN 1 THEN N'Teacher ' WHEN 2 THEN N'Accountant ' ELSE N'Caretaker ' END, a.i), N'About me.',
       DATEADD(MINUTE, -a.i, @Now), CASE WHEN a.i % 2 = 0 THEN DATEADD(SECOND, -a.i * 3, @Now) END
FROM #A AS a;
-- 3 to 10 skills each
;WITH s AS (SELECT TOP (10) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS o FROM sys.all_columns)
INSERT INTO JobPortal.ProfileSkill (AccountId, SkillId, SortOrder)
SELECT a.AccountId, sk.Id, s.o FROM #A AS a JOIN s ON s.o <= 3 + a.i % 8 JOIN #Sk AS sk ON sk.k = (a.i * 13 + s.o * 17) % @SkN;
-- 0 to 5 Places I Would Work: parishes (odd o) and dioceses (even o)
;WITH s AS (SELECT TOP (5) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS o FROM sys.all_columns)
INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId)
SELECT DISTINCT a.AccountId, CASE WHEN s.o % 2 = 1 THEN 3 ELSE 1 END, CASE WHEN s.o % 2 = 1 THEN pl.ParishId ELSE pl.DioceseId END
FROM #A AS a JOIN s ON s.o <= a.i % 6 JOIN #Pl AS pl ON pl.k = (a.i * 31 + s.o * 4567) % @PlN;
INSERT INTO JobPortal.PreferenceEmploymentType (AccountId, EmploymentTypeId)
SELECT a.AccountId, 1 + a.i % 6 FROM #A AS a WHERE a.i % 3 <> 0
UNION SELECT a.AccountId, 1 + (a.i + 2) % 6 FROM #A AS a WHERE a.i % 3 = 1;
INSERT INTO JobPortal.PreferenceWorkplaceType (AccountId, WorkplaceTypeId) SELECT a.AccountId, 1 + a.i % 3 FROM #A AS a WHERE a.i % 2 = 0;

-- the posters: DP of the diocese with the most homes, PP of a parish of it, OP an organization
DECLARE @BigD int = (SELECT TOP (1) a.DioceseId FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp7-plan-R-%' AND a.DioceseId IS NOT NULL
                                         AND EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.DioceseId = a.DioceseId AND p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NOT NULL)
                      GROUP BY a.DioceseId ORDER BY COUNT(1) DESC, a.DioceseId);
DECLARE @PPar int, @PVic int;
SELECT TOP (1) @PPar = p.Id, @PVic = p.VicariateId FROM dbo.Parish AS p WHERE p.DioceseId = @BigD AND p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.VicariateId IS NOT NULL
ORDER BY (SELECT COUNT(1) FROM JobPortal.Account AS a WHERE a.VicariateId = p.VicariateId) DESC, p.Id;
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-plan-R-dp@example.invalid', 3, 9969001, N'Plan', N'Diocese', 2, 2, @BigD, NULL, NULL, NULL, NULL, 1, 1, @Now),
       (N'jp7-plan-R-pp@example.invalid', 3, 9969002, N'Plan', N'Parish', 2, 3, @BigD, @PVic, @PPar, NULL, NULL, 1, 1, @Now),
       (N'jp7-plan-R-op@example.invalid', 3, 9969003, N'Plan', N'Org', 2, 4, NULL, NULL, NULL, 9969003, N'JP7 Plan Org', 1, 1, @Now);
DECLARE @DP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-plan-R-dp@example.invalid'),
        @PP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-plan-R-pp@example.invalid'),
        @OP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-plan-R-op@example.invalid');
DECLARE @Skills nvarchar(100) = (SELECT CONCAT(N'[', STRING_AGG(CONCAT(Id, N''), N','), N']') FROM (SELECT TOP (5) Id FROM #Sk ORDER BY k) AS x);
DECLARE @OneSkill nvarchar(100) = (SELECT CONCAT(N'[', Id, N']') FROM #Sk WHERE k = 7);
DECLARE @Target int = (SELECT TOP (1) a.AccountId FROM #A AS a JOIN JobPortal.Account AS ac ON ac.Id = a.AccountId WHERE a.Grp = 1 AND ac.DioceseId = @BigD ORDER BY a.i);
-- a poster who opened many people: @N old TalentView rows (older than the 24-hour window, younger than 180 days) and 150 inside the window
INSERT INTO JobPortal.TalentView (PosterAccountId, SeekerAccountId, FirstViewedAt, LastViewedAt, ViewCount)
SELECT @DP, a.AccountId, DATEADD(DAY, -2 - a.i % 170, @Now), CASE WHEN a.i <= 150 THEN DATEADD(MINUTE, -a.i, @Now) ELSE DATEADD(DAY, -2 - a.i % 170, @Now) END, 1
FROM #A AS a WHERE a.Grp = 1 AND a.AccountId <> @Target;

UPDATE STATISTICS JobPortal.Account; UPDATE STATISTICS JobPortal.Preference; UPDATE STATISTICS JobPortal.ProfileSkill; UPDATE STATISTICS JobPortal.PreferencePlace;
UPDATE STATISTICS JobPortal.Profile; UPDATE STATISTICS JobPortal.TalentView; UPDATE STATISTICS dbo.UserDetails; UPDATE STATISTICS Parish.Member;
SET @Msg = CONCAT(N'PLAN R data: people ', (SELECT COUNT(1) FROM #A), N', reached by DP ', (SELECT COUNT(1) FROM JobPortal.fn_TalentReach(@DP, NULL, NULL)),
                  N', by OP ', (SELECT COUNT(1) FROM JobPortal.fn_TalentReach(@OP, NULL, NULL)), N', by PP ', (SELECT COUNT(1) FROM JobPortal.fn_TalentReach(@PP, NULL, NULL)),
                  N', minors or off reached ', (SELECT COUNT(1) FROM JobPortal.fn_TalentReach(@OP, NULL, NULL) AS r JOIN #A AS a ON a.AccountId = r.AccountId WHERE a.Grp <> 1),
                  N', skills ', (SELECT COUNT(1) FROM JobPortal.ProfileSkill AS s JOIN #A AS a ON a.AccountId = s.AccountId),
                  N', places ', (SELECT COUNT(1) FROM JobPortal.PreferencePlace AS s JOIN #A AS a ON a.AccountId = s.AccountId),
                  N', views of DP ', (SELECT COUNT(1) FROM JobPortal.TalentView WHERE PosterAccountId = @DP));
PRINT @Msg;

SET @i = 1;
WHILE @i <= 3
BEGIN
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @DP, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1a DP no filter, best match, page 1', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1b OP no filter, best match, page 1', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PageNumber = 50, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1c OP no filter, page 50', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SortBy = '2', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1d OP no filter, recently updated', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SortBy = '3', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1e OP no filter, name', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @Search = N'organist', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1f OP keywords (no other filter)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @EmploymentTypeIds = N'[1,2]', @WorkplaceTypeIds = N'[3]', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q1g OP types only', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PlaceKind = 1, @PlaceId = @BigD, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q2a OP diocese filter', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PlaceKind = 2, @PlaceId = @PVic, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q2b OP deanery filter', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @PlaceKind = 3, @PlaceId = @PPar, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q2c OP parish filter', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SkillIds = @Skills, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q2d OP 5 skills', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @OP, @SkillIds = @OneSkill, @Search = N'teacher', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q2e OP 1 skill + keywords', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @PP, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q3a PP no filter (its diocese)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @PP, @PlaceKind = 3, @PlaceId = @PPar, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q3b PP own parish filter', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @PP, @SkillIds = @Skills, @SortBy = '3', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q3c PP 5 skills, name', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 2, @AccountId = @PP, @Search = N'last12', @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Bucket VALUES (N'Q3d PP keywords', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @DP, @Id = @Target;
    INSERT INTO @Bucket VALUES (N'Q4a profile (DP, with the view record and the cap count)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @Start = SYSDATETIME(); EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 1, @AccountId = @PP;
    INSERT INTO @Bucket VALUES (N'Q4b filters (PP)', DATEDIFF(MILLISECOND, @Start, SYSDATETIME()));
    SET @i += 1;
END

PRINT N'PLAN ===== R timings (ms): first run, then runs 2 and 3';
DECLARE @Line nvarchar(400);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR
    SELECT CONCAT(N'PLAN R ', Name, N': ', STRING_AGG(CONCAT(Ms, N''), N' / ') WITHIN GROUP (ORDER BY Seq)) FROM @Bucket GROUP BY Name ORDER BY MIN(Seq);
OPEN c; FETCH NEXT FROM c INTO @Line;
WHILE @@FETCH_STATUS = 0 BEGIN PRINT @Line; FETCH NEXT FROM c INTO @Line; END
CLOSE c; DEALLOCATE c;

ROLLBACK TRANSACTION;
GO
