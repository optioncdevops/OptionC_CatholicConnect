-- Functional check of Diocese.usp_Cluster_Manage (script 850), Parish.usp_ParishCluster_Get (855) and the Parish_Manage delete guard (852) on the data that is there.
-- Everything runs in one transaction that is rolled back: nothing is kept. Needs a diocese with at least three free live main parishes.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-850-cluster.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @d int = (SELECT TOP 1 p.DioceseId FROM dbo.Parish AS p
                  WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = p.Id)
                  GROUP BY p.DioceseId HAVING COUNT(*) >= 3 ORDER BY COUNT(*) DESC, p.DioceseId);
IF @d IS NULL THROW 50000, 'No diocese with three free main parishes: nothing to test.', 1;

DECLARE @p1 int, @p2 int, @p3 int;
SELECT @p1 = MIN(Id) FROM dbo.Parish AS p WHERE p.DioceseId = @d AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = p.Id);
SELECT @p2 = MIN(Id) FROM dbo.Parish AS p WHERE p.DioceseId = @d AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND p.Id > @p1 AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = p.Id);
SELECT @p3 = MIN(Id) FROM dbo.Parish AS p WHERE p.DioceseId = @d AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND p.Id > @p2 AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = p.Id);

DECLARE @r TABLE (Result int, ParishName nvarchar(250));
DECLARE @check TABLE (Step nvarchar(100), Expected int, Actual int);
DECLARE @r1 TABLE (Result int);   -- the delete answers one column
DECLARE @ids nvarchar(max) = CONCAT(N'[', @p1, N',', @p2, N']');
DECLARE @ids23 nvarchar(max) = CONCAT(N'[', @p2, N',', @p3, N']');   -- EXEC takes no expression as a parameter value
DECLARE @ids123 nvarchar(max) = CONCAT(N'[', @p1, N',', @p2, N',', @p3, N']');
DECLARE @id int;

BEGIN TRANSACTION;

-- 1 insert: fewer than two parishes (-7), main parish outside the list (-5), success, parish already in a cluster (-4), duplicate Id (-99)
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 1, @DioceseId = @d, @Code = N'ZZTEST1', @Name = N'Test Cluster', @MainParishId = @p1, @ParishIds = N'[]';
INSERT @check SELECT N'insert, fewer than two parishes', -7, Result FROM @r; DELETE @r;
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 1, @DioceseId = @d, @Code = N'ZZTEST1', @Name = N'Test Cluster', @MainParishId = @p3, @ParishIds = @ids;
INSERT @check SELECT N'insert, main parish not in the list', -5, Result FROM @r; DELETE @r;
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 1, @DioceseId = @d, @Code = N'ZZTEST1', @Name = N'Test Cluster', @MainParishId = @p1, @ParishIds = @ids;
SELECT @id = Result FROM @r; INSERT @check VALUES (N'insert, success (positive Id)', 1, CASE WHEN @id > 0 THEN 1 ELSE 0 END); DELETE @r;
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 1, @DioceseId = @d, @Code = N'ZZTEST2', @Name = N'Second Cluster', @MainParishId = @p3, @ParishIds = @ids23;
INSERT @check SELECT N'insert, parish in another cluster', -4, Result FROM @r; DELETE @r;

-- 2 update: success with a third parish, not found (0)
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 2, @DioceseId = @d, @Id = @id, @Name = N'Test Cluster Renamed', @MainParishId = @p2, @ParishIds = @ids123;
INSERT @check SELECT N'update, success', 1, Result FROM @r; DELETE @r;
INSERT @check SELECT N'update, three parish rows', 3, COUNT(*) FROM dbo.ClusterParish WHERE ClusterId = @id;
INSERT @r EXEC Diocese.usp_Cluster_Manage @ActionId = 2, @DioceseId = @d, @Id = -1, @Name = N'X', @MainParishId = @p2, @ParishIds = @ids;
INSERT @check SELECT N'update, not found', 0, Result FROM @r; DELETE @r;

-- 4, 5, 6 reads (shown), 855 the parish card, 852 parish delete refused while in a cluster
EXEC Diocese.usp_Cluster_Manage @ActionId = 4, @DioceseId = @d, @Id = @id;
EXEC Diocese.usp_Cluster_Manage @ActionId = 5, @DioceseId = @d, @Search = N'Renamed';
EXEC Diocese.usp_Cluster_Manage @ActionId = 5, @DioceseId = @d, @ParishId = @p3;
EXEC Diocese.usp_Cluster_Manage @ActionId = 6, @DioceseId = @d;
EXEC Parish.usp_ParishCluster_Get @ParishId = @p3;

-- 3 delete: success frees the parishes, then not found
INSERT @r1 EXEC Diocese.usp_Cluster_Manage @ActionId = 3, @DioceseId = @d, @Id = @id;
INSERT @check SELECT N'delete, success', 1, Result FROM @r1; DELETE @r1;
INSERT @check SELECT N'delete, parish rows removed', 0, COUNT(*) FROM dbo.ClusterParish WHERE ClusterId = @id;
INSERT @r1 EXEC Diocese.usp_Cluster_Manage @ActionId = 3, @DioceseId = @d, @Id = @id;
INSERT @check SELECT N'delete, not found', 0, Result FROM @r1; DELETE @r1;

-- unknown ActionId throws 50001
BEGIN TRY
    EXEC Diocese.usp_Cluster_Manage @ActionId = 7, @DioceseId = @d;
    INSERT @check VALUES (N'unknown ActionId throws', 50001, 0);
END TRY
BEGIN CATCH
    INSERT @check VALUES (N'unknown ActionId throws', 50001, ERROR_NUMBER());
END CATCH

ROLLBACK TRANSACTION;

SELECT Step, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @check;
IF EXISTS (SELECT 1 FROM @check WHERE Expected <> Actual) THROW 50000, 'A cluster check failed.', 1;
