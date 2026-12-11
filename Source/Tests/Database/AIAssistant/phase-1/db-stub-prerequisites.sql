-- Test support for AIAssistant phase 1: minimal stand-ins for the existing tables the AIAssistant scripts reference, so the scripts can be proved
-- on an EMPTY scratch database (never on the shared development database). Column names and types follow the real tables (dbo.Diocese, dbo.Parish,
-- dbo.UserDetails, dbo.Role, ParishAcutis.Role/ModuleFeature/ModuleRight, and the organization name tables the tenant-name checks read: dbo.Congregation, dbo.CongregationProvince, Seminary.Seminary); only the columns the AIAssistant objects use are kept.
-- Run first: sqlcmd -S .\SQLEXPRESS -E -C -I -b -d aiassistant_scratch -i db-stub-prerequisites.sql
SET NOCOUNT ON;
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'ParishAcutis') EXEC (N'CREATE SCHEMA ParishAcutis');
GO
IF OBJECT_ID(N'dbo.Diocese') IS NULL CREATE TABLE dbo.Diocese (Id int NOT NULL PRIMARY KEY, Name nvarchar(500) NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'dbo.Parish') IS NULL CREATE TABLE dbo.Parish (Id int NOT NULL PRIMARY KEY, DioceseId int NOT NULL REFERENCES dbo.Diocese (Id), Name nvarchar(500) NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'dbo.Role') IS NULL CREATE TABLE dbo.Role (Id int NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL, RoleType tinyint NOT NULL DEFAULT 1, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'dbo.UserDetails') IS NULL
    CREATE TABLE dbo.UserDetails (Id int NOT NULL PRIMARY KEY, DioceseId int NULL, ParishId int NULL, Email nvarchar(510) NOT NULL, FirstName nvarchar(200) NOT NULL,
                                  LastName nvarchar(200) NULL, PrimaryRoleId int NOT NULL, IsActive bit NOT NULL DEFAULT 1, IsDeleted bit NOT NULL DEFAULT 0,
                                  HasDiocesePortalAccess bit NOT NULL DEFAULT 0, HasParishPortalAccess bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'ParishAcutis.Role') IS NULL CREATE TABLE ParishAcutis.Role (Id int NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL, IsSystem bit NOT NULL DEFAULT 0, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'ParishAcutis.UserDetails') IS NULL CREATE TABLE ParishAcutis.UserDetails (Id int NOT NULL PRIMARY KEY, Email nvarchar(510) NOT NULL, FirstName nvarchar(200) NOT NULL, RoleId int NOT NULL, IsActive bit NOT NULL DEFAULT 1, IsLocked bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'ParishAcutis.ModuleFeature') IS NULL
    CREATE TABLE ParishAcutis.ModuleFeature (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(200) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(200) NULL,
                                             Icon nvarchar(100) NULL, SortOrder int NOT NULL, IsActive bit NOT NULL DEFAULT 1);
IF OBJECT_ID(N'ParishAcutis.ModuleRight') IS NULL
    CREATE TABLE ParishAcutis.ModuleRight (Id int IDENTITY(1, 1) NOT NULL PRIMARY KEY, RoleId int NOT NULL, FeatureId int NOT NULL, AccessRight tinyint NOT NULL,
                                           CreatedBy int NULL, CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(), UpdatedBy int NULL, UpdatedAt datetime2 NULL);
GO
-- The Acutis menu as it stands before the AI Integration menu (ids 1 to 18, titles abbreviated): the menu script must pick free ids after these.
INSERT INTO ParishAcutis.Role (Id, Name, IsSystem) SELECT 1, N'Acutis Admin', 1 WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1);
INSERT INTO ParishAcutis.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder)
SELECT v.Id, NULL, v.Title, 1, v.RoutePath, N'Circle', v.Id
FROM (VALUES (1, N'Dashboard', N'/'), (2, N'Administration', NULL), (3, N'Diocese', N'/diocese-details'), (4, N'Parish', N'/parish-details'), (5, N'User Details', N'/user-details'),
             (7, N'User Rights', N'/user-rights'), (14, N'Organizations', N'/organizations'), (17, N'Roles', N'/roles'), (18, N'Seminaries', N'/seminaries')) AS v (Id, Title, RoutePath)
WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS f WHERE f.Id = v.Id);
-- Acutis staff: 900 Admin (role 1), 901 a second role with no rights, 902 a locked admin.
INSERT INTO ParishAcutis.Role (Id, Name, IsSystem) SELECT 2, N'Viewer', 0 WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 2);
INSERT INTO ParishAcutis.UserDetails (Id, Email, FirstName, RoleId, IsActive, IsLocked)
SELECT v.Id, v.Email, v.FirstName, v.RoleId, v.IsActive, v.IsLocked FROM (VALUES (900, N'staff900@example.test', N'Admin', 1, 1, 0), (901, N'staff901@example.test', N'Viewer', 2, 1, 0), (902, N'staff902@example.test', N'Locked', 1, 1, 1)) AS v (Id, Email, FirstName, RoleId, IsActive, IsLocked)
WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = v.Id);
-- Sample data for the procedure tests.
INSERT INTO dbo.Diocese (Id, Name) SELECT v.Id, v.Name FROM (VALUES (1, N'Diocese One'), (2, N'Diocese Two')) AS v (Id, Name) WHERE NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = v.Id);
INSERT INTO dbo.Parish (Id, DioceseId, Name) SELECT v.Id, v.DioceseId, v.Name FROM (VALUES (11, 1, N'St Anne'), (12, 1, N'St Paul'), (21, 2, N'St John')) AS v (Id, DioceseId, Name) WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = v.Id);
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Seminary') EXEC (N'CREATE SCHEMA Seminary');
GO
IF OBJECT_ID(N'dbo.Congregation') IS NULL CREATE TABLE dbo.Congregation (Id int NOT NULL PRIMARY KEY, Name nvarchar(250) NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'dbo.CongregationProvince') IS NULL CREATE TABLE dbo.CongregationProvince (Id int NOT NULL PRIMARY KEY, Name nvarchar(150) NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'Seminary.Seminary') IS NULL CREATE TABLE Seminary.Seminary (Id int NOT NULL PRIMARY KEY, Name nvarchar(200) NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
GO
INSERT INTO dbo.Congregation (Id, Name) SELECT v.Id, v.Name FROM (VALUES (1, N'Sisters of Mercy')) AS v (Id, Name) WHERE NOT EXISTS (SELECT 1 FROM dbo.Congregation WHERE Id = v.Id);
INSERT INTO dbo.CongregationProvince (Id, Name) SELECT v.Id, v.Name FROM (VALUES (1, N'Province of Saint Joseph')) AS v (Id, Name) WHERE NOT EXISTS (SELECT 1 FROM dbo.CongregationProvince WHERE Id = v.Id);
INSERT INTO Seminary.Seminary (Id, Name) SELECT v.Id, v.Name FROM (VALUES (1, N'Holy Cross Seminary')) AS v (Id, Name) WHERE NOT EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Id = v.Id);
INSERT INTO dbo.Congregation (Id, Name, IsDeleted) SELECT v.Id, v.Name, 1 FROM (VALUES (2, N'Deleted Congregation')) AS v (Id, Name) WHERE NOT EXISTS (SELECT 1 FROM dbo.Congregation WHERE Id = v.Id);
GO
INSERT INTO dbo.Role (Id, Name) SELECT v.Id, v.Name FROM (VALUES (1, N'Admin'), (2, N'Secretary')) AS v (Id, Name) WHERE NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Id = v.Id);
INSERT INTO dbo.UserDetails (Id, DioceseId, ParishId, Email, FirstName, LastName, PrimaryRoleId)
SELECT v.Id, v.DioceseId, v.ParishId, v.Email, v.FirstName, v.LastName, v.RoleId
FROM (VALUES (101, 1, NULL, N'd1admin@example.test', N'Dina', N'One', 1), (111, 1, 11, N'p11a@example.test', N'Pat', N'Anne', 1), (112, 1, 11, N'p11b@example.test', N'Sam', N'Anne', 2),
             (121, 1, 12, N'p12a@example.test', N'Lee', N'Paul', 1), (201, 2, NULL, N'd2admin@example.test', N'Dan', N'Two', 1), (211, 2, 21, N'p21a@example.test', N'Jo', N'John', 2))
     AS v (Id, DioceseId, ParishId, Email, FirstName, LastName, RoleId)
WHERE NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = v.Id);
GO
