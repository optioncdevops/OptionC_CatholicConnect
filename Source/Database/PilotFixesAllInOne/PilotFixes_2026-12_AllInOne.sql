-- =============================================================================================================
-- PilotFixes_2026-12_AllInOne.sql   (generated 2026-12-15 from Source/Database/2.Script; do not edit, change the numbered scripts)
-- Database    : the main Parish database (optionccom_parish on dev; the database of ConnectionStrings:ConnString of the pilot Parish API)
-- Contents    : the fixes of 2026-12-10 to 2026-12-16
--   1. 869_Parish_CommunityDirectory_SchoolLeaders.sql        School tab leaders by role category (Head / Deputy Head)
--   2. 879_Parish_Conversation_DirectoryAndAttachments.sql    directory messages to priest/staff refused after the attachments script
--   3. 796_JobPortal_PlacePicker_Contains.sql                 Job Portal place search matches anywhere in the name
--   4. 913_JobPortal_Job_DuplicateTitle.sql                   Job Portal Duplicate adds " (Copy)" to the title (re-test 2026-12-15)
--   5. 914_JobPortal_Job_CloseDateAndSearch.sql               Job Portal My Jobs: search in more columns; Close sets today as the closing date (TSL 2026-12-16)
--   6. 915_JobPortal_Job_ScheduledClosingDate.sql             Job Portal: a Scheduled job cannot be edited to close before it publishes (TSL 2026-12-16; deploy the API too)
-- Each part runs only when the objects it needs exist; otherwise it prints SKIPPED and changes nothing.
-- Re-runnable. Run after a backup:  sqlcmd -C -I -b -S <server> -d <database> -U <login> -i PilotFixes_2026-12_AllInOne.sql
-- No secrets, no personal data.
-- =============================================================================================================
SET NOEXEC OFF;
GO

-- =============================================================================================================
-- Part 1: 869_Parish_CommunityDirectory_SchoolLeaders.sql  (Community Directory School tab leaders)
-- =============================================================================================================
IF OBJECT_ID(N'Parish.usp_CommunityDirectory_Get', N'P') IS NULL OR COL_LENGTH(N'Institution.JobRole', N'RoleCategoryId') IS NULL
BEGIN
    PRINT N'Part 1 SKIPPED (869_Parish_CommunityDirectory_SchoolLeaders.sql): Community Directory (scripts 860, 863 to 867) is not on this database: run CommunityDirectory_AllInOne.sql first.';
    SET NOEXEC ON;
END
ELSE
    PRINT N'Part 1: 869_Parish_CommunityDirectory_SchoolLeaders.sql';
GO
-- =============================================================================================================
-- Script      : 869_Parish_CommunityDirectory_SchoolLeaders.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Community Directory, School tab: fixes the school leaders. Scripts 864 and 867 marked a staff member as a leader when JobRoleId was 10, 13
--               or 6, the identity ids of the President, Vice President and Dean rows of ONE institution (Institution.JobRole rows are per institution),
--               so the principal of any other school was never shown as a leader. A leader is now a staff member whose job role is in the role category
--               Head (1) or Deputy Head (2) of dbo.InstitutionRoleCategory (Principal, Vice Principal, President, ... of every institution).
-- Objects     :
--   Parish.usp_CommunityDirectory_Get   replaces script 867; only IsLeader and the leader order of action 8 change (Institution.JobRole.RoleCategoryId
--                 instead of fixed JobRoleIds). Every other action is as script 867 (any other ActionId: THROW 50001).
-- Indexes     : as script 867.
-- Plan check  : not run at 100,000 rows (bounded by one parish and one family).
-- Depends on  : 867_Parish_CommunityDirectory_ChildClasses.sql.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish. Run 869 again after every run of 865, 866 or 867.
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
    @SortDescending  bit            = 0,
    @UserId          int            = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                                ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @LetterPattern nvarchar(2) = CASE WHEN @Letter LIKE N'[A-Za-z]' THEN @Letter + N'%' END;
    DECLARE @DirectorRoleId int = 1, @CouncilKind tinyint = 2, @PastorRoleId int = 6, @ParishPriestLabel nvarchar(50) = N'Parish Priest',
            @MeetingCount int = 6, @Now datetime2 = SYSUTCDATETIME();
    DECLARE @HeadRoleCategoryId int = 1, @DeputyHeadRoleCategoryId int = 2;
    DECLARE @SonRelationshipId int = 8, @DaughterRelationshipId int = 10;
    DECLARE @LiveParish bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;
    SET @SortDescending = ISNULL(@SortDescending, 0);

    IF @ActionId = 1
    BEGIN
        SELECT (SELECT COUNT(1) FROM Parish.Family AS f INNER JOIN Parish.FamilyDirectoryListing AS dl ON dl.FamilyId = f.Id AND dl.IsListed = 1
                WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND @LiveParish = 1) AS FamilyCount,
               (SELECT COUNT(1) FROM Parish.Member AS m INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                     INNER JOIN Parish.FamilyDirectoryListing AS dl ON dl.FamilyId = f.Id AND dl.IsListed = 1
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
        -- Script 866: only the households that chose to be listed, with only the details each one shares, for every viewer (staff included).
        DECLARE @Families TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Families (Id)
        SELECT f.Id
        FROM Parish.Family AS f
             INNER JOIN Parish.FamilyDirectoryListing AS dl ON dl.FamilyId = f.Id AND dl.IsListed = 1
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND @LiveParish = 1
          AND (@LetterPattern IS NULL OR f.Name LIKE @LetterPattern)
          AND (@SearchPattern IS NULL OR f.Name LIKE @SearchPattern OR (dl.ShowPhone = 1 AND f.HomePhone LIKE @SearchPattern) OR (dl.ShowEmail = 1 AND f.Email LIKE @SearchPattern)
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
               CASE WHEN dl.ShowPhone = 1 THEN f.HomePhone END AS HomePhone,
               CASE WHEN dl.ShowEmail = 1 THEN f.Email END AS Email,
               CASE WHEN dl.ShowAddress = 1 THEN NULLIF(LTRIM(RTRIM(ISNULL(f.AddressLine1, N'') + ISNULL(N' ' + f.AddressLine2, N''))), N'') END AS StreetAddress,
               f.City, st.Name AS StateName, f.IsActive,
               CASE WHEN dl.ShowChildren = 1 THEN (SELECT STRING_AGG(c.FirstName, N', ') WITHIN GROUP (ORDER BY c.DateOfBirth, c.Id)
                                                   FROM Parish.Member AS c
                                                   WHERE c.FamilyId = f.Id AND c.IsDeleted = 0 AND c.IsArchived = 0
                                                     AND c.RelationshipTypeId IN (@SonRelationshipId, @DaughterRelationshipId)) END AS ChildrenNames,
               CASE WHEN dl.ShowMinistries = 1 THEN (SELECT STRING_AGG(x.Name, N', ') WITHIN GROUP (ORDER BY x.Name)
                                                     FROM (SELECT DISTINCT g.Name
                                                           FROM Parish.Member AS fm
                                                                INNER JOIN Parish.vw_MinistryMember AS mm ON mm.MemberId = fm.Id AND mm.IsDeleted = 0 AND mm.Status = 1
                                                                INNER JOIN Parish.vw_Ministry AS g ON g.Id = mm.MinistryId AND g.Kind = mm.Kind AND g.IsDeleted = 0 AND g.IsActive = 1
                                                           WHERE fm.FamilyId = f.Id AND fm.IsDeleted = 0 AND fm.IsArchived = 0) AS x) END AS MinistryNames,
               CAST(CASE WHEN me.FamilyId IS NULL THEN 0 ELSE 1 END AS bit) AS IsMine,
               CASE WHEN dl.AllowMessages = 1 AND me.FamilyId IS NULL
                    THEN (SELECT TOP (1) u.Id
                          FROM Parish.Member AS fm
                               INNER JOIN dbo.UserDetails AS u ON u.Id = fm.UserId AND u.IsDeleted = 0 AND u.IsActive = 1
                          WHERE fm.FamilyId = f.Id AND fm.IsDeleted = 0 AND fm.IsArchived = 0
                          ORDER BY CASE WHEN fm.Id = f.HeadMemberId THEN 0 ELSE 1 END, fm.Id) END AS MessageUserId
        FROM @Families AS pg
             INNER JOIN Parish.Family AS f ON f.Id = pg.Id
             INNER JOIN Parish.FamilyDirectoryListing AS dl ON dl.FamilyId = f.Id
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             LEFT JOIN dbo.State AS st ON st.Id = f.StateId
             OUTER APPLY (SELECT TOP (1) my.FamilyId FROM Parish.Member AS my WHERE my.FamilyId = f.Id AND my.UserId = @UserId AND my.IsDeleted = 0) AS me
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
             INNER JOIN Parish.FamilyDirectoryListing AS dl ON dl.FamilyId = f.Id AND dl.IsListed = 1
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND @LiveParish = 1
          AND (@LetterPattern IS NULL OR f.Name LIKE @LetterPattern)
          AND (@SearchPattern IS NULL OR f.Name LIKE @SearchPattern OR (dl.ShowPhone = 1 AND f.HomePhone LIKE @SearchPattern) OR (dl.ShowEmail = 1 AND f.Email LIKE @SearchPattern)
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
               ISNULL(s.ContactEmail, u.Email) AS Email, u.IsActive,
               CASE WHEN u.IsActive = 1 AND s.UserId <> ISNULL(@UserId, 0) THEN s.UserId END AS MessageUserId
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
        SELECT x.UserId AS Id, x.Name, CASE WHEN x.IsParishPriest = 1 THEN @ParishPriestLabel ELSE r.Name END AS RoleName,
               CASE WHEN x.IsActive = 1 AND x.UserId <> ISNULL(@UserId, 0) THEN x.UserId END AS MessageUserId
        FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, @PastorRoleId AS RoleId, CAST(1 AS bit) AS IsParishPriest, pa.IsActive
              FROM dbo.Parish AS p
                   INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
              WHERE p.Id = @ParishId AND p.IsDeleted = 0
              UNION ALL
              SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), pc.RoleId, CAST(0 AS bit), u.IsActive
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
               mr.Name AS RoleName, m.DateFrom, m.DateTo, mu.Id AS MessageUserId
        FROM Parish.vw_Ministry AS c
             INNER JOIN Parish.vw_MinistryMember AS m ON m.MinistryId = c.Id AND m.Kind = c.Kind AND m.IsDeleted = 0 AND m.Status = 1
             LEFT JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
             LEFT JOIN dbo.UserDetails AS mu ON mu.Id = COALESCE(m.UserId, CASE WHEN pm.IsDeleted = 0 THEN pm.UserId END, rp.UserId)
                                              AND mu.IsDeleted = 0 AND mu.IsActive = 1 AND mu.Id <> ISNULL(@UserId, 0)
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

        -- Script 867: the classes of the signed-in user's own children (sons and daughters of the user's family, not archived) by the name of their Program
        -- (Parish.Member.ProgramId -> Parish.Program.Name), trimmed; matched to the class a school typed for a teacher (InstitutionStaff.RoleNote).
        DECLARE @ChildClasses TABLE (ClassName nvarchar(200) NOT NULL, FirstName nvarchar(200) NOT NULL);
        INSERT INTO @ChildClasses (ClassName, FirstName)
        SELECT LTRIM(RTRIM(pr.Name)), c.FirstName
        FROM Parish.Member AS c
             INNER JOIN Parish.Program AS pr ON pr.Id = c.ProgramId
        WHERE c.FamilyId IN (SELECT my.FamilyId FROM Parish.Member AS my WHERE my.UserId = @UserId AND my.IsDeleted = 0 AND my.IsArchived = 0)
          AND c.IsDeleted = 0 AND c.IsArchived = 0 AND c.RelationshipTypeId IN (@SonRelationshipId, @DaughterRelationshipId)
          AND @UserId IS NOT NULL;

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

        SELECT st.Id, st.InstitutionId, LTRIM(RTRIM(ISNULL(st.FirstName, N'') + N' ' + ISNULL(st.LastName, N''))) AS Name, jr.Name AS RoleName,
               NULLIF(LTRIM(RTRIM(st.RoleNote)), N'') AS RoleNote, CAST(CASE WHEN jr.RoleCategoryId IN (@HeadRoleCategoryId, @DeputyHeadRoleCategoryId) THEN 1 ELSE 0 END AS bit) AS IsLeader,
               st.Email, st.Phone, mu.Id AS MessageUserId,
               (SELECT STRING_AGG(cc.FirstName, N', ') WITHIN GROUP (ORDER BY cc.FirstName) FROM @ChildClasses AS cc WHERE cc.ClassName = LTRIM(RTRIM(st.RoleNote))) AS ChildNames
        FROM @Schools AS k
             INNER JOIN dbo.InstitutionStaff AS st ON st.InstitutionId = k.Id AND st.IsDeleted = 0 AND st.IsActive = 1
             LEFT JOIN Institution.JobRole AS jr ON jr.Id = st.JobRoleId
             LEFT JOIN Parish.Member AS pm ON pm.Id = st.MemberId AND pm.IsDeleted = 0
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = st.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS mu ON mu.Id = COALESCE(st.UserId, pm.UserId, rp.UserId) AND mu.IsDeleted = 0 AND mu.IsActive = 1 AND mu.Id <> ISNULL(@UserId, 0)
        ORDER BY st.InstitutionId, CASE WHEN jr.RoleCategoryId IN (@HeadRoleCategoryId, @DeputyHeadRoleCategoryId) THEN 0 ELSE 1 END,
                 CASE WHEN EXISTS (SELECT 1 FROM @ChildClasses AS cc WHERE cc.ClassName = LTRIM(RTRIM(st.RoleNote))) THEN 0 ELSE 1 END,
                 ISNULL(jr.DisplayOrder, 32767), st.RoleNote, st.LastName, st.FirstName, st.Id;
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
              AND EXISTS (SELECT 1 FROM Parish.FamilyDirectoryListing AS dl WHERE dl.FamilyId = f.Id AND dl.IsListed = 1)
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
          AND EXISTS (SELECT 1 FROM Parish.FamilyDirectoryListing AS dl WHERE dl.FamilyId = f.Id AND dl.IsListed = 1)
        ORDER BY Letter;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_CommunityDirectory_Get: unknown ActionId.', 1;
END
GO
GO
SET NOEXEC OFF;
GO

-- =============================================================================================================
-- Part 2: 879_Parish_Conversation_DirectoryAndAttachments.sql  (Directory messages to priest/staff with Communication Center attachments)
-- =============================================================================================================
IF OBJECT_ID(N'Parish.ConversationAttachment', N'U') IS NULL OR OBJECT_ID(N'Parish.fn_DirectoryMessageUser') IS NULL
BEGIN
    PRINT N'Part 2 SKIPPED (879_Parish_Conversation_DirectoryAndAttachments.sql): needs Parish.ConversationAttachment (860_Parish_ConversationAttachment.sql) and Parish.fn_DirectoryMessageUser (865/866).';
    SET NOEXEC ON;
END
ELSE
    PRINT N'Part 2: 879_Parish_Conversation_DirectoryAndAttachments.sql';
GO
-- =============================================================================================================
-- Script      : 879_Parish_Conversation_DirectoryAndAttachments.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Joins two versions of Parish.usp_Conversation_Manage written in parallel from script 701 (merge of `dev` into `dev_jobportal`, 2026-12-12):
--               865_Parish_CommunityDirectory_Message.sql (this branch: a message may go to any person of the Community Directory with an active account)
--               and 860_Parish_ConversationAttachment.sql (`dev`: reply returns the new message id, mark read also clears the "New message" notifications,
--               the messages page returns the attachments). Whichever of the two ran last removed the other's change (on the development database 860 ran
--               after 865 on 2026-12-11, so directory messages were refused). This script is the body of 860 with the recipient check of 865 in action 1.
-- Objects     :
--   Parish.usp_Conversation_Manage   replaces 860 and 865; same parameters, ActionIds and result shapes as 860; action 1 accepts the parish office
--                 (NULL), a priest of the parish, or a user of Parish.fn_DirectoryMessageUser(@ParishId) other than the sender (else Result -1).
-- Indexes     : as scripts 698, 701 and 860.
-- Plan check  : not run at 100,000 rows (the change is one EXISTS on an inline function bounded by one parish).
-- Depends on  : 860_Parish_ConversationAttachment.sql (Parish.ConversationAttachment), 866_Parish_FamilyDirectoryListing.sql (Parish.fn_DirectoryMessageUser).
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish. Run 879 again after every run of 860 or 865.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Conversation_Manage
    @ActionId        int,
    @ParishId        int,
    @UserId          int,
    @RoleId          int            = NULL,
    @Id              int            = NULL,
    @Subject         nvarchar(150)  = NULL,
    @Body            nvarchar(2000) = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @RecipientUserId int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MemberRoleId int = 10, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12, @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @IsOffice bit = CASE WHEN @RoleId IS NOT NULL AND @RoleId <> @MemberRoleId THEN 1 ELSE 0 END;

    -- The priests of the parish a member may write to.
    DECLARE @Priests TABLE (UserId int NOT NULL PRIMARY KEY, RoleId int NOT NULL);
    IF @ActionId IN (1, 6)
    BEGIN
        INSERT INTO @Priests (UserId, RoleId)
        SELECT p.PastorId, @PastorRoleId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.PastorId IS NOT NULL;

        INSERT INTO @Priests (UserId, RoleId)
        SELECT pc.UserId, MIN(pc.RoleId)
        FROM dbo.ParishClergy AS pc
        WHERE pc.ParishId = @ParishId AND pc.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
          AND NOT EXISTS (SELECT 1 FROM @Priests AS x WHERE x.UserId = pc.UserId)
        GROUP BY pc.UserId;

        DELETE x FROM @Priests AS x
        WHERE NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Id = x.UserId AND u.IsDeleted = 0 AND u.IsActive = 1);
    END

    IF @ActionId = 6
    BEGIN
        SELECT x.UserId, LTRIM(u.FirstName + ISNULL(N' ' + u.LastName, N'')) AS Name, r.Name AS RoleName
        FROM @Priests AS x
             JOIN dbo.UserDetails AS u ON u.Id = x.UserId
             JOIN dbo.Role AS r ON r.Id = x.RoleId
        WHERE x.UserId <> @UserId
        ORDER BY CASE x.RoleId WHEN @PastorRoleId THEN 0 WHEN @AssociatePastorRoleId THEN 1 ELSE 2 END, Name, x.UserId;
        RETURN;
    END

    IF @ActionId = 1
    BEGIN
        -- Script 879 (from 865): a priest of the parish, or any person of the Community Directory with an active account (Parish.fn_DirectoryMessageUser).
        IF @RecipientUserId IS NOT NULL AND (@RecipientUserId = @UserId
                                             OR (NOT EXISTS (SELECT 1 FROM @Priests WHERE UserId = @RecipientUserId)
                                                 AND NOT EXISTS (SELECT 1 FROM Parish.fn_DirectoryMessageUser(@ParishId) AS d WHERE d.UserId = @RecipientUserId)))
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO Parish.Conversation (ParishId, MemberUserId, RecipientUserId, Subject, CreatedAt, LastMessageAt) VALUES (@ParishId, @UserId, @RecipientUserId, @Subject, @Now, @Now);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            INSERT INTO Parish.ConversationMessage (ConversationId, FromUserId, Body, CreatedAt) VALUES (@NewId, @UserId, @Body, @Now);
            IF @RecipientUserId IS NOT NULL
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @RecipientUserId, @UserId, LEFT(N'New message: ' + @Subject, 200), LEFT(@Body, 2000), N'/communication-center');
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        SELECT @NewId AS Result;
        RETURN;
    END

    DECLARE @MemberUserId int, @ConvRecipientId int, @ConvSubject nvarchar(150);
    IF @ActionId IN (2, 3, 5)
    BEGIN
        SELECT @MemberUserId = MemberUserId, @ConvRecipientId = RecipientUserId, @ConvSubject = Subject
        FROM Parish.Conversation
        WHERE Id = @Id AND ParishId = @ParishId
          AND (MemberUserId = @UserId OR RecipientUserId = @UserId OR (RecipientUserId IS NULL AND @IsOffice = 1));

        IF @MemberUserId IS NULL
        BEGIN
            IF @ActionId = 5
            BEGIN
                SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
                SELECT 0 AS TotalCount;
                SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
            END
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @MessageId int;
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO Parish.ConversationMessage (ConversationId, FromUserId, Body, CreatedAt) VALUES (@Id, @UserId, @Body, @Now);
            SET @MessageId = CAST(SCOPE_IDENTITY() AS int);
            UPDATE Parish.Conversation SET LastMessageAt = @Now WHERE Id = @Id;
            IF @MemberUserId <> @UserId
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @MemberUserId, @UserId, LEFT(N'New message: ' + @ConvSubject, 200), LEFT(@Body, 2000), N'/communication-center');
            ELSE IF @ConvRecipientId IS NOT NULL
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @ConvRecipientId, @UserId, LEFT(N'New message: ' + @ConvSubject, 200), LEFT(@Body, 2000), N'/communication-center');
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        SELECT @MessageId AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @Marked int;
        UPDATE Parish.ConversationMessage SET ReadAt = @Now
        WHERE ConversationId = @Id AND ReadAt IS NULL AND FromUserId <> @UserId;
        SET @Marked = @@ROWCOUNT;

        -- The "New message: {subject}" notifications of this conversation (written by ActionIds 1 and 2) are read once the conversation is opened.
        UPDATE n SET ReadAt = @Now
        FROM Parish.Notification AS n
        WHERE n.ToUserId = @UserId AND n.ParishId = @ParishId AND n.IsDeleted = 0 AND n.ReadAt IS NULL
          AND n.LinkPath = N'/communication-center' AND n.Title = LEFT(N'New message: ' + @ConvSubject, 200)
          AND n.FromUserId IN (SELECT m.FromUserId FROM Parish.ConversationMessage AS m WHERE m.ConversationId = @Id AND m.FromUserId <> @UserId);

        SELECT @Marked AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT c.Id, c.Subject, c.LastMessageAt,
               LTRIM(u.FirstName + ISNULL(N' ' + u.LastName, N'')) AS MemberName,
               CASE WHEN c.RecipientUserId IS NULL THEN NULL ELSE LTRIM(ru.FirstName + ISNULL(N' ' + ru.LastName, N'')) END AS RecipientName,
               CAST(CASE WHEN c.MemberUserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine,
               (SELECT TOP (1) LEFT(m.Body, 200) FROM Parish.ConversationMessage AS m WHERE m.ConversationId = c.Id ORDER BY m.Id DESC) AS LastMessage,
               (SELECT COUNT(1) FROM Parish.ConversationMessage AS m WHERE m.ConversationId = c.Id AND m.ReadAt IS NULL AND m.FromUserId <> @UserId) AS UnreadCount
        FROM Parish.Conversation AS c
             JOIN dbo.UserDetails AS u ON u.Id = c.MemberUserId
             LEFT JOIN dbo.UserDetails AS ru ON ru.Id = c.RecipientUserId
        WHERE c.ParishId = @ParishId
          AND (c.MemberUserId = @UserId OR c.RecipientUserId = @UserId OR (c.RecipientUserId IS NULL AND @IsOffice = 1))
          AND (@Search IS NULL OR c.Subject LIKE @Search + N'%')
        ORDER BY c.LastMessageAt DESC, c.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Conversation AS c
        WHERE c.ParishId = @ParishId
          AND (c.MemberUserId = @UserId OR c.RecipientUserId = @UserId OR (c.RecipientUserId IS NULL AND @IsOffice = 1))
          AND (@Search IS NULL OR c.Subject LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (Id int NOT NULL PRIMARY KEY);
        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.ConversationMessage AS m
        WHERE m.ConversationId = @Id
        ORDER BY m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT m.Id, m.Body, m.CreatedAt, m.ReadAt,
               LTRIM(u.FirstName + ISNULL(N' ' + u.LastName, N'')) AS FromName,
               CAST(CASE WHEN m.FromUserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsMine
        FROM @Page AS p
             JOIN Parish.ConversationMessage AS m ON m.Id = p.Id
             JOIN dbo.UserDetails AS u ON u.Id = m.FromUserId
        ORDER BY m.Id DESC;

        SELECT COUNT(1) AS TotalCount FROM Parish.ConversationMessage WHERE ConversationId = @Id;

        SELECT a.Id, a.MessageId, a.OriginalFileName, a.ContentType, a.FileSize
        FROM @Page AS p
             JOIN Parish.ConversationAttachment AS a ON a.MessageId = p.Id
        ORDER BY a.MessageId DESC, a.Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Conversation_Manage: unknown @ActionId.', 1;
END
GO
GO
SET NOEXEC OFF;
GO

-- =============================================================================================================
-- Part 3: 796_JobPortal_PlacePicker_Contains.sql  (Job Portal place search matches anywhere in the name)
-- =============================================================================================================
IF OBJECT_ID(N'JobPortal.usp_JobAudience_Manage', N'P') IS NULL OR OBJECT_ID(N'JobPortal.usp_Preference_Manage', N'P') IS NULL
BEGIN
    PRINT N'Part 3 SKIPPED (796_JobPortal_PlacePicker_Contains.sql): Job Portal procedures are not on this database.';
    SET NOEXEC ON;
END
ELSE
    PRINT N'Part 3: 796_JobPortal_PlacePicker_Contains.sql';
GO
-- 796_JobPortal_PlacePicker_Contains.sql
-- Job Portal, pilot fix (2026-12-10): the place pickers matched the name prefix only, so "Birmingham" did not find "Diocese of Birmingham"
-- and a diocese past the first page could not be reached. 706 and 778 are applied and not edited.
--
--   JobPortal.usp_JobAudience_Manage   re-created from 778 unchanged except ActionId 3 (the poster's place picker): @Search matches anywhere in the name.
--   JobPortal.usp_Preference_Manage    re-created from 706 unchanged except ActionId 3 (the seeker's place picker): the same.
-- Wildcards typed by the user stay escaped. The pickers read dbo.Diocese / dbo.Vicariate / dbo.Parish (thousands of rows), so the scan of a
-- contains search is accepted (owner volume ~10,000, jobportal-expected-volume).
-- Supersedes 778 for usp_JobAudience_Manage and 706 for usp_Preference_Manage. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobAudience_Manage
    @ActionId       int,
    @AccountId      int,
    @Id             int           = NULL,
    @OpenToMovers   bit           = NULL,
    @Places         nvarchar(max) = NULL,
    @Groups         nvarchar(max) = NULL,
    @Version        bigint        = NULL,
    @PlaceKind      tinyint       = NULL,
    @GroupKind      tinyint       = NULL,
    @DioceseId      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @OwnDioceseId int, @OwnVicariateId int, @OwnParishId int, @JobId int, @Status tinyint, @Closing date,
            @OldMovers bit, @Invalid bit = 0, @GroupRefused bit = 0, @Refusal int, @OldPlaces nvarchar(max), @NewPlaces nvarchar(max),
            @OldGroups nvarchar(max), @NewGroups nvarchar(max), @KindSource tinyint, @CurrentVersion bigint,
            @PlacesMax int = 50,                 -- places of one job (API AudienceLimits.PlacesMax)
            @PlacesMaxLength int = 10000,        -- characters of @Places: far above 50 places, refused before any OPENJSON
            @GroupsMax int = 20,                 -- groups of one job (API AudienceLimits.GroupsMax)
            @GroupsMaxLength int = 4000,         -- characters of @Groups (API AudienceLimits.GroupsJsonMaxLength): far above 20 groups, refused before any OPENJSON
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);
    IF @UnitKind = 2        -- a Parish Poster chooses only from its own parish, the parish's vicariate and its diocese
        SELECT @OwnParishId = p.Id, @OwnVicariateId = p.VicariateId, @OwnDioceseId = p.DioceseId FROM dbo.Parish AS p WHERE p.Id = @UnitId AND p.IsDeleted = 0;

    IF @ActionId = 1        -- the audience of a job: the job, its places, its groups, the active kinds
    BEGIN
        SELECT @JobId = Id FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

        -- Version (778): the job's last change in milliseconds since 1970 (UpdatedAt, or CreatedAt before any change); the save sends it back and is refused
        -- (-12) when the job changed since this read
        SELECT j.Id AS JobId, j.OpenToMovers, CAST(CASE WHEN @UnitKind = 2 THEN 0 ELSE 1 END AS bit) AS AnyPlace,
               DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(j.UpdatedAt, j.CreatedAt)) AS Version
        FROM JobPortal.Job AS j WHERE j.Id = @JobId;
        SELECT CAST(au.PlaceKind AS int) AS PlaceKind, au.PlaceId,
               CAST(CASE au.PlaceKind WHEN 0 THEN N'Everyone' WHEN 1 THEN d.Name WHEN 2 THEN v.Name ELSE p.Name END AS nvarchar(250)) AS Name,
               CAST(CASE au.PlaceKind WHEN 2 THEN vd.Name WHEN 3 THEN NULLIF(CONCAT_WS(N', ', pv.Name, vd.Name), N'') END AS nvarchar(500)) AS ParentName
        FROM JobPortal.JobAudience AS au
        LEFT JOIN dbo.Diocese AS d ON au.PlaceKind = 1 AND d.Id = au.PlaceId
        LEFT JOIN dbo.Vicariate AS v ON au.PlaceKind = 2 AND v.Id = au.PlaceId
        LEFT JOIN dbo.Parish AS p ON au.PlaceKind = 3 AND p.Id = au.PlaceId
        LEFT JOIN dbo.Vicariate AS pv ON pv.Id = p.VicariateId
        LEFT JOIN dbo.Diocese AS vd ON vd.Id = COALESCE(v.DioceseId, p.DioceseId)
        WHERE au.JobId = @JobId
        ORDER BY au.PlaceKind, Name, au.PlaceId;

        -- the groups (770): names read as stored (a group no longer live is still named, so the poster can remove it)
        SELECT CAST(g.GroupKind AS int) AS GroupKind, g.GroupId,
               CAST(CASE k.Source WHEN 1 THEN k.Name WHEN 2 THEN ISNULL(mi.Name, k.Name) ELSE ISNULL(c.Name, k.Name) END AS nvarchar(250)) AS Name,
               CAST(CASE k.Source
                        WHEN 2 THEN NULLIF(CONCAT_WS(N', ', CASE mi.Kind WHEN 1 THEN N'Association' WHEN 2 THEN N'Council' WHEN 3 THEN N'Commission' WHEN 4 THEN N'Community' END,
                                                     md.Name), N'')
                        WHEN 3 THEN NULLIF(c.Abbreviation, N'') END AS nvarchar(500)) AS ParentName
        FROM JobPortal.JobAudienceGroup AS g
        JOIN JobPortal.AudienceGroupKind AS k ON k.Id = g.GroupKind
        LEFT JOIN Diocese.Ministry AS mi ON k.Source = 2 AND mi.Id = g.GroupId
        LEFT JOIN dbo.Diocese AS md ON md.Id = mi.DioceseId
        LEFT JOIN dbo.Congregation AS c ON k.Source = 3 AND c.Id = g.GroupId
        WHERE g.JobId = @JobId
        ORDER BY k.SortOrder, Name, g.GroupId;

        SELECT CAST(k.Id AS int) AS GroupKind, k.Name, CAST(CASE WHEN k.Source IN (2, 3) THEN 1 ELSE 0 END AS bit) AS HasChoices
        FROM JobPortal.AudienceGroupKind AS k
        WHERE k.IsActive = 1 AND @JobId IS NOT NULL
        ORDER BY k.SortOrder, k.Id;
    END
    ELSE IF @ActionId = 2        -- save the audience: places and groups replace the job's, OpenToMovers is stored, a live job's change is logged
    BEGIN
        IF @UnitId IS NULL OR (@UnitKind = 2 AND @OwnParishId IS NULL)        -- not a Poster, or a Parish Poster whose parish is no longer live (697)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DECLARE @Raw TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, PlaceKind int NULL, PlaceId int NULL);
        DECLARE @Place TABLE (PlaceKind tinyint NOT NULL, PlaceId int NOT NULL, PRIMARY KEY (PlaceKind, PlaceId));
        DECLARE @RawGroup TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, GroupKind int NULL, GroupId int NULL);
        DECLARE @Group TABLE (GroupKind tinyint NOT NULL, GroupId int NOT NULL, PRIMARY KEY (GroupKind, GroupId));
        SET @OpenToMovers = ISNULL(@OpenToMovers, 0);

        IF @Version IS NULL
            SET @Invalid = 1;        -- (778) the version read by GetJobAudience is required
        ELSE IF @Places IS NULL OR DATALENGTH(@Places) / 2 > @PlacesMaxLength
            SET @Invalid = 1;        -- missing, or too long to be a valid set: refused here, before ISJSON or OPENJSON reads it (697)
        ELSE IF ISJSON(@Places) = 0 OR LEFT(LTRIM(@Places), 1) <> N'['
            SET @Invalid = 1;        -- not a JSON array
        ELSE
            INSERT INTO @Raw (Position, IsObject, PlaceKind, PlaceId)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), TRY_CONVERT(int, x.KindText), TRY_CONVERT(int, x.IdText)
            FROM OPENJSON(@Places) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END) WITH (KindText nvarchar(max) N'$.PlaceKind', IdText nvarchar(max) N'$.PlaceId') AS x;

        -- the groups (771): a missing list is refused, never read as "no groups" (a stale caller must not clear a limit and widen the audience)
        IF @Groups IS NULL OR DATALENGTH(@Groups) / 2 > @GroupsMaxLength
            SET @Invalid = 1;
        ELSE IF ISJSON(@Groups) = 0 OR LEFT(LTRIM(@Groups), 1) <> N'['
            SET @Invalid = 1;
        ELSE
            INSERT INTO @RawGroup (Position, IsObject, GroupKind, GroupId)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), TRY_CONVERT(int, x.KindText), TRY_CONVERT(int, x.IdText)
            FROM OPENJSON(@Groups) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END) WITH (KindText nvarchar(max) N'$.GroupKind', IdText nvarchar(max) N'$.GroupId') AS x;

        SET @Invalid =
            CASE WHEN @Invalid = 1 THEN 1
                 WHEN (SELECT COUNT(1) FROM @Raw) > @PlacesMax THEN 1        -- an empty array is valid: no audience (publish and reopen answer -9)
                 WHEN EXISTS (SELECT 1 FROM @Raw WHERE IsObject = 0 OR PlaceKind IS NULL OR PlaceId IS NULL OR PlaceKind NOT BETWEEN 0 AND 3
                                                    OR (PlaceKind = 0 AND PlaceId <> 0) OR (PlaceKind > 0 AND PlaceId <= 0)) THEN 1
                 WHEN EXISTS (SELECT 1 FROM @Raw GROUP BY PlaceKind, PlaceId HAVING COUNT(1) > 1) THEN 1
                 WHEN EXISTS (SELECT 1 FROM @Raw WHERE PlaceKind = 0) AND (SELECT COUNT(1) FROM @Raw) > 1 THEN 1        -- Everyone is exclusive
                 WHEN (SELECT COUNT(1) FROM @RawGroup) > @GroupsMax THEN 1        -- an empty array is valid: no group limit
                 WHEN EXISTS (SELECT 1 FROM @RawGroup WHERE IsObject = 0 OR GroupKind IS NULL OR GroupId IS NULL OR GroupKind NOT BETWEEN 1 AND 255 OR GroupId < 0) THEN 1
                 WHEN EXISTS (SELECT 1 FROM @RawGroup GROUP BY GroupKind, GroupId HAVING COUNT(1) > 1) THEN 1
                 ELSE 0
            END;
        IF @Invalid = 0
        BEGIN
            INSERT INTO @Place (PlaceKind, PlaceId) SELECT CAST(PlaceKind AS tinyint), PlaceId FROM @Raw;
            INSERT INTO @Group (GroupKind, GroupId) SELECT CAST(GroupKind AS tinyint), GroupId FROM @RawGroup;
        END

        -- every place is one the poster may choose and is live: the one rule of JobPortal.fn_AudiencePlaceAllowed (697), which publish and reopen check again
        IF EXISTS (SELECT 1 FROM @Place AS pl WHERE NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, pl.PlaceKind, pl.PlaceId)))
            SET @Invalid = 1;
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @Closing = ClosingDate, @OldMovers = OpenToMovers,
                   @CurrentVersion = DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt))
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            -- (778) only a group the poster ADDS must be one it may choose now (fn_AudienceGroupAllowed, 770); a stored group the poster kept may stay,
            -- so a poster is never pushed to widen the audience; publish and reopen still refuse a stored group that no longer passes (-11). Read under
            -- the Job row lock: every writer of the job's group rows takes it first
            IF @Status IS NOT NULL
               AND EXISTS (SELECT 1 FROM @Group AS gr
                           WHERE NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id AND g.GroupKind = gr.GroupKind AND g.GroupId = gr.GroupId)
                             AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudienceGroupAllowed(@UnitKind, @UnitId, gr.GroupKind, gr.GroupId)))
                SET @GroupRefused = 1;

            SET @Refusal =
                CASE WHEN @Status IS NULL THEN -1
                     WHEN @Status = 3 OR (@Status = 2 AND @Closing < @Today) THEN -4        -- a Closed job (by hand or by its date)
                     WHEN @Invalid = 1 THEN -6
                     WHEN @Version <> @CurrentVersion THEN -12        -- (778) the job changed since GetJobAudience read it: a stale save never replaces the audience
                     WHEN @GroupRefused = 1 THEN -11
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            SET @OldPlaces = ISNULL((SELECT PlaceKind, PlaceId FROM JobPortal.JobAudience WHERE JobId = @Id ORDER BY PlaceKind, PlaceId FOR JSON PATH), N'[]');
            SET @NewPlaces = ISNULL((SELECT PlaceKind, PlaceId FROM @Place ORDER BY PlaceKind, PlaceId FOR JSON PATH), N'[]');
            SET @OldGroups = ISNULL((SELECT GroupKind, GroupId FROM JobPortal.JobAudienceGroup WHERE JobId = @Id ORDER BY GroupKind, GroupId FOR JSON PATH), N'[]');
            SET @NewGroups = ISNULL((SELECT GroupKind, GroupId FROM @Group ORDER BY GroupKind, GroupId FOR JSON PATH), N'[]');

            -- the group rows first (W2: before JobAudience and the Job update, see the header)
            DELETE g FROM JobPortal.JobAudienceGroup AS g
            WHERE g.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @Group AS gr WHERE gr.GroupKind = g.GroupKind AND gr.GroupId = g.GroupId);
            INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
            SELECT @Id, gr.GroupKind, gr.GroupId FROM @Group AS gr
            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id AND g.GroupKind = gr.GroupKind AND g.GroupId = gr.GroupId);

            IF @Status = 2 AND (@OldPlaces <> @NewPlaces COLLATE Latin1_General_BIN2 OR @OldGroups <> @NewGroups COLLATE Latin1_General_BIN2 OR @OldMovers <> @OpenToMovers)
                INSERT INTO JobPortal.JobAudienceHistory (JobId, ChangedBy, ChangedAt, OldPlaces, NewPlaces, OldOpenToMovers, NewOpenToMovers, OldGroups, NewGroups)
                VALUES (@Id, @AccountId, @Now, @OldPlaces, @NewPlaces, @OldMovers, @OpenToMovers, @OldGroups, @NewGroups);

            DELETE au FROM JobPortal.JobAudience AS au
            WHERE au.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @Place AS pl WHERE pl.PlaceKind = au.PlaceKind AND pl.PlaceId = au.PlaceId);
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @Id, pl.PlaceKind, pl.PlaceId FROM @Place AS pl
            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.JobAudience AS au WHERE au.JobId = @Id AND au.PlaceKind = pl.PlaceKind AND au.PlaceId = pl.PlaceId);
            UPDATE JobPortal.Job SET OpenToMovers = @OpenToMovers, UpdatedBy = @AccountId, UpdatedAt = @Now WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- the place picker: one page of the places the poster may choose, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        IF @UnitKind = 2        -- a Parish Poster: its own diocese, vicariate and parish only (at most one row of each kind)
        BEGIN
            DECLARE @Own TABLE (PlaceKind int NOT NULL, PlaceId int NOT NULL, Name nvarchar(250) NOT NULL, ParentName nvarchar(500) NULL, DioceseId int NOT NULL);
            INSERT INTO @Own (PlaceKind, PlaceId, Name, ParentName, DioceseId)
            SELECT 1, d.Id, d.Name, NULL, d.Id FROM dbo.Diocese AS d WHERE d.Id = @OwnDioceseId AND d.IsDeleted = 0
            UNION ALL
            SELECT 2, v.Id, v.Name, d.Name, v.DioceseId FROM dbo.Vicariate AS v JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0 WHERE v.Id = @OwnVicariateId AND v.IsDeleted = 0
            UNION ALL
            SELECT 3, p.Id, p.Name, NULLIF(CONCAT_WS(N', ', v.Name, d.Name), N''), p.DioceseId
            FROM dbo.Parish AS p
            JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
            LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
            WHERE p.Id = @OwnParishId AND p.IsDeleted = 0;

            SELECT o.PlaceKind, o.PlaceId, o.Name, o.ParentName
            FROM @Own AS o
            WHERE o.PlaceKind = @PlaceKind AND (@Pattern IS NULL OR o.Name LIKE @Pattern) AND (@DioceseId IS NULL OR @PlaceKind = 1 OR o.DioceseId = @DioceseId)
            ORDER BY o.Name, o.PlaceId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT COUNT(1)
            FROM @Own AS o
            WHERE o.PlaceKind = @PlaceKind AND (@Pattern IS NULL OR o.Name LIKE @Pattern) AND (@DioceseId IS NULL OR @PlaceKind = 1 OR o.DioceseId = @DioceseId);
        END
        ELSE IF @UnitKind IS NOT NULL AND @PlaceKind = 1        -- dioceses (UX_Diocese_Name)
        BEGIN
            SELECT CAST(1 AS int) AS PlaceKind, d.Id AS PlaceId, d.Name, CAST(NULL AS nvarchar(500)) AS ParentName
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern)
            ORDER BY d.Name, d.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern) OPTION (RECOMPILE);
        END
        ELSE IF @UnitKind IS NOT NULL AND @PlaceKind = 2        -- vicariates (UX_Vicariate_DioceseId_Name), the diocese as the parent
        BEGIN
            SELECT CAST(2 AS int) AS PlaceKind, v.Id AS PlaceId, v.Name, CAST(d.Name AS nvarchar(500)) AS ParentName
            FROM dbo.Vicariate AS v
            JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0
            WHERE v.IsDeleted = 0 AND (@DioceseId IS NULL OR v.DioceseId = @DioceseId) AND (@Pattern IS NULL OR v.Name LIKE @Pattern)
            ORDER BY v.Name, v.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1)
            FROM dbo.Vicariate AS v
            JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0
            WHERE v.IsDeleted = 0 AND (@DioceseId IS NULL OR v.DioceseId = @DioceseId) AND (@Pattern IS NULL OR v.Name LIKE @Pattern)
            OPTION (RECOMPILE);
        END
        ELSE IF @UnitKind IS NOT NULL AND @PlaceKind = 3        -- main parishes (IX_Parish_AcutisListName), "vicariate, diocese" as the parent
        BEGIN
            WITH Page AS
            (
                SELECT p.Id, p.Name, p.DioceseId
                FROM dbo.Parish AS p
                WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@Pattern IS NULL OR p.Name LIKE @Pattern)
                  AND EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.Id = p.DioceseId AND d.IsDeleted = 0)
                ORDER BY p.Name, p.Id
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            )
            SELECT CAST(3 AS int) AS PlaceKind, pg.Id AS PlaceId, pg.Name, CAST(NULLIF(CONCAT_WS(N', ', v.Name, d.Name), N'') AS nvarchar(500)) AS ParentName
            FROM Page AS pg
            JOIN dbo.Parish AS p ON p.Id = pg.Id
            JOIN dbo.Diocese AS d ON d.Id = pg.DioceseId
            LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
            ORDER BY pg.Name, pg.Id
            OPTION (RECOMPILE);

            SELECT COUNT(1)
            FROM dbo.Parish AS p
            WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@Pattern IS NULL OR p.Name LIKE @Pattern)
              AND EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.Id = p.DioceseId AND d.IsDeleted = 0)
            OPTION (RECOMPILE);
        END
        ELSE        -- not a Poster, or a kind outside 1 to 3: an empty page
        BEGIN
            SELECT CAST(NULL AS int) AS PlaceKind, CAST(NULL AS int) AS PlaceId, CAST(NULL AS nvarchar(250)) AS Name, CAST(NULL AS nvarchar(500)) AS ParentName WHERE 1 = 0;
            SELECT 0;
        END
    END
    ELSE IF @ActionId = 4        -- the group picker (771): Result, one page of the choices of one kind the poster may choose, then the total count
    BEGIN
        DECLARE @GroupPattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                                   THEN REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Scope TABLE (DioceseId int NOT NULL PRIMARY KEY, Name nvarchar(250) NOT NULL);        -- the dioceses whose groups the poster may choose
        DECLARE @Choice TABLE (GroupId int NOT NULL PRIMARY KEY, Name nvarchar(250) NOT NULL, ParentName nvarchar(500) NULL);
        SELECT @KindSource = k.Source FROM JobPortal.AudienceGroupKind AS k WHERE k.Id = @GroupKind AND k.IsActive = 1;

        SET @Refusal = CASE WHEN @UnitId IS NULL OR (@UnitKind = 2 AND @OwnParishId IS NULL) THEN -2
                            WHEN @KindSource IS NULL OR @KindSource NOT IN (2, 3) THEN -6 END;
        SELECT ISNULL(@Refusal, 1) AS Result;

        IF @Refusal IS NULL
        BEGIN
            -- the rule of fn_AudiencePlaceAllowed for dioceses, written for a set: a Parish Poster its own diocese, the other posters every live diocese
            INSERT INTO @Scope (DioceseId, Name)
            SELECT d.Id, d.Name FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@DioceseId IS NULL OR d.Id = @DioceseId) AND (@UnitKind IN (1, 3) OR d.Id = @OwnDioceseId);

            IF @KindSource = 2        -- ministry bodies: live and active, of a diocese in scope; "{kind}, {diocese}" as the parent
                INSERT INTO @Choice (GroupId, Name, ParentName)
                SELECT mi.Id, mi.Name,
                       CONCAT_WS(N', ', CASE mi.Kind WHEN 1 THEN N'Association' WHEN 2 THEN N'Council' WHEN 3 THEN N'Commission' WHEN 4 THEN N'Community' END, s.Name)
                FROM @Scope AS s
                JOIN Diocese.Ministry AS mi ON mi.DioceseId = s.DioceseId AND mi.IsDeleted = 0 AND mi.IsActive = 1
                WHERE @GroupPattern IS NULL OR mi.Name LIKE @GroupPattern
                OPTION (RECOMPILE);
            ELSE                      -- congregations: live and active, with an active presence in a diocese in scope; the abbreviation as the parent
                INSERT INTO @Choice (GroupId, Name, ParentName)
                SELECT c.Id, c.Name, NULLIF(c.Abbreviation, N'')
                FROM dbo.Congregation AS c
                WHERE c.IsDeleted = 0 AND c.IsActive = 1
                  AND (@GroupPattern IS NULL OR c.Name LIKE @GroupPattern OR c.Abbreviation LIKE @GroupPattern)
                  AND EXISTS (SELECT 1 FROM dbo.CongregationPresence AS cp JOIN @Scope AS s ON s.DioceseId = cp.DioceseId
                              WHERE cp.CongregationId = c.Id AND cp.IsDeleted = 0 AND cp.Status = 1)
                OPTION (RECOMPILE);
        END

        SELECT CAST(@GroupKind AS int) AS GroupKind, ch.GroupId, ch.Name, ch.ParentName
        FROM @Choice AS ch
        ORDER BY ch.Name, ch.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Choice;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobAudience_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Preference_Manage
    @ActionId          int,
    @AccountId         int,
    @EmploymentTypeIds nvarchar(max) = NULL,
    @WorkplaceTypeIds  nvarchar(max) = NULL,
    @Places            nvarchar(max) = NULL,
    @OpenToWork        bit           = NULL,
    @PlaceKind         tinyint       = NULL,
    @DioceseId         int           = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @IsAdult bit, @Invalid bit = 0, @Lookup bit = 0, @Locked int,
            @IdsMaxLength int = 1000,            -- characters of each id list: far above the 6 employment and 3 workplace types
            @PlacesMaxLength int = 2000,         -- characters of @Places: far above 5 places of the longest form
            @PlacesMax int = 5,                  -- API PreferenceLimits.PlacesMax (JP-D12)
            @Now datetime2(3) = SYSUTCDATETIME();
    SELECT @SeekerId = AccountId, @IsAdult = IsAdult FROM JobPortal.fn_SeekerAccount(@AccountId);

    DECLARE @EmploymentType TABLE (Position int NOT NULL PRIMARY KEY, TypeId int NULL);
    DECLARE @WorkplaceType TABLE (Position int NOT NULL PRIMARY KEY, TypeId int NULL);
    DECLARE @Place TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, Kind int NULL, PlaceId int NULL);

    IF @ActionId = 1        -- the preferences and their options
    BEGIN
        SELECT CAST(CASE WHEN p.OpenToWork = 1 AND s.IsAdult = 1 THEN 1 ELSE 0 END AS bit) AS OpenToWork, s.IsAdult
        FROM JobPortal.fn_SeekerAccount(@SeekerId) AS s
        LEFT JOIN JobPortal.Preference AS p ON p.AccountId = s.AccountId;

        SELECT CAST(e.EmploymentTypeId AS int) AS Id FROM JobPortal.PreferenceEmploymentType AS e WHERE e.AccountId = @SeekerId ORDER BY e.EmploymentTypeId;
        SELECT CAST(w.WorkplaceTypeId AS int) AS Id FROM JobPortal.PreferenceWorkplaceType AS w WHERE w.AccountId = @SeekerId ORDER BY w.WorkplaceTypeId;

        SELECT CAST(pp.PlaceKind AS int) AS Kind, pp.PlaceId AS Id,
               CAST(CASE pp.PlaceKind WHEN 1 THEN d.Name WHEN 2 THEN v.Name ELSE p.Name END AS nvarchar(250)) AS Name,
               CAST(CASE pp.PlaceKind WHEN 2 THEN vd.Name WHEN 3 THEN NULLIF(CONCAT_WS(N', ', pv.Name, vd.Name), N'') END AS nvarchar(500)) AS ParentName
        FROM JobPortal.PreferencePlace AS pp
        LEFT JOIN dbo.Diocese AS d ON pp.PlaceKind = 1 AND d.Id = pp.PlaceId
        LEFT JOIN dbo.Vicariate AS v ON pp.PlaceKind = 2 AND v.Id = pp.PlaceId
        LEFT JOIN dbo.Parish AS p ON pp.PlaceKind = 3 AND p.Id = pp.PlaceId
        LEFT JOIN dbo.Vicariate AS pv ON pv.Id = p.VicariateId
        LEFT JOIN dbo.Diocese AS vd ON vd.Id = COALESCE(v.DioceseId, p.DioceseId)
        WHERE pp.AccountId = @SeekerId
        ORDER BY pp.PlaceKind, Name, pp.PlaceId;

        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
    END
    ELSE IF @ActionId = 2        -- save the whole set
    BEGIN
        IF @SeekerId IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        -- the lengths first, each in its own IF, before ISJSON or OPENJSON read the text
        IF @EmploymentTypeIds IS NULL OR @WorkplaceTypeIds IS NULL OR @Places IS NULL
            SET @Invalid = 1;
        ELSE IF DATALENGTH(@EmploymentTypeIds) / 2 > @IdsMaxLength OR DATALENGTH(@WorkplaceTypeIds) / 2 > @IdsMaxLength OR DATALENGTH(@Places) / 2 > @PlacesMaxLength
            SET @Invalid = 1;
        ELSE IF ISJSON(@EmploymentTypeIds) = 0 OR LEFT(LTRIM(@EmploymentTypeIds), 1) <> N'[' OR ISJSON(@WorkplaceTypeIds) = 0 OR LEFT(LTRIM(@WorkplaceTypeIds), 1) <> N'['
                OR ISJSON(@Places) = 0 OR LEFT(LTRIM(@Places), 1) <> N'['
            SET @Invalid = 1;

        IF @Invalid = 0
        BEGIN
            INSERT INTO @EmploymentType (Position, TypeId)
            SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(@EmploymentTypeIds) AS j;
            INSERT INTO @WorkplaceType (Position, TypeId)
            SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(@WorkplaceTypeIds) AS j;
            INSERT INTO @Place (Position, IsObject, Kind, PlaceId)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), TRY_CONVERT(int, x.KindText), TRY_CONVERT(int, x.IdText)
            FROM OPENJSON(@Places) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END) WITH (KindText nvarchar(max) N'$.Kind', IdText nvarchar(max) N'$.Id') AS x;

            IF EXISTS (SELECT 1 FROM @EmploymentType WHERE TypeId IS NULL) OR EXISTS (SELECT 1 FROM @EmploymentType GROUP BY TypeId HAVING COUNT(1) > 1)
               OR EXISTS (SELECT 1 FROM @WorkplaceType WHERE TypeId IS NULL) OR EXISTS (SELECT 1 FROM @WorkplaceType GROUP BY TypeId HAVING COUNT(1) > 1)
               OR (SELECT COUNT(1) FROM @Place) > @PlacesMax
               OR EXISTS (SELECT 1 FROM @Place WHERE IsObject = 0 OR Kind IS NULL OR Kind NOT BETWEEN 1 AND 3 OR PlaceId IS NULL OR PlaceId <= 0)
               OR EXISTS (SELECT 1 FROM @Place GROUP BY Kind, PlaceId HAVING COUNT(1) > 1)
                SET @Invalid = 1;
            ELSE IF EXISTS (SELECT 1 FROM @EmploymentType AS t WHERE NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType AS e WHERE e.Id = t.TypeId))
                 OR EXISTS (SELECT 1 FROM @WorkplaceType AS t WHERE NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType AS w WHERE w.Id = t.TypeId))
                 -- every place is live: the JP2 rule of a place any poster may choose (UnitKind 3, an Organization Poster: any live place), script 697
                 OR EXISTS (SELECT 1 FROM @Place AS pl WHERE NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(3, NULL, CAST(pl.Kind AS tinyint), pl.PlaceId)))
                SET @Lookup = 1;
        END

        IF @Invalid = 1 OR @Lookup = 1 OR (ISNULL(@OpenToWork, 0) = 1 AND @IsAdult = 0)
        BEGIN
            SELECT CASE WHEN @Invalid = 1 THEN -3 WHEN @Lookup = 1 THEN -4 ELSE -6 END AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = AccountId FROM JobPortal.Preference WITH (UPDLOCK, HOLDLOCK) WHERE AccountId = @SeekerId;        -- one save of a set at a time
            IF @Locked IS NULL
                INSERT INTO JobPortal.Preference (AccountId, OpenToWork) VALUES (@SeekerId, ISNULL(@OpenToWork, 0));
            ELSE
                UPDATE JobPortal.Preference SET OpenToWork = ISNULL(@OpenToWork, 0), UpdatedAt = @Now WHERE AccountId = @SeekerId;

            DELETE FROM JobPortal.PreferenceEmploymentType WHERE AccountId = @SeekerId;
            INSERT INTO JobPortal.PreferenceEmploymentType (AccountId, EmploymentTypeId) SELECT @SeekerId, CAST(TypeId AS tinyint) FROM @EmploymentType;
            DELETE FROM JobPortal.PreferenceWorkplaceType WHERE AccountId = @SeekerId;
            INSERT INTO JobPortal.PreferenceWorkplaceType (AccountId, WorkplaceTypeId) SELECT @SeekerId, CAST(TypeId AS tinyint) FROM @WorkplaceType;
            DELETE FROM JobPortal.PreferencePlace WHERE AccountId = @SeekerId;
            INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId) SELECT @SeekerId, CAST(Kind AS tinyint), PlaceId FROM @Place;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- the place picker: one page of live places, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        IF @SeekerId IS NOT NULL AND @PlaceKind = 1        -- dioceses (UX_Diocese_Name)
        BEGIN
            SELECT CAST(1 AS int) AS Kind, d.Id, d.Name, CAST(NULL AS nvarchar(500)) AS ParentName
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern)
            ORDER BY d.Name, d.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern) OPTION (RECOMPILE);
        END
        ELSE IF @SeekerId IS NOT NULL AND @PlaceKind = 2        -- vicariates of live dioceses (UX_Vicariate_DioceseId_Name), the diocese as the parent
        BEGIN
            SELECT CAST(2 AS int) AS Kind, v.Id, v.Name, CAST(d.Name AS nvarchar(500)) AS ParentName
            FROM dbo.Vicariate AS v
            JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0
            WHERE v.IsDeleted = 0 AND (@DioceseId IS NULL OR v.DioceseId = @DioceseId) AND (@Pattern IS NULL OR v.Name LIKE @Pattern)
            ORDER BY v.Name, v.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1)
            FROM dbo.Vicariate AS v
            JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0
            WHERE v.IsDeleted = 0 AND (@DioceseId IS NULL OR v.DioceseId = @DioceseId) AND (@Pattern IS NULL OR v.Name LIKE @Pattern)
            OPTION (RECOMPILE);
        END
        ELSE IF @SeekerId IS NOT NULL AND @PlaceKind = 3        -- main parishes of live dioceses (IX_Parish_AcutisListName), "vicariate, diocese" as the parent
        BEGIN
            WITH Page AS
            (
                SELECT p.Id, p.Name, p.DioceseId
                FROM dbo.Parish AS p
                WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@Pattern IS NULL OR p.Name LIKE @Pattern)
                  AND EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.Id = p.DioceseId AND d.IsDeleted = 0)
                ORDER BY p.Name, p.Id
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            )
            SELECT CAST(3 AS int) AS Kind, pg.Id, pg.Name, CAST(NULLIF(CONCAT_WS(N', ', v.Name, d.Name), N'') AS nvarchar(500)) AS ParentName
            FROM Page AS pg
            JOIN dbo.Parish AS p ON p.Id = pg.Id
            JOIN dbo.Diocese AS d ON d.Id = pg.DioceseId
            LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
            ORDER BY pg.Name, pg.Id
            OPTION (RECOMPILE);

            SELECT COUNT(1)
            FROM dbo.Parish AS p
            WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@Pattern IS NULL OR p.Name LIKE @Pattern)
              AND EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.Id = p.DioceseId AND d.IsDeleted = 0)
            OPTION (RECOMPILE);
        END
        ELSE        -- not a current Job Seeker, or a kind outside 1 to 3: an empty page
        BEGIN
            SELECT CAST(NULL AS int) AS Kind, CAST(NULL AS int) AS Id, CAST(NULL AS nvarchar(250)) AS Name, CAST(NULL AS nvarchar(500)) AS ParentName WHERE 1 = 0;
            SELECT 0;
        END
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Preference_Manage: unknown @ActionId.', 1;
END
GO
GO
SET NOEXEC OFF;
GO

-- =============================================================================================================
-- Part 4: 913_JobPortal_Job_DuplicateTitle.sql  (Job Portal Duplicate adds " (Copy)" to the title)
-- =============================================================================================================
IF OBJECT_ID(N'JobPortal.usp_Job_Manage', N'P') IS NULL OR OBJECT_ID(N'JobPortal.JobAudienceGroup', N'U') IS NULL
BEGIN
    PRINT N'Part 4 SKIPPED (913_JobPortal_Job_DuplicateTitle.sql): needs the Job Portal through script 778 (JobPortal.usp_Job_Manage, JobPortal.JobAudienceGroup).';
    SET NOEXEC ON;
END
ELSE
    PRINT N'Part 4: 913_JobPortal_Job_DuplicateTitle.sql';
GO
-- 913_JobPortal_Job_DuplicateTitle.sql
-- Job Portal, pilot re-test 2026-12-15 (issue N5): a duplicated job kept the exact title of its source, so My Jobs showed two identical rows.
-- 778 is applied and not edited.
--
--   JobPortal.usp_Job_Manage   re-created from 778 (ActionIds 1 to 12, parameters and result sets unchanged). Only ActionId 9 (duplicate) changes: the copy's
--                            title is the source title + " (Copy)", the source cut to 143 characters so the result fits Title nvarchar(150).
--
-- NEVER RE-RUN an older script that defines JobPortal.usp_Job_Manage after this one (691, 692, 694, 696, 697, 698, 771, 778): each would drop this change and
-- older ones (778 PHASES.md "Rules in force").
-- Depends on: 778. Safe to run more than once. Run with sqlcmd -C -I -b. No secrets, no personal data.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Job_Manage
    @ActionId                int,
    @AccountId               int,
    @Id                      int            = NULL,
    @HiringKind              tinyint        = NULL,
    @HiringId                int            = NULL,
    @CuriaOffice             nvarchar(150)  = NULL,
    @Title                   nvarchar(150)  = NULL,
    @CategoryId              int            = NULL,
    @EmploymentTypeId        tinyint        = NULL,
    @Openings                smallint       = NULL,
    @AboutRole               nvarchar(max)  = NULL,
    @Responsibilities        nvarchar(max)  = NULL,
    @RequiredQualifications  nvarchar(max)  = NULL,
    @PreferredQualifications nvarchar(max)  = NULL,
    @Benefits                nvarchar(max)  = NULL,
    @ExperienceLevelId       tinyint        = NULL,
    @EducationLevelId        tinyint        = NULL,
    @WorkplaceTypeId         tinyint        = NULL,
    @Location                nvarchar(200)  = NULL,
    @SalaryFrom              decimal(18, 2) = NULL,
    @SalaryTo                decimal(18, 2) = NULL,
    @CurrencyCode            char(3)        = NULL,
    @SalaryPer               tinyint        = NULL,
    @ShowSalary              bit            = NULL,
    @StartDate               date           = NULL,
    @ClosingDate             date           = NULL,
    @ContactName             nvarchar(100)  = NULL,
    @ContactEmail            nvarchar(255)  = NULL,
    @ContactPhone            nvarchar(20)   = NULL,
    @ApplyMethod             tinyint        = NULL,
    @ApplyUrl                nvarchar(500)  = NULL,
    @ResumeMode              tinyint        = NULL,
    @CoverLetterMode         tinyint        = NULL,
    @SkillIds                nvarchar(max)  = NULL,
    @Languages               nvarchar(max)  = NULL,
    @Requirements            nvarchar(max)  = NULL,
    @PublishAt               datetime2(3)   = NULL,
    @FileName                nvarchar(100)  = NULL,
    @FileTitle               nvarchar(150)  = NULL,
    @State                   tinyint        = NULL,
    @PageNumber              int            = 1,
    @PageSize                int            = 10,
    @Search                  nvarchar(100)  = NULL,
    @SortBy                  varchar(50)    = NULL,
    @SortDescending          bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @HiringName nvarchar(250), @Status tinyint, @OldClosing date, @OldPublishAt datetime2(3), @NewId int,
            @OldFile nvarchar(100), @OldFile2 nvarchar(100), @OldTitle nvarchar(150), @JobHiringKind tinyint, @JobHiringId int, @JobCategoryId int,
            @SkillsMax int = 20,                 -- skills of one job (API JobLimits.SkillsMax)
            @SkillIdsMaxLength int = 1000,       -- characters of @SkillIds: far above 20 ids, refused before any ISJSON or OPENJSON (698)
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    DECLARE @SkillId TABLE (Position int NOT NULL PRIMARY KEY, SkillId int NULL);
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId IN (1, 2, 3, 6, 7, 8, 9, 10, 11) AND @UnitId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)        -- insert or update: the hiring unit and the lookups are checked first
    BEGIN
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @HiringKind AND HiringId = @HiringId;
        IF @HiringName IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @CategoryId AND IsActive = 1)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType WHERE Id = @EmploymentTypeId)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType WHERE Id = @WorkplaceTypeId)
           OR (@ExperienceLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.ExperienceLevel WHERE Id = @ExperienceLevelId))
           OR (@EducationLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.EducationLevel WHERE Id = @EducationLevelId))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        -- the skill ids (698): the length first, in its own IF, before ISJSON or OPENJSON read the text
        IF DATALENGTH(@SkillIds) / 2 > @SkillIdsMaxLength
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
        IF @SkillIds IS NOT NULL AND (ISJSON(@SkillIds) = 0 OR LEFT(LTRIM(@SkillIds), 1) <> N'[')        -- not a JSON array
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
        INSERT INTO @SkillId (Position, SkillId)
        SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(ISNULL(@SkillIds, N'[]')) AS j;
        IF (SELECT COUNT(1) FROM @SkillId) > @SkillsMax
           OR EXISTS (SELECT 1 FROM @SkillId WHERE SkillId IS NULL OR SkillId <= 0)        -- not a whole number above 0
           OR EXISTS (SELECT 1 FROM @SkillId GROUP BY SkillId HAVING COUNT(1) > 1)          -- a repeat
           -- an insert takes active skills only; an update may also keep an inactive skill the job already has (checked under the Job row lock below)
           OR (@ActionId = 1 AND EXISTS (SELECT 1 FROM @SkillId AS x WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        SET @CuriaOffice = CASE WHEN @UnitKind = 1 THEN @CuriaOffice END;        -- a Curia office belongs to a diocese job only
        SET @ApplyUrl = CASE WHEN @ApplyMethod = 2 THEN @ApplyUrl END;
    END

    IF @ActionId = 1        -- insert a Draft
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, CreatedBy)
            VALUES (@UnitKind, @UnitId, @HiringKind, @HiringId, @HiringName, @CuriaOffice, @Title, @CategoryId, @EmploymentTypeId, @Openings, @AboutRole,
                    @Responsibilities, @RequiredQualifications, @PreferredQualifications, @Benefits, @ExperienceLevelId, @EducationLevelId, @WorkplaceTypeId,
                    @Location, @SalaryFrom, @SalaryTo, ISNULL(@CurrencyCode, 'USD'), @SalaryPer, ISNULL(@ShowSalary, 0), @StartDate, @ClosingDate, @ContactName,
                    @ContactEmail, @ContactPhone, @ApplyMethod, @ApplyUrl, @ResumeMode, @CoverLetterMode, @AccountId);
            SET @NewId = SCOPE_IDENTITY();
            EXEC JobPortal.usp_Job_SaveLists @Id = @NewId, @SkillIds = @SkillIds, @Languages = @Languages, @Requirements = @Requirements;
            -- the default audience (JP2, 696): a diocese job its diocese, a parish job its parish; an organization has no place
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, CAST(CASE @UnitKind WHEN 1 THEN 1 ELSE 3 END AS tinyint), @UnitId WHERE @UnitKind IN (1, 2);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- update a Draft, Scheduled or Open job
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result;
                RETURN;
            END
            -- every skill is active, or one the job already has (an inactive skill is kept on edit, never added) (698)
            IF EXISTS (SELECT 1 FROM @SkillId AS x
                       WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)
                         AND NOT EXISTS (SELECT 1 FROM JobPortal.JobSkill AS s WHERE s.JobId = @Id AND s.SkillId = x.SkillId))
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -6 AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET HiringKind = @HiringKind, HiringId = @HiringId, HiringName = @HiringName, CuriaOffice = @CuriaOffice, Title = @Title, CategoryId = @CategoryId,
                EmploymentTypeId = @EmploymentTypeId, Openings = @Openings, AboutRole = @AboutRole, Responsibilities = @Responsibilities,
                RequiredQualifications = @RequiredQualifications, PreferredQualifications = @PreferredQualifications, Benefits = @Benefits,
                ExperienceLevelId = @ExperienceLevelId, EducationLevelId = @EducationLevelId, WorkplaceTypeId = @WorkplaceTypeId, Location = @Location,
                SalaryFrom = @SalaryFrom, SalaryTo = @SalaryTo, CurrencyCode = ISNULL(@CurrencyCode, 'USD'), SalaryPer = @SalaryPer, ShowSalary = ISNULL(@ShowSalary, 0),
                StartDate = @StartDate, ClosingDate = @ClosingDate, ContactName = @ContactName, ContactEmail = @ContactEmail, ContactPhone = @ContactPhone,
                ApplyMethod = @ApplyMethod, ApplyUrl = @ApplyUrl, ResumeMode = @ResumeMode, CoverLetterMode = @CoverLetterMode, UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            EXEC JobPortal.usp_Job_SaveLists @Id = @Id, @SkillIds = @SkillIds, @Languages = @Languages, @Requirements = @Requirements;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- delete a Draft (soft); the API removes its files
    BEGIN
        UPDATE JobPortal.Job
        SET IsDeleted = 1, UpdatedBy = @AccountId, UpdatedAt = @Now, @OldFile = CoverFileName, @OldFile2 = DescriptionFileName, @Status = Status
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0 AND Status = 1;

        IF @@ROWCOUNT = 1
            SELECT 1 AS Result, @OldFile AS CoverFileName, @OldFile2 AS DescriptionFileName;
        ELSE
            SELECT CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0) THEN -4 ELSE -1 END AS Result,
                   CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName;
    END
    ELSE IF @ActionId = 4        -- one job with its lists
    BEGIN
        SELECT @NewId = Id FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

        SELECT j.Id, j.HiringKind, j.HiringId, j.HiringName, j.CuriaOffice, j.Title, j.CategoryId, c.Name AS CategoryName, j.EmploymentTypeId,
               et.Name AS EmploymentTypeName, j.Openings, j.AboutRole, j.Responsibilities, j.RequiredQualifications, j.PreferredQualifications, j.Benefits,
               j.ExperienceLevelId, el.Name AS ExperienceLevelName, j.EducationLevelId, ed.Name AS EducationLevelName, j.WorkplaceTypeId, wt.Name AS WorkplaceTypeName,
               j.Location, j.SalaryFrom, j.SalaryTo, j.CurrencyCode, j.SalaryPer, j.ShowSalary, j.StartDate, j.ClosingDate, j.PublishAt, j.Status,
               CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State,
               j.ClosedAt, j.ContactName, j.ContactEmail, j.ContactPhone, j.ApplyMethod, j.ApplyUrl, j.ResumeMode, j.CoverLetterMode, j.ExternalClickCount,
               j.CoverFileName, j.DescriptionFileName, j.DescriptionFileTitle, e.LogoFileName AS EmployerLogoFileName,
               TRIM(CONCAT(a.FirstName, N' ', a.LastName)) AS PostedByName, j.CreatedAt, j.UpdatedAt
        FROM JobPortal.Job AS j
        JOIN dbo.InstitutionRoleCategory AS c ON c.Id = j.CategoryId
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
        JOIN JobPortal.Account AS a ON a.Id = j.CreatedBy
        LEFT JOIN JobPortal.ExperienceLevel AS el ON el.Id = j.ExperienceLevelId
        LEFT JOIN JobPortal.EducationLevel AS ed ON ed.Id = j.EducationLevelId
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = j.OwnerKind AND e.UnitId = j.OwnerId
        WHERE j.Id = @NewId;

        SELECT k.Id, k.Name, k.IsActive FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.JobId = @NewId ORDER BY s.SortOrder, k.Name;
        SELECT l.Name FROM JobPortal.JobLanguage AS l WHERE l.JobId = @NewId ORDER BY l.SortOrder;
        SELECT r.Text FROM JobPortal.JobRequirement AS r WHERE r.JobId = @NewId ORDER BY r.SortOrder;
    END
    ELSE IF @ActionId = 5        -- My Jobs: one page, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        SELECT j.Id, j.Title, j.HiringName, et.Name AS EmploymentTypeName, j.Location, j.ApplyMethod, st.State, j.ClosingDate, j.PublishAt, j.CreatedAt,
               CAST(CASE WHEN j.CoverFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover
        FROM JobPortal.Job AS j
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern)
          AND (@State IS NULL OR st.State = @State)
        ORDER BY CASE WHEN @SortBy = 'Title' AND @SortDescending = 0 THEN j.Title END ASC,
                 CASE WHEN @SortBy = 'Title' AND @SortDescending = 1 THEN j.Title END DESC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 0 THEN j.ClosingDate END ASC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 1 THEN j.ClosingDate END DESC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 0 THEN st.State END ASC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 1 THEN st.State END DESC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 0 THEN j.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 1 THEN j.CreatedAt END DESC,
                 j.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1)
        FROM JobPortal.Job AS j
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern)
          AND (@State IS NULL OR st.State = @State)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (6, 7, 8)        -- 6 publish or re-schedule, 7 close, 8 reopen
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @OldClosing = ClosingDate, @OldPublishAt = PublishAt, @JobHiringKind = HiringKind, @JobHiringId = HiringId,
                   @JobCategoryId = CategoryId
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            SET @PublishAt = CASE WHEN @PublishAt IS NULL OR @PublishAt < @Now THEN @Now ELSE @PublishAt END;

            DECLARE @Refusal int =
                CASE WHEN @Status IS NULL THEN -1
                     -- publish: a Draft, or a Scheduled job (published, not yet live, not closed)
                     WHEN @ActionId = 6 AND NOT (@Status = 1 OR (@Status = 2 AND @OldPublishAt > @Now AND @OldClosing >= @Today)) THEN -4
                     WHEN @ActionId = 6 AND (@OldClosing < @Today OR @OldClosing < CAST(@PublishAt AS date)) THEN -5
                     -- close: a Scheduled or Open job
                     WHEN @ActionId = 7 AND NOT (@Status = 2 AND @OldClosing >= @Today) THEN -4
                     -- reopen: a Closed job (by hand or by its date), with a new closing date not passed
                     WHEN @ActionId = 8 AND NOT (@Status = 3 OR (@Status = 2 AND @OldClosing < @Today)) THEN -4
                     WHEN @ActionId = 8 AND (@ClosingDate IS NULL OR @ClosingDate < @Today) THEN -5
                     -- publish and reopen make the job live: the hiring unit must still be the poster's (a sponsorship may have ended) and the category active
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId) THEN -3
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
                     -- publish and reopen need an audience (JP2, 696): nobody would see a job without one
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudience WHERE JobId = @Id) THEN -9
                     -- and every stored place must still be one the poster may choose and live (697): a place deleted, or a parish moved, since the save
                     WHEN @ActionId IN (6, 8) AND EXISTS (SELECT 1 FROM JobPortal.JobAudience AS au WHERE au.JobId = @Id
                                                          AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId))) THEN -10
                     -- and every stored group must still be one the poster may choose (771, JP8 D8-4): a kind switched off, a ministry or congregation no longer live
                     WHEN @ActionId IN (6, 8) AND EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id
                                                          AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudienceGroupAllowed(@UnitKind, @UnitId, g.GroupKind, g.GroupId))) THEN -11
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET Status = CASE WHEN @ActionId = 7 THEN 3 ELSE 2 END,
                PublishAt = CASE WHEN @ActionId = 6 THEN @PublishAt ELSE PublishAt END,
                ClosedAt = CASE WHEN @ActionId = 7 THEN @Now END,
                ClosingDate = CASE WHEN @ActionId = 8 THEN @ClosingDate ELSE ClosingDate END,
                UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9        -- duplicate as a new Draft with its form (unlocked), without files; the title gets " (Copy)" (913)
    BEGIN
        DECLARE @QuestionMap TABLE (OldId int NOT NULL PRIMARY KEY, NewId int NOT NULL);
        SELECT @JobHiringKind = HiringKind, @JobHiringId = HiringId, @JobCategoryId = CategoryId
        FROM JobPortal.Job
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId;
        DECLARE @CopyRefusal int =
            CASE WHEN @JobHiringKind IS NULL THEN -1
                 WHEN @HiringName IS NULL THEN -3        -- the copy may only hire for a unit the poster may still act for
                 WHEN NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
            END;
        IF @CopyRefusal IS NOT NULL
        BEGIN
            SELECT @CopyRefusal AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                   CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, OpenToMovers, CreatedBy)
            SELECT OwnerKind, OwnerId, HiringKind, HiringId, @HiringName, CuriaOffice, CONCAT(LEFT(Title, 143), N' (Copy)'), CategoryId, EmploymentTypeId, Openings, AboutRole,
                   Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                   Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                   ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, OpenToMovers, @AccountId
            FROM JobPortal.Job
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -1 AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                       CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
                RETURN;
            END

            SET @NewId = SCOPE_IDENTITY();
            -- the active skills only (698): a skill no longer listed stays on the source job but is not copied
            INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder)
            SELECT @NewId, s.SkillId, CAST(ROW_NUMBER() OVER (ORDER BY s.SortOrder, s.SkillId) AS tinyint)
            FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId AND k.IsActive = 1
            WHERE s.JobId = @Id;
            INSERT INTO JobPortal.JobLanguage (JobId, SortOrder, Name) SELECT @NewId, SortOrder, Name FROM JobPortal.JobLanguage WHERE JobId = @Id;
            INSERT INTO JobPortal.JobRequirement (JobId, SortOrder, Text) SELECT @NewId, SortOrder, Text FROM JobPortal.JobRequirement WHERE JobId = @Id;
            -- the audience (JP2, 696): the places that are still allowed and live (697); OpenToMovers was copied with the job row
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, au.PlaceKind, au.PlaceId FROM JobPortal.JobAudience AS au
            WHERE au.JobId = @Id AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId));
            -- the groups (778): EVERY group of the source, unchanged. Groups only narrow, so a copy that lost a group would be seen by more people than the
            -- source (one that lost all would go to everyone in its places). A group that no longer passes fn_AudienceGroupAllowed stays on the Draft; publish
            -- refuses it (-11) until the poster changes Who Can See It
            INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
            SELECT @NewId, g.GroupKind, g.GroupId FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id;
            -- the application form (JP1b): the questions, then their options through the old-to-new question map; FormLockedAt stays NULL on the copy
            MERGE INTO JobPortal.JobQuestion AS t
            USING (SELECT Id, SortOrder, Kind, Text, HelpText, IsRequired FROM JobPortal.JobQuestion WHERE JobId = @Id) AS s
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (JobId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@NewId, s.SortOrder, s.Kind, s.Text, s.HelpText, s.IsRequired)
            OUTPUT s.Id, inserted.Id INTO @QuestionMap (OldId, NewId);
            INSERT INTO JobPortal.JobQuestionOption (QuestionId, SortOrder, Text, IsScreenOut)
            SELECT m.NewId, o.SortOrder, o.Text, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o JOIN @QuestionMap AS m ON m.OldId = o.QuestionId;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result, CoverFileName, DescriptionFileName, DescriptionFileTitle FROM JobPortal.Job WHERE Id = @Id;
    END
    ELSE IF @ActionId IN (10, 11)        -- 10 cover photo, 11 job-description file
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @OldFile = CASE WHEN @ActionId = 10 THEN CoverFileName ELSE DescriptionFileName END, @Status = Status, @OldClosing = ClosingDate
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3 OR (@Status = 2 AND @OldClosing < @Today)        -- a Closed job (by hand or by its date) keeps its files
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            IF @ActionId = 10
                UPDATE JobPortal.Job SET CoverFileName = @FileName, UpdatedBy = @AccountId, UpdatedAt = @Now WHERE Id = @Id;
            ELSE
                UPDATE JobPortal.Job SET DescriptionFileName = @FileName, DescriptionFileTitle = CASE WHEN @FileName IS NULL THEN NULL ELSE @FileTitle END,
                                         UpdatedBy = @AccountId, UpdatedAt = @Now
                WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @OldFile AS OldFileName;
    END
    ELSE IF @ActionId = 12        -- the options of the job form
    BEGIN
        SELECT HiringKind, HiringId, HiringName, DefaultLocation FROM JobPortal.fn_PosterHiringUnit(@AccountId) ORDER BY SortGroup, HiringName, HiringId;
        SELECT Id, Name FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY SortOrder, Name;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.ExperienceLevel ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EducationLevel ORDER BY SortOrder;
        SELECT Id, Name FROM JobPortal.Skill WHERE IsActive = 1 ORDER BY Name, Id;        -- the fixed skill list (698), about 150 rows
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Job_Manage: unknown @ActionId.', 1;
END
GO
GO
SET NOEXEC OFF;
GO

-- =============================================================================================================
-- Part 5: 914_JobPortal_Job_CloseDateAndSearch.sql  (My Jobs search columns; Close sets today as the closing date; needs part 4)
-- =============================================================================================================
IF OBJECT_ID(N'JobPortal.usp_Job_Manage', N'P') IS NULL OR OBJECT_ID(N'JobPortal.JobAudienceGroup', N'U') IS NULL
BEGIN
    PRINT N'Part 5 SKIPPED (914_JobPortal_Job_CloseDateAndSearch.sql): needs the Job Portal through script 778 (JobPortal.usp_Job_Manage, JobPortal.JobAudienceGroup).';
    SET NOEXEC ON;
END
ELSE
    PRINT N'Part 5: 914_JobPortal_Job_CloseDateAndSearch.sql';
GO
-- 914_JobPortal_Job_CloseDateAndSearch.sql
-- Job Portal, TSL defects 2026-12-16 (My Jobs). 913 is applied and not edited.
--
--   JobPortal.usp_Job_Manage   re-created from 913 (ActionIds 1 to 12, parameters and result sets unchanged), with:
--     5 (My Jobs list)  @Search matches anywhere in Title, Hiring For (HiringName), Location or Employment Type (was: the start of Title only). Typed
--                       wildcards stay escaped. One poster unit's jobs (tens to hundreds), so the scan of a contains search is accepted
--                       (owner volume ~10,000, jobportal-expected-volume).
--     7 (close)         a job closed by hand before its closing date gets today (@Today, the earliest calendar date anywhere, as every date check here)
--                       as its ClosingDate, so My Jobs shows the date it closed; ClosedAt still keeps the exact time. Reopen (8) asks for a new date as before.
--
-- NEVER RE-RUN an older script that defines JobPortal.usp_Job_Manage after this one (691, 692, 694, 696, 697, 698, 771, 778, 913).
-- Depends on: 913. Safe to run more than once. Run with sqlcmd -C -I -b. No secrets, no personal data.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Job_Manage
    @ActionId                int,
    @AccountId               int,
    @Id                      int            = NULL,
    @HiringKind              tinyint        = NULL,
    @HiringId                int            = NULL,
    @CuriaOffice             nvarchar(150)  = NULL,
    @Title                   nvarchar(150)  = NULL,
    @CategoryId              int            = NULL,
    @EmploymentTypeId        tinyint        = NULL,
    @Openings                smallint       = NULL,
    @AboutRole               nvarchar(max)  = NULL,
    @Responsibilities        nvarchar(max)  = NULL,
    @RequiredQualifications  nvarchar(max)  = NULL,
    @PreferredQualifications nvarchar(max)  = NULL,
    @Benefits                nvarchar(max)  = NULL,
    @ExperienceLevelId       tinyint        = NULL,
    @EducationLevelId        tinyint        = NULL,
    @WorkplaceTypeId         tinyint        = NULL,
    @Location                nvarchar(200)  = NULL,
    @SalaryFrom              decimal(18, 2) = NULL,
    @SalaryTo                decimal(18, 2) = NULL,
    @CurrencyCode            char(3)        = NULL,
    @SalaryPer               tinyint        = NULL,
    @ShowSalary              bit            = NULL,
    @StartDate               date           = NULL,
    @ClosingDate             date           = NULL,
    @ContactName             nvarchar(100)  = NULL,
    @ContactEmail            nvarchar(255)  = NULL,
    @ContactPhone            nvarchar(20)   = NULL,
    @ApplyMethod             tinyint        = NULL,
    @ApplyUrl                nvarchar(500)  = NULL,
    @ResumeMode              tinyint        = NULL,
    @CoverLetterMode         tinyint        = NULL,
    @SkillIds                nvarchar(max)  = NULL,
    @Languages               nvarchar(max)  = NULL,
    @Requirements            nvarchar(max)  = NULL,
    @PublishAt               datetime2(3)   = NULL,
    @FileName                nvarchar(100)  = NULL,
    @FileTitle               nvarchar(150)  = NULL,
    @State                   tinyint        = NULL,
    @PageNumber              int            = 1,
    @PageSize                int            = 10,
    @Search                  nvarchar(100)  = NULL,
    @SortBy                  varchar(50)    = NULL,
    @SortDescending          bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @HiringName nvarchar(250), @Status tinyint, @OldClosing date, @OldPublishAt datetime2(3), @NewId int,
            @OldFile nvarchar(100), @OldFile2 nvarchar(100), @OldTitle nvarchar(150), @JobHiringKind tinyint, @JobHiringId int, @JobCategoryId int,
            @SkillsMax int = 20,                 -- skills of one job (API JobLimits.SkillsMax)
            @SkillIdsMaxLength int = 1000,       -- characters of @SkillIds: far above 20 ids, refused before any ISJSON or OPENJSON (698)
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    DECLARE @SkillId TABLE (Position int NOT NULL PRIMARY KEY, SkillId int NULL);
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId IN (1, 2, 3, 6, 7, 8, 9, 10, 11) AND @UnitId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)        -- insert or update: the hiring unit and the lookups are checked first
    BEGIN
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @HiringKind AND HiringId = @HiringId;
        IF @HiringName IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @CategoryId AND IsActive = 1)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType WHERE Id = @EmploymentTypeId)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType WHERE Id = @WorkplaceTypeId)
           OR (@ExperienceLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.ExperienceLevel WHERE Id = @ExperienceLevelId))
           OR (@EducationLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.EducationLevel WHERE Id = @EducationLevelId))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        -- the skill ids (698): the length first, in its own IF, before ISJSON or OPENJSON read the text
        IF DATALENGTH(@SkillIds) / 2 > @SkillIdsMaxLength
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
        IF @SkillIds IS NOT NULL AND (ISJSON(@SkillIds) = 0 OR LEFT(LTRIM(@SkillIds), 1) <> N'[')        -- not a JSON array
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
        INSERT INTO @SkillId (Position, SkillId)
        SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(ISNULL(@SkillIds, N'[]')) AS j;
        IF (SELECT COUNT(1) FROM @SkillId) > @SkillsMax
           OR EXISTS (SELECT 1 FROM @SkillId WHERE SkillId IS NULL OR SkillId <= 0)        -- not a whole number above 0
           OR EXISTS (SELECT 1 FROM @SkillId GROUP BY SkillId HAVING COUNT(1) > 1)          -- a repeat
           -- an insert takes active skills only; an update may also keep an inactive skill the job already has (checked under the Job row lock below)
           OR (@ActionId = 1 AND EXISTS (SELECT 1 FROM @SkillId AS x WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        SET @CuriaOffice = CASE WHEN @UnitKind = 1 THEN @CuriaOffice END;        -- a Curia office belongs to a diocese job only
        SET @ApplyUrl = CASE WHEN @ApplyMethod = 2 THEN @ApplyUrl END;
    END

    IF @ActionId = 1        -- insert a Draft
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, CreatedBy)
            VALUES (@UnitKind, @UnitId, @HiringKind, @HiringId, @HiringName, @CuriaOffice, @Title, @CategoryId, @EmploymentTypeId, @Openings, @AboutRole,
                    @Responsibilities, @RequiredQualifications, @PreferredQualifications, @Benefits, @ExperienceLevelId, @EducationLevelId, @WorkplaceTypeId,
                    @Location, @SalaryFrom, @SalaryTo, ISNULL(@CurrencyCode, 'USD'), @SalaryPer, ISNULL(@ShowSalary, 0), @StartDate, @ClosingDate, @ContactName,
                    @ContactEmail, @ContactPhone, @ApplyMethod, @ApplyUrl, @ResumeMode, @CoverLetterMode, @AccountId);
            SET @NewId = SCOPE_IDENTITY();
            EXEC JobPortal.usp_Job_SaveLists @Id = @NewId, @SkillIds = @SkillIds, @Languages = @Languages, @Requirements = @Requirements;
            -- the default audience (JP2, 696): a diocese job its diocese, a parish job its parish; an organization has no place
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, CAST(CASE @UnitKind WHEN 1 THEN 1 ELSE 3 END AS tinyint), @UnitId WHERE @UnitKind IN (1, 2);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- update a Draft, Scheduled or Open job
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result;
                RETURN;
            END
            -- every skill is active, or one the job already has (an inactive skill is kept on edit, never added) (698)
            IF EXISTS (SELECT 1 FROM @SkillId AS x
                       WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)
                         AND NOT EXISTS (SELECT 1 FROM JobPortal.JobSkill AS s WHERE s.JobId = @Id AND s.SkillId = x.SkillId))
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -6 AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET HiringKind = @HiringKind, HiringId = @HiringId, HiringName = @HiringName, CuriaOffice = @CuriaOffice, Title = @Title, CategoryId = @CategoryId,
                EmploymentTypeId = @EmploymentTypeId, Openings = @Openings, AboutRole = @AboutRole, Responsibilities = @Responsibilities,
                RequiredQualifications = @RequiredQualifications, PreferredQualifications = @PreferredQualifications, Benefits = @Benefits,
                ExperienceLevelId = @ExperienceLevelId, EducationLevelId = @EducationLevelId, WorkplaceTypeId = @WorkplaceTypeId, Location = @Location,
                SalaryFrom = @SalaryFrom, SalaryTo = @SalaryTo, CurrencyCode = ISNULL(@CurrencyCode, 'USD'), SalaryPer = @SalaryPer, ShowSalary = ISNULL(@ShowSalary, 0),
                StartDate = @StartDate, ClosingDate = @ClosingDate, ContactName = @ContactName, ContactEmail = @ContactEmail, ContactPhone = @ContactPhone,
                ApplyMethod = @ApplyMethod, ApplyUrl = @ApplyUrl, ResumeMode = @ResumeMode, CoverLetterMode = @CoverLetterMode, UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            EXEC JobPortal.usp_Job_SaveLists @Id = @Id, @SkillIds = @SkillIds, @Languages = @Languages, @Requirements = @Requirements;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- delete a Draft (soft); the API removes its files
    BEGIN
        UPDATE JobPortal.Job
        SET IsDeleted = 1, UpdatedBy = @AccountId, UpdatedAt = @Now, @OldFile = CoverFileName, @OldFile2 = DescriptionFileName, @Status = Status
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0 AND Status = 1;

        IF @@ROWCOUNT = 1
            SELECT 1 AS Result, @OldFile AS CoverFileName, @OldFile2 AS DescriptionFileName;
        ELSE
            SELECT CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0) THEN -4 ELSE -1 END AS Result,
                   CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName;
    END
    ELSE IF @ActionId = 4        -- one job with its lists
    BEGIN
        SELECT @NewId = Id FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

        SELECT j.Id, j.HiringKind, j.HiringId, j.HiringName, j.CuriaOffice, j.Title, j.CategoryId, c.Name AS CategoryName, j.EmploymentTypeId,
               et.Name AS EmploymentTypeName, j.Openings, j.AboutRole, j.Responsibilities, j.RequiredQualifications, j.PreferredQualifications, j.Benefits,
               j.ExperienceLevelId, el.Name AS ExperienceLevelName, j.EducationLevelId, ed.Name AS EducationLevelName, j.WorkplaceTypeId, wt.Name AS WorkplaceTypeName,
               j.Location, j.SalaryFrom, j.SalaryTo, j.CurrencyCode, j.SalaryPer, j.ShowSalary, j.StartDate, j.ClosingDate, j.PublishAt, j.Status,
               CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State,
               j.ClosedAt, j.ContactName, j.ContactEmail, j.ContactPhone, j.ApplyMethod, j.ApplyUrl, j.ResumeMode, j.CoverLetterMode, j.ExternalClickCount,
               j.CoverFileName, j.DescriptionFileName, j.DescriptionFileTitle, e.LogoFileName AS EmployerLogoFileName,
               TRIM(CONCAT(a.FirstName, N' ', a.LastName)) AS PostedByName, j.CreatedAt, j.UpdatedAt
        FROM JobPortal.Job AS j
        JOIN dbo.InstitutionRoleCategory AS c ON c.Id = j.CategoryId
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
        JOIN JobPortal.Account AS a ON a.Id = j.CreatedBy
        LEFT JOIN JobPortal.ExperienceLevel AS el ON el.Id = j.ExperienceLevelId
        LEFT JOIN JobPortal.EducationLevel AS ed ON ed.Id = j.EducationLevelId
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = j.OwnerKind AND e.UnitId = j.OwnerId
        WHERE j.Id = @NewId;

        SELECT k.Id, k.Name, k.IsActive FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.JobId = @NewId ORDER BY s.SortOrder, k.Name;
        SELECT l.Name FROM JobPortal.JobLanguage AS l WHERE l.JobId = @NewId ORDER BY l.SortOrder;
        SELECT r.Text FROM JobPortal.JobRequirement AS r WHERE r.JobId = @NewId ORDER BY r.SortOrder;
    END
    ELSE IF @ActionId = 5        -- My Jobs: one page, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;        -- anywhere in the text (914)

        SELECT j.Id, j.Title, j.HiringName, et.Name AS EmploymentTypeName, j.Location, j.ApplyMethod, st.State, j.ClosingDate, j.PublishAt, j.CreatedAt,
               CAST(CASE WHEN j.CoverFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover
        FROM JobPortal.Job AS j
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern OR j.HiringName LIKE @Pattern OR j.Location LIKE @Pattern OR et.Name LIKE @Pattern)        -- 914
          AND (@State IS NULL OR st.State = @State)
        ORDER BY CASE WHEN @SortBy = 'Title' AND @SortDescending = 0 THEN j.Title END ASC,
                 CASE WHEN @SortBy = 'Title' AND @SortDescending = 1 THEN j.Title END DESC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 0 THEN j.ClosingDate END ASC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 1 THEN j.ClosingDate END DESC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 0 THEN st.State END ASC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 1 THEN st.State END DESC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 0 THEN j.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 1 THEN j.CreatedAt END DESC,
                 j.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1)
        FROM JobPortal.Job AS j
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern OR j.HiringName LIKE @Pattern OR j.Location LIKE @Pattern OR et.Name LIKE @Pattern)        -- 914
          AND (@State IS NULL OR st.State = @State)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (6, 7, 8)        -- 6 publish or re-schedule, 7 close, 8 reopen
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @OldClosing = ClosingDate, @OldPublishAt = PublishAt, @JobHiringKind = HiringKind, @JobHiringId = HiringId,
                   @JobCategoryId = CategoryId
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            SET @PublishAt = CASE WHEN @PublishAt IS NULL OR @PublishAt < @Now THEN @Now ELSE @PublishAt END;

            DECLARE @Refusal int =
                CASE WHEN @Status IS NULL THEN -1
                     -- publish: a Draft, or a Scheduled job (published, not yet live, not closed)
                     WHEN @ActionId = 6 AND NOT (@Status = 1 OR (@Status = 2 AND @OldPublishAt > @Now AND @OldClosing >= @Today)) THEN -4
                     WHEN @ActionId = 6 AND (@OldClosing < @Today OR @OldClosing < CAST(@PublishAt AS date)) THEN -5
                     -- close: a Scheduled or Open job
                     WHEN @ActionId = 7 AND NOT (@Status = 2 AND @OldClosing >= @Today) THEN -4
                     -- reopen: a Closed job (by hand or by its date), with a new closing date not passed
                     WHEN @ActionId = 8 AND NOT (@Status = 3 OR (@Status = 2 AND @OldClosing < @Today)) THEN -4
                     WHEN @ActionId = 8 AND (@ClosingDate IS NULL OR @ClosingDate < @Today) THEN -5
                     -- publish and reopen make the job live: the hiring unit must still be the poster's (a sponsorship may have ended) and the category active
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId) THEN -3
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
                     -- publish and reopen need an audience (JP2, 696): nobody would see a job without one
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudience WHERE JobId = @Id) THEN -9
                     -- and every stored place must still be one the poster may choose and live (697): a place deleted, or a parish moved, since the save
                     WHEN @ActionId IN (6, 8) AND EXISTS (SELECT 1 FROM JobPortal.JobAudience AS au WHERE au.JobId = @Id
                                                          AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId))) THEN -10
                     -- and every stored group must still be one the poster may choose (771, JP8 D8-4): a kind switched off, a ministry or congregation no longer live
                     WHEN @ActionId IN (6, 8) AND EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id
                                                          AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudienceGroupAllowed(@UnitKind, @UnitId, g.GroupKind, g.GroupId))) THEN -11
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET Status = CASE WHEN @ActionId = 7 THEN 3 ELSE 2 END,
                PublishAt = CASE WHEN @ActionId = 6 THEN @PublishAt ELSE PublishAt END,
                ClosedAt = CASE WHEN @ActionId = 7 THEN @Now END,
                -- 914: a job closed by hand before its closing date gets today as its closing date (My Jobs shows when it closed; Reopen asks for a new one)
                ClosingDate = CASE WHEN @ActionId = 8 THEN @ClosingDate WHEN @ActionId = 7 AND ClosingDate > @Today THEN @Today ELSE ClosingDate END,
                UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9        -- duplicate as a new Draft with its form (unlocked), without files; the title gets " (Copy)" (913)
    BEGIN
        DECLARE @QuestionMap TABLE (OldId int NOT NULL PRIMARY KEY, NewId int NOT NULL);
        SELECT @JobHiringKind = HiringKind, @JobHiringId = HiringId, @JobCategoryId = CategoryId
        FROM JobPortal.Job
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId;
        DECLARE @CopyRefusal int =
            CASE WHEN @JobHiringKind IS NULL THEN -1
                 WHEN @HiringName IS NULL THEN -3        -- the copy may only hire for a unit the poster may still act for
                 WHEN NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
            END;
        IF @CopyRefusal IS NOT NULL
        BEGIN
            SELECT @CopyRefusal AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                   CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, OpenToMovers, CreatedBy)
            SELECT OwnerKind, OwnerId, HiringKind, HiringId, @HiringName, CuriaOffice, CONCAT(LEFT(Title, 143), N' (Copy)'), CategoryId, EmploymentTypeId, Openings, AboutRole,
                   Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                   Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                   ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, OpenToMovers, @AccountId
            FROM JobPortal.Job
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -1 AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                       CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
                RETURN;
            END

            SET @NewId = SCOPE_IDENTITY();
            -- the active skills only (698): a skill no longer listed stays on the source job but is not copied
            INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder)
            SELECT @NewId, s.SkillId, CAST(ROW_NUMBER() OVER (ORDER BY s.SortOrder, s.SkillId) AS tinyint)
            FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId AND k.IsActive = 1
            WHERE s.JobId = @Id;
            INSERT INTO JobPortal.JobLanguage (JobId, SortOrder, Name) SELECT @NewId, SortOrder, Name FROM JobPortal.JobLanguage WHERE JobId = @Id;
            INSERT INTO JobPortal.JobRequirement (JobId, SortOrder, Text) SELECT @NewId, SortOrder, Text FROM JobPortal.JobRequirement WHERE JobId = @Id;
            -- the audience (JP2, 696): the places that are still allowed and live (697); OpenToMovers was copied with the job row
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, au.PlaceKind, au.PlaceId FROM JobPortal.JobAudience AS au
            WHERE au.JobId = @Id AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId));
            -- the groups (778): EVERY group of the source, unchanged. Groups only narrow, so a copy that lost a group would be seen by more people than the
            -- source (one that lost all would go to everyone in its places). A group that no longer passes fn_AudienceGroupAllowed stays on the Draft; publish
            -- refuses it (-11) until the poster changes Who Can See It
            INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
            SELECT @NewId, g.GroupKind, g.GroupId FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id;
            -- the application form (JP1b): the questions, then their options through the old-to-new question map; FormLockedAt stays NULL on the copy
            MERGE INTO JobPortal.JobQuestion AS t
            USING (SELECT Id, SortOrder, Kind, Text, HelpText, IsRequired FROM JobPortal.JobQuestion WHERE JobId = @Id) AS s
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (JobId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@NewId, s.SortOrder, s.Kind, s.Text, s.HelpText, s.IsRequired)
            OUTPUT s.Id, inserted.Id INTO @QuestionMap (OldId, NewId);
            INSERT INTO JobPortal.JobQuestionOption (QuestionId, SortOrder, Text, IsScreenOut)
            SELECT m.NewId, o.SortOrder, o.Text, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o JOIN @QuestionMap AS m ON m.OldId = o.QuestionId;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result, CoverFileName, DescriptionFileName, DescriptionFileTitle FROM JobPortal.Job WHERE Id = @Id;
    END
    ELSE IF @ActionId IN (10, 11)        -- 10 cover photo, 11 job-description file
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @OldFile = CASE WHEN @ActionId = 10 THEN CoverFileName ELSE DescriptionFileName END, @Status = Status, @OldClosing = ClosingDate
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3 OR (@Status = 2 AND @OldClosing < @Today)        -- a Closed job (by hand or by its date) keeps its files
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            IF @ActionId = 10
                UPDATE JobPortal.Job SET CoverFileName = @FileName, UpdatedBy = @AccountId, UpdatedAt = @Now WHERE Id = @Id;
            ELSE
                UPDATE JobPortal.Job SET DescriptionFileName = @FileName, DescriptionFileTitle = CASE WHEN @FileName IS NULL THEN NULL ELSE @FileTitle END,
                                         UpdatedBy = @AccountId, UpdatedAt = @Now
                WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @OldFile AS OldFileName;
    END
    ELSE IF @ActionId = 12        -- the options of the job form
    BEGIN
        SELECT HiringKind, HiringId, HiringName, DefaultLocation FROM JobPortal.fn_PosterHiringUnit(@AccountId) ORDER BY SortGroup, HiringName, HiringId;
        SELECT Id, Name FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY SortOrder, Name;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.ExperienceLevel ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EducationLevel ORDER BY SortOrder;
        SELECT Id, Name FROM JobPortal.Skill WHERE IsActive = 1 ORDER BY Name, Id;        -- the fixed skill list (698), about 150 rows
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Job_Manage: unknown @ActionId.', 1;
END
GO
GO
SET NOEXEC OFF;
GO

-- =============================================================================================================
-- Part 6: 915_JobPortal_Job_ScheduledClosingDate.sql  (a Scheduled job's closing date not before its publish date; needs part 5)
-- =============================================================================================================
IF OBJECT_ID(N'JobPortal.usp_Job_Manage', N'P') IS NULL OR OBJECT_ID(N'JobPortal.JobAudienceGroup', N'U') IS NULL
BEGIN
    PRINT N'Part 6 SKIPPED (915_JobPortal_Job_ScheduledClosingDate.sql): needs the Job Portal through script 778 (JobPortal.usp_Job_Manage, JobPortal.JobAudienceGroup).';
    SET NOEXEC ON;
END
ELSE
    PRINT N'Part 6: 915_JobPortal_Job_ScheduledClosingDate.sql';
GO
-- 915_JobPortal_Job_ScheduledClosingDate.sql
-- Job Portal, TSL defect 2026-12-16 (Job Details screenshot: a Scheduled job publishing 12/20 with closing date 12/16). 914 is applied and not edited.
--
--   JobPortal.usp_Job_Manage   re-created from 914 (ActionIds 1 to 12, parameters and result sets unchanged except one new refusal), with:
--     2 (update)  a Scheduled job (Status 2, PublishAt in the future) whose new @ClosingDate is before the publish date is refused with -5
--                 (JobManageStatus.ClosingDatePassed, 422 "The closing date has passed or is before the publish date. Choose a later closing date."),
--                 the rule publish (6) already applies. Nothing is written on a refusal.
--
-- NEVER RE-RUN an older script that defines JobPortal.usp_Job_Manage after this one (691, 692, 694, 696, 697, 698, 771, 778, 913, 914).
-- Depends on: 914. Deploy with the JobPortal API that maps -5 on UpdateJob to 422 (an older API answers it with 500 "save failed").
-- Safe to run more than once. Run with sqlcmd -C -I -b. No secrets, no personal data.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Job_Manage
    @ActionId                int,
    @AccountId               int,
    @Id                      int            = NULL,
    @HiringKind              tinyint        = NULL,
    @HiringId                int            = NULL,
    @CuriaOffice             nvarchar(150)  = NULL,
    @Title                   nvarchar(150)  = NULL,
    @CategoryId              int            = NULL,
    @EmploymentTypeId        tinyint        = NULL,
    @Openings                smallint       = NULL,
    @AboutRole               nvarchar(max)  = NULL,
    @Responsibilities        nvarchar(max)  = NULL,
    @RequiredQualifications  nvarchar(max)  = NULL,
    @PreferredQualifications nvarchar(max)  = NULL,
    @Benefits                nvarchar(max)  = NULL,
    @ExperienceLevelId       tinyint        = NULL,
    @EducationLevelId        tinyint        = NULL,
    @WorkplaceTypeId         tinyint        = NULL,
    @Location                nvarchar(200)  = NULL,
    @SalaryFrom              decimal(18, 2) = NULL,
    @SalaryTo                decimal(18, 2) = NULL,
    @CurrencyCode            char(3)        = NULL,
    @SalaryPer               tinyint        = NULL,
    @ShowSalary              bit            = NULL,
    @StartDate               date           = NULL,
    @ClosingDate             date           = NULL,
    @ContactName             nvarchar(100)  = NULL,
    @ContactEmail            nvarchar(255)  = NULL,
    @ContactPhone            nvarchar(20)   = NULL,
    @ApplyMethod             tinyint        = NULL,
    @ApplyUrl                nvarchar(500)  = NULL,
    @ResumeMode              tinyint        = NULL,
    @CoverLetterMode         tinyint        = NULL,
    @SkillIds                nvarchar(max)  = NULL,
    @Languages               nvarchar(max)  = NULL,
    @Requirements            nvarchar(max)  = NULL,
    @PublishAt               datetime2(3)   = NULL,
    @FileName                nvarchar(100)  = NULL,
    @FileTitle               nvarchar(150)  = NULL,
    @State                   tinyint        = NULL,
    @PageNumber              int            = 1,
    @PageSize                int            = 10,
    @Search                  nvarchar(100)  = NULL,
    @SortBy                  varchar(50)    = NULL,
    @SortDescending          bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @HiringName nvarchar(250), @Status tinyint, @OldClosing date, @OldPublishAt datetime2(3), @NewId int,
            @OldFile nvarchar(100), @OldFile2 nvarchar(100), @OldTitle nvarchar(150), @JobHiringKind tinyint, @JobHiringId int, @JobCategoryId int,
            @SkillsMax int = 20,                 -- skills of one job (API JobLimits.SkillsMax)
            @SkillIdsMaxLength int = 1000,       -- characters of @SkillIds: far above 20 ids, refused before any ISJSON or OPENJSON (698)
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    DECLARE @SkillId TABLE (Position int NOT NULL PRIMARY KEY, SkillId int NULL);
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId IN (1, 2, 3, 6, 7, 8, 9, 10, 11) AND @UnitId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)        -- insert or update: the hiring unit and the lookups are checked first
    BEGIN
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @HiringKind AND HiringId = @HiringId;
        IF @HiringName IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @CategoryId AND IsActive = 1)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType WHERE Id = @EmploymentTypeId)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType WHERE Id = @WorkplaceTypeId)
           OR (@ExperienceLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.ExperienceLevel WHERE Id = @ExperienceLevelId))
           OR (@EducationLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.EducationLevel WHERE Id = @EducationLevelId))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        -- the skill ids (698): the length first, in its own IF, before ISJSON or OPENJSON read the text
        IF DATALENGTH(@SkillIds) / 2 > @SkillIdsMaxLength
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
        IF @SkillIds IS NOT NULL AND (ISJSON(@SkillIds) = 0 OR LEFT(LTRIM(@SkillIds), 1) <> N'[')        -- not a JSON array
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
        INSERT INTO @SkillId (Position, SkillId)
        SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(ISNULL(@SkillIds, N'[]')) AS j;
        IF (SELECT COUNT(1) FROM @SkillId) > @SkillsMax
           OR EXISTS (SELECT 1 FROM @SkillId WHERE SkillId IS NULL OR SkillId <= 0)        -- not a whole number above 0
           OR EXISTS (SELECT 1 FROM @SkillId GROUP BY SkillId HAVING COUNT(1) > 1)          -- a repeat
           -- an insert takes active skills only; an update may also keep an inactive skill the job already has (checked under the Job row lock below)
           OR (@ActionId = 1 AND EXISTS (SELECT 1 FROM @SkillId AS x WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        SET @CuriaOffice = CASE WHEN @UnitKind = 1 THEN @CuriaOffice END;        -- a Curia office belongs to a diocese job only
        SET @ApplyUrl = CASE WHEN @ApplyMethod = 2 THEN @ApplyUrl END;
    END

    IF @ActionId = 1        -- insert a Draft
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, CreatedBy)
            VALUES (@UnitKind, @UnitId, @HiringKind, @HiringId, @HiringName, @CuriaOffice, @Title, @CategoryId, @EmploymentTypeId, @Openings, @AboutRole,
                    @Responsibilities, @RequiredQualifications, @PreferredQualifications, @Benefits, @ExperienceLevelId, @EducationLevelId, @WorkplaceTypeId,
                    @Location, @SalaryFrom, @SalaryTo, ISNULL(@CurrencyCode, 'USD'), @SalaryPer, ISNULL(@ShowSalary, 0), @StartDate, @ClosingDate, @ContactName,
                    @ContactEmail, @ContactPhone, @ApplyMethod, @ApplyUrl, @ResumeMode, @CoverLetterMode, @AccountId);
            SET @NewId = SCOPE_IDENTITY();
            EXEC JobPortal.usp_Job_SaveLists @Id = @NewId, @SkillIds = @SkillIds, @Languages = @Languages, @Requirements = @Requirements;
            -- the default audience (JP2, 696): a diocese job its diocese, a parish job its parish; an organization has no place
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, CAST(CASE @UnitKind WHEN 1 THEN 1 ELSE 3 END AS tinyint), @UnitId WHERE @UnitKind IN (1, 2);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- update a Draft, Scheduled or Open job (915: a Scheduled job's closing date not before its publish date, else -5)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @OldPublishAt = PublishAt FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result;
                RETURN;
            END
            -- 915: a Scheduled job (published, not yet live) may not close before the day it goes live, the same rule as publish (6, -5)
            IF @Status = 2 AND @OldPublishAt > @Now AND @ClosingDate < CAST(@OldPublishAt AS date)
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -5 AS Result;
                RETURN;
            END
            -- every skill is active, or one the job already has (an inactive skill is kept on edit, never added) (698)
            IF EXISTS (SELECT 1 FROM @SkillId AS x
                       WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)
                         AND NOT EXISTS (SELECT 1 FROM JobPortal.JobSkill AS s WHERE s.JobId = @Id AND s.SkillId = x.SkillId))
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -6 AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET HiringKind = @HiringKind, HiringId = @HiringId, HiringName = @HiringName, CuriaOffice = @CuriaOffice, Title = @Title, CategoryId = @CategoryId,
                EmploymentTypeId = @EmploymentTypeId, Openings = @Openings, AboutRole = @AboutRole, Responsibilities = @Responsibilities,
                RequiredQualifications = @RequiredQualifications, PreferredQualifications = @PreferredQualifications, Benefits = @Benefits,
                ExperienceLevelId = @ExperienceLevelId, EducationLevelId = @EducationLevelId, WorkplaceTypeId = @WorkplaceTypeId, Location = @Location,
                SalaryFrom = @SalaryFrom, SalaryTo = @SalaryTo, CurrencyCode = ISNULL(@CurrencyCode, 'USD'), SalaryPer = @SalaryPer, ShowSalary = ISNULL(@ShowSalary, 0),
                StartDate = @StartDate, ClosingDate = @ClosingDate, ContactName = @ContactName, ContactEmail = @ContactEmail, ContactPhone = @ContactPhone,
                ApplyMethod = @ApplyMethod, ApplyUrl = @ApplyUrl, ResumeMode = @ResumeMode, CoverLetterMode = @CoverLetterMode, UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            EXEC JobPortal.usp_Job_SaveLists @Id = @Id, @SkillIds = @SkillIds, @Languages = @Languages, @Requirements = @Requirements;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- delete a Draft (soft); the API removes its files
    BEGIN
        UPDATE JobPortal.Job
        SET IsDeleted = 1, UpdatedBy = @AccountId, UpdatedAt = @Now, @OldFile = CoverFileName, @OldFile2 = DescriptionFileName, @Status = Status
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0 AND Status = 1;

        IF @@ROWCOUNT = 1
            SELECT 1 AS Result, @OldFile AS CoverFileName, @OldFile2 AS DescriptionFileName;
        ELSE
            SELECT CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0) THEN -4 ELSE -1 END AS Result,
                   CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName;
    END
    ELSE IF @ActionId = 4        -- one job with its lists
    BEGIN
        SELECT @NewId = Id FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

        SELECT j.Id, j.HiringKind, j.HiringId, j.HiringName, j.CuriaOffice, j.Title, j.CategoryId, c.Name AS CategoryName, j.EmploymentTypeId,
               et.Name AS EmploymentTypeName, j.Openings, j.AboutRole, j.Responsibilities, j.RequiredQualifications, j.PreferredQualifications, j.Benefits,
               j.ExperienceLevelId, el.Name AS ExperienceLevelName, j.EducationLevelId, ed.Name AS EducationLevelName, j.WorkplaceTypeId, wt.Name AS WorkplaceTypeName,
               j.Location, j.SalaryFrom, j.SalaryTo, j.CurrencyCode, j.SalaryPer, j.ShowSalary, j.StartDate, j.ClosingDate, j.PublishAt, j.Status,
               CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State,
               j.ClosedAt, j.ContactName, j.ContactEmail, j.ContactPhone, j.ApplyMethod, j.ApplyUrl, j.ResumeMode, j.CoverLetterMode, j.ExternalClickCount,
               j.CoverFileName, j.DescriptionFileName, j.DescriptionFileTitle, e.LogoFileName AS EmployerLogoFileName,
               TRIM(CONCAT(a.FirstName, N' ', a.LastName)) AS PostedByName, j.CreatedAt, j.UpdatedAt
        FROM JobPortal.Job AS j
        JOIN dbo.InstitutionRoleCategory AS c ON c.Id = j.CategoryId
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
        JOIN JobPortal.Account AS a ON a.Id = j.CreatedBy
        LEFT JOIN JobPortal.ExperienceLevel AS el ON el.Id = j.ExperienceLevelId
        LEFT JOIN JobPortal.EducationLevel AS ed ON ed.Id = j.EducationLevelId
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = j.OwnerKind AND e.UnitId = j.OwnerId
        WHERE j.Id = @NewId;

        SELECT k.Id, k.Name, k.IsActive FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.JobId = @NewId ORDER BY s.SortOrder, k.Name;
        SELECT l.Name FROM JobPortal.JobLanguage AS l WHERE l.JobId = @NewId ORDER BY l.SortOrder;
        SELECT r.Text FROM JobPortal.JobRequirement AS r WHERE r.JobId = @NewId ORDER BY r.SortOrder;
    END
    ELSE IF @ActionId = 5        -- My Jobs: one page, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;        -- anywhere in the text (914)

        SELECT j.Id, j.Title, j.HiringName, et.Name AS EmploymentTypeName, j.Location, j.ApplyMethod, st.State, j.ClosingDate, j.PublishAt, j.CreatedAt,
               CAST(CASE WHEN j.CoverFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover
        FROM JobPortal.Job AS j
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern OR j.HiringName LIKE @Pattern OR j.Location LIKE @Pattern OR et.Name LIKE @Pattern)        -- 914
          AND (@State IS NULL OR st.State = @State)
        ORDER BY CASE WHEN @SortBy = 'Title' AND @SortDescending = 0 THEN j.Title END ASC,
                 CASE WHEN @SortBy = 'Title' AND @SortDescending = 1 THEN j.Title END DESC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 0 THEN j.ClosingDate END ASC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 1 THEN j.ClosingDate END DESC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 0 THEN st.State END ASC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 1 THEN st.State END DESC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 0 THEN j.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 1 THEN j.CreatedAt END DESC,
                 j.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1)
        FROM JobPortal.Job AS j
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern OR j.HiringName LIKE @Pattern OR j.Location LIKE @Pattern OR et.Name LIKE @Pattern)        -- 914
          AND (@State IS NULL OR st.State = @State)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (6, 7, 8)        -- 6 publish or re-schedule, 7 close, 8 reopen
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @OldClosing = ClosingDate, @OldPublishAt = PublishAt, @JobHiringKind = HiringKind, @JobHiringId = HiringId,
                   @JobCategoryId = CategoryId
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            SET @PublishAt = CASE WHEN @PublishAt IS NULL OR @PublishAt < @Now THEN @Now ELSE @PublishAt END;

            DECLARE @Refusal int =
                CASE WHEN @Status IS NULL THEN -1
                     -- publish: a Draft, or a Scheduled job (published, not yet live, not closed)
                     WHEN @ActionId = 6 AND NOT (@Status = 1 OR (@Status = 2 AND @OldPublishAt > @Now AND @OldClosing >= @Today)) THEN -4
                     WHEN @ActionId = 6 AND (@OldClosing < @Today OR @OldClosing < CAST(@PublishAt AS date)) THEN -5
                     -- close: a Scheduled or Open job
                     WHEN @ActionId = 7 AND NOT (@Status = 2 AND @OldClosing >= @Today) THEN -4
                     -- reopen: a Closed job (by hand or by its date), with a new closing date not passed
                     WHEN @ActionId = 8 AND NOT (@Status = 3 OR (@Status = 2 AND @OldClosing < @Today)) THEN -4
                     WHEN @ActionId = 8 AND (@ClosingDate IS NULL OR @ClosingDate < @Today) THEN -5
                     -- publish and reopen make the job live: the hiring unit must still be the poster's (a sponsorship may have ended) and the category active
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId) THEN -3
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
                     -- publish and reopen need an audience (JP2, 696): nobody would see a job without one
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudience WHERE JobId = @Id) THEN -9
                     -- and every stored place must still be one the poster may choose and live (697): a place deleted, or a parish moved, since the save
                     WHEN @ActionId IN (6, 8) AND EXISTS (SELECT 1 FROM JobPortal.JobAudience AS au WHERE au.JobId = @Id
                                                          AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId))) THEN -10
                     -- and every stored group must still be one the poster may choose (771, JP8 D8-4): a kind switched off, a ministry or congregation no longer live
                     WHEN @ActionId IN (6, 8) AND EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id
                                                          AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudienceGroupAllowed(@UnitKind, @UnitId, g.GroupKind, g.GroupId))) THEN -11
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET Status = CASE WHEN @ActionId = 7 THEN 3 ELSE 2 END,
                PublishAt = CASE WHEN @ActionId = 6 THEN @PublishAt ELSE PublishAt END,
                ClosedAt = CASE WHEN @ActionId = 7 THEN @Now END,
                -- 914: a job closed by hand before its closing date gets today as its closing date (My Jobs shows when it closed; Reopen asks for a new one)
                ClosingDate = CASE WHEN @ActionId = 8 THEN @ClosingDate WHEN @ActionId = 7 AND ClosingDate > @Today THEN @Today ELSE ClosingDate END,
                UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9        -- duplicate as a new Draft with its form (unlocked), without files; the title gets " (Copy)" (913)
    BEGIN
        DECLARE @QuestionMap TABLE (OldId int NOT NULL PRIMARY KEY, NewId int NOT NULL);
        SELECT @JobHiringKind = HiringKind, @JobHiringId = HiringId, @JobCategoryId = CategoryId
        FROM JobPortal.Job
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId;
        DECLARE @CopyRefusal int =
            CASE WHEN @JobHiringKind IS NULL THEN -1
                 WHEN @HiringName IS NULL THEN -3        -- the copy may only hire for a unit the poster may still act for
                 WHEN NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
            END;
        IF @CopyRefusal IS NOT NULL
        BEGIN
            SELECT @CopyRefusal AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                   CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, OpenToMovers, CreatedBy)
            SELECT OwnerKind, OwnerId, HiringKind, HiringId, @HiringName, CuriaOffice, CONCAT(LEFT(Title, 143), N' (Copy)'), CategoryId, EmploymentTypeId, Openings, AboutRole,
                   Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                   Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                   ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, OpenToMovers, @AccountId
            FROM JobPortal.Job
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -1 AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                       CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
                RETURN;
            END

            SET @NewId = SCOPE_IDENTITY();
            -- the active skills only (698): a skill no longer listed stays on the source job but is not copied
            INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder)
            SELECT @NewId, s.SkillId, CAST(ROW_NUMBER() OVER (ORDER BY s.SortOrder, s.SkillId) AS tinyint)
            FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId AND k.IsActive = 1
            WHERE s.JobId = @Id;
            INSERT INTO JobPortal.JobLanguage (JobId, SortOrder, Name) SELECT @NewId, SortOrder, Name FROM JobPortal.JobLanguage WHERE JobId = @Id;
            INSERT INTO JobPortal.JobRequirement (JobId, SortOrder, Text) SELECT @NewId, SortOrder, Text FROM JobPortal.JobRequirement WHERE JobId = @Id;
            -- the audience (JP2, 696): the places that are still allowed and live (697); OpenToMovers was copied with the job row
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, au.PlaceKind, au.PlaceId FROM JobPortal.JobAudience AS au
            WHERE au.JobId = @Id AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId));
            -- the groups (778): EVERY group of the source, unchanged. Groups only narrow, so a copy that lost a group would be seen by more people than the
            -- source (one that lost all would go to everyone in its places). A group that no longer passes fn_AudienceGroupAllowed stays on the Draft; publish
            -- refuses it (-11) until the poster changes Who Can See It
            INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
            SELECT @NewId, g.GroupKind, g.GroupId FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id;
            -- the application form (JP1b): the questions, then their options through the old-to-new question map; FormLockedAt stays NULL on the copy
            MERGE INTO JobPortal.JobQuestion AS t
            USING (SELECT Id, SortOrder, Kind, Text, HelpText, IsRequired FROM JobPortal.JobQuestion WHERE JobId = @Id) AS s
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (JobId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@NewId, s.SortOrder, s.Kind, s.Text, s.HelpText, s.IsRequired)
            OUTPUT s.Id, inserted.Id INTO @QuestionMap (OldId, NewId);
            INSERT INTO JobPortal.JobQuestionOption (QuestionId, SortOrder, Text, IsScreenOut)
            SELECT m.NewId, o.SortOrder, o.Text, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o JOIN @QuestionMap AS m ON m.OldId = o.QuestionId;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result, CoverFileName, DescriptionFileName, DescriptionFileTitle FROM JobPortal.Job WHERE Id = @Id;
    END
    ELSE IF @ActionId IN (10, 11)        -- 10 cover photo, 11 job-description file
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @OldFile = CASE WHEN @ActionId = 10 THEN CoverFileName ELSE DescriptionFileName END, @Status = Status, @OldClosing = ClosingDate
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3 OR (@Status = 2 AND @OldClosing < @Today)        -- a Closed job (by hand or by its date) keeps its files
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            IF @ActionId = 10
                UPDATE JobPortal.Job SET CoverFileName = @FileName, UpdatedBy = @AccountId, UpdatedAt = @Now WHERE Id = @Id;
            ELSE
                UPDATE JobPortal.Job SET DescriptionFileName = @FileName, DescriptionFileTitle = CASE WHEN @FileName IS NULL THEN NULL ELSE @FileTitle END,
                                         UpdatedBy = @AccountId, UpdatedAt = @Now
                WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @OldFile AS OldFileName;
    END
    ELSE IF @ActionId = 12        -- the options of the job form
    BEGIN
        SELECT HiringKind, HiringId, HiringName, DefaultLocation FROM JobPortal.fn_PosterHiringUnit(@AccountId) ORDER BY SortGroup, HiringName, HiringId;
        SELECT Id, Name FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY SortOrder, Name;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.ExperienceLevel ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EducationLevel ORDER BY SortOrder;
        SELECT Id, Name FROM JobPortal.Skill WHERE IsActive = 1 ORDER BY Name, Id;        -- the fixed skill list (698), about 150 rows
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Job_Manage: unknown @ActionId.', 1;
END
GO
GO
SET NOEXEC OFF;
GO

PRINT N'PilotFixes_2026-12_AllInOne.sql finished.';
GO
