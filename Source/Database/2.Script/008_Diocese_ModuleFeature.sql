-- Diocese.ModuleFeature: the menu of the Diocese portal (sidebar entries and what a right is granted on).
-- Diocese.ModuleRight: the access of a role to a feature in one diocese. AccessRight: 1 = Read/Write, 2 = Read Only, 0 = Deny
-- (no row = Deny). The Diocese API checks it on every action (read needs 1 or 2, a change needs 1), the sidebar shows features with 1 or 2.
-- Kind: 0 = section header, 1 = top item (a link, or a group when RoutePath is NULL), 2 = child of ParentId.
-- Seed: the legacy catalogue (legacy Diocese.ModuleFeatures) with the legacy feature ids, the routes of the new app and lucide icon
-- names; plus 43 Seminarians and 44 Pastor Transfer report, which the legacy app reached only by URL (no right could be granted).
-- Depends on: 004_dbo_Role.sql. Safe to run more than once. Run against the CatholicConnect database.
-- Indexes: UX_ModuleRight_DioceseId_RoleId_FeatureId (menu and access look-ups of Diocese.usp_Authentication_GetUser and
-- Diocese.usp_ModuleRight_GetAccess), IX_ModuleRight_RoleId / _FeatureId (foreign keys).

IF OBJECT_ID(N'Diocese.ModuleFeature', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.ModuleFeature
    (
        Id        int           NOT NULL,
        ParentId  int           NULL,
        Title     nvarchar(100) NOT NULL,
        Kind      tinyint       NOT NULL,
        RoutePath nvarchar(100) NULL,
        Icon      nvarchar(50)  NULL,
        SortOrder int           NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_ModuleFeature_IsActive DEFAULT (1),
        CONSTRAINT PK_ModuleFeature PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ModuleFeature_ModuleFeature FOREIGN KEY (ParentId) REFERENCES Diocese.ModuleFeature (Id),
        CONSTRAINT CK_ModuleFeature_Kind CHECK (Kind IN (0, 1, 2))
    );
    CREATE INDEX IX_ModuleFeature_ParentId ON Diocese.ModuleFeature (ParentId);
END
GO

IF OBJECT_ID(N'Diocese.ModuleRight', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.ModuleRight
    (
        Id          int          IDENTITY (1, 1) NOT NULL,
        DioceseId   int          NOT NULL,
        RoleId      int          NOT NULL,
        FeatureId   int          NOT NULL,
        AccessRight tinyint      NOT NULL,
        CreatedBy   int          NULL,
        CreatedAt   datetime2(3) NOT NULL CONSTRAINT DF_ModuleRight_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int          NULL,
        UpdatedAt   datetime2(3) NULL,
        CONSTRAINT PK_ModuleRight PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ModuleRight_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_ModuleRight_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id),
        CONSTRAINT FK_ModuleRight_ModuleFeature FOREIGN KEY (FeatureId) REFERENCES Diocese.ModuleFeature (Id),
        CONSTRAINT CK_ModuleRight_AccessRight CHECK (AccessRight IN (0, 1, 2))
    );
    CREATE UNIQUE INDEX UX_ModuleRight_DioceseId_RoleId_FeatureId ON Diocese.ModuleRight (DioceseId, RoleId, FeatureId) INCLUDE (AccessRight);
    CREATE INDEX IX_ModuleRight_RoleId ON Diocese.ModuleRight (RoleId);
    CREATE INDEX IX_ModuleRight_FeatureId ON Diocese.ModuleRight (FeatureId);
END
GO

-- The rows are staged first and merged in two passes (top-level rows, then children), so the self foreign key is always satisfied.
DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int NOT NULL);
INSERT INTO @Feature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES
    (1,  NULL, N'Dashboard',               1, N'/',                       N'LayoutDashboard', 1),
    (2,  NULL, N'Administration',          0, NULL,                       NULL,               2),
    (3,  NULL, N'User Rights',             1, N'/user-rights',            N'ShieldCheck',     3),
    (40, NULL, N'Diocese Calendar',        1, N'/diocese-calendar',       N'CalendarDays',    4),
    (4,  NULL, N'Communication',           1, NULL,                       N'Megaphone',       5),
    (5,  4,    N'Announcements',           2, N'/announcements',          NULL,               6),
    (6,  4,    N'Bishop''s Message',       2, N'/bishop-message',         NULL,               7),
    (7,  NULL, N'Church Profile',          0, NULL,                       NULL,               8),
    (8,  NULL, N'Diocese',                 1, N'/diocese',                N'Landmark',        9),
    (9,  NULL, N'Vicariate',               1, N'/vicariates',             N'Map',             10),
    (10, NULL, N'Parish',                  1, N'/parishes',               N'Church',          11),
    (11, NULL, N'Mission Parish',          1, N'/mission-parishes',       N'House',           12),
    (12, NULL, N'Institutes',              1, N'/institutes',             N'School',          13),
    (13, NULL, N'Members',                 1, NULL,                       N'Users',           14),
    (14, 13,   N'Pastors Details',         2, N'/priests',                NULL,               15),
    (15, 13,   N'Religious Men',           2, N'/religious-men',          NULL,               16),
    (16, 13,   N'Religious Women',         2, N'/religious-women',        NULL,               17),
    (43, 13,   N'Seminarians',             2, N'/seminarians',            NULL,               18),
    (17, 13,   N'Staff Details',           2, N'/staff',                  NULL,               19),
    (33, 13,   N'Transfer',                2, N'/pastor-transfer',        NULL,               20),
    (18, NULL, N'Ministries',              0, NULL,                       NULL,               21),
    (19, NULL, N'Council',                 1, N'/councils',               N'Gavel',           22),
    (20, NULL, N'Commissions',             1, N'/commissions',            N'Briefcase',       23),
    (21, NULL, N'Associations',            1, N'/associations',           N'HeartHandshake',  24),
    (22, NULL, N'Communities',             1, N'/communities',            N'UsersRound',      25),
    (39, NULL, N'Groups',                  1, N'/ministry-groups',        N'Group',           26),
    (41, NULL, N'Programs',                1, N'/programs',               N'ClipboardList',   27),
    (23, NULL, N'Reports',                 0, NULL,                       NULL,               28),
    (24, NULL, N'Sacramental Reports',     1, NULL,                       N'BookOpen',        29),
    (25, 24,   N'Baptism',                 2, N'/reports/baptism',        NULL,               30),
    (26, 24,   N'Holy Eucharist',          2, N'/reports/eucharist',      NULL,               31),
    (27, 24,   N'Confirmation',            2, N'/reports/confirmation',   NULL,               32),
    (28, 24,   N'Matrimony',               2, N'/reports/matrimony',      NULL,               33),
    (29, 24,   N'Anointing Of The Sick',   2, N'/reports/anointing',      NULL,               34),
    (30, 24,   N'Bereavement And Funeral', 2, N'/reports/funerals',       NULL,               35),
    (31, NULL, N'General Reports',         1, NULL,                       N'FileText',        36),
    (42, 31,   N'Custom Report',           2, N'/reports/custom',         NULL,               37),
    (32, 31,   N'Parish Details',          2, N'/reports/directory',      NULL,               38),
    (37, 31,   N'Institute Report',        2, N'/reports/institutes',     NULL,               39),
    (44, 31,   N'Pastor Transfer',         2, N'/reports/pastor-transfer', NULL,              40),
    (34, NULL, N'Settings',                0, NULL,                       NULL,               41),
    (35, NULL, N'General Settings',        1, N'/settings',               N'Settings',        42),
    (36, NULL, N'Data Acquisition',        1, N'/data-acquisition',       N'Database',        43);

MERGE Diocese.ModuleFeature AS target
USING (SELECT Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder FROM @Feature WHERE ParentId IS NULL) AS source
ON target.Id = source.Id
WHEN MATCHED THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder);

MERGE Diocese.ModuleFeature AS target
USING (SELECT Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder FROM @Feature WHERE ParentId IS NOT NULL) AS source
ON target.Id = source.Id
WHEN MATCHED THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder);
GO
