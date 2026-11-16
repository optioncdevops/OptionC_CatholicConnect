-- Event.ModuleFeature: the menu of the Event portal (sidebar entries and what a right is granted on).
-- Event.ModuleRight: the access of a role to a feature. AccessRight: 1 = Read/Write, 2 = Read Only, 0 = Deny (no row = Deny).
--   ParishId NULL  = the default of the role in every parish.
--   ParishId given = the right of the role in that parish; it wins over the default.
--   So a new parish needs no rows. The Event API checks the right on every action (read needs 1 or 2, a change needs 1); the sidebar
--   shows features with 1 or 2.
-- Kind: 0 = section header (no route, always shown), 1 = page (a link). ParentId is kept for the shape shared with the other portals and is
--   NULL for every row: the Event menu is a list of section headers followed by their pages (SortOrder decides the order).
-- Seed: the menu of the legacy EMS layout (_LayoutEMSMenu.cshtml, E-B.152) as 6 section headers (ids 31 to 36) and 27 pages (ids 1 to 27,
--   the EventFeature values of the API), with the routes of the new app and lucide icon names. A page is a "Coming Soon" page of the app
--   until its phase is built (.claude/phases/Event/PHASES.md): 1 Home and 2 Events Calendar (phase 10), 3 Events, 4 Event Settings and
--   26 Organization Profile (phase 2), 5 Registration Form, 6 Tickets and 7 Discounts (phase 4), 8 Speakers, 9 Sponsors and
--   10 Photo Gallery (phase 3), 11 Checklist, 12 Budgets and 15 Contact Directory (phase 7), 13 Donations and 14 In-Kind Gifts (phase 8),
--   16 to 25 the ten lookups (phase 1), 27 Event Evaluations (phase 9).
-- Default rights (ParishId NULL): Read/Write on every page for 1 Admin, 6 Pastor, 7 Staff, 11 Associate Pastor and 12 Assistant Pastor;
--   nothing for 8 Religious Men, 9 Religious Women and 10 Member until a parish grants it. A default that already exists is left as it is.
-- Depends on: 001_dbo_Schemas.sql, 004_dbo_Role.sql, 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_ModuleRight_ParishId_RoleId_FeatureId (menu and access look-ups of Event.usp_Authentication_GetUser and
-- Event.usp_ModuleRight_GetAccess; one row per parish, role and feature, and one default row per role and feature),
-- IX_EventModuleRight_RoleId / _FeatureId (foreign keys).

IF OBJECT_ID(N'Event.ModuleFeature', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ModuleFeature
    (
        Id        int           NOT NULL,
        ParentId  int           NULL,
        Title     nvarchar(100) NOT NULL,
        Kind      tinyint       NOT NULL,
        RoutePath nvarchar(100) NULL,
        Icon      nvarchar(50)  NULL,
        SortOrder int           NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_EventModuleFeature_IsActive DEFAULT (1),
        CONSTRAINT PK_EventModuleFeature PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EventModuleFeature_EventModuleFeature FOREIGN KEY (ParentId) REFERENCES Event.ModuleFeature (Id),
        CONSTRAINT CK_EventModuleFeature_Kind CHECK (Kind IN (0, 1))
    );
    CREATE INDEX IX_EventModuleFeature_ParentId ON Event.ModuleFeature (ParentId);
END
GO

IF OBJECT_ID(N'Event.ModuleRight', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ModuleRight
    (
        Id          int          IDENTITY (1, 1) NOT NULL,
        ParishId    int          NULL,
        RoleId      int          NOT NULL,
        FeatureId   int          NOT NULL,
        AccessRight tinyint      NOT NULL,
        CreatedBy   int          NULL,
        CreatedAt   datetime2(3) NOT NULL CONSTRAINT DF_EventModuleRight_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int          NULL,
        UpdatedAt   datetime2(3) NULL,
        CONSTRAINT PK_EventModuleRight PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EventModuleRight_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_EventModuleRight_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id),
        CONSTRAINT FK_EventModuleRight_EventModuleFeature FOREIGN KEY (FeatureId) REFERENCES Event.ModuleFeature (Id),
        CONSTRAINT CK_EventModuleRight_AccessRight CHECK (AccessRight IN (0, 1, 2))
    );
    CREATE UNIQUE INDEX UX_ModuleRight_ParishId_RoleId_FeatureId ON Event.ModuleRight (ParishId, RoleId, FeatureId) INCLUDE (AccessRight);
    CREATE INDEX IX_EventModuleRight_RoleId ON Event.ModuleRight (RoleId);
    CREATE INDEX IX_EventModuleRight_FeatureId ON Event.ModuleRight (FeatureId);
END
GO

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int NOT NULL, IsActive bit NOT NULL);
INSERT INTO @Feature (Id, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES
    (31, N'Dashboard',          0, NULL,                     NULL,               1,  1),
    (1,  N'Home',               1, N'/',                     N'LayoutDashboard', 2,  1),
    (2,  N'Events Calendar',    1, N'/events-calendar',      N'CalendarDays',    3,  1),
    (32, N'Events',             0, NULL,                     NULL,               4,  1),
    (3,  N'Events',             1, N'/events',               N'CalendarCheck',   5,  1),
    (4,  N'Event Settings',     1, N'/event-settings',       N'Settings',        6,  1),
    (5,  N'Registration Form',  1, N'/registration-form',    N'ClipboardList',   7,  1),
    (6,  N'Tickets',            1, N'/tickets',              N'Ticket',          8,  1),
    (7,  N'Discounts',          1, N'/discounts',            N'Percent',         9,  1),
    (8,  N'Speakers',           1, N'/speakers',             N'Mic',             10, 1),
    (9,  N'Sponsors',           1, N'/sponsors',             N'Handshake',       11, 1),
    (10, N'Photo Gallery',      1, N'/photo-gallery',        N'Image',           12, 1),
    (33, N'Event Operations',   0, NULL,                     NULL,               13, 1),
    (11, N'Checklist',          1, N'/checklist',            N'ListChecks',      14, 1),
    (12, N'Budgets',            1, N'/budgets',              N'Wallet',          15, 1),
    (13, N'Donations',          1, N'/donations',            N'HeartHandshake',  16, 1),
    (14, N'In-Kind Gifts',      1, N'/in-kind-gifts',        N'Gift',            17, 1),
    (15, N'Contact Directory',  1, N'/contact-directory',    N'BookUser',        18, 1),
    (34, N'Data Acquisition',   0, NULL,                     NULL,               19, 1),
    (16, N'Locations',          1, N'/locations',            N'MapPin',          20, 1),
    (17, N'Categories',         1, N'/categories',           N'Tags',            21, 1),
    (18, N'Event Types',        1, N'/event-types',          N'Tag',             22, 1),
    (19, N'Task Categories',    1, N'/task-categories',      N'ListTodo',        23, 1),
    (20, N'Statuses',           1, N'/statuses',             N'Activity',        24, 1),
    (21, N'Offer Types',        1, N'/offer-types',          N'BadgePercent',    25, 1),
    (22, N'Payment Types',      1, N'/payment-types',        N'CreditCard',      26, 1),
    (23, N'Ticket Types',       1, N'/ticket-types',         N'TicketCheck',     27, 1),
    (24, N'Countries',          1, N'/countries',            N'Globe',           28, 1),
    (25, N'States',             1, N'/states',               N'Map',             29, 1),
    (35, N'Settings',           0, NULL,                     NULL,               30, 1),
    (26, N'Organization Profile', 1, N'/organization-profile', N'Building2',     31, 1),
    (36, N'Reports',            0, NULL,                     NULL,               32, 1),
    (27, N'Event Evaluations',  1, N'/event-evaluations',    N'ClipboardCheck',  33, 1);

MERGE Event.ModuleFeature AS target
USING (SELECT Id, Title, Kind, RoutePath, Icon, SortOrder, IsActive FROM @Feature) AS source
ON target.Id = source.Id
WHEN MATCHED THEN
    UPDATE SET Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);
GO

-- Default rights (ParishId NULL) of the staff roles on every feature that has a page. A default that already exists is not changed.
INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, r.Id, f.Id, 1
FROM dbo.Role AS r
CROSS JOIN Event.ModuleFeature AS f
WHERE r.Id IN (1, 6, 7, 11, 12)
  AND f.RoutePath IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM Event.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = r.Id AND mr.FeatureId = f.Id);
GO
