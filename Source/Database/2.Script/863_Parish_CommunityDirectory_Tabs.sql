-- =============================================================================================================
-- Script      : 863_Parish_CommunityDirectory_Tabs.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Community Directory, the tabs of the design (owner request 2026-12-10): Parish, Members, Ministries, Parish Staff, Parish Council, School,
--               Groups, and the search across the directory. Replaces Parish.usp_CommunityDirectory_Get of script 860 (actions 1 to 4 unchanged, except the
--               @Letter filter of action 2 and the FullName column of action 3) and adds actions 5 to 10. Read only; the parish is the token's.
--               (Numbered 863: 861 and 862 are used by a stream that is not pushed yet.)
-- Objects     :
--   Parish.usp_CommunityDirectory_Get   ActionIds (DefaultNumber One to Ten; any other value: THROW 50001)
--     1 summary   as script 860.
--     2 families  as script 860, plus @Letter (one letter: only the families whose name starts with it).
--     3 staff     as script 860, plus FullName (First Last) for the staff cards.
--     4 ministries as script 860.
--     5 parish    three result sets: the parish (name, patron, diocese, deanery, address, phones, e-mail, website); the parish priest and the clergy (name,
--                 role); the recurring Mass times (ScheduleDate NULL: type, days, time, place, language, note).
--     6 councils  two result sets: the active councils (Id, Name, Description, EstablishedOn); their active members (CouncilId, Name, RoleName, DateFrom,
--                 DateTo), the management roles in their order, then the name.
--     7 meetings  the meetings of the councils: the next 6 from now (IsUpcoming 1) and the last 6 before now (IsUpcoming 0).
--     8 school    two result sets: the active schools of the parish (institution types 1 Elementary School and 2 High School, located in, sponsored by or
--                 linked to the parish); the active staff of those schools (InstitutionId, Name, RoleName, Email, Phone).
--     9 search    one page across families, staff, associations, councils and communities whose name matches @Search (contains), then the total count.
--                 Columns: ResultType (family, staff, association, council, community), Id, Name, Detail. Sorted by the name, then the type and Id.
--    10 letters   the first letters of the live family names (for the A to Z buttons).
-- Indexes     : as script 860; council members by MinistryId, meetings by MinistryId, institutions by the parish links of script 620.
-- Plan check  : not run at 100,000 rows (each list is bounded by one parish).
-- Depends on  : 006_dbo_Vicariate.sql, 013_dbo_Parish.sql, 086_Parish_Meeting.sql, 100_Parish_MinistryTables.sql, 620_dbo_Institution.sql,
--               621_Institution_JobRole.sql, the Mass schedule tables, 860_Parish_CommunityDirectory.sql.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_CommunityDirectory_Get
    @ActionId        int,
    @ParishId        int,
    @Kind            tinyint        = NULL,
    @Letter          nchar(1)       = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                                ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @LetterPattern nvarchar(2) = CASE WHEN @Letter LIKE N'[A-Za-z]' THEN @Letter + N'%' END;
    DECLARE @DirectorRoleId int = 1, @CouncilKind tinyint = 2, @PastorRoleId int = 6, @ParishPriestLabel nvarchar(50) = N'Parish Priest',
            @MeetingCount int = 6, @Now datetime2 = SYSUTCDATETIME();
    DECLARE @LiveParish bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;
    SET @SortDescending = ISNULL(@SortDescending, 0);

    IF @ActionId = 1
    BEGIN
        SELECT (SELECT COUNT(1) FROM Parish.Family AS f WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND @LiveParish = 1) AS FamilyCount,
               (SELECT COUNT(1) FROM Parish.Member AS m INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND m.IsDeleted = 0 AND m.IsArchived = 0 AND @LiveParish = 1) AS MemberCount,
               (SELECT COUNT(1) FROM Parish.Staff AS s INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
                WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0 AND u.IsDeleted = 0 AND @LiveParish = 1) AS StaffCount,
               (SELECT COUNT(1) FROM Parish.Association AS a WHERE a.ParishId = @ParishId AND a.IsDeleted = 0 AND @LiveParish = 1) AS AssociationCount,
               (SELECT COUNT(1) FROM Parish.Council AS c WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND @LiveParish = 1) AS CouncilCount,
               (SELECT COUNT(1) FROM Parish.Community AS c WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND @LiveParish = 1) AS CommunityCount;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Families TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Families (Id)
        SELECT f.Id
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND @LiveParish = 1
          AND (@LetterPattern IS NULL OR f.Name LIKE @LetterPattern)
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR f.HomePhone LIKE @SearchPattern OR f.Email LIKE @SearchPattern
               OR f.City LIKE @SearchPattern OR ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N'') LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN f.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN f.Code END DESC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 0 THEN h.LastName END ASC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 1 THEN h.LastName END DESC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN f.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN f.City END DESC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 0 THEN (SELECT COUNT(1) FROM Parish.Member AS sc WHERE sc.FamilyId = f.Id AND sc.IsDeleted = 0 AND sc.IsArchived = 0) END ASC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 1 THEN (SELECT COUNT(1) FROM Parish.Member AS sc WHERE sc.FamilyId = f.Id AND sc.IsDeleted = 0 AND sc.IsArchived = 0) END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN f.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN f.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN f.Name END DESC,
                 f.Name ASC,
                 f.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT f.Id, f.Code, f.Name, NULLIF(LTRIM(RTRIM(ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N''))), N',') AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount,
               f.HomePhone, f.Email, f.City, st.Name AS StateName, f.IsActive
        FROM @Families AS pg
             INNER JOIN Parish.Family AS f ON f.Id = pg.Id
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             LEFT JOIN dbo.State AS st ON st.Id = f.StateId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND @LiveParish = 1
          AND (@LetterPattern IS NULL OR f.Name LIKE @LetterPattern)
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR f.HomePhone LIKE @SearchPattern OR f.Email LIKE @SearchPattern
               OR f.City LIKE @SearchPattern OR ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N'') LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @Staff TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, UserId int NOT NULL);

        INSERT INTO @Staff (UserId)
        SELECT s.UserId
        FROM Parish.Staff AS s
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
             LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0 AND u.IsDeleted = 0 AND @LiveParish = 1
          AND (@SearchPattern IS NULL OR s.Code LIKE @SearchPattern OR ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N'') LIKE @SearchPattern
               OR r.Name LIKE @SearchPattern OR ISNULL(s.ContactEmail, u.Email) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN s.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN s.Code END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN ISNULL(s.ContactEmail, u.Email) END ASC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN ISNULL(s.ContactEmail, u.Email) END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN u.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN u.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 u.LastName ASC,
                 u.FirstName ASC,
                 s.UserId ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT s.UserId, s.Code, LTRIM(RTRIM(ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N''))) AS Name,
               LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS FullName, r.Name AS RoleName,
               ISNULL(s.ContactEmail, u.Email) AS Email, u.IsActive
        FROM @Staff AS pg
             INNER JOIN Parish.Staff AS s ON s.UserId = pg.UserId
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
             LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Staff AS s
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
             LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0 AND u.IsDeleted = 0 AND @LiveParish = 1
          AND (@SearchPattern IS NULL OR s.Code LIKE @SearchPattern OR ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N'') LIKE @SearchPattern
               OR r.Name LIKE @SearchPattern OR ISNULL(s.ContactEmail, u.Email) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        DECLARE @Ministries TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Ministries (Id)
        SELECT g.Id
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0 AND @LiveParish = 1
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR g.Description LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 0 THEN (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.Kind = g.Kind AND sm.IsDeleted = 0 AND sm.Status = 1) END ASC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 1 THEN (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.Kind = g.Kind AND sm.IsDeleted = 0 AND sm.Status = 1) END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Kind, g.Name, g.Description, g.EstablishedOn, g.IsActive,
               (SELECT STRING_AGG(COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName), N'; ')
                FROM Parish.vw_MinistryMember AS m
                     LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.MinistryId = g.Id AND m.Kind = g.Kind AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS LeaderNames,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS m WHERE m.MinistryId = g.Id AND m.Kind = g.Kind AND m.IsDeleted = 0 AND m.Status = 1) AS MemberCount
        FROM @Ministries AS pg
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = pg.Id AND g.Kind = @Kind
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0 AND @LiveParish = 1
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR g.Description LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT p.Id, p.Name, p.Patron, d.Name AS DioceseName, v.Name AS VicariateName, p.AddressLine1, p.AddressLine2, p.City, s.Name AS StateName, p.ZipCode,
               p.Landline, p.Mobile, p.Email, p.Website
        FROM dbo.Parish AS p
             INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
             LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0
             LEFT JOIN dbo.State AS s ON s.Id = p.StateId
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;

        -- The parish priest first, then the clergy by role and name; names and roles only.
        SELECT x.UserId AS Id, x.Name, CASE WHEN x.IsParishPriest = 1 THEN @ParishPriestLabel ELSE r.Name END AS RoleName
        FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, @PastorRoleId AS RoleId, CAST(1 AS bit) AS IsParishPriest
              FROM dbo.Parish AS p
                   INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
              WHERE p.Id = @ParishId AND p.IsDeleted = 0
              UNION ALL
              SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), pc.RoleId, CAST(0 AS bit)
              FROM dbo.ParishClergy AS pc
                   INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0
              WHERE pc.ParishId = @ParishId AND @LiveParish = 1) AS x
             INNER JOIN dbo.Role AS r ON r.Id = x.RoleId
        ORDER BY x.IsParishPriest DESC, x.RoleId, x.Name, x.UserId;

        -- The recurring Mass times (no date), one row per time.
        SELECT mt.Id, t.Name AS TypeName,
               (SELECT STRING_AGG(md.Name, N', ') WITHIN GROUP (ORDER BY md.Id) FROM Parish.MassScheduleDay AS sd INNER JOIN Parish.MassDay AS md ON md.Id = sd.DayId
                WHERE sd.ScheduleId = ms.Id) AS Days,
               mt.StartsAt, mp.Name AS PlaceName, l.Name AS LanguageName, mt.Note
        FROM Parish.MassSchedule AS ms
             INNER JOIN Parish.MassType AS t ON t.Id = ms.TypeId
             INNER JOIN Parish.MassScheduleTime AS mt ON mt.ScheduleId = ms.Id
             INNER JOIN Parish.MassPlace AS mp ON mp.Id = mt.PlaceId
             INNER JOIN dbo.Language AS l ON l.Id = mt.LanguageId
        WHERE ms.ParishId = @ParishId AND ms.IsDeleted = 0 AND ms.ScheduleDate IS NULL AND @LiveParish = 1
        ORDER BY ms.TypeId, (SELECT MIN(sd.DayId) FROM Parish.MassScheduleDay AS sd WHERE sd.ScheduleId = ms.Id), mt.StartsAt, ms.Id, mt.RowNo;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Name, c.Description, c.EstablishedOn
        FROM Parish.vw_Ministry AS c
        WHERE c.ParishId = @ParishId AND c.Kind = @CouncilKind AND c.IsDeleted = 0 AND c.IsActive = 1 AND @LiveParish = 1
        ORDER BY c.Name, c.Id;

        SELECT m.Id, m.MinistryId AS CouncilId,
               COALESCE(pm.FirstName + N' ' + pm.LastName, rp.FirstName + N' ' + rp.LastName, u.FirstName + N' ' + u.LastName) AS Name,
               mr.Name AS RoleName, m.DateFrom, m.DateTo
        FROM Parish.vw_Ministry AS c
             INNER JOIN Parish.vw_MinistryMember AS m ON m.MinistryId = c.Id AND m.Kind = c.Kind AND m.IsDeleted = 0 AND m.Status = 1
             LEFT JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE c.ParishId = @ParishId AND c.Kind = @CouncilKind AND c.IsDeleted = 0 AND c.IsActive = 1 AND @LiveParish = 1
        ORDER BY c.Name, c.Id, ISNULL(mr.SortOrder, 255), COALESCE(pm.LastName, rp.LastName, u.LastName), m.Id;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT x.Id, x.CouncilName, x.Name, x.Venue, x.StartsAt, x.IsUpcoming
        FROM (SELECT u.Id, u.CouncilName, u.Name, u.Venue, u.StartsAt, u.IsUpcoming
              FROM (SELECT TOP (@MeetingCount) mt.Id, c.Name AS CouncilName, mt.Name, mt.Venue, mt.StartsAt, CAST(1 AS bit) AS IsUpcoming
                    FROM Parish.Meeting AS mt
                         INNER JOIN Parish.Council AS c ON c.Id = mt.MinistryId AND c.IsDeleted = 0
                    WHERE c.ParishId = @ParishId AND mt.IsDeleted = 0 AND mt.StartsAt >= @Now AND @LiveParish = 1
                    ORDER BY mt.StartsAt, mt.Id) AS u
              UNION ALL
              SELECT p.Id, p.CouncilName, p.Name, p.Venue, p.StartsAt, p.IsUpcoming
              FROM (SELECT TOP (@MeetingCount) mt.Id, c.Name AS CouncilName, mt.Name, mt.Venue, mt.StartsAt, CAST(0 AS bit) AS IsUpcoming
                    FROM Parish.Meeting AS mt
                         INNER JOIN Parish.Council AS c ON c.Id = mt.MinistryId AND c.IsDeleted = 0
                    WHERE c.ParishId = @ParishId AND mt.IsDeleted = 0 AND mt.StartsAt < @Now AND @LiveParish = 1
                    ORDER BY mt.StartsAt DESC, mt.Id DESC) AS p) AS x
        ORDER BY x.IsUpcoming DESC, CASE WHEN x.IsUpcoming = 1 THEN x.StartsAt END ASC, x.StartsAt DESC, x.Id;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Schools TABLE (Id int NOT NULL PRIMARY KEY);

        INSERT INTO @Schools (Id)
        SELECT i.Id
        FROM dbo.Institution AS i
        WHERE i.IsDeleted = 0 AND i.IsActive = 1 AND i.InstitutionTypeId IN (1, 2) AND @LiveParish = 1
          AND (i.LocatedInParishId = @ParishId OR i.SponsorParishId = @ParishId
               OR EXISTS (SELECT 1 FROM dbo.InstitutionParish AS ip WHERE ip.InstitutionId = i.Id AND ip.ParishId = @ParishId AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL));

        SELECT i.Id, i.Name, t.Name AS TypeName, i.AddressLine1, i.AddressLine2, i.City, s.Name AS StateName, i.ZipCode, i.Phone, i.Email, i.Website
        FROM @Schools AS k
             INNER JOIN dbo.Institution AS i ON i.Id = k.Id
             INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
             LEFT JOIN dbo.State AS s ON s.Id = i.StateId
        ORDER BY i.Name, i.Id;

        SELECT st.Id, st.InstitutionId, LTRIM(RTRIM(ISNULL(st.FirstName, N'') + N' ' + ISNULL(st.LastName, N''))) AS Name, jr.Name AS RoleName, st.Email, st.Phone
        FROM @Schools AS k
             INNER JOIN dbo.InstitutionStaff AS st ON st.InstitutionId = k.Id AND st.IsDeleted = 0 AND st.IsActive = 1
             LEFT JOIN Institution.JobRole AS jr ON jr.Id = st.JobRoleId
        ORDER BY st.InstitutionId, ISNULL(jr.DisplayOrder, 32767), st.LastName, st.FirstName, st.Id;
        RETURN;
    END

    IF @ActionId = 9
    BEGIN
        DECLARE @Hits TABLE (ResultType varchar(20) NOT NULL, Id int NOT NULL, Name nvarchar(300) NOT NULL, Detail nvarchar(300) NULL);

        IF @SearchPattern IS NOT NULL AND @LiveParish = 1
        BEGIN
            INSERT INTO @Hits (ResultType, Id, Name, Detail)
            SELECT 'family', f.Id, f.Name, NULLIF(LTRIM(RTRIM(ISNULL(h.FirstName, N'') + N' ' + ISNULL(h.LastName, N''))), N'')
            FROM Parish.Family AS f
                 LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
            WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
              AND (f.Name LIKE @SearchPattern OR ISNULL(h.FirstName, N'') + N' ' + ISNULL(h.LastName, N'') LIKE @SearchPattern);

            INSERT INTO @Hits (ResultType, Id, Name, Detail)
            SELECT 'staff', s.UserId, LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))), r.Name
            FROM Parish.Staff AS s
                 INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId AND u.IsDeleted = 0
                 LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0
              AND (ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'') LIKE @SearchPattern OR r.Name LIKE @SearchPattern);

            INSERT INTO @Hits (ResultType, Id, Name, Detail)
            SELECT CASE g.Kind WHEN 1 THEN 'association' WHEN 2 THEN 'council' ELSE 'community' END, g.Id, g.Name, g.Description
            FROM Parish.vw_Ministry AS g
            WHERE g.ParishId = @ParishId AND g.IsDeleted = 0 AND (g.Name LIKE @SearchPattern OR g.Description LIKE @SearchPattern);
        END

        SELECT h.ResultType, h.Id, h.Name, h.Detail
        FROM @Hits AS h
        ORDER BY h.Name, h.ResultType, h.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Hits;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        SELECT DISTINCT UPPER(LEFT(f.Name, 1)) AS Letter
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND @LiveParish = 1 AND f.Name LIKE N'[A-Za-z]%'
        ORDER BY Letter;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_CommunityDirectory_Get: unknown ActionId.', 1;
END
GO
