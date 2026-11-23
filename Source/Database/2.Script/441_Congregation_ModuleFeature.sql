-- Religious Congregations, phase RC10 (owner decision 2026-11-23: the same menu and rights model as Diocese and Parish).
-- Congregation.ModuleFeature: the menu of the Congregation portal (sidebar entries and what a right is granted on).
-- Congregation.ModuleRight: the access of a portal role to a feature. AccessRight: 1 = Read/Write, 2 = Read Only, 0 = Deny (no row = Deny).
--   PortalRole: the role of dbo.CongregationUser.Role (1 Provincial, 2 Local Superior). The portal roles are not dbo.Role rows (dbo.Role holds the staff roles and the
--   portal accounts store 1 / 2 since RC6), so the column has a CHECK instead of a foreign key.
--   CongregationId NULL  = the default of the role in every congregation.
--   CongregationId given = the right of the role in that congregation; it wins over the default (no page writes it yet).
--   The Congregation API checks the right before every guarded action (read needs 1 or 2, a change needs 1); the sidebar shows the active features with 1 or 2.
--   The Provincial-only actions and the scope rules (RC15, RC17) stay in the API and the procedures on top of these rights.
-- Kind: 0 = section header, 1 = top item. Seed: the menu the congregation app showed statically in RC6 / RC7, with the same ids, routes and icons; 14 Reports
--   (the portal reports of RC9) is inactive until the app has its page (its right is still checked).
-- Default rights (CongregationId NULL): the RC6 / RC7 role menu. Provincial: Read/Write everywhere except 2 Dioceses and 14 Reports (Read Only). Local Superior: Read/Write on
--   1, 3, 4, 5, 7, 11 and the headers 12 and 13; Read Only on 6 Assignments and 14 Reports; nothing on 2, 8, 9, 10. A default that already exists is left as it is.
-- Indexes: UX_CongregationModuleRight (look-ups of Congregation.usp_ModuleRight_Manage), IX_CongregationModuleRight_FeatureId (foreign key).
-- Depends on: 440_Congregation_Schema.sql, 142_dbo_Congregation.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

IF OBJECT_ID(N'Congregation.ModuleFeature', N'U') IS NULL
BEGIN
    CREATE TABLE Congregation.ModuleFeature
    (
        Id        int           NOT NULL,
        ParentId  int           NULL,
        Title     nvarchar(100) NOT NULL,
        Kind      tinyint       NOT NULL,
        RoutePath nvarchar(100) NULL,
        Icon      nvarchar(50)  NULL,
        SortOrder int           NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_CongregationModuleFeature_IsActive DEFAULT (1),
        CONSTRAINT PK_CongregationModuleFeature PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationModuleFeature_CongregationModuleFeature FOREIGN KEY (ParentId) REFERENCES Congregation.ModuleFeature (Id),
        CONSTRAINT CK_CongregationModuleFeature_Kind CHECK (Kind IN (0, 1, 2))
    );
END
GO

IF OBJECT_ID(N'Congregation.ModuleRight', N'U') IS NULL
BEGIN
    CREATE TABLE Congregation.ModuleRight
    (
        Id             int          IDENTITY (1, 1) NOT NULL,
        CongregationId int          NULL,
        PortalRole     tinyint      NOT NULL,
        FeatureId      int          NOT NULL,
        AccessRight    tinyint      NOT NULL,
        CreatedBy      int          NULL,
        CreatedAt      datetime2(3) NOT NULL CONSTRAINT DF_CongregationModuleRight_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int          NULL,
        UpdatedAt      datetime2(3) NULL,
        CONSTRAINT PK_CongregationModuleRight PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationModuleRight_Congregation FOREIGN KEY (CongregationId) REFERENCES dbo.Congregation (Id),
        CONSTRAINT FK_CongregationModuleRight_CongregationModuleFeature FOREIGN KEY (FeatureId) REFERENCES Congregation.ModuleFeature (Id),
        CONSTRAINT CK_CongregationModuleRight_PortalRole CHECK (PortalRole IN (1, 2)),
        CONSTRAINT CK_CongregationModuleRight_AccessRight CHECK (AccessRight IN (0, 1, 2))
    );
    CREATE UNIQUE INDEX UX_CongregationModuleRight ON Congregation.ModuleRight (CongregationId, PortalRole, FeatureId) INCLUDE (AccessRight);
    CREATE INDEX IX_CongregationModuleRight_FeatureId ON Congregation.ModuleRight (FeatureId);
END
GO

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int NOT NULL, IsActive bit NOT NULL);
INSERT INTO @Feature (Id, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES
    (1,  N'Dashboard',      1, N'/',                N'LayoutDashboard', 1,  1),
    (12, N'Congregation',   0, NULL,                NULL,               2,  1),
    (2,  N'Dioceses',       1, N'/dioceses',        N'Landmark',        3,  1),
    (3,  N'Houses',         1, N'/houses',          N'House',           4,  1),
    (4,  N'Members',        1, N'/members',         N'Users',           5,  1),
    (5,  N'Formation',      1, N'/formation',       N'BookOpen',        6,  1),
    (6,  N'Assignments',    1, N'/assignments',     N'Briefcase',       7,  1),
    (7,  N'Away & Abroad',  1, N'/away-and-abroad', N'Globe',           8,  1),
    (8,  N'Works',          1, N'/works',           N'School',          9,  1),
    (9,  N'Parishes',       1, N'/parishes',        N'Church',          10, 1),
    (14, N'Reports',        1, N'/reports',         N'FileChartColumn', 11, 0),
    (13, N'Administration', 0, NULL,                NULL,               12, 1),
    (10, N'Users',          1, N'/users',           N'UserCheck',       13, 1),
    (11, N'My Profile',     1, N'/profile',         N'IdCard',          14, 1);

MERGE Congregation.ModuleFeature AS target
USING @Feature AS source ON target.Id = source.Id
WHEN MATCHED AND (target.Title <> source.Title OR target.Kind <> source.Kind OR ISNULL(target.RoutePath, N'') <> ISNULL(source.RoutePath, N'')
                  OR ISNULL(target.Icon, N'') <> ISNULL(source.Icon, N'') OR target.SortOrder <> source.SortOrder OR target.IsActive <> source.IsActive) THEN
    UPDATE SET Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);
GO

DECLARE @Right TABLE (PortalRole tinyint NOT NULL, FeatureId int NOT NULL, AccessRight tinyint NOT NULL, PRIMARY KEY (PortalRole, FeatureId));
INSERT INTO @Right (PortalRole, FeatureId, AccessRight) VALUES
    (1, 1, 1), (1, 12, 1), (1, 2, 2), (1, 3, 1), (1, 4, 1), (1, 5, 1), (1, 6, 1), (1, 7, 1), (1, 8, 1), (1, 9, 1), (1, 14, 2), (1, 13, 1), (1, 10, 1), (1, 11, 1),
    (2, 1, 1), (2, 12, 1), (2, 3, 1), (2, 4, 1), (2, 5, 1), (2, 6, 2), (2, 7, 1), (2, 14, 2), (2, 13, 1), (2, 11, 1);

INSERT INTO Congregation.ModuleRight (CongregationId, PortalRole, FeatureId, AccessRight)
SELECT NULL, r.PortalRole, r.FeatureId, r.AccessRight
FROM @Right AS r
WHERE NOT EXISTS (SELECT 1 FROM Congregation.ModuleRight AS m WHERE m.CongregationId IS NULL AND m.PortalRole = r.PortalRole AND m.FeatureId = r.FeatureId);
GO
