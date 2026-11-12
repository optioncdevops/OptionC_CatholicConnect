-- dbo.Role.ParishId: the parish that added a role (the legacy dbo.Roles.ParishId with TypeId 2, created on the legacy Data Acquisition > User Role
-- node). A parish role (RoleType 2) belongs to one parish and is offered only there; a global role (RoleType 0, no diocese, no parish) is offered
-- in every parish. Decision taken for the Parish Portal migration (Doc/Migration/ParishPortal/README.md risk 2): the shared dbo.Role keeps the
-- parish roles with a ParishId, the way it keeps the diocese roles with a DioceseId.
-- UX_Role_ParishId_Name: one active role name per parish (the legacy checked the name among all roles of every parish). The global unique index
-- UX_Role_RoleType_Name (script 026) ignores parish rows because they carry a ParishId (it filters DioceseId IS NULL only, so a parish role with
-- the name of a global role is refused by the procedure, not by the index).
-- IX_Role_ParishId: the parish role list and the role look-ups of Parish.usp_UserRight_Manage.
-- Depends on: 004_dbo_Role.sql, 013_dbo_Parish.sql, 026_dbo_SupportData_Schema.sql. Safe to run more than once. Run with sqlcmd -I.

IF COL_LENGTH(N'dbo.Role', N'ParishId') IS NULL
    ALTER TABLE dbo.Role ADD ParishId int NULL CONSTRAINT FK_Role_Parish FOREIGN KEY REFERENCES dbo.Parish (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Role') AND name = N'UX_Role_ParishId_Name')
    CREATE UNIQUE INDEX UX_Role_ParishId_Name ON dbo.Role (ParishId, Name) WHERE IsDeleted = 0 AND ParishId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Role') AND name = N'IX_Role_ParishId')
    CREATE INDEX IX_Role_ParishId ON dbo.Role (ParishId) INCLUDE (Name, RoleType, IsSystem) WHERE IsDeleted = 0;
GO
