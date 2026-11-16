-- dbo.Role: the unique role name per role type is a rule of the GLOBAL roles only (defect found by the audit of 2026-11-12).
-- UX_Role_RoleType_Name (script 026, RoleType + Name, filter IsDeleted = 0 AND DioceseId IS NULL) was meant for the global roles, but a role that a PARISH added in the Parish
-- portal (RoleType 2 with a ParishId, scripts 056 and 058) has no diocese either, so it fell under the same filter although script 056 says the index ignores parish rows. Two
-- results: (1) two different parishes could not both have a role of the same name (the index refused the second one although UX_Role_ParishId_Name allows it), and
-- (2) the name of a parish role blocked a global Parish Role of the Acutis Data Acquisition screen (and the other way round) with a duplicate answer.
-- Fixed: the filter now also requires ParishId IS NULL, so the index covers exactly the global roles (RoleType 0, 1, 2 without diocese and without parish); a parish role is unique
-- per parish by UX_Role_ParishId_Name, a diocese role per diocese by the procedures. The new filter is less strict than the old one, so no existing row can violate it.
-- The procedures already compare names the same way (ParishAcutis.usp_SupportData_Manage version 3, script 069: DioceseId IS NULL AND ParishId IS NULL).
-- Plan: the index is read only by the duplicate checks and the lists of the global roles; those queries filter on the same three predicates, so the filtered index still matches.
-- Depends on: 026_dbo_SupportData_Schema.sql, 056_dbo_Role_ParishId.sql. Safe to run more than once. Run with sqlcmd -C -I -b (QUOTED_IDENTIFIER ON for filtered indexes).

IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Role') AND name = N'UX_Role_RoleType_Name' AND ISNULL(filter_definition, N'') NOT LIKE N'%ParishId%')
    DROP INDEX UX_Role_RoleType_Name ON dbo.Role;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Role') AND name = N'UX_Role_RoleType_Name')
    CREATE UNIQUE INDEX UX_Role_RoleType_Name ON dbo.Role (RoleType, Name) WHERE IsDeleted = 0 AND DioceseId IS NULL AND ParishId IS NULL;
GO
