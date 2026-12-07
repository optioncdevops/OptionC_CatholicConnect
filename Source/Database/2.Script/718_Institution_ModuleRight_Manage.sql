-- =============================================================================================================
-- Script      : 718_Institution_ModuleRight_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN2 (decision IN9): Institution.usp_ModuleRight_Manage, the rights and the menu of the Institution portal (the role of
--               Congregation.usp_ModuleRight_Manage, script 442, plus the access the Admin gives one person). Read only. The caller (the Institution API) passes the
--               institution of the token and the InstitutionUser row and role it has just re-read from the database (never values from the request).
--               Effective right of a feature = the better of
--                 (a) the role's right: the @InstitutionId row of Institution.ModuleRight, else the default row (InstitutionId NULL), else 0 Deny; and
--                 (b) for a Staff account (@PortalRole 2) on a grantable feature: its Institution.UserModuleAccess row, CanManage = 1 Read/Write, CanView = 2 Read Only.
--               Better: 1 Read/Write over 2 Read Only over 0 Deny. The feature's IsActive is not read by action 1, so an inactive menu entry still guards its actions.
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = access right (One)   one int column AccessRight: the effective right of @PortalRole / @InstitutionUserId on @FeatureId in @InstitutionId.
--   2 = menu (Two)           the active features with an effective right of 1 or 2, ordered by SortOrder, Id: FeatureId, ParentId, Title, Kind, RoutePath, Icon, SortOrder,
--                            AccessRight. At most 10 features (717): no paging.
--   Any other @ActionId: THROW 50001.
-- Indexes     : UX_ModuleRight_InstitutionId_PortalRole_FeatureId, UX_UserModuleAccess_InstitutionUserId_ModuleFeatureId, PK_ModuleFeature.
-- Depends on  : 717_Institution_ModuleFeature.sql.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-01, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_ModuleRight_Manage
    @ActionId          int,
    @InstitutionId     int     = NULL,
    @InstitutionUserId int     = NULL,
    @PortalRole        tinyint = NULL,
    @FeatureId         int     = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, N'Unknown ActionId.', 1;

    DECLARE @Rights TABLE (FeatureId int NOT NULL PRIMARY KEY, AccessRight tinyint NOT NULL);

    INSERT INTO @Rights (FeatureId, AccessRight)
    SELECT f.Id,
           CASE WHEN ISNULL(r.AccessRight, 0) = 1 OR ISNULL(p.Personal, 0) = 1 THEN 1
                WHEN ISNULL(r.AccessRight, 0) = 2 OR ISNULL(p.Personal, 0) = 2 THEN 2
                ELSE 0 END
    FROM Institution.ModuleFeature AS f
    OUTER APPLY (SELECT TOP (1) m.AccessRight
                 FROM Institution.ModuleRight AS m
                 WHERE m.PortalRole = @PortalRole AND m.FeatureId = f.Id AND (m.InstitutionId = @InstitutionId OR m.InstitutionId IS NULL)
                 ORDER BY CASE WHEN m.InstitutionId IS NULL THEN 1 ELSE 0 END) AS r
    OUTER APPLY (SELECT CAST(CASE WHEN a.CanManage = 1 THEN 1 WHEN a.CanView = 1 THEN 2 ELSE 0 END AS tinyint) AS Personal
                 FROM Institution.UserModuleAccess AS a
                 WHERE @PortalRole = 2 AND f.IsGrantable = 1 AND a.InstitutionUserId = @InstitutionUserId AND a.ModuleFeatureId = f.Id) AS p
    WHERE @ActionId = 2 OR f.Id = @FeatureId;

    IF @ActionId = 1        -- access right
    BEGIN
        SELECT ISNULL((SELECT AccessRight FROM @Rights WHERE FeatureId = @FeatureId), 0) AS AccessRight;
        RETURN;
    END;

    -- 2 = menu
    SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder, r.AccessRight
    FROM Institution.ModuleFeature AS f
    INNER JOIN @Rights AS r ON r.FeatureId = f.Id
    WHERE f.IsActive = 1 AND r.AccessRight IN (1, 2)
    ORDER BY f.SortOrder, f.Id;
END;
GO
