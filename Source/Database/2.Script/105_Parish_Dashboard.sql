-- The report letterhead and the dashboard of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 13.1 and 13.16, phase 13 step A, decisions P74 and
-- P76). Replaces the legacy [Parish].[GetParishDashboardDetails] (anonymous controller, the parish, the user and the role from the browser, about twenty
-- queries under READ UNCOMMITTED of which the page used two result sets, a second database for the saint of the day) and the parish header of
-- [dbo].[GetParishProfileById] that the dashboard read.
--
-- Parish.usp_Report_Header (@ParishId the token's): the letterhead of a printed or exported report, the columns of the certificate header (parish name and
--   address, diocese, pastor, logo file name); no row when the parish is gone.
--
-- Parish.usp_Dashboard_Get (@ParishId, @RoleId the token's): seven result sets, always all answered (empty when the parish is gone or the role may not read
--   the section; a right is the parish row of Parish.ModuleRight, else the default row, Read/Write 1 or Read Only 2, of an active feature):
--   1 the parish header: name, patron, address, diocese, vicariate, started and established dates, phone, e-mail, the pastor with e-mail and mobile, logo file;
--   2 the access row: CanReadAnnouncements (21), CanReadConnectCards (18), CanReadCouncils (40), CanReadAssociations (42), CanReadInstitutions (100);
--   3 the tiles: FeatureId and Total for each figure the role may read: 34 mission parishes, 5 live families, 6 live members not archived, 40 councils,
--     42 associations, 43 communities, 100 institutions (live rows of the parish);
--   4 the banners of the parish (Id, OriginalFileName, SortOrder);
--   5 the connect cards current today that the caller may see (the rule of Parish.usp_ConnectCard_Manage: the Admin (1) and the Pastor (6) every card, the
--     author his own, the others the cards addressed to their role), at most 5, latest first;
--   6 the councils (Kind 1) and associations (Kind 2) the role may read, at most 10 of each by name, with the count of their active members (Status 1);
--   7 the institutions, at most 10 by name, with their established date.
--   The announcements are read by the service through Parish.usp_Announcement_Manage (its audience rule) when the access row allows it.
-- Depends on: 013_dbo_Parish.sql, 054_Parish_ModuleFeature.sql, 058_Parish_SupportData.sql (banners), 064_Parish_People.sql, 074_Parish_Institution.sql,
--   094_Parish_ConnectCard.sql, 100_Parish_MinistryTables.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes relied on: PK_Parish, UX_ModuleRight_ParishId_RoleId_FeatureId, the list indexes of Parish.Family, Parish.Member, Parish.Council,
--   Parish.Association, Parish.Community, Parish.Institution (ParishId first), IX_ConnectCard_List, the member indexes of the ministry member tables.
-- Plan check (2026-11-14, 100,000 families and 100,000 members of one parish inserted and rolled back, check_105): the figures read 2,041 (Family) and 925
--   (Member) pages, 3 for the parish, 36 for the rights; the whole call 62 ms elapsed (119 ms with the first compile).

CREATE OR ALTER PROCEDURE Parish.usp_Report_Header
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, c.Name AS CountryName, d.Name AS DioceseName,
           NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, p.LogoFileName
    FROM dbo.Parish AS p
         INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
         LEFT JOIN dbo.State AS st ON st.Id = p.StateId
         LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
         LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
    WHERE p.Id = @ParishId AND p.IsDeleted = 0;
END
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

    -- 3 the tiles, in the order of the page
    SELECT t.FeatureId, t.Total
    FROM (SELECT 34 AS FeatureId, 1 AS SortOrder, (SELECT COUNT(1) FROM dbo.Parish AS mp WHERE mp.MainParishId = @ParishId AND mp.IsDeleted = 0) AS Total
          UNION ALL SELECT 5, 2, (SELECT COUNT(1) FROM Parish.Family AS f WHERE f.ParishId = @ParishId AND f.IsDeleted = 0)
          UNION ALL SELECT 6, 3, (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0)
          UNION ALL SELECT 40, 4, (SELECT COUNT(1) FROM Parish.Council AS co WHERE co.ParishId = @ParishId AND co.IsDeleted = 0)
          UNION ALL SELECT 42, 5, (SELECT COUNT(1) FROM Parish.Association AS a WHERE a.ParishId = @ParishId AND a.IsDeleted = 0)
          UNION ALL SELECT 43, 6, (SELECT COUNT(1) FROM Parish.Community AS cm WHERE cm.ParishId = @ParishId AND cm.IsDeleted = 0)
          UNION ALL SELECT 100, 7, (SELECT COUNT(1) FROM Parish.Institution AS i WHERE i.ParishId = @ParishId AND i.IsDeleted = 0)) AS t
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
