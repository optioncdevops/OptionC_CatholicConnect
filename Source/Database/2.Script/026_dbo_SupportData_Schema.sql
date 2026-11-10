-- Schema changes behind the Acutis Data Acquisition screen (Doc/Migration/ParishAcutis/MAPPING.md section 2, decisions D-B5 and DEC-8, DEC-14): it
-- manages four lists over the shared tables dbo.Role (role type 1 diocese, 2 parish), dbo.Country and dbo.State.
--   1. CK_Role_RoleType also allows 2 (a parish role, the legacy TypeId 2 of the "Parish Role" node): 0 every portal, 1 diocese, 2 parish, 3 ministry
--      position, 4 Acutis. The roles of type 0 (Admin, Pastor, Staff ... all IsSystem = 1) stay and are shown, read only, in both role nodes, as the
--      legacy list did (TypeId IN (0, 1) and (0, 2)).
--   2. Audit columns on dbo.Country and dbo.State (CreatedBy, CreatedAt, UpdatedBy, UpdatedAt): they had none, the screen now creates and renames rows.
--      All four are NULL for the seeded legacy rows (script 002), which have no creator and no creation time to record.
--   3. Unique names, so two saves at the same time cannot both pass the duplicate check (the unique index is the last line of defence, the procedure
--      checks first):
--        UX_Role_RoleType_Name        one active role name per role type among the global roles (not diocese-added, not deleted)
--        UX_State_CountryId_Name      one state name per country (the legacy check ignored the country, so "Georgia" of two countries clashed:
--                                     defect F-31 of the analysis, not reproduced)
--      dbo.Country already has UX_Country_Name (script 002).
--   4. Indexes of the list queries (backend 0.28): IX_Role_Name (the role list in name order, filtered like the unique index) and IX_State_Name
--      (the state list in name order). The country list uses UX_Country_Name, the states of one country use UX_State_CountryId_Name.
-- Country and state rows are deleted for real (the procedure refuses while any row refers to them), so no IsDeleted column is added and a name can be
-- used again; a role is deleted with the existing IsDeleted flag and the unique index ignores deleted rows.
-- Depends on: 002_dbo_Reference.sql, 004_dbo_Role.sql, 019_dbo_Role_Acutis.sql. Safe to run more than once. Run against the CatholicConnect database.

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Role_RoleType' AND parent_object_id = OBJECT_ID(N'dbo.Role') AND definition LIKE N'%(2)%')
BEGIN
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Role_RoleType' AND parent_object_id = OBJECT_ID(N'dbo.Role'))
        ALTER TABLE dbo.Role DROP CONSTRAINT CK_Role_RoleType;
    ALTER TABLE dbo.Role ADD CONSTRAINT CK_Role_RoleType CHECK (RoleType IN (0, 1, 2, 3, 4));
END
GO

IF COL_LENGTH(N'dbo.Country', N'CreatedBy') IS NULL
    ALTER TABLE dbo.Country ADD CreatedBy int NULL, CreatedAt datetime2(3) NULL, UpdatedBy int NULL, UpdatedAt datetime2(3) NULL;
GO

IF COL_LENGTH(N'dbo.State', N'CreatedBy') IS NULL
    ALTER TABLE dbo.State ADD CreatedBy int NULL, CreatedAt datetime2(3) NULL, UpdatedBy int NULL, UpdatedAt datetime2(3) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Role_RoleType_Name' AND object_id = OBJECT_ID(N'dbo.Role'))
    CREATE UNIQUE INDEX UX_Role_RoleType_Name ON dbo.Role (RoleType, Name) WHERE IsDeleted = 0 AND DioceseId IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Role_Name' AND object_id = OBJECT_ID(N'dbo.Role'))
    CREATE INDEX IX_Role_Name ON dbo.Role (Name) INCLUDE (RoleType, IsSystem) WHERE IsDeleted = 0 AND DioceseId IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_State_CountryId_Name' AND object_id = OBJECT_ID(N'dbo.State'))
    CREATE UNIQUE INDEX UX_State_CountryId_Name ON dbo.State (CountryId, Name);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_State_Name' AND object_id = OBJECT_ID(N'dbo.State'))
    CREATE INDEX IX_State_Name ON dbo.State (Name) INCLUDE (CountryId);
GO
