-- One-time: clears the church data of the database (dioceses, parishes, users and everything that hangs off them) so that
-- 004_dbo_LegacyDataMigration.sql can load the legacy data into a clean database (owner request 2026-11-19).
--
-- CLEARED (every row):
--   dbo.Diocese, dbo.Parish, dbo.UserDetails and every table of the schemas dbo, Diocese and Parish that references one of them,
--   directly or through another cleared table (found from the foreign keys at run time, so a table added later is included):
--   vicariates, user roles, parish clergy, persons, staff, ministries, members, families, sacraments, surveys, posts, settings, rights ...
--   plus Parish.MinistryKey, Parish.MinistryMemberKey and the Migration schema (id maps and log of 004).
-- CLEARED (only some rows):
--   dbo.Role: the roles a diocese or a parish created (DioceseId or ParishId set); the global roles stay.
--   Parish.ModuleRight: the rights of a parish (ParishId set); the default rights (ParishId NULL) stay.
-- KEPT (never touched):
--   the lookup and seed tables (Country, State, BloodGroup, Designation, EducationLevel, EducationProgram, Ethnicity, FormationStage,
--   Language, ManagementRole, Prefix, the global roles, Diocese.ModuleFeature, Diocese.CustomReportColumnCatalog, Parish.ModuleFeature,
--   Parish.CustomReportColumn, Parish.ConnectCardType, Parish.MassDay, Parish.MassType, Parish.RelationshipType) and the whole
--   ParishAcutis schema (the Acutis administrator account, its roles and rights, ParishAcutis.DioceseDefaultRight, liturgy readings).
--   Files on disk (logos, photos, documents under each service's Doc_BasePath) are not touched.
--
-- How: one transaction. The foreign keys of the cleared tables are switched off, every row is deleted, then the same foreign keys are
-- switched on again WITH CHECK, which proves nothing points at a deleted row. Any failure rolls everything back. After a committed run
-- the identity of each cleared table is reset, so the next row gets Id 1.
--
-- HOW TO RUN (SQL Server Management Studio, AFTER A BACKUP): open this file, press Execute. Nothing to type on a command line.
--   1. Run it as it is (@DryRun = 1): it deletes, shows the counts in the Results tab, then undoes everything.
--   2. Change @DryRun to 0 (the SETTING line below) and run it again: the data is deleted for real.
-- It switches to optionccom_parish by itself and refuses to run in any other database.

USE optionccom_parish;

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

-- The Virtual Store ledgers (stock movements, sales, returns, order and delivery history, payment events, history and refunds) refuse a delete
-- unless this session says it is a purge; this one-time script is one (the flag lives only for this connection).
EXEC sys.sp_set_session_context @key = N'StoreLedgerPurge', @value = 1;

DECLARE @DryRun bit = 1;   -- <<< SETTING: 1 = test run (deletes, shows the counts, then undoes everything); 0 = delete for real

IF DB_NAME() <> N'optionccom_parish'
    THROW 50950, 'This script only runs in optionccom_parish: nothing was deleted.', 1;
IF OBJECT_ID(N'dbo.Diocese', N'U') IS NULL OR OBJECT_ID(N'dbo.Parish', N'U') IS NULL OR OBJECT_ID(N'dbo.UserDetails', N'U') IS NULL
    THROW 50951, 'dbo.Diocese, dbo.Parish or dbo.UserDetails is missing: this is not a Catholic Connect database.', 1;

-- 1. The tables to clear: the three roots, every table that references a cleared table (dbo.Role is never followed), the extra tables.
CREATE TABLE #Clear (ObjectId int NOT NULL PRIMARY KEY, Name nvarchar(260) NOT NULL, RowFilter nvarchar(200) NULL);

INSERT INTO #Clear (ObjectId, Name)
SELECT t.object_id, QUOTENAME(SCHEMA_NAME(t.schema_id)) + N'.' + QUOTENAME(t.name)
FROM sys.tables AS t
WHERE t.object_id IN (OBJECT_ID(N'dbo.Diocese'), OBJECT_ID(N'dbo.Parish'), OBJECT_ID(N'dbo.UserDetails'));

WHILE 1 = 1
BEGIN
    INSERT INTO #Clear (ObjectId, Name)
    SELECT DISTINCT t.object_id, QUOTENAME(SCHEMA_NAME(t.schema_id)) + N'.' + QUOTENAME(t.name)
    FROM sys.foreign_keys AS fk
    JOIN #Clear AS c ON c.ObjectId = fk.referenced_object_id
    JOIN sys.tables AS t ON t.object_id = fk.parent_object_id
    WHERE SCHEMA_NAME(t.schema_id) IN (N'dbo', N'Diocese', N'Parish')
      AND t.object_id <> OBJECT_ID(N'dbo.Role')
      AND NOT EXISTS (SELECT 1 FROM #Clear AS x WHERE x.ObjectId = t.object_id);
    IF @@ROWCOUNT = 0 BREAK;
END

INSERT INTO #Clear (ObjectId, Name)
SELECT t.object_id, QUOTENAME(SCHEMA_NAME(t.schema_id)) + N'.' + QUOTENAME(t.name)
FROM sys.tables AS t
WHERE (SCHEMA_NAME(t.schema_id) = N'Migration' OR t.object_id IN (OBJECT_ID(N'Parish.MinistryKey'), OBJECT_ID(N'Parish.MinistryMemberKey')))
  AND NOT EXISTS (SELECT 1 FROM #Clear AS x WHERE x.ObjectId = t.object_id);

UPDATE #Clear SET RowFilter = N'ParishId IS NOT NULL' WHERE ObjectId = OBJECT_ID(N'Parish.ModuleRight');

-- 2. Rows before.
CREATE TABLE #Count (Name nvarchar(260) NOT NULL PRIMARY KEY, RowsBefore bigint NOT NULL, RowsAfter bigint NULL);
INSERT INTO #Count (Name, RowsBefore)
SELECT c.Name, SUM(p.rows) FROM #Clear AS c JOIN sys.partitions AS p ON p.object_id = c.ObjectId AND p.index_id IN (0, 1) GROUP BY c.Name;
INSERT INTO #Count (Name, RowsBefore) SELECT N'[dbo].[Role] (diocese and parish roles)', COUNT_BIG(*) FROM dbo.Role WHERE DioceseId IS NOT NULL OR ParishId IS NOT NULL;

-- the enabled foreign keys of the cleared tables (switched off, then on again WITH CHECK)
CREATE TABLE #Fk (TableName nvarchar(260) NOT NULL, FkName sysname NOT NULL);
INSERT INTO #Fk (TableName, FkName)
SELECT c.Name, fk.name FROM sys.foreign_keys AS fk JOIN #Clear AS c ON c.ObjectId = fk.parent_object_id WHERE fk.is_disabled = 0;

DECLARE @Sql nvarchar(max);

BEGIN TRY
    BEGIN TRANSACTION;

    SELECT @Sql = STRING_AGG(CAST(N'ALTER TABLE ' + TableName + N' NOCHECK CONSTRAINT ' + QUOTENAME(FkName) + N';' AS nvarchar(max)), NCHAR(10)) FROM #Fk;
    EXEC sys.sp_executesql @Sql;

    -- the roles of a diocese or a parish go first: their own foreign keys to dbo.Diocese / dbo.Parish stay switched on
    DELETE FROM dbo.Role WHERE DioceseId IS NOT NULL OR ParishId IS NOT NULL;

    SELECT @Sql = STRING_AGG(CAST(N'DELETE FROM ' + Name + ISNULL(N' WHERE ' + RowFilter, N'') + N';' AS nvarchar(max)), NCHAR(10)) FROM #Clear;
    EXEC sys.sp_executesql @Sql;

    SELECT @Sql = STRING_AGG(CAST(N'ALTER TABLE ' + TableName + N' WITH CHECK CHECK CONSTRAINT ' + QUOTENAME(FkName) + N';' AS nvarchar(max)), NCHAR(10)) FROM #Fk;
    EXEC sys.sp_executesql @Sql;

    -- 3. Rows after (counted, not read from the catalog, so the result is exact inside the transaction).
    SELECT @Sql = STRING_AGG(CAST(N'UPDATE #Count SET RowsAfter = (SELECT COUNT_BIG(*) FROM ' + Name + N') WHERE Name = N''' + REPLACE(Name, N'''', N'''''') + N''';' AS nvarchar(max)), NCHAR(10)) FROM #Clear;
    EXEC sys.sp_executesql @Sql;
    UPDATE #Count SET RowsAfter = (SELECT COUNT_BIG(*) FROM dbo.Role WHERE DioceseId IS NOT NULL OR ParishId IS NOT NULL) WHERE Name = N'[dbo].[Role] (diocese and parish roles)';

    IF EXISTS (SELECT 1 FROM #Count AS n LEFT JOIN #Clear AS c ON c.Name = n.Name WHERE n.RowsAfter > 0 AND c.RowFilter IS NULL)
        THROW 50952, 'A table still has rows after the delete: everything was rolled back.', 1;

    SELECT Name AS TableName, RowsBefore, RowsAfter FROM #Count WHERE RowsBefore > 0 OR RowsAfter > 0 ORDER BY Name;
    SELECT COUNT(*) AS TablesCleared, SUM(RowsBefore) AS RowsBefore, SUM(RowsAfter) AS RowsAfter FROM #Count;

    IF @DryRun = 1
    BEGIN
        ROLLBACK TRANSACTION;
        PRINT 'DRY RUN: everything above was rolled back, nothing was deleted.';
    END
    ELSE
    BEGIN
        COMMIT TRANSACTION;
        PRINT 'Church data cleared.';

        -- identity back to the start (only on tables that have handed out an Id, so the next row gets Id 1)
        SELECT @Sql = STRING_AGG(CAST(N'DBCC CHECKIDENT (N''' + REPLACE(c.Name, N'''', N'''''') + N''', RESEED, 0) WITH NO_INFOMSGS;' AS nvarchar(max)), NCHAR(10))
        FROM #Clear AS c JOIN sys.identity_columns AS ic ON ic.object_id = c.ObjectId
        WHERE ic.last_value IS NOT NULL AND c.RowFilter IS NULL;
        IF @Sql IS NOT NULL EXEC sys.sp_executesql @Sql;
        PRINT 'Identity values reset.';
    END
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT CONCAT('FAILED, rolled back: error ', ERROR_NUMBER(), ' line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    THROW;
END CATCH
