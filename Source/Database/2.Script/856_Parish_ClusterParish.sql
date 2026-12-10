-- =============================================================================================================
-- Script      : 856_Parish_ClusterParish.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Clusters (owner request 2026-12-08, after scripts 848-855): the Cluster Dashboard of the Parish portal and the switch between the parishes of a cluster.
--   1 Parish.ModuleFeature 129 "Cluster Dashboard"  /cluster-dashboard  (Kind 1, top item, icon Network, SortOrder 1: right after 1 Dashboard; ParishFeature.ClusterDashboard).
--     Id 129 is free on every remote branch (git ls-tree, 2026-12-08). Default rights (ParishId NULL): Read/Write for 1 Admin and 6 Pastor; other roles get a right on
--     User Rights. A right that exists is never changed. The menu shows the item only while the user's own parish is in a live cluster (point 2).
--   2 Parish.usp_Authentication_GetUser  version 2 (replaces script 055). New optional @ParishId: the parish to work in (NULL or 0 = the user's own parish, as before).
--     "The own parish" is dbo.UserDetails.ParishId (the home parish); another parish is accepted only when ALL hold, otherwise the own parish is used:
--       the own parish is in a live cluster (dbo.Cluster.IsDeleted = 0), @ParishId is a live parish of the same cluster, and the active role has Read/Write (1)
--       on feature 129 in the own parish (Read Only on 129 opens the dashboard but never the switch, because the switched session works with the role's rights) (the parish row, else the default row). Result 1 then carries the chosen parish (ParishId, ParishName, DioceseId, DioceseName).
--     The menu (result 3) always uses the rights of the own parish (the user keeps the same rights in every parish of the cluster), and leaves out feature 129 when the
--     own parish is in no live cluster. Results 1 and 2 are otherwise unchanged.
--   3 Parish.usp_ModuleRight_GetAccess  version 2 (replaces script 055). @ParishId (the token's) may now be the own parish OR a live parish of the own parish's live
--     cluster while the role has Read/Write (1) on feature 129 there; the right on @FeatureId is always read for the own parish. Feature 129 is Deny when the own parish is in
--     no live cluster. Every other condition of version 1 is kept (active, unlocked, not deleted, portal access, the role is held). Checked on every request, so a
--     parish taken out of the cluster, a cluster deleted or a right withdrawn stops the switched session at once.
--   4 Parish.usp_ClusterDashboard_Get  NEW. @ParishId (the token's parish), @UserId (the token's), @FilterParishId (NULL or 0 = every parish of the cluster),
--     @DateFrom / @DateTo (the period of the sacrament and request counts, dates). One action, so no @ActionId. Six result sets in one round trip:
--       1 the live cluster of @ParishId: Id, Code, Name, MainParishId, MainParishName (no row when the parish is in no live cluster; every other set is then empty);
--       2 the live parishes of the cluster (the switch list and the filter): ParishId, ParishName, City, IsMainParish, IsCurrent (= @ParishId), IsHome (= the user's
--         own parish); main parish first, then by name;
--       3 the figures of each selected parish: ParishId, ParishName, the register counts of Parish.fn_ParishCounts (Families, Members, Councils, Associations,
--         Communities, Institutions), the sacraments recorded in the period (Baptisms, FirstCommunions, Confirmations, Marriages, Funerals, Anointings: the
--         BaptismDate, EucharistDate, ConfirmationDate, MarriageDate, BurialDate, AnointingDate of live rows), SacramentRequests (requested in the period), and the
--         open requests now: PendingSacramentRequests (Status 1), PendingMassRequests (Status 1, live); main parish first, then by name;
--       4 the totals of set 3 (one row, the same figure columns; zeros when nothing is selected);
--       5 the upcoming events of the selected parishes: the live published events (Status 2, PublishAt reached, not expired, not deleted) whose last date is today or
--         later and that start within 30 days: EventId, Title, StartDate, EndDate, IsAllDay, TimeFrom, ParishName; at most 20, by StartDate, TimeFrom, Id;
--       6 the open approvals of the selected parishes, newest first, at most 50: Kind (1 sacrament request, 2 mass request), Id, Title (the sacrament, or 'Mass Intention': the
--         intention text itself is never returned, it can hold personal details), ParishName, RequestedByName, RequestedAt.
--     A cluster holds a handful of parishes, so sets 2 to 4 are bounded and returned whole; sets 5 and 6 are capped.
-- Depends on  : 055_Parish_Authentication.sql (replaced procedures), 804_Parish_Parish360_InstitutionRegister.sql (Parish.fn_ParishCounts), 848_dbo_Cluster.sql,
--               076-081 (sacrament tables, Parish.SacramentRequest), 149_Parish_MassRequest.sql, 161_dbo_ChurchEvent.sql.
-- Indexes     : UX_ClusterParish_ParishId, PK_ClusterParish, PK_Cluster, UX_ModuleRight_ParishId_RoleId_FeatureId, the ParishId indexes of the sacrament tables,
--               IX_SacramentRequest_List, IX_ChurchEvent_Calendar. Plan check: Source/Tests/Database/Parish/cluster/db-test-856-cluster-parish.sql.
-- Re-runnable : yes (MERGE, NOT EXISTS, CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-08, NOT applied (the development database is shared; scripts 848-855 come first).
-- =============================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

MERGE Parish.ModuleFeature AS target
USING (VALUES (129, CAST(NULL AS int), N'Cluster Dashboard', 1, N'/cluster-dashboard', N'Network', 1, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, -1) <> ISNULL(source.ParentId, -1) OR target.Title <> source.Title OR target.Kind <> source.Kind
    OR ISNULL(target.RoutePath, N'') <> ISNULL(source.RoutePath, N'') OR ISNULL(target.Icon, N'') <> ISNULL(source.Icon, N'')
    OR target.SortOrder <> source.SortOrder OR target.IsActive <> source.IsActive) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

-- Read/Write for the Admin (1) and Pastor (6) roles, the default rows of every parish.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, r.RoleId, 129, 1
FROM (VALUES (1), (6)) AS r (RoleId)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS m WHERE m.ParishId IS NULL AND m.RoleId = r.RoleId AND m.FeatureId = 129);

COMMIT TRANSACTION;
GO

-- Parish.usp_Authentication_GetUser version 2: see point 2 of the header; the text of version 1 (script 055) is kept except @ParishId, the home / active parish and the menu.
CREATE OR ALTER PROCEDURE Parish.usp_Authentication_GetUser
    @Email    nvarchar(255) = NULL,
    @UserId   int           = NULL,
    @RoleId   int           = NULL,
    @Password nvarchar(40)  = NULL,
    @ParishId int           = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @Password;

    DECLARE @ClusterFeatureId int = 129;
    DECLARE @Id int, @HomeParishId int, @PrimaryRoleId int, @ActiveRoleId int, @ActiveParishId int, @HomeClusterId int;

    IF @UserId IS NOT NULL
        SELECT @Id = u.Id, @HomeParishId = u.ParishId, @PrimaryRoleId = u.PrimaryRoleId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND (u.HasParishPortalAccess = 1 OR p.AdminUserId = u.Id);
    ELSE
        SELECT @Id = u.Id, @HomeParishId = u.ParishId, @PrimaryRoleId = u.PrimaryRoleId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND (u.HasParishPortalAccess = 1 OR p.AdminUserId = u.Id);

    SET @ActiveRoleId = @PrimaryRoleId;
    IF @Id IS NOT NULL AND @RoleId IS NOT NULL
       AND (@RoleId = @PrimaryRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = @Id AND ur.RoleId = @RoleId))
        SET @ActiveRoleId = @RoleId;

    SELECT @HomeClusterId = c.Id
    FROM dbo.ClusterParish AS cp
    INNER JOIN dbo.Cluster AS c ON c.Id = cp.ClusterId AND c.IsDeleted = 0
    WHERE cp.ParishId = @HomeParishId;

    SET @ActiveParishId = @HomeParishId;
    IF @Id IS NOT NULL AND @ParishId > 0 AND @ParishId <> @HomeParishId AND @HomeClusterId IS NOT NULL
       AND EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId AND p.IsDeleted = 0
                   WHERE cp.ClusterId = @HomeClusterId AND cp.ParishId = @ParishId)
       AND COALESCE((SELECT pr.AccessRight FROM Parish.ModuleRight AS pr WHERE pr.ParishId = @HomeParishId AND pr.RoleId = @ActiveRoleId AND pr.FeatureId = @ClusterFeatureId),
                    (SELECT dr.AccessRight FROM Parish.ModuleRight AS dr WHERE dr.ParishId IS NULL AND dr.RoleId = @ActiveRoleId AND dr.FeatureId = @ClusterFeatureId),
                    0) = 1
        SET @ActiveParishId = @ParishId;

    SELECT u.Id AS UserId, p.DioceseId, d.Name AS DioceseName, p.Id AS ParishId, p.Name AS ParishName, u.Email, u.FirstName,
           ISNULL(u.LastName, N'') AS LastName,
           dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) AS PasswordMatches,
           r.Id AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked
    FROM dbo.UserDetails AS u
    INNER JOIN dbo.Parish AS p ON p.Id = @ActiveParishId
    INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
    INNER JOIN dbo.Role AS r ON r.Id = @ActiveRoleId
    WHERE u.Id = @Id;

    SELECT r.Id AS RoleId, r.Name AS RoleName
    FROM dbo.Role AS r
    WHERE r.IsDeleted = 0
      AND (r.Id = @PrimaryRoleId OR r.Id IN (SELECT ur.RoleId FROM dbo.UserRole AS ur WHERE ur.UserId = @Id))
    ORDER BY r.Name, r.Id;

    SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder,
           CASE WHEN f.RoutePath IS NULL THEN CAST(1 AS tinyint) ELSE COALESCE(pr.AccessRight, dr.AccessRight) END AS AccessRight
    FROM Parish.ModuleFeature AS f
    LEFT JOIN Parish.ModuleRight AS pr ON pr.FeatureId = f.Id AND pr.ParishId = @HomeParishId AND pr.RoleId = @ActiveRoleId
    LEFT JOIN Parish.ModuleRight AS dr ON dr.FeatureId = f.Id AND dr.ParishId IS NULL AND dr.RoleId = @ActiveRoleId
    WHERE @Id IS NOT NULL
      AND f.IsActive = 1
      AND (f.Id <> @ClusterFeatureId OR @HomeClusterId IS NOT NULL)
      AND (f.RoutePath IS NULL OR COALESCE(pr.AccessRight, dr.AccessRight) IN (1, 2))
    ORDER BY f.SortOrder, f.Id;
END
GO

-- Parish.usp_ModuleRight_GetAccess version 2: see point 3 of the header. 1 Read/Write, 2 Read Only, 0 Deny.
CREATE OR ALTER PROCEDURE Parish.usp_ModuleRight_GetAccess
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @FeatureId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ClusterFeatureId int = 129;
    DECLARE @AccessRight tinyint = 0, @HomeParishId int, @HomeClusterId int, @Allowed bit = 0;

    SELECT @HomeParishId = u.ParishId
    FROM dbo.UserDetails AS u
    INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
    WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
      AND (u.HasParishPortalAccess = 1 OR p.AdminUserId = u.Id)
      AND (u.PrimaryRoleId = @RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @RoleId));

    IF @HomeParishId IS NOT NULL
    BEGIN
        SELECT @HomeClusterId = c.Id
        FROM dbo.ClusterParish AS cp
        INNER JOIN dbo.Cluster AS c ON c.Id = cp.ClusterId AND c.IsDeleted = 0
        WHERE cp.ParishId = @HomeParishId;

        IF @ParishId = @HomeParishId
            SET @Allowed = 1;
        ELSE IF @HomeClusterId IS NOT NULL
             AND EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId AND p.IsDeleted = 0
                         WHERE cp.ClusterId = @HomeClusterId AND cp.ParishId = @ParishId)
             AND COALESCE((SELECT pr.AccessRight FROM Parish.ModuleRight AS pr WHERE pr.ParishId = @HomeParishId AND pr.RoleId = @RoleId AND pr.FeatureId = @ClusterFeatureId),
                          (SELECT dr.AccessRight FROM Parish.ModuleRight AS dr WHERE dr.ParishId IS NULL AND dr.RoleId = @RoleId AND dr.FeatureId = @ClusterFeatureId),
                          0) = 1
            SET @Allowed = 1;

        IF @FeatureId = @ClusterFeatureId AND @HomeClusterId IS NULL
            SET @Allowed = 0;
    END

    IF @Allowed = 1
        SELECT @AccessRight = COALESCE(
                   (SELECT pr.AccessRight FROM Parish.ModuleRight AS pr WHERE pr.ParishId = @HomeParishId AND pr.RoleId = @RoleId AND pr.FeatureId = @FeatureId),
                   (SELECT dr.AccessRight FROM Parish.ModuleRight AS dr WHERE dr.ParishId IS NULL AND dr.RoleId = @RoleId AND dr.FeatureId = @FeatureId),
                   0);

    SELECT @AccessRight AS AccessRight;
END
GO

-- Parish.usp_ClusterDashboard_Get: see point 4 of the header.
CREATE OR ALTER PROCEDURE Parish.usp_ClusterDashboard_Get
    @ParishId       int,
    @UserId         int,
    @FilterParishId int  = NULL,
    @DateFrom       date,
    @DateTo         date
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @UpcomingDays int = 30, @MaxEvents int = 20, @MaxApprovals int = 50, @PendingStatus tinyint = 1, @PublishedStatus tinyint = 2;
    DECLARE @Now datetime2(0) = SYSUTCDATETIME();
    DECLARE @Today date = CAST(@Now AS date);
    DECLARE @PeriodEnd datetime2(3) = DATEADD(DAY, 1, CAST(@DateTo AS datetime2(3)));
    DECLARE @ClusterId int, @HomeParishId int;

    SELECT @HomeParishId = u.ParishId FROM dbo.UserDetails AS u WHERE u.Id = @UserId AND u.IsDeleted = 0;

    SELECT @ClusterId = c.Id
    FROM dbo.ClusterParish AS cp
    INNER JOIN dbo.Cluster AS c ON c.Id = cp.ClusterId AND c.IsDeleted = 0
    WHERE cp.ParishId = @ParishId;

    DECLARE @Member TABLE (ParishId int NOT NULL PRIMARY KEY, ParishName nvarchar(250) NOT NULL, City nvarchar(100) NULL, IsMainParish bit NOT NULL, IsSelected bit NOT NULL);
    INSERT INTO @Member (ParishId, ParishName, City, IsMainParish, IsSelected)
    SELECT p.Id, p.Name, p.City,
           CASE WHEN c.MainParishId = p.Id THEN 1 ELSE 0 END,
           CASE WHEN ISNULL(@FilterParishId, 0) = 0 OR @FilterParishId = p.Id THEN 1 ELSE 0 END
    FROM dbo.ClusterParish AS cp
    INNER JOIN dbo.Cluster AS c ON c.Id = cp.ClusterId
    INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId AND p.IsDeleted = 0
    WHERE cp.ClusterId = @ClusterId;

    -- 1 the cluster
    SELECT c.Id, c.Code, c.Name, c.MainParishId, mp.Name AS MainParishName
    FROM dbo.Cluster AS c
    INNER JOIN dbo.Parish AS mp ON mp.Id = c.MainParishId
    WHERE c.Id = @ClusterId;

    -- 2 the parishes of the cluster
    SELECT m.ParishId, m.ParishName, m.City, m.IsMainParish,
           CAST(CASE WHEN m.ParishId = @ParishId THEN 1 ELSE 0 END AS bit) AS IsCurrent,
           CAST(CASE WHEN m.ParishId = @HomeParishId THEN 1 ELSE 0 END AS bit) AS IsHome
    FROM @Member AS m
    ORDER BY m.IsMainParish DESC, m.ParishName, m.ParishId;

    -- 3 the figures of each selected parish
    SELECT m.ParishId, m.ParishName, m.IsMainParish, k.Families, k.Members, k.Councils, k.Associations, k.Communities, k.Institutions,
           (SELECT COUNT(1) FROM Parish.Baptism AS x WHERE x.ParishId = m.ParishId AND x.IsDeleted = 0 AND x.BaptismDate BETWEEN @DateFrom AND @DateTo) AS Baptisms,
           (SELECT COUNT(1) FROM Parish.Eucharist AS x WHERE x.ParishId = m.ParishId AND x.IsDeleted = 0 AND x.EucharistDate BETWEEN @DateFrom AND @DateTo) AS FirstCommunions,
           (SELECT COUNT(1) FROM Parish.Confirmation AS x WHERE x.ParishId = m.ParishId AND x.IsDeleted = 0 AND x.ConfirmationDate BETWEEN @DateFrom AND @DateTo) AS Confirmations,
           (SELECT COUNT(1) FROM Parish.Matrimony AS x WHERE x.ParishId = m.ParishId AND x.IsDeleted = 0 AND x.MarriageDate BETWEEN @DateFrom AND @DateTo) AS Marriages,
           (SELECT COUNT(1) FROM Parish.Funeral AS x WHERE x.ParishId = m.ParishId AND x.IsDeleted = 0 AND x.BurialDate BETWEEN @DateFrom AND @DateTo) AS Funerals,
           (SELECT COUNT(1) FROM Parish.AnointingOfTheSick AS x WHERE x.ParishId = m.ParishId AND x.IsDeleted = 0 AND x.AnointingDate BETWEEN @DateFrom AND @DateTo) AS Anointings,
           (SELECT COUNT(1) FROM Parish.SacramentRequest AS x WHERE x.ParishId = m.ParishId AND x.RequestedAt >= @DateFrom AND x.RequestedAt < @PeriodEnd) AS SacramentRequests,
           (SELECT COUNT(1) FROM Parish.SacramentRequest AS x WHERE x.ParishId = m.ParishId AND x.Status = @PendingStatus) AS PendingSacramentRequests,
           (SELECT COUNT(1) FROM Parish.MassRequest AS x WHERE x.ParishId = m.ParishId AND x.IsDeleted = 0 AND x.Status = @PendingStatus) AS PendingMassRequests
    INTO #Figure
    FROM @Member AS m
    CROSS APPLY Parish.fn_ParishCounts(m.ParishId) AS k
    WHERE m.IsSelected = 1;

    SELECT f.ParishId, f.ParishName, f.Families, f.Members, f.Councils, f.Associations, f.Communities, f.Institutions, f.Baptisms, f.FirstCommunions, f.Confirmations,
           f.Marriages, f.Funerals, f.Anointings, f.SacramentRequests, f.PendingSacramentRequests, f.PendingMassRequests
    FROM #Figure AS f
    ORDER BY f.IsMainParish DESC, f.ParishName, f.ParishId;

    -- 4 the totals
    SELECT ISNULL(SUM(f.Families), 0) AS Families, ISNULL(SUM(f.Members), 0) AS Members, ISNULL(SUM(f.Councils), 0) AS Councils,
           ISNULL(SUM(f.Associations), 0) AS Associations, ISNULL(SUM(f.Communities), 0) AS Communities, ISNULL(SUM(f.Institutions), 0) AS Institutions,
           ISNULL(SUM(f.Baptisms), 0) AS Baptisms, ISNULL(SUM(f.FirstCommunions), 0) AS FirstCommunions, ISNULL(SUM(f.Confirmations), 0) AS Confirmations,
           ISNULL(SUM(f.Marriages), 0) AS Marriages, ISNULL(SUM(f.Funerals), 0) AS Funerals, ISNULL(SUM(f.Anointings), 0) AS Anointings,
           ISNULL(SUM(f.SacramentRequests), 0) AS SacramentRequests, ISNULL(SUM(f.PendingSacramentRequests), 0) AS PendingSacramentRequests,
           ISNULL(SUM(f.PendingMassRequests), 0) AS PendingMassRequests
    FROM #Figure AS f;

    -- 5 the upcoming events
    SELECT TOP (@MaxEvents) e.Id AS EventId, e.Title, e.StartDate, e.EndDate, e.IsAllDay, e.TimeFrom, m.ParishName
    FROM dbo.ChurchEvent AS e
    INNER JOIN @Member AS m ON m.ParishId = e.ParishId AND m.IsSelected = 1
    WHERE e.IsDeleted = 0 AND e.Status = @PublishedStatus AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
      AND e.LastDate >= @Today AND e.StartDate <= DATEADD(DAY, @UpcomingDays, @Today)
    ORDER BY e.StartDate, e.TimeFrom, e.Id;

    -- 6 the open approvals
    SELECT TOP (@MaxApprovals) a.Kind, a.Id, a.Title, a.ParishName, a.RequestedByName, a.RequestedAt
    FROM (SELECT CAST(1 AS tinyint) AS Kind, r.Id,
                 CASE r.Kind WHEN 1 THEN N'Baptism' WHEN 2 THEN N'Holy Eucharist' WHEN 3 THEN N'Confirmation' WHEN 4 THEN N'Matrimony' ELSE N'Funeral' END AS Title,
                 m.ParishName, CONCAT(u.FirstName, N' ', u.LastName) AS RequestedByName, r.RequestedAt
          FROM Parish.SacramentRequest AS r
          INNER JOIN @Member AS m ON m.ParishId = r.ParishId AND m.IsSelected = 1
          INNER JOIN dbo.UserDetails AS u ON u.Id = r.RequestedBy
          WHERE r.Status = @PendingStatus
          UNION ALL
          SELECT CAST(2 AS tinyint), q.Id, N'Mass Intention', m.ParishName, CONCAT(q.FirstName, N' ', q.LastName), q.CreatedAt
          FROM Parish.MassRequest AS q
          INNER JOIN @Member AS m ON m.ParishId = q.ParishId AND m.IsSelected = 1
          WHERE q.IsDeleted = 0 AND q.Status = @PendingStatus) AS a
    ORDER BY a.RequestedAt DESC, a.Kind, a.Id;

    DROP TABLE #Figure;
END
GO
