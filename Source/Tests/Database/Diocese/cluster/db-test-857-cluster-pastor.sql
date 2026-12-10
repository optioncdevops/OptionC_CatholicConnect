-- Functional check of script 857 (the cluster's parish priest and the Pastor Transfer type filter) on the data that is there. Everything runs in one transaction that is
-- rolled back: nothing is kept. Needs a diocese with at least three free live main parishes (in no cluster, no parish priest); the free Pastor (an active role 6
-- account that is no parish priest and in no parish clergy) is created inside the transaction, because the development data has none. It checks Diocese.usp_Cluster_Manage:
--   -10 a parish with a parish priest is refused; -11 a pastor who is not free is refused;
--   an add with a pastor makes him the parish priest of the main parish, gives his account that parish and Parish portal sign-in, and opens a cluster posting;
--   Parish.usp_ModuleRight_GetAccess then gives him the Cluster Dashboard (feature 129);
--   changing the main parish moves him (no -8), an update without a pastor releases him, a delete releases him (no -9);
-- and shows Diocese.usp_PastorTransfer_Manage ActionId 2 with @TransferType 2 (he is listed) for a visual check.
-- Run after scripts 848-857: sqlcmd -S <server> -d <database> -C -I -b -i db-test-857-cluster-pastor.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @PastorRoleId int = 6, @ClusterFeatureId int = 129;
DECLARE @d int, @pastor int, @p1 int, @p2 int, @p3 int, @id int;

SELECT TOP (1) @d = x.DioceseId
FROM dbo.Parish AS x
WHERE x.MainParishId IS NULL AND x.IsDeleted = 0 AND x.PastorId IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = x.Id)
GROUP BY x.DioceseId HAVING COUNT(*) >= 3
ORDER BY COUNT(*) DESC, x.DioceseId;
IF @d IS NULL THROW 50000, 'No diocese with three free main parishes: nothing to test.', 1;

SELECT @p1 = MIN(x.Id) FROM dbo.Parish AS x WHERE x.DioceseId = @d AND x.MainParishId IS NULL AND x.IsDeleted = 0 AND x.PastorId IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = x.Id);
SELECT @p2 = MIN(x.Id) FROM dbo.Parish AS x WHERE x.DioceseId = @d AND x.MainParishId IS NULL AND x.IsDeleted = 0 AND x.PastorId IS NULL AND x.Id > @p1 AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = x.Id);
SELECT @p3 = MIN(x.Id) FROM dbo.Parish AS x WHERE x.DioceseId = @d AND x.MainParishId IS NULL AND x.IsDeleted = 0 AND x.PastorId IS NULL AND x.Id > @p2 AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = x.Id);

DECLARE @check TABLE (Step nvarchar(100), Expected int, Actual int);
DECLARE @r TABLE (Result int, ParishName nvarchar(250));
DECLARE @r1 TABLE (Result int);   -- the delete answers one column
DECLARE @a TABLE (AccessRight tinyint);
DECLARE @ids12 nvarchar(max) = CONCAT(N'[', @p1, N',', @p2, N']');   -- EXEC takes no expression as a parameter value
DECLARE @ids13 nvarchar(max) = CONCAT(N'[', @p1, N',', @p3, N']');

BEGIN TRANSACTION;

-- A free pastor of the diocese, kept only inside this transaction.
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked)
VALUES (@d, N'zz.test857.pastor@example.invalid', 0x00, N'Test', N'Pastor 857', @PastorRoleId, 1, 0);
SET @pastor = CAST(SCOPE_IDENTITY() AS int);

-- -10: a parish with a parish priest cannot be added.
UPDATE dbo.Parish SET PastorId = @pastor WHERE Id = @p3;
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 1, @DioceseId = @d, @Code = N'ZZT857', @Name = N'Test Cluster 857', @MainParishId = @p1, @ParishIds = @ids13;
INSERT @check SELECT N'add, parish has a parish priest', -10, Result FROM @r; DELETE @r;
UPDATE dbo.Parish SET PastorId = NULL WHERE Id = @p3;

-- -11: a pastor who is not free (no such account) is refused.
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 1, @DioceseId = @d, @Code = N'ZZT857', @Name = N'Test Cluster 857', @MainParishId = @p1, @ParishIds = @ids12, @PastorId = -1;
INSERT @check SELECT N'add, pastor not free', -11, Result FROM @r; DELETE @r;

-- Add with the pastor: he becomes the parish priest of the main parish with Parish portal sign-in and a cluster posting.
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 1, @DioceseId = @d, @Code = N'ZZT857', @Name = N'Test Cluster 857', @MainParishId = @p1, @ParishIds = @ids12, @PastorId = @pastor;
SELECT @id = Result FROM @r; DELETE @r;
INSERT @check VALUES (N'add with pastor, success', 1, CASE WHEN @id > 0 THEN 1 ELSE 0 END);
INSERT @check SELECT N'add: main parish priest is the pastor', 1, CASE WHEN PastorId = @pastor THEN 1 ELSE 0 END FROM dbo.Parish WHERE Id = @p1;
INSERT @check SELECT N'add: account parish is the main parish', 1, CASE WHEN ParishId = @p1 AND HasParishPortalAccess = 1 AND PrimaryRoleId = @PastorRoleId THEN 1 ELSE 0 END FROM dbo.UserDetails WHERE Id = @pastor;
INSERT @check SELECT N'add: one open cluster posting', 1, COUNT(*) FROM dbo.PriestHistory WHERE UserId = @pastor AND DateTo IS NULL AND ClusterId = @id AND IsParishPriest = 1;
INSERT @a EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @p1, @UserId = @pastor, @RoleId = @PastorRoleId, @FeatureId = @ClusterFeatureId;
INSERT @check SELECT N'pastor: Cluster Dashboard Read/Write', 1, AccessRight FROM @a; DELETE @a;

-- The form shows him as the cluster's parish priest, and the transfer list of type Cluster Parish holds him (visual check).
EXEC Diocese.usp_Cluster_Manage @ActionId = 4, @DioceseId = @d, @Id = @id;
EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @TransferType = 2, @PageSize = 100;

-- Change the main parish with the same pastor: no -8, he moves to the new main parish.
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 2, @DioceseId = @d, @Id = @id, @Name = N'Test Cluster 857', @MainParishId = @p2, @ParishIds = @ids12, @PastorId = @pastor;
INSERT @check SELECT N'update, main parish moves with the pastor', 1, Result FROM @r; DELETE @r;
INSERT @check SELECT N'update: old main parish has no priest', 1, CASE WHEN PastorId IS NULL THEN 1 ELSE 0 END FROM dbo.Parish WHERE Id = @p1;
INSERT @check SELECT N'update: new main parish priest is the pastor', 1, CASE WHEN PastorId = @pastor THEN 1 ELSE 0 END FROM dbo.Parish WHERE Id = @p2;
INSERT @check SELECT N'update: account parish follows', 1, CASE WHEN ParishId = @p2 THEN 1 ELSE 0 END FROM dbo.UserDetails WHERE Id = @pastor;
INSERT @check SELECT N'update: still one open posting', 1, COUNT(*) FROM dbo.PriestHistory WHERE UserId = @pastor AND DateTo IS NULL;

-- Update without a pastor releases him.
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 2, @DioceseId = @d, @Id = @id, @Name = N'Test Cluster 857', @MainParishId = @p2, @ParishIds = @ids12, @PastorId = NULL;
INSERT @check SELECT N'update without pastor, success', 1, Result FROM @r; DELETE @r;
INSERT @check SELECT N'release: main parish has no priest', 1, CASE WHEN PastorId IS NULL THEN 1 ELSE 0 END FROM dbo.Parish WHERE Id = @p2;
INSERT @check SELECT N'release: account has no parish', 1, CASE WHEN ParishId IS NULL THEN 1 ELSE 0 END FROM dbo.UserDetails WHERE Id = @pastor;
INSERT @check SELECT N'release: no open posting', 0, COUNT(*) FROM dbo.PriestHistory WHERE UserId = @pastor AND DateTo IS NULL;

-- Post him again, then delete the cluster: no -9, he is released.
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 2, @DioceseId = @d, @Id = @id, @Name = N'Test Cluster 857', @MainParishId = @p2, @ParishIds = @ids12, @PastorId = @pastor;
INSERT @check SELECT N'update with pastor again, success', 1, Result FROM @r; DELETE @r;
INSERT @r1 EXEC Diocese.usp_Cluster_Manage @ActionId = 3, @DioceseId = @d, @Id = @id;
INSERT @check SELECT N'delete with its pastor, success', 1, Result FROM @r1; DELETE @r1;
INSERT @check SELECT N'delete: pastor released', 0, COUNT(*) FROM dbo.PriestHistory WHERE UserId = @pastor AND DateTo IS NULL;

ROLLBACK TRANSACTION;

SELECT Step, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @check;
IF EXISTS (SELECT 1 FROM @check WHERE Expected <> Actual) THROW 50000, 'A cluster pastor check failed.', 1;
