-- Review fixes of Parish phase 14 (security-reviewer and standards-reviewer of 2026-11-19, phase 14 LOG.md). Scripts 148, 149 and 150 are applied and stay as
-- they are; this script corrects them.
--
-- 1 Rights of 62 Mass Requests and 75 Mass Requests (General Reports). Script 148 gave them the rights of 57 Mass Schedule and 74 Member Statistics, features
--   without personal data, while a mass request holds the requester's name, e-mail, mobile and intention. The rule is now: a role (not 10) holds on 62 and 75
--   the right it holds on 6 Members, row by row (the same ParishId, NULL for the default row): every Parish.ModuleRight row on 62 or 75 of a role other than 10
--   gets the AccessRight of that role's row on 6 (0 Deny, 1 Read/Write, 2 Read Only), and is deleted when the role has no row on 6 (no row is Deny). Role 10
--   Member keeps its rows (Read/Write on 62 for the own requests, nothing on 75: plan section 4.3). No row is added. On Development every such role holds
--   Read/Write on 6, so no value changes there; the script is the rule for every other database. Script 148 copies the rights of 57 / 74 only when a row is
--   missing: run this script again after any re-run of 148.
-- 2 Parish.usp_Parish360_Get (CREATE OR ALTER, the text of script 150 with one change): the own family of a role 10 caller is found as script 149 finds the
--   own member: a seek of the filtered UX_Member_UserId (UserId = @UserId AND UserId IS NOT NULL, the IS NOT NULL written out so the filter matches), then the
--   row by its key, whose ParishId must be @ParishId and IsDeleted 0. Before, the lookup did not check the parish (a member account of another parish read the
--   register entries of its own family in this parish's 360 View; the names were still limited to the register rights) and could not use the filtered index.
--   Result sets, columns and rows otherwise unchanged.
-- 3 Parish.usp_MassRequest_Manage (CREATE OR ALTER, the text of script 149 with the same parameters, ActionIds 1 to 8 and result sets; only actions 5 and 8
--   change) and five new indexes. Backend rule 0.28.8 asks for well under 200 ms; script 149 recorded a list search of 854 ms (an OR over LastName, FirstName,
--   DedicatedTo and Intention that read every request of the parish, twice: page and count), the report shape (status and one month) 276 ms and the member
--   lookup search 562 ms. Most of the last two was the one-off cost of the first call on freshly loaded rows (the compile and the synchronous update of the
--   column statistics); the steady state of 149 (db-plan-151-mass-request.sql run against 149) was 277 ms for that search and 144 ms for a search on the
--   intention, all others under 100 ms, and the member lookup spent most of its 60 to 93 ms compiling three OPTION (RECOMPILE) statements on every call.
--   5 = list, now three paths with the same result:
--       a search by staff: four prefix seeks (LastName, FirstName, DedicatedTo, Intention) of four covering indexes, whose UNION (with the filter and sort
--         columns) is kept in a table variable; the status, church and date filters, the sort, the page and the count then read those rows only;
--       a role 10 caller: the own requests from IX_MassRequest_MemberId (a member has a handful) into the same table variable, the search on those rows;
--       staff without a search: as before (OPTION (RECOMPILE) folds the unused filters and the sort to the index order), with the new IX_MassRequest_Status
--         for a status filter with or without request dates (report 75). The count is a result set again in every path: the count of script 149 was one, a
--         count assigned to a variable would not get the values embedded by OPTION (RECOMPILE) and read the whole parish.
--   8 = member lookup: the last name and code seeks, then the families matched and their members, as separate statements without OPTION (RECOMPILE)
--       (fixed seeks whose plans are cached; script 149 recompiled a union of the three and the page and count on every call, most of its time); the page and
--       the count read the members found; without a search the page is the ordered seek of IX_Member_List.
--   The result sets, the sort whitelist, the tie-breakers (Id DESC for the list, Id for the lookup), the filters and the role 10 rules are those of script 149.
-- Indexes created here (Parish.MassRequest, all filtered on IsDeleted = 0; a parish makes a few hundred requests a year, so the writes stay cheap):
--   IX_MassRequest_Status (ParishId, Status, CreatedAt DESC, Id DESC) INCLUDE (ChurchId, MemberId, FirstChoiceDate, LastName, FirstName, Intention);
--   IX_MassRequest_LastName, IX_MassRequest_FirstName, IX_MassRequest_DedicatedTo, IX_MassRequest_Intention: (ParishId, the column, Id) INCLUDE (the other
--   columns of Status, ChurchId, CreatedAt, FirstChoiceDate, LastName, FirstName, Intention), so a search reads no table row.
-- Indexes relied on besides: those of scripts 149 (IX_MassRequest_List, IX_MassRequest_MemberId), 064 (UX_Member_UserId, IX_Member_List,
--   UX_Member_ParishId_Code, IX_Member_FamilyId, IX_Family_List) and those named in the header of script 150.
-- Plan check (2026-11-19, Source/Tests/Database/Parish/phase-14-owner-menu-mass-requests/db-plan-151-mass-request.sql: one parish with 10,000 families,
--   100,000 members and 100,000 requests inserted and rolled back, the data of db-plan-149; each shape called 12 times, "warm" the average of the last 10, in
--   brackets the same run against script 149):
--   list page 1 of 20 41 ms [55] (7 reads + 2,712 for the count, as 149); page 5,000 97 ms [88] (2,425 + 2,712, the deep offset); status 1 and one month,
--   page of 100 (report 75) 34 ms [26] (6 + 17 reads by IX_MassRequest_Status; 149 read 11 + 75); status 2 alone 48 ms [44] (8 + 308); search "Last12" by first
--   choice date 17 ms [277] (four seeks 33 reads, 1,000 rows found; 149 2,425 + 2,425); search "Intention 7" (11,000 rows found, 11 % of the parish) 120 ms
--   [144] (seeks 160, the rows found 129 + 129); search "Last12" with status and month 14 ms [36]; role 10 list 27 ms [25] and role 10 search 20 ms [86] (this
--   test member has 1,334 requests: 4,012 reads to fetch them; a real member has a handful); get by id 0 ms (3 reads); the insert duplicate check 0 ms (2);
--   member lookup page 1 46 ms [82] (66 + 2,336 for the count of 100,000 members); lookup search "Last123" 5 ms [93], family name "PlanFamily0123" 5 ms [82],
--   code "ZPM1234" 2 ms [60] (the seeks 6 to 40 reads, page and count about 310 each). Every shape is well under 200 ms. The first ("cold") call of a shape
--   on freshly loaded rows still costs 150 to 900 ms (compile and statistics update), as in 149: that is the one-off figure 149 recorded. Times vary by
--   about 20 % between runs on the shared server.
-- Row checks (same folder): db-test-151-rights.sql (section 1 on fictional parish rows, 5 / 5), db-test-149-mass-request.sql (32 / 32 and the two THROW
--   cases, the printed lists as before), db-test-150-parish360.sql (A to D unchanged; new case E: a role 10 account whose member row is in another parish
--   gets no register entry of this parish; before 151 it got its family's baptism).
-- Depends on: 148_Parish_ModuleFeature_OwnerMenu.sql, 149_Parish_MassRequest.sql, 150_Parish_Parish360.sql (and the scripts they depend on). Safe to run
--   more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- 1 the rights of 62 and 75 follow 6 Members (role 10 rows left as they are)
BEGIN TRANSACTION;

UPDATE r
SET AccessRight = m.AccessRight, UpdatedAt = SYSUTCDATETIME()
FROM Parish.ModuleRight AS r
     INNER JOIN Parish.ModuleRight AS m ON m.FeatureId = 6 AND m.RoleId = r.RoleId
                                       AND (m.ParishId = r.ParishId OR (m.ParishId IS NULL AND r.ParishId IS NULL))
WHERE r.FeatureId IN (62, 75) AND r.RoleId <> 10 AND r.AccessRight <> m.AccessRight;

DELETE r
FROM Parish.ModuleRight AS r
WHERE r.FeatureId IN (62, 75) AND r.RoleId <> 10
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS m
                  WHERE m.FeatureId = 6 AND m.RoleId = r.RoleId AND (m.ParishId = r.ParishId OR (m.ParishId IS NULL AND r.ParishId IS NULL)));

COMMIT TRANSACTION;
GO

-- 3 the indexes of the list (before the procedure that relies on them)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.MassRequest') AND name = N'IX_MassRequest_Status')
    CREATE INDEX IX_MassRequest_Status ON Parish.MassRequest (ParishId, Status, CreatedAt DESC, Id DESC)
        INCLUDE (ChurchId, MemberId, FirstChoiceDate, LastName, FirstName, Intention)
        WHERE IsDeleted = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.MassRequest') AND name = N'IX_MassRequest_LastName')
    CREATE INDEX IX_MassRequest_LastName ON Parish.MassRequest (ParishId, LastName, Id) INCLUDE (Status, ChurchId, CreatedAt, FirstChoiceDate, FirstName, Intention) WHERE IsDeleted = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.MassRequest') AND name = N'IX_MassRequest_FirstName')
    CREATE INDEX IX_MassRequest_FirstName ON Parish.MassRequest (ParishId, FirstName, Id) INCLUDE (Status, ChurchId, CreatedAt, FirstChoiceDate, LastName, Intention) WHERE IsDeleted = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.MassRequest') AND name = N'IX_MassRequest_DedicatedTo')
    CREATE INDEX IX_MassRequest_DedicatedTo ON Parish.MassRequest (ParishId, DedicatedTo, Id) INCLUDE (Status, ChurchId, CreatedAt, FirstChoiceDate, LastName, FirstName, Intention) WHERE IsDeleted = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.MassRequest') AND name = N'IX_MassRequest_Intention')
    CREATE INDEX IX_MassRequest_Intention ON Parish.MassRequest (ParishId, Intention, Id) INCLUDE (Status, ChurchId, CreatedAt, FirstChoiceDate, LastName, FirstName) WHERE IsDeleted = 0;
GO

-- 2 the 360 View: the own family of a role 10 caller checked against the parish
CREATE OR ALTER PROCEDURE Parish.usp_Parish360_Get
    @ParishId int,
    @UserId   int,
    @RoleId   int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today datetime2(0) = CAST(CAST(SYSDATETIME() AS date) AS datetime2(0));
    DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0) THEN 1 ELSE 0 END;
    DECLARE @MemberRoleId int = 10, @PastorRoleId int = 6;
    DECLARE @MaxClergy int = 20, @MaxClusters int = 10, @MaxSacraments int = 5, @MaxActivities int = 5;
    -- A caller of role 10 sees only the register entries of the members of the own family (-1: no live member row in this parish, so none), as the register
    -- procedures. Two seeks: the member id from the filtered UX_Member_UserId (it covers Id; its IS NOT NULL is written out because a parameter alone does not
    -- match the filter), then the row by the key; the parish and the soft delete are checked on that one row.
    DECLARE @OwnFamilyId int;
    IF @RoleId = @MemberRoleId
    BEGIN
        DECLARE @OwnMemberId int, @OwnParishId int, @OwnDeleted bit;
        SELECT @OwnMemberId = m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.UserId IS NOT NULL;

        SELECT @OwnFamilyId = m.FamilyId, @OwnParishId = m.ParishId, @OwnDeleted = m.IsDeleted FROM Parish.Member AS m WHERE m.Id = @OwnMemberId;

        IF @OwnMemberId IS NULL OR @OwnParishId <> @ParishId OR @OwnDeleted = 1
            SET @OwnFamilyId = -1;
    END

    -- The features the role may read among those the page shows, then one flag per section (each list statement runs only when its flag is set).
    DECLARE @Readable TABLE (FeatureId int NOT NULL PRIMARY KEY);
    INSERT INTO @Readable (FeatureId)
    SELECT f.Id
    FROM Parish.ModuleFeature AS f
         LEFT JOIN Parish.ModuleRight AS pr ON pr.FeatureId = f.Id AND pr.ParishId = @ParishId AND pr.RoleId = @RoleId
         LEFT JOIN Parish.ModuleRight AS dr ON dr.FeatureId = f.Id AND dr.ParishId IS NULL AND dr.RoleId = @RoleId
    WHERE @Found = 1
      AND f.Id IN (9, 10, 11, 12, 14, 15, 34, 98, 101)
      AND f.IsActive = 1
      AND COALESCE(pr.AccessRight, dr.AccessRight) IN (1, 2);

    DECLARE @CanReadClergy bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 101) THEN 1 ELSE 0 END,
            @CanReadClusters bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 34) THEN 1 ELSE 0 END,
            @CanReadActivities bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 98) THEN 1 ELSE 0 END,
            @CanReadBaptisms bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 9) THEN 1 ELSE 0 END,
            @CanReadEucharists bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 10) THEN 1 ELSE 0 END,
            @CanReadConfirmations bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 11) THEN 1 ELSE 0 END,
            @CanReadMatrimonies bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 12) THEN 1 ELSE 0 END,
            @CanReadAnointings bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 14) THEN 1 ELSE 0 END,
            @CanReadFunerals bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 15) THEN 1 ELSE 0 END;

    -- 1 the parish header (the columns of the dashboard header)
    SELECT p.Name AS ParishName, p.Patron, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, c.Name AS CountryName,
           d.Name AS DioceseName, v.Name AS VicariateName, p.StartedOn, p.EstablishedOn, p.Mobile, p.Email,
           NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, u.Email AS PastorEmail, up.Mobile AS PastorMobile,
           p.LogoFileName
    FROM dbo.Parish AS p
         INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
         LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0
         LEFT JOIN dbo.State AS st ON st.Id = p.StateId
         LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
         LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId AND u.IsDeleted = 0
         LEFT JOIN Parish.UserProfile AS up ON up.UserId = u.Id
    WHERE @Found = 1 AND p.Id = @ParishId;

    -- 2 the access row
    SELECT @CanReadClergy AS CanReadClergy, @CanReadClusters AS CanReadClusters, @CanReadActivities AS CanReadActivities, @CanReadBaptisms AS CanReadBaptisms,
           @CanReadEucharists AS CanReadEucharists, @CanReadConfirmations AS CanReadConfirmations, @CanReadMatrimonies AS CanReadMatrimonies,
           @CanReadAnointings AS CanReadAnointings, @CanReadFunerals AS CanReadFunerals
    WHERE @Found = 1;

    -- 3 the counts (every caller of the page)
    SELECT n.MissionParishes, n.Families, n.Members, n.Councils, n.Associations, n.Communities, n.BaseCommunities, n.Programs, n.Institutions
    FROM Parish.fn_ParishCounts(@ParishId) AS n
    WHERE @Found = 1;

    -- 4 the clergy: the pastor first, then the clergy by role and name
    SELECT TOP (@MaxClergy) x.UserId, x.Name, x.Email, x.RoleId, r.Name AS RoleName
    FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, pa.Email, @PastorRoleId AS RoleId, 0 AS SortKey
          FROM dbo.Parish AS p
               INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
          WHERE p.Id = @ParishId AND p.IsDeleted = 0
          UNION ALL
          SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), u.Email, pc.RoleId, 1
          FROM dbo.ParishClergy AS pc
               INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0
          WHERE pc.ParishId = @ParishId) AS x
         INNER JOIN dbo.Role AS r ON r.Id = x.RoleId
    WHERE @CanReadClergy = 1
    ORDER BY x.SortKey, x.RoleId, x.Name, x.UserId;

    -- 5 the clusters: the mission parishes
    SELECT TOP (@MaxClusters) m.Id, m.Code, m.Name, m.Patron, m.City
    FROM dbo.Parish AS m
    WHERE @CanReadClusters = 1 AND m.MainParishId = @ParishId AND m.IsDeleted = 0
    ORDER BY m.Name, m.Id;

    -- 6 the recent sacraments. A staff caller (@OwnFamilyId NULL): the latest entries of the register by its list index. A caller of role 10: the latest
    --   entries of the live members of the own family, found through the member indexes of the registers (a handful of rows), never by reading the register.
    DECLARE @Sacraments TABLE (FeatureId int NOT NULL, Id int NOT NULL, Name nvarchar(250) NOT NULL, SacramentDate date NOT NULL, PRIMARY KEY (FeatureId, Id));
    DECLARE @OwnMembers TABLE (Id int NOT NULL PRIMARY KEY);
    IF @OwnFamilyId IS NOT NULL
        INSERT INTO @OwnMembers (Id) SELECT m.Id FROM Parish.Member AS m WHERE m.FamilyId = @OwnFamilyId AND m.IsDeleted = 0;

    IF @CanReadBaptisms = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 9, b.Id, LTRIM(RTRIM(b.FirstName + N' ' + b.LastName)), b.BaptismDate
        FROM Parish.Baptism AS b WHERE b.ParishId = @ParishId AND b.IsDeleted = 0 ORDER BY b.BaptismDate DESC, b.Id DESC;
    IF @CanReadBaptisms = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 9, b.Id, LTRIM(RTRIM(b.FirstName + N' ' + b.LastName)), b.BaptismDate
        FROM @OwnMembers AS o INNER JOIN Parish.Baptism AS b ON b.MemberId = o.Id AND b.MemberId IS NOT NULL AND b.IsDeleted = 0
        WHERE b.ParishId = @ParishId ORDER BY b.BaptismDate DESC, b.Id DESC;

    IF @CanReadEucharists = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 10, e.Id, LTRIM(RTRIM(e.FirstName + N' ' + e.LastName)), e.EucharistDate
        FROM Parish.Eucharist AS e WHERE e.ParishId = @ParishId AND e.IsDeleted = 0 ORDER BY e.EucharistDate DESC, e.Id DESC;
    IF @CanReadEucharists = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 10, e.Id, LTRIM(RTRIM(e.FirstName + N' ' + e.LastName)), e.EucharistDate
        FROM @OwnMembers AS o INNER JOIN Parish.Eucharist AS e ON e.MemberId = o.Id AND e.MemberId IS NOT NULL AND e.IsDeleted = 0
        WHERE e.ParishId = @ParishId ORDER BY e.EucharistDate DESC, e.Id DESC;

    IF @CanReadConfirmations = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 11, c.Id, LTRIM(RTRIM(c.FirstName + N' ' + c.LastName)), c.ConfirmationDate
        FROM Parish.Confirmation AS c WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 ORDER BY c.ConfirmationDate DESC, c.Id DESC;
    IF @CanReadConfirmations = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 11, c.Id, LTRIM(RTRIM(c.FirstName + N' ' + c.LastName)), c.ConfirmationDate
        FROM @OwnMembers AS o INNER JOIN Parish.Confirmation AS c ON c.MemberId = o.Id AND c.MemberId IS NOT NULL AND c.IsDeleted = 0
        WHERE c.ParishId = @ParishId ORDER BY c.ConfirmationDate DESC, c.Id DESC;

    IF @CanReadMatrimonies = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 12, x.Id,
               LTRIM(RTRIM(x.GroomFirstName + N' ' + x.GroomLastName)) + N' & ' + LTRIM(RTRIM(x.BrideFirstName + N' ' + x.BrideLastName)), x.MarriageDate
        FROM Parish.Matrimony AS x WHERE x.ParishId = @ParishId AND x.IsDeleted = 0 ORDER BY x.MarriageDate DESC, x.Id DESC;
    IF @CanReadMatrimonies = 1 AND @OwnFamilyId IS NOT NULL
    BEGIN
        -- the marriages whose groom or bride is of the own family, first (two seeks per member), then their rows
        DECLARE @OwnMarriages TABLE (Id int NOT NULL PRIMARY KEY);
        INSERT INTO @OwnMarriages (Id)
        SELECT g.Id FROM @OwnMembers AS o INNER JOIN Parish.Matrimony AS g ON g.GroomMemberId = o.Id AND g.GroomMemberId IS NOT NULL AND g.IsDeleted = 0
        UNION
        SELECT w.Id FROM @OwnMembers AS o INNER JOIN Parish.Matrimony AS w ON w.BrideMemberId = o.Id AND w.BrideMemberId IS NOT NULL AND w.IsDeleted = 0;

        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 12, x.Id,
               LTRIM(RTRIM(x.GroomFirstName + N' ' + x.GroomLastName)) + N' & ' + LTRIM(RTRIM(x.BrideFirstName + N' ' + x.BrideLastName)), x.MarriageDate
        FROM @OwnMarriages AS k INNER JOIN Parish.Matrimony AS x ON x.Id = k.Id
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
        ORDER BY x.MarriageDate DESC, x.Id DESC;
    END

    IF @CanReadAnointings = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 14, a.Id, LTRIM(RTRIM(a.FirstName + N' ' + a.LastName)), a.AnointingDate
        FROM Parish.AnointingOfTheSick AS a WHERE a.ParishId = @ParishId AND a.IsDeleted = 0 ORDER BY a.AnointingDate DESC, a.Id DESC;
    IF @CanReadAnointings = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 14, a.Id, LTRIM(RTRIM(a.FirstName + N' ' + a.LastName)), a.AnointingDate
        FROM @OwnMembers AS o INNER JOIN Parish.AnointingOfTheSick AS a ON a.MemberId = o.Id AND a.MemberId IS NOT NULL AND a.IsDeleted = 0
        WHERE a.ParishId = @ParishId ORDER BY a.AnointingDate DESC, a.Id DESC;

    IF @CanReadFunerals = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 15, fu.Id, LTRIM(RTRIM(fu.FirstName + N' ' + fu.LastName)), fu.DateOfDeath
        FROM Parish.Funeral AS fu WHERE fu.ParishId = @ParishId AND fu.IsDeleted = 0 ORDER BY fu.DateOfDeath DESC, fu.Id DESC;
    IF @CanReadFunerals = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 15, fu.Id, LTRIM(RTRIM(fu.FirstName + N' ' + fu.LastName)), fu.DateOfDeath
        FROM @OwnMembers AS o INNER JOIN Parish.Funeral AS fu ON fu.MemberId = o.Id AND fu.MemberId IS NOT NULL AND fu.IsDeleted = 0
        WHERE fu.ParishId = @ParishId ORDER BY fu.DateOfDeath DESC, fu.Id DESC;

    SELECT s.FeatureId, s.Id, s.Name, s.SacramentDate
    FROM @Sacraments AS s
    ORDER BY s.FeatureId, s.SacramentDate DESC, s.Id DESC;

    -- 7 the upcoming activities of every kind
    SELECT TOP (@MaxActivities) a.Id, a.ParentKind, a.ParentId,
           CASE a.ParentKind WHEN 0 THEN p.Name WHEN 5 THEN b.Name WHEN 6 THEN g.Name ELSE mi.Name END AS ParentName,
           a.Title, a.StartsAt, a.Status
    FROM Parish.Activity AS a
         INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId
         LEFT JOIN Parish.vw_Ministry AS mi ON a.ParentKind IN (1, 2, 4) AND mi.Id = a.ParentId AND mi.IsDeleted = 0
         LEFT JOIN Parish.BaseCommunity AS b ON a.ParentKind = 5 AND b.Id = a.ParentId AND b.IsDeleted = 0
         LEFT JOIN Parish.ParishProgram AS g ON a.ParentKind = 6 AND g.Id = a.ParentId AND g.IsDeleted = 0
    WHERE @CanReadActivities = 1 AND a.ParishId = @ParishId AND a.IsDeleted = 0 AND a.StartsAt >= @Today
      AND (a.ParentKind = 0 OR mi.Id IS NOT NULL OR b.Id IS NOT NULL OR g.Id IS NOT NULL)
    ORDER BY a.StartsAt, a.Id;
END
GO

-- 3 the mass requests: actions 5 and 8 rewritten for speed, actions 1 to 4, 6 and 7 as script 149
CREATE OR ALTER PROCEDURE Parish.usp_MassRequest_Manage
    @ActionId              int,
    @ParishId              int,
    @UserId                int           = NULL,
    @RoleId                int           = NULL,
    @Id                    int           = NULL,
    @ChurchId              int           = NULL,
    @RequesterKind         tinyint       = NULL,
    @FamilyId              int           = NULL,
    @MemberId              int           = NULL,
    @FirstName             nvarchar(100) = NULL,
    @LastName              nvarchar(100) = NULL,
    @Email                 nvarchar(255) = NULL,
    @Mobile                nvarchar(20)  = NULL,
    @DedicatedTo           nvarchar(100) = NULL,
    @Intention             nvarchar(100) = NULL,
    @FirstChoiceDate       date          = NULL,
    @SecondChoiceDate      date          = NULL,
    @AdditionalInformation nvarchar(255) = NULL,
    @Status                tinyint       = NULL,
    @PaymentAmount         decimal(18,2) = NULL,
    @DecisionReason        nvarchar(500) = NULL,
    @FromDate              date          = NULL,
    @ToDate                date          = NULL,
    @PageNumber            int           = 1,
    @PageSize              int           = 10,
    @Search                nvarchar(100) = NULL,
    @SortBy                nvarchar(50)  = NULL,
    @SortDescending        bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 6 AND (@Status IS NULL OR @Status NOT IN (2, 3))
        THROW 50002, N'Parish.usp_MassRequest_Manage: the decision must be 2 (approve) or 3 (reject).', 1;

    DECLARE @IsMember bit = CASE WHEN @RoleId = 10 THEN 1 ELSE 0 END, @OwnMemberId int, @OwnFamilyId int;

    -- The own member of a role 10 caller (UX_Member_UserId); -1 when the caller is not a member of the parish, so no row matches.
    IF @IsMember = 1
    BEGIN
        -- Two seeks: the member id from the filtered UX_Member_UserId (it covers Id; its IS NOT NULL is written out because a parameter alone does not match
        -- the filter), then the row by the key; the parish and the soft delete are checked on that one row.
        DECLARE @OwnParishId int, @OwnDeleted bit;
        SELECT @OwnMemberId = m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.UserId IS NOT NULL;

        SELECT @OwnFamilyId = m.FamilyId, @OwnParishId = m.ParishId, @OwnDeleted = m.IsDeleted FROM Parish.Member AS m WHERE m.Id = @OwnMemberId;

        IF @OwnMemberId IS NULL OR @OwnParishId <> @ParishId OR @OwnDeleted = 1
            SELECT @OwnMemberId = -1, @OwnFamilyId = NULL;
    END

    -- The existing request of an update, delete or decide: live, of the parish, and the caller's own for role 10.
    IF @ActionId IN (2, 3, 6)
    BEGIN
        IF @ActionId = 6 AND @IsMember = 1
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        DECLARE @CurrentStatus tinyint;
        SELECT @CurrentStatus = r.Status
        FROM Parish.MassRequest AS r
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0 AND (@IsMember = 0 OR r.MemberId = @OwnMemberId);

        IF @CurrentStatus IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @CurrentStatus <> 1
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        -- A role 10 caller always asks for the own member; the e-mail and mobile are then the member's.
        IF @IsMember = 1
        BEGIN
            IF @OwnMemberId = -1
            BEGIN
                SELECT -7 AS Result;
                RETURN;
            END

            SELECT @RequesterKind = 3, @MemberId = @OwnMemberId, @FamilyId = @OwnFamilyId, @Email = NULL, @Mobile = NULL;
        END

        SET @ChurchId = ISNULL(@ChurchId, @ParishId);
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = @ChurchId AND p.IsDeleted = 0 AND (p.Id = @ParishId OR p.MainParishId = @ParishId))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @RequesterKind = 2
        BEGIN
            SELECT @FamilyId = NULL, @MemberId = NULL, @FirstName = NULLIF(LTRIM(RTRIM(@FirstName)), N''), @LastName = NULLIF(LTRIM(RTRIM(@LastName)), N'');
            IF @FirstName IS NULL OR @LastName IS NULL
            BEGIN
                SELECT -6 AS Result;
                RETURN;
            END
        END
        ELSE IF @RequesterKind IN (1, 3)
        BEGIN
            DECLARE @MemberFamilyId int, @MemberFirstName nvarchar(100), @MemberLastName nvarchar(100), @MemberEmail nvarchar(255), @MemberMobile nvarchar(20);
            SELECT @MemberFamilyId = m.FamilyId, @MemberFirstName = m.FirstName, @MemberLastName = m.LastName, @MemberEmail = COALESCE(m.Email, u.Email),
                   @MemberMobile = m.Mobile
            FROM Parish.Member AS m
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
            WHERE m.Id = @MemberId AND m.ParishId = @ParishId AND m.IsDeleted = 0;

            IF @MemberFamilyId IS NULL
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            IF @RequesterKind = 1 AND @FamilyId IS NOT NULL AND @FamilyId <> @MemberFamilyId
            BEGIN
                SELECT -6 AS Result;
                RETURN;
            END

            SELECT @FamilyId = @MemberFamilyId, @FirstName = @MemberFirstName, @LastName = @MemberLastName,
                   @Email = COALESCE(NULLIF(LTRIM(RTRIM(@Email)), N''), @MemberEmail), @Mobile = COALESCE(NULLIF(LTRIM(RTRIM(@Mobile)), N''), @MemberMobile);
        END
        ELSE
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @SecondChoiceDate IS NOT NULL AND @SecondChoiceDate <= @FirstChoiceDate
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        SELECT @Email = NULLIF(LTRIM(RTRIM(@Email)), N''), @Mobile = NULLIF(LTRIM(RTRIM(@Mobile)), N'');
        IF @Email IS NULL OR @Mobile IS NULL
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @MemberId IS NOT NULL
               AND EXISTS (SELECT 1
                           FROM Parish.MassRequest AS r WITH (UPDLOCK, HOLDLOCK)
                           WHERE r.MemberId = @MemberId AND r.FirstChoiceDate = @FirstChoiceDate AND r.IsDeleted = 0 AND r.Status <> 3
                             AND (@ActionId = 1 OR r.Id <> @Id))
            BEGIN
                COMMIT TRANSACTION; -- nothing was written; a COMMIT (not a ROLLBACK) keeps an outer transaction of the caller open
                SELECT -99 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.MassRequest (ParishId, ChurchId, RequesterKind, FamilyId, MemberId, FirstName, LastName, Email, Mobile, DedicatedTo, Intention,
                                                FirstChoiceDate, SecondChoiceDate, AdditionalInformation, CreatedBy)
                VALUES (@ParishId, @ChurchId, @RequesterKind, @FamilyId, @MemberId, @FirstName, @LastName, @Email, @Mobile, @DedicatedTo, @Intention,
                        @FirstChoiceDate, @SecondChoiceDate, @AdditionalInformation, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.MassRequest
                SET ChurchId = @ChurchId, RequesterKind = @RequesterKind, FamilyId = @FamilyId, MemberId = @MemberId, FirstName = @FirstName, LastName = @LastName,
                    Email = @Email, Mobile = @Mobile, DedicatedTo = @DedicatedTo, Intention = @Intention, FirstChoiceDate = @FirstChoiceDate,
                    SecondChoiceDate = @SecondChoiceDate, AdditionalInformation = @AdditionalInformation, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND Status = 1 AND IsDeleted = 0;
            END

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.MassRequest SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND Status = 1 AND IsDeleted = 0;
        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -98 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT r.Id, r.ChurchId, c.Name AS ChurchName, r.RequesterKind, r.FamilyId, f.Name AS FamilyName, r.MemberId, r.FirstName, r.LastName, r.Email, r.Mobile,
               r.DedicatedTo, r.Intention, r.FirstChoiceDate, r.SecondChoiceDate, r.AdditionalInformation, r.Status, r.PaymentAmount, r.DecisionReason,
               r.CreatedAt AS RequestedAt, r.DecidedAt, NULLIF(LTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N'')), N'') AS DecidedByName
        FROM Parish.MassRequest AS r
             INNER JOIN dbo.Parish AS c ON c.Id = r.ChurchId
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0 AND (@IsMember = 0 OR r.MemberId = @OwnMemberId);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Like nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @FromAt datetime2(3) = CAST(@FromDate AS datetime2(3)), @ToAt datetime2(3) = CAST(DATEADD(DAY, 1, @ToDate) AS datetime2(3));
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        -- the rows found by a search or for a role 10 caller, with the filter and sort columns (so the page and the count read no other row)
        DECLARE @Found TABLE (Id int NOT NULL PRIMARY KEY, Status tinyint NOT NULL, ChurchId int NOT NULL, CreatedAt datetime2(3) NOT NULL, FirstChoiceDate date NOT NULL,
                              LastName nvarchar(100) NOT NULL, FirstName nvarchar(100) NOT NULL, Intention nvarchar(100) NOT NULL);

        IF @IsMember = 0 AND @Like IS NOT NULL
        BEGIN
            -- a search by staff: four prefix seeks of covering indexes (one per column) and their union, then the filters, the sort and the page on the rows
            -- found only; an OR over the columns would read every request of the parish (a UNION measured faster than four inserts that skip the rows found)
            INSERT INTO @Found (Id, Status, ChurchId, CreatedAt, FirstChoiceDate, LastName, FirstName, Intention)
            SELECT r.Id, r.Status, r.ChurchId, r.CreatedAt, r.FirstChoiceDate, r.LastName, r.FirstName, r.Intention FROM Parish.MassRequest AS r WHERE r.ParishId = @ParishId AND r.IsDeleted = 0 AND r.LastName LIKE @Like
            UNION
            SELECT r.Id, r.Status, r.ChurchId, r.CreatedAt, r.FirstChoiceDate, r.LastName, r.FirstName, r.Intention FROM Parish.MassRequest AS r WHERE r.ParishId = @ParishId AND r.IsDeleted = 0 AND r.FirstName LIKE @Like
            UNION
            SELECT r.Id, r.Status, r.ChurchId, r.CreatedAt, r.FirstChoiceDate, r.LastName, r.FirstName, r.Intention FROM Parish.MassRequest AS r WHERE r.ParishId = @ParishId AND r.IsDeleted = 0 AND r.DedicatedTo LIKE @Like
            UNION
            SELECT r.Id, r.Status, r.ChurchId, r.CreatedAt, r.FirstChoiceDate, r.LastName, r.FirstName, r.Intention FROM Parish.MassRequest AS r WHERE r.ParishId = @ParishId AND r.IsDeleted = 0 AND r.Intention LIKE @Like;
        END
        ELSE IF @IsMember = 1
        BEGIN
            -- a role 10 caller: the own requests (IX_MassRequest_MemberId, a handful of rows), the search on those rows
            INSERT INTO @Found (Id, Status, ChurchId, CreatedAt, FirstChoiceDate, LastName, FirstName, Intention)
            SELECT r.Id, r.Status, r.ChurchId, r.CreatedAt, r.FirstChoiceDate, r.LastName, r.FirstName, r.Intention
            FROM Parish.MassRequest AS r
            WHERE r.MemberId = @OwnMemberId AND r.IsDeleted = 0 AND r.ParishId = @ParishId
              AND (@Like IS NULL OR r.LastName LIKE @Like OR r.FirstName LIKE @Like OR r.DedicatedTo LIKE @Like OR r.Intention LIKE @Like);
        END

        IF @IsMember = 1 OR @Like IS NOT NULL
        BEGIN
            -- the rows found: the filters, the sort and (below) the count on them alone
            INSERT INTO @Page (Id)
            SELECT r.Id
            FROM @Found AS r
            WHERE (@Status IS NULL OR r.Status = @Status)
              AND (@ChurchId IS NULL OR r.ChurchId = @ChurchId)
              AND (@FromAt IS NULL OR r.CreatedAt >= @FromAt)
              AND (@ToAt IS NULL OR r.CreatedAt < @ToAt)
            ORDER BY CASE WHEN @SortBy = N'firstChoiceDate' AND @SortDescending = 0 THEN r.FirstChoiceDate END ASC,
                     CASE WHEN @SortBy = N'firstChoiceDate' AND @SortDescending = 1 THEN r.FirstChoiceDate END DESC,
                     CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 0 THEN r.LastName END ASC,
                     CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 0 THEN r.FirstName END ASC,
                     CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 1 THEN r.LastName END DESC,
                     CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 1 THEN r.FirstName END DESC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.Status END ASC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.Status END DESC,
                     CASE WHEN @SortBy = N'intention' AND @SortDescending = 0 THEN r.Intention END ASC,
                     CASE WHEN @SortBy = N'intention' AND @SortDescending = 1 THEN r.Intention END DESC,
                     CASE WHEN @SortBy = N'requestedAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                     r.CreatedAt DESC,
                     r.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        END
        ELSE
        BEGIN
            -- staff without a search: the filters on the parish's rows (IX_MassRequest_List by request date, IX_MassRequest_Status by status and request
            -- date); OPTION (RECOMPILE) folds the unused filters and the sort to the index order (here and in the count below, which is therefore a result set:
            -- the values are not embedded into a statement that assigns a variable)
            INSERT INTO @Page (Id)
            SELECT r.Id
            FROM Parish.MassRequest AS r
            WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
              AND (@Status IS NULL OR r.Status = @Status)
              AND (@ChurchId IS NULL OR r.ChurchId = @ChurchId)
              AND (@FromAt IS NULL OR r.CreatedAt >= @FromAt)
              AND (@ToAt IS NULL OR r.CreatedAt < @ToAt)
            ORDER BY CASE WHEN @SortBy = N'firstChoiceDate' AND @SortDescending = 0 THEN r.FirstChoiceDate END ASC,
                     CASE WHEN @SortBy = N'firstChoiceDate' AND @SortDescending = 1 THEN r.FirstChoiceDate END DESC,
                     CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 0 THEN r.LastName END ASC,
                     CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 0 THEN r.FirstName END ASC,
                     CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 1 THEN r.LastName END DESC,
                     CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 1 THEN r.FirstName END DESC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.Status END ASC,
                     CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.Status END DESC,
                     CASE WHEN @SortBy = N'intention' AND @SortDescending = 0 THEN r.Intention END ASC,
                     CASE WHEN @SortBy = N'intention' AND @SortDescending = 1 THEN r.Intention END DESC,
                     CASE WHEN @SortBy = N'requestedAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                     r.CreatedAt DESC,
                     r.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        END

        SELECT r.Id, r.ChurchId, c.Name AS ChurchName, r.RequesterKind, r.FamilyId, f.Name AS FamilyName, r.MemberId, r.FirstName, r.LastName, r.Email, r.Mobile,
               r.DedicatedTo, r.Intention, r.FirstChoiceDate, r.SecondChoiceDate, r.Status, r.PaymentAmount, r.DecisionReason, r.CreatedAt AS RequestedAt,
               r.DecidedAt
        FROM @Page AS pg
             INNER JOIN Parish.MassRequest AS r ON r.Id = pg.Id
             INNER JOIN dbo.Parish AS c ON c.Id = r.ChurchId
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
        ORDER BY pg.RowNo;

        IF @IsMember = 1 OR @Like IS NOT NULL
            SELECT COUNT(1) AS TotalCount
            FROM @Found AS r
            WHERE (@Status IS NULL OR r.Status = @Status)
              AND (@ChurchId IS NULL OR r.ChurchId = @ChurchId)
              AND (@FromAt IS NULL OR r.CreatedAt >= @FromAt)
              AND (@ToAt IS NULL OR r.CreatedAt < @ToAt);
        ELSE
            SELECT COUNT(1) AS TotalCount
            FROM Parish.MassRequest AS r
            WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
              AND (@Status IS NULL OR r.Status = @Status)
              AND (@ChurchId IS NULL OR r.ChurchId = @ChurchId)
              AND (@FromAt IS NULL OR r.CreatedAt >= @FromAt)
              AND (@ToAt IS NULL OR r.CreatedAt < @ToAt)
            OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        UPDATE Parish.MassRequest
        SET Status = @Status, PaymentAmount = CASE WHEN @Status = 2 THEN @PaymentAmount END, DecisionReason = CASE WHEN @Status = 3 THEN @DecisionReason END,
            DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME(), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND Status = 1 AND IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END

        SELECT 1 AS Result, r.Email, r.FirstName, r.LastName, r.Intention, r.DedicatedTo, r.FirstChoiceDate, r.SecondChoiceDate, c.Name AS ChurchName,
               r.PaymentAmount, r.DecisionReason
        FROM Parish.MassRequest AS r
             INNER JOIN dbo.Parish AS c ON c.Id = r.ChurchId
        WHERE r.Id = @Id;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT p.Id, p.Name
        FROM dbo.Parish AS p
        WHERE p.IsDeleted = 0 AND (p.Id = @ParishId OR p.MainParishId = @ParishId)
        ORDER BY CASE WHEN p.Id = @ParishId THEN 0 ELSE 1 END, p.Name, p.Id;

        SELECT m.Id AS MemberId, m.FamilyId, f.Name AS FamilyName, m.FirstName, m.LastName, COALESCE(m.Email, u.Email) AS Email, m.Mobile
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
        WHERE @IsMember = 1 AND m.Id = @OwnMemberId;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @MemberLike nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Hits TABLE (Id int NOT NULL PRIMARY KEY);
        DECLARE @Families TABLE (Id int NOT NULL PRIMARY KEY);

        IF @IsMember = 1
        BEGIN
            -- no lookup for a role 10 caller: an empty page and a count of 0, as before
            SELECT m.Id, m.Code, m.FirstName, m.LastName, m.FamilyId, f.Name AS FamilyName, COALESCE(m.Email, u.Email) AS Email, m.Mobile
            FROM Parish.Member AS m
                 INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
            WHERE 1 = 0;

            SELECT 0 AS TotalCount;
            RETURN;
        END

        IF @MemberLike IS NULL
        BEGIN
            -- no search: the ordered seek of IX_Member_List (ParishId, LastName, FirstName, then the key)
            SELECT m.Id, m.Code, m.FirstName, m.LastName, m.FamilyId, f.Name AS FamilyName, COALESCE(m.Email, u.Email) AS Email, m.Mobile
            FROM Parish.Member AS m
                 INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
            WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
            ORDER BY m.LastName, m.FirstName, m.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT COUNT(1) AS TotalCount
            FROM Parish.Member AS m
            WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0;
            RETURN;
        END

        -- A search is three prefix seeks (the last name by IX_Member_List, the code by UX_Member_ParishId_Code, the family name by IX_Family_List and
        -- IX_Member_FamilyId) whose union is then paged; an OR over the columns would read every member of the parish. Separate statements, each a fixed
        -- seek whose plan is cached (script 149 recompiled one union of the three on every call, most of its time): the families matched first, then their
        -- members by IX_Member_FamilyId.
        INSERT INTO @Hits (Id)
        SELECT m.Id FROM Parish.Member AS m WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.LastName LIKE @MemberLike;

        INSERT INTO @Hits (Id)
        SELECT m.Id
        FROM Parish.Member AS m
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.Code LIKE @MemberLike
          AND NOT EXISTS (SELECT 1 FROM @Hits AS h WHERE h.Id = m.Id);

        INSERT INTO @Families (Id)
        SELECT f.Id FROM Parish.Family AS f WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND f.Name LIKE @MemberLike;

        INSERT INTO @Hits (Id)
        SELECT m.Id
        FROM @Families AS fm
             INNER JOIN Parish.Member AS m ON m.FamilyId = fm.Id AND m.IsDeleted = 0
        WHERE NOT EXISTS (SELECT 1 FROM @Hits AS h WHERE h.Id = m.Id);

        SELECT m.Id, m.Code, m.FirstName, m.LastName, m.FamilyId, f.Name AS FamilyName, COALESCE(m.Email, u.Email) AS Email, m.Mobile
        FROM @Hits AS h
             INNER JOIN Parish.Member AS m ON m.Id = h.Id
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
        ORDER BY m.LastName, m.FirstName, m.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount
        FROM @Hits AS h
             INNER JOIN Parish.Member AS m ON m.Id = h.Id
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_MassRequest_Manage: unknown @ActionId.', 1;
END
GO
