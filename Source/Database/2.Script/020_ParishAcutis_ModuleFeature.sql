-- The Acutis portal menu and its rights (Doc/Migration/ParishAcutis, decision D-A3; phase 0).
-- ParishAcutis.ModuleFeature: the menu of the Acutis portal, seeded (the legacy acutis.ModuleFeatures had 8 rows: Dashboard, the header
-- Administration, Diocese, Parish, User Details, the header Settings, User Rights, Data Acquisition; Liturgy Calendar was routed but missing
-- from the menu and is added). Kind: 0 section header, 1 top item (a link, or a group without a route), 2 child of a group.
-- ParishAcutis.ModuleRight: the access of a role to a feature. The Acutis portal has no diocese scope, so the key is (RoleId, FeatureId).
-- AccessRight: 1 Read/Write, 2 Read Only, 0 Deny (a missing row is Deny). The legacy column was a bit, so Read Only could not be stored.
-- Seeded rights: Read/Write on every feature for role 36 (Acutis Admin). Every other role has no right until the User Rights screen grants one.
-- Depends on: 019_dbo_Role_Acutis.sql. Safe to run more than once. Run against the CatholicConnect database.

IF OBJECT_ID(N'ParishAcutis.ModuleFeature', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.ModuleFeature
    (
        Id        int           NOT NULL,
        ParentId  int           NULL,
        Title     nvarchar(100) NOT NULL,
        Kind      tinyint       NOT NULL,
        RoutePath nvarchar(100) NULL,
        Icon      nvarchar(50)  NULL,
        SortOrder int           NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_AcutisModuleFeature_IsActive DEFAULT (1),
        CONSTRAINT PK_AcutisModuleFeature PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AcutisModuleFeature_AcutisModuleFeature FOREIGN KEY (ParentId) REFERENCES ParishAcutis.ModuleFeature (Id),
        CONSTRAINT CK_AcutisModuleFeature_Kind CHECK (Kind IN (0, 1, 2))
    );
    CREATE INDEX IX_AcutisModuleFeature_ParentId ON ParishAcutis.ModuleFeature (ParentId);
END
GO

IF OBJECT_ID(N'ParishAcutis.ModuleRight', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.ModuleRight
    (
        Id          int          IDENTITY (1, 1) NOT NULL,
        RoleId      int          NOT NULL,
        FeatureId   int          NOT NULL,
        AccessRight tinyint      NOT NULL,
        CreatedBy   int          NULL,
        CreatedAt   datetime2(3) NOT NULL CONSTRAINT DF_AcutisModuleRight_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int          NULL,
        UpdatedAt   datetime2(3) NULL,
        CONSTRAINT PK_AcutisModuleRight PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AcutisModuleRight_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id),
        CONSTRAINT FK_AcutisModuleRight_AcutisModuleFeature FOREIGN KEY (FeatureId) REFERENCES ParishAcutis.ModuleFeature (Id),
        CONSTRAINT CK_AcutisModuleRight_AccessRight CHECK (AccessRight IN (0, 1, 2))
    );
    CREATE UNIQUE INDEX UX_AcutisModuleRight_RoleId_FeatureId ON ParishAcutis.ModuleRight (RoleId, FeatureId) INCLUDE (AccessRight);
    CREATE INDEX IX_AcutisModuleRight_FeatureId ON ParishAcutis.ModuleRight (FeatureId);
END
GO

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int NOT NULL);
INSERT INTO @Feature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES
    (1, NULL, N'Dashboard',        1, N'/',                N'LayoutDashboard', 1),
    (2, NULL, N'Administration',   0, NULL,                NULL,               2),
    (3, NULL, N'Diocese',          1, N'/diocese-details', N'Landmark',        3),
    (4, NULL, N'Parish',           1, N'/parish-details',  N'Church',          4),
    (5, NULL, N'User Details',     1, N'/user-details',    N'Users',           5),
    (6, NULL, N'Settings',         0, NULL,                NULL,               6),
    (7, NULL, N'User Rights',      1, N'/user-rights',     N'ShieldCheck',     7),
    (8, NULL, N'Data Acquisition', 1, N'/data-acquisition', N'Database',       8),
    (9, NULL, N'Liturgy Calendar', 1, N'/liturgy-calendar', N'CalendarDays',   9);

MERGE ParishAcutis.ModuleFeature AS target
USING @Feature AS source
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, 0) <> ISNULL(source.ParentId, 0) OR target.Title <> source.Title OR target.Kind <> source.Kind
                  OR ISNULL(target.RoutePath, N'') <> ISNULL(source.RoutePath, N'') OR ISNULL(target.Icon, N'') <> ISNULL(source.Icon, N'')
                  OR target.SortOrder <> source.SortOrder) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder);
GO

-- Read/Write on every page feature for the Acutis Admin role (36); a right that already exists is left as it is.
INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
SELECT 36, f.Id, 1
FROM ParishAcutis.ModuleFeature AS f
WHERE f.RoutePath IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE mr.RoleId = 36 AND mr.FeatureId = f.Id);
GO
