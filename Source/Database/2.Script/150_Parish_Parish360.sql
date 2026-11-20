-- The Parish 360 View of the Parish portal (owner decision O5 of Doc/Migration/OptionCDioceseApi/03-implementation-plan.md section 1; Parish phase 14 step
-- P14-C; menu 111 /parish-360 of script 148): a read-only summary of the signed-in parish. New, there is no legacy page.
--
-- Parish.fn_ParishCounts (@ParishId): an inline table-valued function, one row with the counts of the live rows of the parish: MissionParishes (dbo.Parish of
--   which it is the main parish), Families, Members (not archived), Councils, Associations, Communities, BaseCommunities, Programs (Parish.ParishProgram),
--   Institutions. The one definition of these figures: the dashboard (Parish.usp_Dashboard_Get, below) and the 360 View read it, so the two pages always agree.
--   Inline, so each caller's plan reads only the counts it uses.
--
-- Parish.usp_Dashboard_Get: a new version of the procedure of script 105 whose tiles (result set 3) read Parish.fn_ParishCounts instead of their own subqueries.
--   Parameters, result sets and rows are unchanged (checked on Development before and after: the same rows for every role). A re-run of script 105 restores
--   the former text, which answers the same rows.
--
-- Parish.usp_Parish360_Get (@ParishId, @UserId, @RoleId the token's; a distinct job, no @ActionId): seven result sets, always all answered (empty when the
--   parish is gone or the role may not read the section). A right is the parish row of Parish.ModuleRight, else the default row, Read/Write 1 or Read Only 2,
--   of an active feature (the rule of Parish.usp_ModuleRight_GetAccess and of the dashboard). Names of people are sent only with the right on their page
--   (plan section 4.3: role 10 Member gets this page but not the registers or the people lists); the counts are sent to every caller of the page.
--   1 the parish header: the columns of the dashboard header (name, patron, address, diocese, vicariate, dates, phone, e-mail, pastor with e-mail and mobile,
--     logo file name);
--   2 the access row: CanReadClergy (101 Our Pastors), CanReadClusters (34 Cluster), CanReadActivities (98), CanReadBaptisms (9), CanReadEucharists (10),
--     CanReadConfirmations (11), CanReadMatrimonies (12), CanReadAnointings (14), CanReadFunerals (15);
--   3 the counts: the row of Parish.fn_ParishCounts;
--   4 the clergy (with 101): the pastor first, then dbo.ParishClergy by role and name (the rows of the Our Pastors page, Parish.usp_ParishProfile_Manage 5),
--     at most 20;
--   5 the clusters (with 34): the mission parishes (Id, Code, Name, Patron, City) by name, at most 10;
--   6 the recent sacraments: for each register the caller may read, its 5 latest live entries (FeatureId of the register, Id, Name, SacramentDate: the
--     baptism, first communion, confirmation, marriage, anointing date or the date of death); a caller of role 10 gets only the entries of the members of the
--     own family, as the register procedures of scripts 076 to 079 answer such a caller (found from the live members of that family through the member
--     indexes of the registers, never by reading the register); ordered by register, then latest first;
--   7 the upcoming activities (with 98): the next 5 activities of every kind starting today or later (server clock), activities of a deleted parent left out
--     (the rule of the calendar, Parish.usp_Activity_Manage 7), with the parent kind, id and name, the title, the start and the status.
-- The schools of the parish (legacy OptionC Diocese API, reached only through the Diocese API forwarder) are not part of this page yet (phase 14 PHASE.md,
--   open item).
-- Depends on: 013_dbo_Parish.sql, 054_Parish_ModuleFeature.sql, 061_Parish_ChurchProfile.sql, 064_Parish_People.sql, 074_Parish_Institution.sql,
--   076 to 079 (the registers), 084_Parish_BaseCommunityProgram.sql, 085_Parish_Activity.sql, 100_Parish_MinistryTables.sql, 105_Parish_Dashboard.sql,
--   148_Parish_ModuleFeature_OwnerMenu.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on (no new index): PK_Parish, IX_Parish_MainParishId, UX_ModuleRight_ParishId_RoleId_FeatureId, UX_Member_UserId, the list indexes of
--   Parish.Family, Parish.Member, Parish.Council, Parish.Association, Parish.Community, Parish.BaseCommunity, Parish.ParishProgram, Parish.Institution (ParishId
--   first), IX_{Register}_List (ParishId, date DESC, Id DESC) of the six registers, UX_{Register}_MemberId, IX_Matrimony_GroomMemberId and
--   IX_Matrimony_BrideMemberId (the role 10 path), IX_Member_FamilyId, IX_Activity_Calendar (ParishId, StartsAt).
-- Plan check (2026-11-19, Source/Tests/Database/Parish/phase-14-owner-menu-mass-requests/db-plan-150-parish360.sql: one parish with 100,000 families,
--   100,000 members, 100,000 baptisms, 100,000 marriages and 100,000 activities inserted and rolled back; after a warm-up call): a staff role 2,955 logical
--   reads in all, 62 to 78 ms (the counts 398 Family + 2,336 Member pages, as the dashboard; each register 3 to 6, the activities 5, the rights 36); role 10
--   with Read Only on Baptism and Matrimony and no own entry 2,923 reads, 79 ms (the own-family baptisms 2, marriages 5). A first version that filtered the
--   register rows by the own family read 601,378 Matrimony pages (1.8 s): hence the member-first statements of result set 6.
-- Row check: db-test-150-parish360.sql in the same folder (staff, role 10 without and with register rights, a parish that does not exist).

CREATE OR ALTER FUNCTION Parish.fn_ParishCounts (@ParishId int)
RETURNS TABLE
AS
RETURN
(
    SELECT (SELECT COUNT(1) FROM dbo.Parish AS mp WHERE mp.MainParishId = @ParishId AND mp.IsDeleted = 0) AS MissionParishes,
           (SELECT COUNT(1) FROM Parish.Family AS f WHERE f.ParishId = @ParishId AND f.IsDeleted = 0) AS Families,
           (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0) AS Members,
           (SELECT COUNT(1) FROM Parish.Council AS co WHERE co.ParishId = @ParishId AND co.IsDeleted = 0) AS Councils,
           (SELECT COUNT(1) FROM Parish.Association AS a WHERE a.ParishId = @ParishId AND a.IsDeleted = 0) AS Associations,
           (SELECT COUNT(1) FROM Parish.Community AS cm WHERE cm.ParishId = @ParishId AND cm.IsDeleted = 0) AS Communities,
           (SELECT COUNT(1) FROM Parish.BaseCommunity AS b WHERE b.ParishId = @ParishId AND b.IsDeleted = 0) AS BaseCommunities,
           (SELECT COUNT(1) FROM Parish.ParishProgram AS g WHERE g.ParishId = @ParishId AND g.IsDeleted = 0) AS Programs,
           (SELECT COUNT(1) FROM Parish.Institution AS i WHERE i.ParishId = @ParishId AND i.IsDeleted = 0) AS Institutions
);
GO

CREATE OR ALTER PROCEDURE Parish.usp_Dashboard_Get
    @ParishId int,
    @UserId   int,
    @RoleId   int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(SYSDATETIME() AS date);
    DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0) THEN 1 ELSE 0 END;
    DECLARE @SeesAllCards bit = CASE WHEN @RoleId IN (1, 6) THEN 1 ELSE 0 END;
    DECLARE @MaxCards int = 5, @MaxMinistries int = 10, @MaxInstitutions int = 10;

    -- The features the role may read among those the dashboard shows.
    DECLARE @Readable TABLE (FeatureId int NOT NULL PRIMARY KEY);
    INSERT INTO @Readable (FeatureId)
    SELECT f.Id
    FROM Parish.ModuleFeature AS f
         LEFT JOIN Parish.ModuleRight AS pr ON pr.FeatureId = f.Id AND pr.ParishId = @ParishId AND pr.RoleId = @RoleId
         LEFT JOIN Parish.ModuleRight AS dr ON dr.FeatureId = f.Id AND dr.ParishId IS NULL AND dr.RoleId = @RoleId
    WHERE @Found = 1
      AND f.Id IN (5, 6, 18, 21, 34, 40, 42, 43, 100)
      AND f.IsActive = 1
      AND COALESCE(pr.AccessRight, dr.AccessRight) IN (1, 2);

    -- 1 the parish header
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
    SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 21) THEN 1 ELSE 0 END AS bit) AS CanReadAnnouncements,
           CAST(CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 18) THEN 1 ELSE 0 END AS bit) AS CanReadConnectCards,
           CAST(CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 40) THEN 1 ELSE 0 END AS bit) AS CanReadCouncils,
           CAST(CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 42) THEN 1 ELSE 0 END AS bit) AS CanReadAssociations,
           CAST(CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 100) THEN 1 ELSE 0 END AS bit) AS CanReadInstitutions
    WHERE @Found = 1;

    -- 3 the tiles, in the order of the page (the counts of Parish.fn_ParishCounts)
    SELECT t.FeatureId, t.Total
    FROM Parish.fn_ParishCounts(@ParishId) AS n
         CROSS APPLY (VALUES (34, 1, n.MissionParishes), (5, 2, n.Families), (6, 3, n.Members), (40, 4, n.Councils), (42, 5, n.Associations),
                             (43, 6, n.Communities), (100, 7, n.Institutions)) AS t (FeatureId, SortOrder, Total)
         INNER JOIN @Readable AS r ON r.FeatureId = t.FeatureId
    ORDER BY t.SortOrder;

    -- 4 the banners
    SELECT b.Id, b.OriginalFileName, b.SortOrder
    FROM Parish.BannerImage AS b
    WHERE @Found = 1 AND b.ParishId = @ParishId
    ORDER BY b.SortOrder, b.Id;

    -- 5 the current connect cards the caller may see
    SELECT TOP (@MaxCards) c.Id, c.TypeId, c.Name, c.DateFrom, c.DateTo, c.Link
    FROM Parish.ConnectCard AS c
    WHERE EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 18)
      AND c.ParishId = @ParishId AND c.IsDeleted = 0 AND c.DateFrom <= @Today AND c.DateTo >= @Today
      AND (@SeesAllCards = 1 OR c.CreatedBy = @UserId
           OR EXISTS (SELECT 1 FROM Parish.ConnectCardAudience AS a WHERE a.CardId = c.Id AND a.RoleId = @RoleId))
    ORDER BY c.DateFrom DESC, c.Id DESC;

    -- 6 the councils and associations with their active members
    SELECT x.Kind, x.Id, x.Name, x.MemberCount
    FROM (SELECT TOP (@MaxMinistries) CAST(1 AS tinyint) AS Kind, co.Id, co.Name,
                 (SELECT COUNT(1) FROM Parish.CouncilMember AS cm WHERE cm.CouncilId = co.Id AND cm.IsDeleted = 0 AND cm.Status = 1) AS MemberCount
          FROM Parish.Council AS co
          WHERE EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 40) AND co.ParishId = @ParishId AND co.IsDeleted = 0
          ORDER BY co.Name, co.Id) AS x
    UNION ALL
    SELECT y.Kind, y.Id, y.Name, y.MemberCount
    FROM (SELECT TOP (@MaxMinistries) CAST(2 AS tinyint) AS Kind, a.Id, a.Name,
                 (SELECT COUNT(1) FROM Parish.AssociationMember AS am WHERE am.AssociationId = a.Id AND am.IsDeleted = 0 AND am.Status = 1) AS MemberCount
          FROM Parish.Association AS a
          WHERE EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 42) AND a.ParishId = @ParishId AND a.IsDeleted = 0
          ORDER BY a.Name, a.Id) AS y
    ORDER BY Kind, Name, Id;

    -- 7 the institutions
    SELECT TOP (@MaxInstitutions) i.Id, i.Name, i.EstablishedOn
    FROM Parish.Institution AS i
    WHERE EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 100) AND i.ParishId = @ParishId AND i.IsDeleted = 0
    ORDER BY i.Name, i.Id;
END
GO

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
    -- A caller of role 10 sees only the register entries of the members of the own family (-1: no member row, so none), as the register procedures.
    DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;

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
