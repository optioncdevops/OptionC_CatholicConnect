-- Religious Congregations, phase RC10 (owner decision 2026-11-23): Congregation.usp_ModuleRight_Manage, the rights and the menu of the Congregation portal (the role of
-- Diocese.usp_ModuleRight_GetAccess / Parish.usp_ModuleRight_GetAccess and of the menu part of their sign-in procedures). Read only. The caller passes the congregation and the
-- portal role of the account it has just re-read (never values from the request).
-- @ActionId in order with no gap (DefaultNumber in C#):
--   1 = access right (One)   one int: the AccessRight of @PortalRole on @FeatureId (the @CongregationId row, else the default row, else 0 Deny). The feature's IsActive is not read,
--                            so an inactive menu entry (14 Reports) still guards its actions.
--   2 = menu (Two)           the active features on which the role has 1 Read/Write or 2 Read Only, ordered by SortOrder: FeatureId, ParentId, Title, Kind, RoutePath, Icon,
--                            SortOrder, AccessRight.
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: UX_CongregationModuleRight (CongregationId, PortalRole, FeatureId), PK_CongregationModuleFeature. At most 14 features: no paging.
-- Depends on: 441_Congregation_ModuleFeature.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Congregation.usp_ModuleRight_Manage
    @ActionId       int,
    @CongregationId int     = NULL,
    @PortalRole     tinyint = NULL,
    @FeatureId      int     = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId = 1        -- access right
    BEGIN
        SELECT ISNULL(
            (SELECT TOP (1) m.AccessRight
             FROM Congregation.ModuleRight AS m
             WHERE m.PortalRole = @PortalRole AND m.FeatureId = @FeatureId AND (m.CongregationId = @CongregationId OR m.CongregationId IS NULL)
             ORDER BY CASE WHEN m.CongregationId IS NULL THEN 1 ELSE 0 END), 0) AS AccessRight;
        RETURN;
    END;

    IF @ActionId = 2        -- menu
    BEGIN
        SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder, r.AccessRight
        FROM Congregation.ModuleFeature AS f
        CROSS APPLY (SELECT TOP (1) m.AccessRight
                     FROM Congregation.ModuleRight AS m
                     WHERE m.PortalRole = @PortalRole AND m.FeatureId = f.Id AND (m.CongregationId = @CongregationId OR m.CongregationId IS NULL)
                     ORDER BY CASE WHEN m.CongregationId IS NULL THEN 1 ELSE 0 END) AS r
        WHERE f.IsActive = 1 AND r.AccessRight IN (1, 2)
        ORDER BY f.SortOrder, f.Id;
        RETURN;
    END;

    THROW 50001, N'Unknown ActionId.', 1;
END;
GO
