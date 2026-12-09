-- Plan check of Diocese.usp_Cluster_Manage ActionId 5 (script 850) on 100,000 clusters, rolled back: nothing is kept. Each cluster gets two parish links drawn from
-- the live main parishes of one diocese, so the ParishId filter and the parish-name search are exercised; UX_ClusterParish_ParishId allows a parish once, so the links
-- are only made for as many parishes as exist and the rest of the clusters have none (the list still pages them).
-- Prints the elapsed milliseconds of each call; read the actual plans with SET STATISTICS XML ON if a step is slow.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-850-cluster.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @d int = (SELECT TOP 1 DioceseId FROM dbo.Parish WHERE MainParishId IS NULL AND IsDeleted = 0 GROUP BY DioceseId ORDER BY COUNT(*) DESC, DioceseId);
DECLARE @anyParish int = (SELECT MIN(Id) FROM dbo.Parish WHERE DioceseId = @d AND MainParishId IS NULL AND IsDeleted = 0);
DECLARE @t datetime2(3);
DECLARE @res TABLE (Step nvarchar(80), Ms int);

BEGIN TRANSACTION;

WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.Cluster (DioceseId, Code, Name, MainParishId)
SELECT @d, CONCAT(N'ZZP', i), CONCAT(N'Plan Cluster ', RIGHT(CONCAT(N'000000', i), 6)), @anyParish FROM n;

INSERT INTO dbo.ClusterParish (ClusterId, ParishId)
SELECT c.Id, p.Id
FROM (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS rn FROM dbo.Parish AS p
      WHERE p.DioceseId = @d AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ParishId = p.Id)) AS p
INNER JOIN (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS rn FROM dbo.Cluster WHERE DioceseId = @d AND Code LIKE N'ZZP%') AS c ON c.rn = (p.rn + 1) / 2;

DECLARE @linked int = (SELECT MAX(ParishId) FROM dbo.ClusterParish AS cp INNER JOIN dbo.Cluster AS c ON c.Id = cp.ClusterId WHERE c.Code LIKE N'ZZP%');
UPDATE STATISTICS dbo.Cluster; UPDATE STATISTICS dbo.ClusterParish;

SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Cluster_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 10;
INSERT @res VALUES (N'default sort (name), page 1 (includes compile)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Cluster_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 9999, @PageSize = 10;
INSERT @res VALUES (N'default sort, page 9999 (deep page)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Cluster_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'code', @SortDescending = 1;
INSERT @res VALUES (N'sort code desc', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Cluster_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'mainParishName';
INSERT @res VALUES (N'sort mainParishName', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Cluster_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'parishCount', @SortDescending = 1;
INSERT @res VALUES (N'sort parishCount desc', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Cluster_Manage @ActionId = 5, @DioceseId = @d, @Search = N'Plan Cluster 0999';
INSERT @res VALUES (N'search name', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Cluster_Manage @ActionId = 5, @DioceseId = @d, @ParishId = @linked;
INSERT @res VALUES (N'filter ParishId', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Cluster_Manage @ActionId = 6, @DioceseId = @d;
INSERT @res VALUES (N'form lists (ActionId 6)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Parish.usp_ParishCluster_Get @ParishId = @linked;
INSERT @res VALUES (N'Parish.usp_ParishCluster_Get', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));

ROLLBACK TRANSACTION;

SELECT Step, Ms FROM @res;
