-- =============================================================================================================
-- Script      : 656_Institution_ModuleFeature.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN2 (Doc/Migration/Institution/README.md section 5.3, decision IN9, section 9 open items 1 and 2): the menu and the rights of the
--               Institution portal (the Congregation model of script 441, plus the access the Admin gives one person).
--   Institution.ModuleFeature     the menu (sidebar entries and what a right is granted on). Kind 0 = section header, 1 = top item. IsGrantable = the Admin may give a
--                                 staff member access to it (IN9, the Access tab of IN3); My Profile and Change Password are every account's own and are not grantable.
--   Institution.ModuleRight       the default access of a portal role to a feature. AccessRight 1 = Read/Write, 2 = Read Only, 0 = Deny (no row = Deny). PortalRole is
--                                 Institution.InstitutionUser.PortalRole (1 Institution Admin, 2 Staff; CHECK, no foreign key). InstitutionId NULL = the default of the
--                                 role in every institution; InstitutionId given = that institution's own right, it wins over the default (no page writes it yet).
--   Institution.UserModuleAccess  the access the Admin gives one staff member on one grantable feature (IN9): CanView, CanManage (Manage includes View, CHECK); unique per
--                                 person-in-institution and feature. The effective right of a Staff account is the better of its role's right and this row
--                                 (Institution.usp_ModuleRight_Manage, script 657); the Admin's own right is never lowered.
-- Seed        : the menu of section 9 item 2 with the Job Roles page of IN32 and the Compliance Renewals list of IN29 (2 to 6 are placeholder pages until IN3 / IN5):
--               1 Dashboard /, 9 header Institution, 2 Institution Profile /institution-profile, 3 Staff /staff, 4 Documents /documents, 5 Job Roles /job-roles,
--               6 Compliance Renewals /compliance-renewals, 10 header My Account, 7 My Profile /profile, 8 Change Password /change-password.
--               Default rights: Institution Admin Read/Write on every feature; Staff Read/Write on 7, 8 and the header 10, Read Only on the header 9 (the app drops a
--               header with no entry under it), nothing else (PL 2026-11-26: Staff sees only My Profile and Change Password until the Admin gives access).
--               A default that already exists is left as it is (an owner may have changed it).
-- Indexes     : UX_ModuleRight_InstitutionId_PortalRole_FeatureId (look-ups of 657), IX_ModuleRight_FeatureId (foreign key),
--               UX_UserModuleAccess_InstitutionUserId_ModuleFeatureId (look-ups of 657), IX_UserModuleAccess_ModuleFeatureId (foreign key).
-- Depends on  : 620_dbo_Institution.sql, 621_Institution_JobRole.sql (schema Institution), 655_Institution_InstitutionUser.sql.
-- Re-runnable : yes (IF OBJECT_ID ... IS NULL, MERGE for the menu, INSERT ... WHERE NOT EXISTS for the rights). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-01, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Institution.ModuleFeature', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.ModuleFeature
    (
        Id          int           NOT NULL,
        ParentId    int           NULL,
        Title       nvarchar(100) NOT NULL,
        Kind        tinyint       NOT NULL,
        RoutePath   nvarchar(100) NULL,
        Icon        nvarchar(50)  NULL,
        SortOrder   int           NOT NULL,
        IsGrantable bit           NOT NULL CONSTRAINT DF_ModuleFeature_IsGrantable DEFAULT (0),
        IsActive    bit           NOT NULL CONSTRAINT DF_ModuleFeature_IsActive DEFAULT (1),
        CONSTRAINT PK_ModuleFeature PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ModuleFeature_ModuleFeature FOREIGN KEY (ParentId) REFERENCES Institution.ModuleFeature (Id),
        CONSTRAINT CK_ModuleFeature_Kind CHECK (Kind IN (0, 1, 2))
    );
END
GO

IF OBJECT_ID(N'Institution.ModuleRight', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.ModuleRight
    (
        Id            int          IDENTITY (1, 1) NOT NULL,
        InstitutionId int          NULL,
        PortalRole    tinyint      NOT NULL,
        FeatureId     int          NOT NULL,
        AccessRight   tinyint      NOT NULL,
        CreatedBy     int          NULL,
        CreatedAt     datetime2(3) NOT NULL CONSTRAINT DF_ModuleRight_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int          NULL,
        UpdatedAt     datetime2(3) NULL,
        CONSTRAINT PK_ModuleRight PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ModuleRight_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id),
        CONSTRAINT FK_ModuleRight_ModuleFeature FOREIGN KEY (FeatureId) REFERENCES Institution.ModuleFeature (Id),
        CONSTRAINT CK_ModuleRight_PortalRole CHECK (PortalRole IN (1, 2)),
        CONSTRAINT CK_ModuleRight_AccessRight CHECK (AccessRight IN (0, 1, 2))
    );
    CREATE UNIQUE INDEX UX_ModuleRight_InstitutionId_PortalRole_FeatureId ON Institution.ModuleRight (InstitutionId, PortalRole, FeatureId) INCLUDE (AccessRight);
    CREATE INDEX IX_ModuleRight_FeatureId ON Institution.ModuleRight (FeatureId);
END
GO

IF OBJECT_ID(N'Institution.UserModuleAccess', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.UserModuleAccess
    (
        Id                int          IDENTITY (1, 1) NOT NULL,
        InstitutionUserId int          NOT NULL,
        ModuleFeatureId   int          NOT NULL,
        CanView           bit          NOT NULL CONSTRAINT DF_UserModuleAccess_CanView DEFAULT (1),
        CanManage         bit          NOT NULL CONSTRAINT DF_UserModuleAccess_CanManage DEFAULT (0),
        CreatedBy         int          NULL,
        CreatedAt         datetime2(3) NOT NULL CONSTRAINT DF_UserModuleAccess_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int          NULL,
        UpdatedAt         datetime2(3) NULL,
        CONSTRAINT PK_UserModuleAccess PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_UserModuleAccess_InstitutionUser FOREIGN KEY (InstitutionUserId) REFERENCES Institution.InstitutionUser (Id),
        CONSTRAINT FK_UserModuleAccess_ModuleFeature FOREIGN KEY (ModuleFeatureId) REFERENCES Institution.ModuleFeature (Id),
        CONSTRAINT CK_UserModuleAccess_ManageIncludesView CHECK (CanManage = 0 OR CanView = 1)
    );
    CREATE UNIQUE INDEX UX_UserModuleAccess_InstitutionUserId_ModuleFeatureId ON Institution.UserModuleAccess (InstitutionUserId, ModuleFeatureId) INCLUDE (CanView, CanManage);
    CREATE INDEX IX_UserModuleAccess_ModuleFeatureId ON Institution.UserModuleAccess (ModuleFeatureId);
END
GO

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int NOT NULL,
                        IsGrantable bit NOT NULL, IsActive bit NOT NULL);
INSERT INTO @Feature (Id, Title, Kind, RoutePath, Icon, SortOrder, IsGrantable, IsActive) VALUES
    (1,  N'Dashboard',           1, N'/',                    N'LayoutDashboard',   1,  1, 1),
    (9,  N'Institution',         0, NULL,                    NULL,                 2,  0, 1),
    (2,  N'Institution Profile', 1, N'/institution-profile', N'Building2',         3,  1, 1),
    (3,  N'Staff',               1, N'/staff',               N'Users',             4,  1, 1),
    (4,  N'Documents',           1, N'/documents',           N'FileText',          5,  1, 1),
    (5,  N'Job Roles',           1, N'/job-roles',           N'Briefcase', 6,  1, 1),
    (6,  N'Compliance Renewals', 1, N'/compliance-renewals', N'ShieldCheck',       7,  1, 1),
    (10, N'My Account',          0, NULL,                    NULL,                 8,  0, 1),
    (7,  N'My Profile',          1, N'/profile',             N'IdCard',            9,  0, 1),
    (8,  N'Change Password',     1, N'/change-password',     N'Settings',          10, 0, 1);

MERGE Institution.ModuleFeature AS target
USING @Feature AS source ON target.Id = source.Id
WHEN MATCHED AND (target.Title <> source.Title OR target.Kind <> source.Kind OR ISNULL(target.RoutePath, N'') <> ISNULL(source.RoutePath, N'')
                  OR ISNULL(target.Icon, N'') <> ISNULL(source.Icon, N'') OR target.SortOrder <> source.SortOrder OR target.IsGrantable <> source.IsGrantable
                  OR target.IsActive <> source.IsActive) THEN
    UPDATE SET Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsGrantable = source.IsGrantable,
               IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsGrantable, IsActive)
    VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsGrantable, source.IsActive);
GO

DECLARE @Right TABLE (PortalRole tinyint NOT NULL, FeatureId int NOT NULL, AccessRight tinyint NOT NULL, PRIMARY KEY (PortalRole, FeatureId));
INSERT INTO @Right (PortalRole, FeatureId, AccessRight) VALUES
    (1, 1, 1), (1, 9, 1), (1, 2, 1), (1, 3, 1), (1, 4, 1), (1, 5, 1), (1, 6, 1), (1, 10, 1), (1, 7, 1), (1, 8, 1),
    (2, 9, 2), (2, 10, 1), (2, 7, 1), (2, 8, 1);

INSERT INTO Institution.ModuleRight (InstitutionId, PortalRole, FeatureId, AccessRight)
SELECT NULL, r.PortalRole, r.FeatureId, r.AccessRight
FROM @Right AS r
WHERE NOT EXISTS (SELECT 1 FROM Institution.ModuleRight AS m WHERE m.InstitutionId IS NULL AND m.PortalRole = r.PortalRole AND m.FeatureId = r.FeatureId);
GO
