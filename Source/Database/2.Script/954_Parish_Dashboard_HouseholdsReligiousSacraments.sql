-- Parish dashboard, more figures (owner request 2026-12-22): the households, the religious men and women, and the six sacramental registers.
--   Parish.usp_Dashboard_Get  version 4 (replaces script 804; version 1 is script 105, 2 is 150): only the readable features and result set 3 (the tiles) change.
--     New tiles, each only for a role that may read its page (Parish.ModuleRight, as before):
--       303 Households              Parish.Household, live rows of the parish (active and inactive: the Households list opens on all statuses)
--        36 Religious Orders Men    dbo.ReligiousPerson, RoleId 8, live rows of the parish (the filter of dbo.usp_ReligiousPerson_Manage for the Parish portal)
--        37 Religious Orders Women  dbo.ReligiousPerson, RoleId 9, the same
--         9 Baptism, 10 Holy Eucharist, 11 Confirmation, 12 Matrimony, 14 Anointing Of The Sick, 15 Bereavement And Funerals
--                                   the live register entries of the parish (Parish.Baptism, Eucharist, Confirmation, Matrimony, AnointingOfTheSick, Funeral)
--     The Parish app shows the people figures in Parish At A Glance and the six register figures in a Sacraments card. Parameters, result sets and columns
--     are unchanged (FeatureId, Total); a client that does not know a feature id skips it.
--   Parish.fn_ParishCounts is not changed (the Parish 360 View reads it): the new counts are read here only.
-- Depends on: 804_Parish_Parish360_InstitutionRegister.sql (replaced; Parish.fn_ParishCounts, Parish.fn_ParishInstitutions). Every other result set is the text of 804.
-- Indexes relied on: the ParishId index of each counted table (as the list procedures of those pages). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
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
      AND f.Id IN (5, 6, 9, 10, 11, 12, 14, 15, 18, 21, 34, 36, 37, 40, 42, 43, 100, 303)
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

    -- 3 the tiles, in the order of the page (the counts of Parish.fn_ParishCounts, then the households, the religious and the six registers)
    SELECT t.FeatureId, t.Total
    FROM Parish.fn_ParishCounts(@ParishId) AS n
         CROSS APPLY (SELECT (SELECT COUNT(1) FROM Parish.Household AS h WHERE h.ParishId = @ParishId AND h.IsDeleted = 0) AS Households,
                             (SELECT COUNT(1) FROM dbo.ReligiousPerson AS rp WHERE rp.ParishId = @ParishId AND rp.RoleId = 8 AND rp.IsDeleted = 0) AS ReligiousMen,
                             (SELECT COUNT(1) FROM dbo.ReligiousPerson AS rp WHERE rp.ParishId = @ParishId AND rp.RoleId = 9 AND rp.IsDeleted = 0) AS ReligiousWomen,
                             (SELECT COUNT(1) FROM Parish.Baptism AS b WHERE b.ParishId = @ParishId AND b.IsDeleted = 0) AS Baptisms,
                             (SELECT COUNT(1) FROM Parish.Eucharist AS e WHERE e.ParishId = @ParishId AND e.IsDeleted = 0) AS Eucharists,
                             (SELECT COUNT(1) FROM Parish.Confirmation AS c WHERE c.ParishId = @ParishId AND c.IsDeleted = 0) AS Confirmations,
                             (SELECT COUNT(1) FROM Parish.Matrimony AS m WHERE m.ParishId = @ParishId AND m.IsDeleted = 0) AS Matrimonies,
                             (SELECT COUNT(1) FROM Parish.AnointingOfTheSick AS a WHERE a.ParishId = @ParishId AND a.IsDeleted = 0) AS Anointings,
                             (SELECT COUNT(1) FROM Parish.Funeral AS fu WHERE fu.ParishId = @ParishId AND fu.IsDeleted = 0) AS Funerals) AS x
         CROSS APPLY (VALUES (34, 1, n.MissionParishes), (303, 2, x.Households), (5, 3, n.Families), (6, 4, n.Members), (36, 5, x.ReligiousMen),
                             (37, 6, x.ReligiousWomen), (40, 7, n.Councils), (42, 8, n.Associations), (43, 9, n.Communities), (100, 10, n.Institutions),
                             (9, 11, x.Baptisms), (10, 12, x.Eucharists), (11, 13, x.Confirmations), (12, 14, x.Matrimonies), (14, 15, x.Anointings),
                             (15, 16, x.Funerals)) AS t (FeatureId, SortOrder, Total)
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
