-- Institutions, phase IN1 (the switch-over), item IN1-8: drops the two lists the institution register replaced (Doc/Migration/Institution/README.md decision IN1, section 5.4).
-- Their rows were test data (owner, 2026-11-25) and were not copied. Nothing in Source/Backend calls these procedures any more (checked 2026-12-01: the Parish Institution and
-- InstitutionMember code, the Congregation Work code and the Diocese congregation Works code were retired in IN1), and the procedures of IN1 (696, 697, 698 to 703, 704 to 713)
-- read dbo.Institution instead.
-- Dropped, in this order:
--   1. Procedures   Parish.usp_Institution_Manage (074, 512), Parish.usp_InstitutionMember_Manage (074), dbo.usp_CongregationWork_Manage (331), Congregation.usp_Work_Manage
--                   (452, 545); also dbo.usp_CongregationPortalWork_Manage and dbo.usp_CongregationPortalAssignment_Manage if a database still has them (454 dropped them).
--   2. Columns      dbo.CongregationAssignment.WorkId and ParishInstitutionId, with every foreign key, index, check and default constraint that names them (found through the
--                   catalog, so the script does not depend on the constraint names of 302, 330 or 699). Kind 2 rows use InstitutionId since 699.
--   3. Tables       dbo.CongregationWork and its lookup dbo.CongregationWorkType (330), then Parish.InstitutionMember and Parish.Institution (074).
-- Depends on: 699 (the assignment columns InstitutionId / InstitutionJobRoleId and the procedures that no longer read the old columns) and 704 to 713. Run it LAST in the phase.
-- Destructive for test data only. Safe to run more than once (every step checks that the object still exists). Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- 1. Procedures
DROP PROCEDURE IF EXISTS Parish.usp_InstitutionMember_Manage;
DROP PROCEDURE IF EXISTS Parish.usp_Institution_Manage;
DROP PROCEDURE IF EXISTS dbo.usp_CongregationWork_Manage;
DROP PROCEDURE IF EXISTS Congregation.usp_Work_Manage;
DROP PROCEDURE IF EXISTS dbo.usp_CongregationPortalWork_Manage;
DROP PROCEDURE IF EXISTS dbo.usp_CongregationPortalAssignment_Manage;
GO

-- 2. The old target columns of dbo.CongregationAssignment and everything that names them
DECLARE @Sql nvarchar(max) = N'';

-- Foreign keys on the columns
SELECT @Sql += N'ALTER TABLE dbo.CongregationAssignment DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';' + NCHAR(10)
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
INNER JOIN sys.columns AS c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
WHERE fk.parent_object_id = OBJECT_ID(N'dbo.CongregationAssignment') AND c.name IN (N'WorkId', N'ParishInstitutionId');

-- Check constraints whose text names a column (the target rule of 302 / 699, if it still names them)
SELECT @Sql += N'ALTER TABLE dbo.CongregationAssignment DROP CONSTRAINT ' + QUOTENAME(cc.name) + N';' + NCHAR(10)
FROM sys.check_constraints AS cc
WHERE cc.parent_object_id = OBJECT_ID(N'dbo.CongregationAssignment')
  AND (cc.definition LIKE N'%[[]WorkId]%' OR cc.definition LIKE N'%[[]ParishInstitutionId]%');

-- Default constraints on the columns
SELECT @Sql += N'ALTER TABLE dbo.CongregationAssignment DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';' + NCHAR(10)
FROM sys.default_constraints AS dc
INNER JOIN sys.columns AS c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.parent_object_id = OBJECT_ID(N'dbo.CongregationAssignment') AND c.name IN (N'WorkId', N'ParishInstitutionId');

-- Indexes that use a column (key, included or filter)
SELECT @Sql += N'DROP INDEX ' + QUOTENAME(i.name) + N' ON dbo.CongregationAssignment;' + NCHAR(10)
FROM sys.indexes AS i
WHERE i.object_id = OBJECT_ID(N'dbo.CongregationAssignment') AND i.is_primary_key = 0 AND i.is_unique_constraint = 0
  AND (EXISTS (SELECT 1 FROM sys.index_columns AS ic INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
               WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND c.name IN (N'WorkId', N'ParishInstitutionId'))
       OR i.filter_definition LIKE N'%[[]WorkId]%' OR i.filter_definition LIKE N'%[[]ParishInstitutionId]%');

IF COL_LENGTH(N'dbo.CongregationAssignment', N'WorkId') IS NOT NULL
    SET @Sql += N'ALTER TABLE dbo.CongregationAssignment DROP COLUMN WorkId;' + NCHAR(10);
IF COL_LENGTH(N'dbo.CongregationAssignment', N'ParishInstitutionId') IS NOT NULL
    SET @Sql += N'ALTER TABLE dbo.CongregationAssignment DROP COLUMN ParishInstitutionId;' + NCHAR(10);

IF @Sql <> N''
BEGIN
    BEGIN TRANSACTION;
    EXEC sys.sp_executesql @Sql;
    COMMIT TRANSACTION;
END
GO

-- 3. Tables. dbo.CongregationWork references Parish.Institution (FK_CongregationWork_ParishInstitution, 330) and its type lookup, so the works go first, then their lookup,
--    then the member list, then the institution list it references.
DROP TABLE IF EXISTS dbo.CongregationWork;
DROP TABLE IF EXISTS dbo.CongregationWorkType;
DROP TABLE IF EXISTS Parish.InstitutionMember;
DROP TABLE IF EXISTS Parish.Institution;
GO
