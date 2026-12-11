-- Functional check of script 856 (the Cluster Dashboard and the parish switch) on the data that is there. Everything runs in one transaction that is rolled back:
-- nothing is kept. Needs a diocese with at least three free live main parishes and an active Parish portal account of role 6 (Pastor) in one of them.
-- It builds a cluster of two parishes (the pastor's parish and one more) and checks:
--   Parish.usp_ModuleRight_GetAccess: own parish allowed; a cluster parish allowed; a parish outside the cluster denied; feature 129 denied without a cluster;
--     the sibling denied with Read Only or Deny on 129, in a deleted cluster, and after it left the cluster;
--   Parish.usp_Authentication_GetUser: @ParishId of the cluster answers that parish, outside the cluster answers the own parish, NULL answers the own parish;
--   the menu holds feature 129 only while the own parish is in a cluster;
--   Parish.usp_ClusterDashboard_Get: six result sets, the parishes of the cluster with IsHome / IsCurrent (shown).
-- Run after scripts 848-856: sqlcmd -S <server> -d <database> -C -I -b -i db-test-856-cluster-parish.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @PastorRoleId int = 6, @ClusterFeatureId int = 129, @FamiliesFeatureId int = 5;
DECLARE @u int, @home int, @d int, @sibling int, @outside int;

SELECT TOP 1 @u = u.Id, @home = u.ParishId, @d = p.DioceseId
FROM dbo.UserDetails AS u
INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0 AND p.MainParishId IS NULL
WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasParishPortalAccess = 1 AND u.PrimaryRoleId = @PastorRoleId
  AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = u.ParishId)
  AND (SELECT COUNT(*) FROM dbo.Parish AS x WHERE x.DioceseId = p.DioceseId AND x.MainParishId IS NULL AND x.IsDeleted = 0
       AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = x.Id)) >= 3
ORDER BY u.Id;
IF @u IS NULL THROW 50000, 'No pastor account in a diocese with three free main parishes: nothing to test.', 1;

SELECT @sibling = MIN(x.Id) FROM dbo.Parish AS x WHERE x.DioceseId = @d AND x.MainParishId IS NULL AND x.IsDeleted = 0 AND x.Id <> @home AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = x.Id);
SELECT @outside = MIN(x.Id) FROM dbo.Parish AS x WHERE x.DioceseId = @d AND x.MainParishId IS NULL AND x.IsDeleted = 0 AND x.Id NOT IN (@home, @sibling) AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = x.Id);

DECLARE @check TABLE (Step nvarchar(100), Expected int, Actual int);
DECLARE @a TABLE (AccessRight tinyint);
DECLARE @r TABLE (Result int, ParishName nvarchar(250));
DECLARE @ids nvarchar(max) = CONCAT(N'[', @home, N',', @sibling, N']');

BEGIN TRANSACTION;

-- Before the cluster: feature 129 is denied, the own parish works, another parish is denied.
INSERT @a EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @home, @UserId = @u, @RoleId = @PastorRoleId, @FeatureId = @ClusterFeatureId;
INSERT @check SELECT N'no cluster: feature 129 denied', 0, AccessRight FROM @a; DELETE @a;
INSERT @a EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @sibling, @UserId = @u, @RoleId = @PastorRoleId, @FeatureId = @FamiliesFeatureId;
INSERT @check SELECT N'no cluster: other parish denied', 0, AccessRight FROM @a; DELETE @a;

-- The cluster of the pastor's parish and one more.
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 1, @DioceseId = @d, @Code = N'ZZT856', @Name = N'Test Cluster 856', @MainParishId = @home, @ParishIds = @ids;
INSERT @check SELECT N'cluster created', 1, CASE WHEN Result > 0 THEN 1 ELSE 0 END FROM @r; DELETE @r;

INSERT @a EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @home, @UserId = @u, @RoleId = @PastorRoleId, @FeatureId = @ClusterFeatureId;
INSERT @check SELECT N'cluster: feature 129 Read/Write', 1, AccessRight FROM @a; DELETE @a;
INSERT @a EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @sibling, @UserId = @u, @RoleId = @PastorRoleId, @FeatureId = @FamiliesFeatureId;
INSERT @check SELECT N'cluster: sibling parish allowed (own rights)', 1, CASE WHEN AccessRight IN (1, 2) THEN 1 ELSE 0 END FROM @a; DELETE @a;
INSERT @a EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @outside, @UserId = @u, @RoleId = @PastorRoleId, @FeatureId = @FamiliesFeatureId;
INSERT @check SELECT N'cluster: outside parish denied', 0, AccessRight FROM @a; DELETE @a;

-- Read Only or Deny on feature 129 in the own parish never opens a sibling parish (only Read/Write does); the parish row overrides the default row.
DELETE FROM Parish.ModuleRight WHERE ParishId = @home AND RoleId = @PastorRoleId AND FeatureId = @ClusterFeatureId;
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@home, @PastorRoleId, @ClusterFeatureId, 2);
INSERT @a EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @sibling, @UserId = @u, @RoleId = @PastorRoleId, @FeatureId = @FamiliesFeatureId;
INSERT @check SELECT N'Read Only on 129: sibling denied', 0, AccessRight FROM @a; DELETE @a;
UPDATE Parish.ModuleRight SET AccessRight = 0 WHERE ParishId = @home AND RoleId = @PastorRoleId AND FeatureId = @ClusterFeatureId;
INSERT @a EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @sibling, @UserId = @u, @RoleId = @PastorRoleId, @FeatureId = @FamiliesFeatureId;
INSERT @check SELECT N'right on 129 withdrawn: sibling denied', 0, AccessRight FROM @a; DELETE @a;
DELETE FROM Parish.ModuleRight WHERE ParishId = @home AND RoleId = @PastorRoleId AND FeatureId = @ClusterFeatureId;

-- A deleted cluster opens nothing.
UPDATE dbo.Cluster SET IsDeleted = 1 WHERE Code = N'ZZT856' AND DioceseId = @d;
INSERT @a EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @sibling, @UserId = @u, @RoleId = @PastorRoleId, @FeatureId = @FamiliesFeatureId;
INSERT @check SELECT N'deleted cluster: sibling denied', 0, AccessRight FROM @a; DELETE @a;
UPDATE dbo.Cluster SET IsDeleted = 0 WHERE Code = N'ZZT856' AND DioceseId = @d;

-- GetUser answers three result sets of different shapes, so they are shown for a visual check (INSERT EXEC cannot capture them).
EXEC Parish.usp_Authentication_GetUser @UserId = @u, @RoleId = @PastorRoleId, @ParishId = @sibling;   -- result 1 must show the sibling parish, result 3 holds feature 129
EXEC Parish.usp_Authentication_GetUser @UserId = @u, @RoleId = @PastorRoleId, @ParishId = @outside;   -- result 1 must show the own parish
EXEC Parish.usp_Authentication_GetUser @UserId = @u, @RoleId = @PastorRoleId;                         -- result 1 must show the own parish

-- The dashboard from the sibling parish (the user switched there).
EXEC Parish.usp_ClusterDashboard_Get @ParishId = @sibling, @UserId = @u, @FilterParishId = NULL, @DateFrom = '2000-01-01', @DateTo = '2100-12-31';
EXEC Parish.usp_ClusterDashboard_Get @ParishId = @sibling, @UserId = @u, @FilterParishId = @home, @DateFrom = '2000-01-01', @DateTo = '2100-12-31';

-- Taking the sibling out of the cluster stops the switched session at once.
DELETE FROM dbo.ClusterParish WHERE ParishId = @sibling;
INSERT @a EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @sibling, @UserId = @u, @RoleId = @PastorRoleId, @FeatureId = @FamiliesFeatureId;
INSERT @check SELECT N'sibling left the cluster: denied', 0, AccessRight FROM @a; DELETE @a;

ROLLBACK TRANSACTION;

SELECT Step, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @check;
IF EXISTS (SELECT 1 FROM @check WHERE Expected <> Actual) THROW 50000, 'A cluster parish check failed.', 1;
