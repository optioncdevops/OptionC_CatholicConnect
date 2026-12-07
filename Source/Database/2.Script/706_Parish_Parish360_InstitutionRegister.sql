-- Institutions, phase IN1 (the switch-over, item IN1-6; Doc/Migration/Institution/README.md decisions IN1, IN24): the Parish dashboard and the Parish 360 View count and list the
-- institutions of the register dbo.Institution instead of Parish.Institution (retired by IN1, dropped at the end of the phase).
--   Parish.fn_ParishInstitutions (@ParishId)  NEW inline table-valued function, one row (InstitutionId) per live institution of the parish, the rule of the parish caller of
--                                             dbo.usp_Institution_Manage v2 (script 698): "the parish" is the parish and, for a main parish, its live mission parishes (IN24);
--                                             an institution of the parish's diocese is the parish's when the parish owns it (kind 2, SponsorParishId), it lies in the parish
--                                             (LocatedInParishId) or the parish supports it (an open dbo.InstitutionParish row: EndedOn NULL, not deleted). Each institution once.
--                                             Also read by dbo.usp_CongregationParishView_Get version 4 (script 712).
--   Parish.fn_ParishCounts (@ParishId)        version 2 (replaces script 150): only the Institutions column changes: the count of Parish.fn_ParishInstitutions (before: the live
--                                             Parish.Institution rows of the parish itself). Every other column is the text of 150.
--   Parish.usp_Dashboard_Get                  version 3 (replaces script 150; version 1 is script 105): only result set 7 (the institutions, at most 10, Id, Name, EstablishedOn,
--                                             by name then id) reads the register through Parish.fn_ParishInstitutions; the tile of feature 100 (result set 3) follows
--                                             fn_ParishCounts. Parameters, result sets, columns and rights unchanged. No @ActionId (a distinct job).
-- Parish.usp_Parish360_Get (script 151) is not re-created: it reads fn_ParishCounts, so its count result set follows this version unchanged.
-- Depends on: 150_Parish_Parish360.sql (replaced), 620_dbo_Institution.sql (dbo.Institution, dbo.InstitutionParish). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: IX_Parish_MainParishId (the missions), IX_Institution_SponsorParishId, IX_Institution_LocatedInParishId, IX_InstitutionParish_ParishId, PK_Institution;
-- every other index as script 150.

SET NOCOUNT ON;
GO

CREATE OR ALTER FUNCTION Parish.fn_ParishInstitutions (@ParishId int)
RETURNS TABLE
AS
RETURN
(
    -- "The parish": the parish and its live mission parishes (IN24); an institution of the same diocese owned by, located in or supported by one of them (the rule of 698).
    SELECT i.Id AS InstitutionId
    FROM dbo.Parish AS x
         INNER JOIN dbo.Institution AS i ON i.SponsorParishId = x.Id AND i.DioceseId = x.DioceseId AND i.IsDeleted = 0
    WHERE (x.Id = @ParishId OR x.MainParishId = @ParishId) AND x.IsDeleted = 0
    UNION
    SELECT i.Id
    FROM dbo.Parish AS x
         INNER JOIN dbo.Institution AS i ON i.LocatedInParishId = x.Id AND i.DioceseId = x.DioceseId AND i.IsDeleted = 0
    WHERE (x.Id = @ParishId OR x.MainParishId = @ParishId) AND x.IsDeleted = 0
    UNION
    SELECT i.Id
    FROM dbo.Parish AS x
         INNER JOIN dbo.InstitutionParish AS ip ON ip.ParishId = x.Id AND ip.EndedOn IS NULL AND ip.IsDeleted = 0
         INNER JOIN dbo.Institution AS i ON i.Id = ip.InstitutionId AND i.DioceseId = x.DioceseId AND i.IsDeleted = 0
    WHERE (x.Id = @ParishId OR x.MainParishId = @ParishId) AND x.IsDeleted = 0
);
GO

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
           (SELECT COUNT(1) FROM Parish.fn_ParishInstitutions(@ParishId) AS i) AS Institutions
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

    -- 7 the institutions of the parish (the register, Parish.fn_ParishInstitutions: owned, located in or supported, the missions included)
    SELECT TOP (@MaxInstitutions) i.Id, i.Name, i.EstablishedOn
    FROM Parish.fn_ParishInstitutions(@ParishId) AS ri
         INNER JOIN dbo.Institution AS i ON i.Id = ri.InstitutionId
    WHERE EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 100)
    ORDER BY i.Name, i.Id;
END
GO
