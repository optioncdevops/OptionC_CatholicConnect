-- More than one pastor in a parish, only one parish priest (owner decision 2026-11-30).
-- The model:
--   dbo.Parish.PastorId          the PARISH PRIEST: one per parish (unchanged). Empty is allowed: a parish whose parish priest is moved out stays without one until one is chosen.
--   dbo.ParishClergy             the other clergy of a parish: RoleId 11 Associate Pastor, 12 Assistant Pastor and, new, 6 Pastor (a pastor who is NOT the parish priest).
--                                Any number per parish; a person serves at most one parish (kept by the procedures, as before).
--   dbo.PriestHistory            one posting per row; new column IsParishPriest: 1 when the posting is as parish priest (RoleId 6 and dbo.Parish.PastorId), 0 otherwise.
-- Changes:
--   1. CK_ParishClergy_RoleId allows 6, 11 and 12 (was 11 and 12).
--   2. dbo.PriestHistory.IsParishPriest bit NOT NULL DEFAULT 0, back-filled to 1 for every RoleId 6 row: until this script a pastor posting was always the parish priest.
--      IX_PriestHistory_ParishId_DateFrom and IX_PriestHistory_UserId_DateFrom are re-created with the new column included (their readers show the role).
-- The procedures that write and read the pastors are changed by the scripts that follow (614 Diocese, 615 Parish, 616 ParishAcutis).
-- Depends on: 013_dbo_Parish.sql, 082_Diocese_Person.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ParishClergy_RoleId' AND parent_object_id = OBJECT_ID(N'dbo.ParishClergy')
                                                  AND definition NOT LIKE N'%(6)%')
BEGIN
    ALTER TABLE dbo.ParishClergy DROP CONSTRAINT CK_ParishClergy_RoleId;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ParishClergy_RoleId' AND parent_object_id = OBJECT_ID(N'dbo.ParishClergy'))
    ALTER TABLE dbo.ParishClergy WITH CHECK ADD CONSTRAINT CK_ParishClergy_RoleId CHECK (RoleId IN (6, 11, 12));
GO

IF COL_LENGTH(N'dbo.PriestHistory', N'IsParishPriest') IS NULL
BEGIN
    ALTER TABLE dbo.PriestHistory ADD IsParishPriest bit NOT NULL CONSTRAINT DF_PriestHistory_IsParishPriest DEFAULT (0);
END
GO

-- Back-fill once: the RoleId 6 postings written before this script were all as parish priest. Re-running finds nothing to change (a RoleId 6 row written after this
-- script with 0 is a pastor that is not the parish priest, and a later run must not turn it into 1: only rows older than the column are touched, marked by the flag below).
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE major_id = OBJECT_ID(N'dbo.PriestHistory') AND name = N'IsParishPriestBackfilled')
BEGIN
    BEGIN TRANSACTION;

    UPDATE dbo.PriestHistory SET IsParishPriest = 1 WHERE RoleId = 6 AND IsParishPriest = 0;

    EXEC sys.sp_addextendedproperty @name = N'IsParishPriestBackfilled', @value = N'613', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PriestHistory';

    COMMIT TRANSACTION;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.index_columns AS ic INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
               WHERE i.object_id = OBJECT_ID(N'dbo.PriestHistory') AND i.name = N'IX_PriestHistory_ParishId_DateFrom' AND COL_NAME(ic.object_id, ic.column_id) = N'IsParishPriest')
    CREATE INDEX IX_PriestHistory_ParishId_DateFrom ON dbo.PriestHistory (ParishId, DateFrom) INCLUDE (UserId, RoleId, DateTo, IsParishPriest) WITH (DROP_EXISTING = ON);
GO

IF NOT EXISTS (SELECT 1 FROM sys.index_columns AS ic INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
               WHERE i.object_id = OBJECT_ID(N'dbo.PriestHistory') AND i.name = N'IX_PriestHistory_UserId_DateFrom' AND COL_NAME(ic.object_id, ic.column_id) = N'IsParishPriest')
    CREATE INDEX IX_PriestHistory_UserId_DateFrom ON dbo.PriestHistory (UserId, DateFrom) INCLUDE (ParishId, RoleId, DateTo, IsParishPriest) WITH (DROP_EXISTING = ON);
GO
