-- dbo.Parish: the filtered indexes of 013_dbo_Parish.sql rebuilt with their filter columns (MainParishId, IsDeleted) included, so SQL Server
-- matches them for the list and count queries of Diocese.usp_Parish_Manage and Diocese.usp_MissionParish_Manage. Without them the total count
-- of the parish list scanned the clustered index: checked 2026-11-09 on 100,000 rolled-back rows, the list call went from about 600 ms to
-- 79 ms (page and count both index seeks on IX_Parish_List).
-- Depends on: 013_dbo_Parish.sql. Safe to run more than once. Run against the CatholicConnect database.

IF NOT EXISTS (SELECT 1
               FROM sys.index_columns AS ic
               INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
               WHERE i.object_id = OBJECT_ID(N'dbo.Parish') AND i.name = N'IX_Parish_List' AND COL_NAME(ic.object_id, ic.column_id) = N'IsDeleted')
BEGIN
    DROP INDEX IF EXISTS IX_Parish_List ON dbo.Parish;
    CREATE INDEX IX_Parish_List ON dbo.Parish (DioceseId, Name) INCLUDE (Code, Patron, VicariateId, PastorId, EstablishedOn, City, Mobile, MainParishId, IsDeleted)
        WHERE MainParishId IS NULL AND IsDeleted = 0;
END
GO

IF NOT EXISTS (SELECT 1
               FROM sys.index_columns AS ic
               INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
               WHERE i.object_id = OBJECT_ID(N'dbo.Parish') AND i.name = N'IX_Parish_MainParishId' AND COL_NAME(ic.object_id, ic.column_id) = N'IsDeleted')
BEGIN
    DROP INDEX IF EXISTS IX_Parish_MainParishId ON dbo.Parish;
    CREATE INDEX IX_Parish_MainParishId ON dbo.Parish (MainParishId) INCLUDE (DioceseId, Code, Name, Patron, EstablishedOn, Mobile, City, IsDeleted) WHERE IsDeleted = 0;
END
GO

IF NOT EXISTS (SELECT 1
               FROM sys.index_columns AS ic
               INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
               WHERE i.object_id = OBJECT_ID(N'dbo.Parish') AND i.name = N'IX_Parish_VicariateId' AND COL_NAME(ic.object_id, ic.column_id) = N'IsDeleted')
BEGIN
    DROP INDEX IF EXISTS IX_Parish_VicariateId ON dbo.Parish;
    CREATE INDEX IX_Parish_VicariateId ON dbo.Parish (VicariateId) INCLUDE (DioceseId, Code, Name, PastorId, City, IsDeleted) WHERE IsDeleted = 0;
END
GO
