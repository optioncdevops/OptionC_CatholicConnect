-- Clusters (owner request 2026-12-08, script 848): Parish.usp_ParishCluster_Get, the read-only Cluster card of the Parish page of the Parish portal (Parish API,
-- ParishProfileController.GetParishCluster). @ParishId is the signed-in user's parish (from the token, never the browser). One action, so no @ActionId.
-- Three result sets in one round trip:
--   1 the live cluster the parish belongs to (Id, Code, Name, MainParishId, MainParishName); no row when the parish is in no cluster;
--   2 the parishes of that cluster "Name" with City and IsMainParish (main parish first, then by name); empty without a cluster;
--   3 the clergy serving the cluster now (the open dbo.PriestHistory postings with its ClusterId): UserId, Name, RoleId, RoleName ("Parish Priest" for a parish priest posting),
--     DateFrom; empty without a cluster. A cluster holds a handful of parishes, so both lists are bounded and returned whole.
-- Depends on: 848_dbo_Cluster.sql, 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_ClusterParish_ParishId, PK_Cluster, PK_ClusterParish, IX_PriestHistory_ClusterId_Open.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishCluster_Get
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ClusterId int;

    SELECT @ClusterId = c.Id
    FROM dbo.ClusterParish AS cp
    INNER JOIN dbo.Cluster AS c ON c.Id = cp.ClusterId AND c.IsDeleted = 0
    INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId AND p.IsDeleted = 0 AND p.DioceseId = c.DioceseId
    WHERE cp.ParishId = @ParishId;

    SELECT c.Id, c.Code, c.Name, c.MainParishId, mp.Name AS MainParishName
    FROM dbo.Cluster AS c
    INNER JOIN dbo.Parish AS mp ON mp.Id = c.MainParishId
    WHERE c.Id = @ClusterId;

    SELECT p.Id AS ParishId, p.Name AS ParishName, p.City, CAST(CASE WHEN p.Id = c.MainParishId THEN 1 ELSE 0 END AS bit) AS IsMainParish
    FROM dbo.Cluster AS c
    INNER JOIN dbo.ClusterParish AS cp ON cp.ClusterId = c.Id
    INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId AND p.IsDeleted = 0
    WHERE c.Id = @ClusterId
    ORDER BY CASE WHEN p.Id = c.MainParishId THEN 0 ELSE 1 END, p.Name, p.Id;

    SELECT h.UserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, h.RoleId,
           CASE WHEN h.IsParishPriest = 1 THEN N'Parish Priest' ELSE r.Name END AS RoleName, h.DateFrom
    FROM dbo.PriestHistory AS h
    INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.IsDeleted = 0
    INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
    WHERE h.ClusterId = @ClusterId AND h.DateTo IS NULL
    ORDER BY h.IsParishPriest DESC, h.RoleId, Name, h.UserId;
END
GO
