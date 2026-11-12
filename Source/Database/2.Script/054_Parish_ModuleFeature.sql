-- Parish.ModuleFeature: the menu of the Parish portal (sidebar entries and what a right is granted on).
-- Parish.ModuleRight: the access of a role to a feature. AccessRight: 1 = Read/Write, 2 = Read Only, 0 = Deny (no row = Deny).
--   ParishId NULL  = the default of the role in every parish.
--   ParishId given = the right of the role in that parish; it wins over the default (written by the User Rights page).
--   So a new parish needs no rows: the legacy system copied the whole template into Parish.ModuleRights for every parish it created.
--   The Parish API checks the right on every action (read needs 1 or 2, a change needs 1); the sidebar shows features with 1 or 2.
-- Kind: 0 = section header, 1 = top item (a link, or a group when RoutePath is NULL), 2 = child of ParentId.
-- Seed: the legacy catalogue (legacy Parish.ModuleFeatures) with the legacy feature ids, the routes of the new app and lucide icon names.
--   IsActive = 0 (kept for their ids, not shown): menu entries that had no page in the legacy app (35 Ordained Priests, 41 Commissions,
--   50 Revenue, 51 Expenses, 52 Budgets, 53 Transferring Money, 55 Accounting Reports), the hand-overs to other systems (22 Giving,
--   23 Event, 24 Volunteer, 99 E-Forms: deferred integrations), the Accounting block the legacy menu procedures hid as not yet developed
--   (45 to 49, 54, 85) and 107 (its one child, 108 Budget, is a top item here).
--   Changed from the legacy tree: 59 Planning And Setup is a group holding 92 Worship Services, 93 Templates and 89 Settings (the legacy
--   59 and 92 opened the same page); 84 Custom Report is a group of the Reports section.
-- Default rights (ParishId NULL; decision P5 of Doc/Migration/ParishPortal/README.md): Read/Write on every page for 1 Admin, 6 Pastor and
--   7 Staff; the same for 11 Associate Pastor and 12 Assistant Pastor with Read Only on 106 Programs, 108 Budget and 110 Forums (the
--   legacy template); nothing for 8 Religious Men, 9 Religious Women and 10 Member until a parish grants it. A default that already
--   exists is left as it is.
-- Depends on: 001_dbo_Schemas.sql, 004_dbo_Role.sql, 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_ModuleRight_ParishId_RoleId_FeatureId (menu and access look-ups of Parish.usp_Authentication_GetUser and
-- Parish.usp_ModuleRight_GetAccess; one row per parish, role and feature, and one default row per role and feature),
-- IX_ModuleRight_RoleId / _FeatureId (foreign keys).

IF OBJECT_ID(N'Parish.ModuleFeature', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ModuleFeature
    (
        Id        int           NOT NULL,
        ParentId  int           NULL,
        Title     nvarchar(100) NOT NULL,
        Kind      tinyint       NOT NULL,
        RoutePath nvarchar(100) NULL,
        Icon      nvarchar(50)  NULL,
        SortOrder int           NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_ParishModuleFeature_IsActive DEFAULT (1),
        CONSTRAINT PK_ParishModuleFeature PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ParishModuleFeature_ParishModuleFeature FOREIGN KEY (ParentId) REFERENCES Parish.ModuleFeature (Id),
        CONSTRAINT CK_ParishModuleFeature_Kind CHECK (Kind IN (0, 1, 2))
    );
    CREATE INDEX IX_ParishModuleFeature_ParentId ON Parish.ModuleFeature (ParentId);
END
GO

IF OBJECT_ID(N'Parish.ModuleRight', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ModuleRight
    (
        Id          int          IDENTITY (1, 1) NOT NULL,
        ParishId    int          NULL,
        RoleId      int          NOT NULL,
        FeatureId   int          NOT NULL,
        AccessRight tinyint      NOT NULL,
        CreatedBy   int          NULL,
        CreatedAt   datetime2(3) NOT NULL CONSTRAINT DF_ParishModuleRight_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int          NULL,
        UpdatedAt   datetime2(3) NULL,
        CONSTRAINT PK_ParishModuleRight PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ParishModuleRight_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_ParishModuleRight_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id),
        CONSTRAINT FK_ParishModuleRight_ParishModuleFeature FOREIGN KEY (FeatureId) REFERENCES Parish.ModuleFeature (Id),
        CONSTRAINT CK_ParishModuleRight_AccessRight CHECK (AccessRight IN (0, 1, 2))
    );
    CREATE UNIQUE INDEX UX_ModuleRight_ParishId_RoleId_FeatureId ON Parish.ModuleRight (ParishId, RoleId, FeatureId) INCLUDE (AccessRight);
    CREATE INDEX IX_ParishModuleRight_RoleId ON Parish.ModuleRight (RoleId);
    CREATE INDEX IX_ParishModuleRight_FeatureId ON Parish.ModuleRight (FeatureId);
END
GO

-- The rows are staged first and merged in two passes (top-level rows, then children), so the self foreign key is always satisfied.
DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int NOT NULL, IsActive bit NOT NULL);
INSERT INTO @Feature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES
    (1,   NULL, N'Dashboard',                 1, N'/',                       N'LayoutDashboard', 1,   1),
    (2,   NULL, N'Administration',            0, NULL,                       NULL,               2,   1),
    (3,   NULL, N'New Registrations',         1, N'/registrations',          N'UserPlus',        3,   1),
    (4,   NULL, N'People',                    1, NULL,                       N'Users',           4,   1),
    (5,   4,    N'Families',                  2, N'/families',               NULL,               5,   1),
    (6,   4,    N'Members',                   2, N'/members',                NULL,               6,   1),
    (36,  4,    N'Religious Men',             2, N'/religious-men',          NULL,               7,   1),
    (37,  4,    N'Religious Women',           2, N'/religious-women',        NULL,               8,   1),
    (7,   4,    N'Staff',                     2, N'/staff',                  NULL,               9,   1),
    (86,  4,    N'Archive Users',             2, N'/archived-members',       NULL,               10,  1),
    (8,   NULL, N'Sacramental Register',      1, NULL,                       N'BookOpen',        11,  1),
    (9,   8,    N'Baptism',                   2, N'/baptism',                NULL,               12,  1),
    (10,  8,    N'Holy Eucharist',            2, N'/eucharist',              NULL,               13,  1),
    (11,  8,    N'Confirmation',              2, N'/confirmation',           NULL,               14,  1),
    (12,  8,    N'Matrimony',                 2, N'/matrimony',              NULL,               15,  1),
    (14,  8,    N'Anointing Of The Sick',     2, N'/anointing-sick',         NULL,               16,  1),
    (15,  8,    N'Bereavement And Funerals',  2, N'/funerals',               NULL,               17,  1),
    (16,  NULL, N'User Rights',               1, N'/user-rights',            N'ShieldCheck',     18,  1),
    (17,  NULL, N'Communication',             1, NULL,                       N'Megaphone',       19,  1),
    (18,  17,   N'Connect Cards',             2, N'/connect-cards',          NULL,               20,  1),
    (19,  17,   N'Alerts',                    2, N'/alerts',                 NULL,               21,  1),
    (20,  17,   N'Newsletters',               2, N'/newsletters',            NULL,               22,  1),
    (21,  17,   N'Announcements',             2, N'/announcements',          NULL,               23,  1),
    (91,  17,   N'Pastor Message',            2, N'/pastor-message',         NULL,               24,  1),
    (109, 17,   N'Blogs',                     2, N'/blogs',                  NULL,               25,  1),
    (110, 17,   N'Forums',                    2, N'/forums',                 NULL,               26,  1),
    (99,  17,   N'E-Forms',                   2, N'/e-forms',                NULL,               27,  0),
    (22,  NULL, N'Community Impact (Giving)', 1, N'/giving',                 N'HandCoins',       28,  0),
    (23,  NULL, N'Event',                     1, N'/events',                 N'CalendarDays',    29,  0),
    (24,  NULL, N'Volunteer',                 1, N'/volunteers',             N'HeartHandshake',  30,  0),
    (107, NULL, N'Accounts & Payroll',        1, NULL,                       N'Receipt',         31,  0),
    (108, NULL, N'Budget',                    1, N'/budget',                 N'PiggyBank',       32,  1),
    (25,  NULL, N'Facility Management',       1, NULL,                       N'Building2',       33,  1),
    (26,  25,   N'Buildings And Rooms',       2, N'/buildings-rooms',        NULL,               34,  1),
    (27,  25,   N'Assets',                    2, N'/assets',                 NULL,               35,  1),
    (28,  25,   N'Request Form',              2, N'/facility-requests',      NULL,               36,  1),
    (29,  25,   N'Maintenance',               2, N'/maintenance',            NULL,               37,  1),
    (30,  NULL, N'Parish Profile',            0, NULL,                       NULL,               38,  1),
    (31,  NULL, N'Diocese',                   1, N'/diocese',                N'Landmark',        39,  1),
    (32,  NULL, N'Vicariate',                 1, N'/vicariate',              N'Map',             40,  1),
    (33,  NULL, N'Parish',                    1, N'/parish',                 N'Church',          41,  1),
    (34,  NULL, N'Mission Parishes',          1, N'/mission-parishes',       N'House',           42,  1),
    (101, NULL, N'Our Pastors',               1, N'/our-pastors',            N'UserRound',       43,  1),
    (35,  NULL, N'Ordained Priests',          1, N'/priests',                N'Cross',           44,  0),
    (105, NULL, N'Seminarian',                1, N'/seminarians',            N'GraduationCap',   45,  1),
    (38,  NULL, N'Institute',                 1, N'/institutes',             N'School',          46,  1),
    (100, NULL, N'Institutions',              1, N'/institutions',           N'University',      47,  1),
    (39,  NULL, N'Ministries',                0, NULL,                       NULL,               48,  1),
    (40,  NULL, N'Council',                   1, N'/councils',               N'Gavel',           49,  1),
    (41,  NULL, N'Commissions',               1, N'/commissions',            N'Briefcase',       50,  0),
    (42,  NULL, N'Associations',              1, N'/associations',           N'Handshake',       51,  1),
    (43,  NULL, N'Communities',               1, N'/communities',            N'UsersRound',      52,  1),
    (102, NULL, N'Groups',                    1, N'/ministry-groups',        N'Group',           53,  1),
    (44,  NULL, N'Base Community',            1, N'/base-communities',       N'Network',         54,  1),
    (106, NULL, N'Programs',                  1, N'/programs',               N'ClipboardList',   55,  1),
    (98,  NULL, N'Activities',                1, N'/activities',             N'Activity',        56,  1),
    (45,  NULL, N'Accounting',                0, NULL,                       NULL,               57,  0),
    (46,  NULL, N'Accounts',                  1, N'/accounts',               N'Wallet',          58,  0),
    (47,  NULL, N'Categories',                1, N'/categories',             N'Tags',            59,  0),
    (48,  NULL, N'Funds',                     1, N'/funds',                  N'Coins',           60,  0),
    (49,  NULL, N'Register Transaction',      1, N'/transactions',           N'ReceiptText',     61,  0),
    (85,  NULL, N'Transaction Summary',       1, N'/transaction-summary',    N'ChartColumn',     62,  0),
    (50,  NULL, N'Revenue',                   1, N'/revenue',                N'TrendingUp',      63,  0),
    (51,  NULL, N'Expenses',                  1, N'/expenses',               N'TrendingDown',    64,  0),
    (52,  NULL, N'Budgets',                   1, N'/budgets',                N'PiggyBank',       65,  0),
    (53,  NULL, N'Transferring Money',        1, N'/money-transfers',        N'ArrowLeftRight',  66,  0),
    (54,  NULL, N'Saved Payees',              1, N'/saved-payees',           N'Contact',         67,  0),
    (55,  NULL, N'Accounting Reports',        1, N'/accounting-reports',     N'FileChartColumn', 68,  0),
    (56,  NULL, N'Worship & Scheduling',      0, NULL,                       NULL,               69,  1),
    (57,  NULL, N'Mass Schedule',             1, N'/mass-schedule',          N'CalendarClock',   70,  1),
    (58,  NULL, N'Liturgy Calendar',          1, N'/liturgy-calendar',       N'Calendar',        71,  1),
    (59,  NULL, N'Planning And Setup',        1, NULL,                       N'FolderCog',       72,  1),
    (92,  59,   N'Worship Services',          2, N'/worship-services',       NULL,               73,  1),
    (93,  59,   N'Templates',                 2, N'/worship-templates',      NULL,               74,  1),
    (89,  59,   N'Settings',                  2, N'/worship-settings',       NULL,               75,  1),
    (60,  NULL, N'Teams And Roles',           1, N'/teams-roles',            N'UsersRound',      76,  1),
    (61,  NULL, N'Song Library',              1, N'/song-library',           N'Music',           77,  1),
    (62,  NULL, N'Mass Requests',             1, N'/mass-requests',          N'HandHeart',       78,  1),
    (63,  NULL, N'Daily Reading',             1, N'/daily-readings',         N'BookOpenText',    79,  1),
    (64,  NULL, N'General',                   0, NULL,                       NULL,               80,  1),
    (65,  NULL, N'General Settings',          1, N'/general-settings',       N'Settings',        81,  1),
    (66,  NULL, N'Data Acquisition',          1, N'/data-acquisition',       N'Database',        82,  1),
    (67,  NULL, N'Church Health',             1, NULL,                       N'HeartPulse',      83,  1),
    (87,  67,   N'Survey',                    2, N'/surveys',                NULL,               84,  1),
    (88,  67,   N'Audit Report',              2, N'/audit-report',           NULL,               85,  1),
    (90,  67,   N'Survey Form',               2, N'/survey-form',            NULL,               86,  1),
    (68,  NULL, N'Reports',                   0, NULL,                       NULL,               87,  1),
    (69,  NULL, N'General Reports',           1, NULL,                       N'FileText',        88,  1),
    (70,  69,   N'Custom Reports',            2, N'/custom-reports',         NULL,               89,  1),
    (71,  69,   N'Mailing Labels',            2, N'/mailing-labels',         NULL,               90,  1),
    (72,  69,   N'Birthday Reports',          2, N'/birthday-report',        NULL,               91,  1),
    (73,  69,   N'Family Statistics',         2, N'/family-statistics',      NULL,               92,  1),
    (74,  69,   N'Member Statistics',         2, N'/member-statistics',      NULL,               93,  1),
    (75,  69,   N'Mass Requests',             2, N'/mass-request-report',    NULL,               94,  1),
    (76,  69,   N'Member Directories',        2, N'/member-directory',       NULL,               95,  1),
    (77,  69,   N'Member Notes',              2, N'/member-notes-report',    NULL,               96,  1),
    (95,  69,   N'Tags',                      2, N'/tags',                   NULL,               97,  1),
    (78,  NULL, N'Sacramental Reports',       1, NULL,                       N'BookMarked',      98,  1),
    (79,  78,   N'Baptism',                   2, N'/baptism-report',         NULL,               99,  1),
    (80,  78,   N'Holy Eucharist',            2, N'/eucharist-report',       NULL,               100, 1),
    (81,  78,   N'Confirmation',              2, N'/confirmation-report',    NULL,               101, 1),
    (82,  78,   N'Matrimony',                 2, N'/matrimony-report',       NULL,               102, 1),
    (83,  78,   N'Bereavement And Funeral',   2, N'/funeral-report',         NULL,               103, 1),
    (84,  NULL, N'Custom Report',             1, NULL,                       N'FilePen',         104, 1),
    (96,  84,   N'Parish Member',             2, N'/parish-member-report',   NULL,               105, 1),
    (97,  84,   N'Parish Ministries',         2, N'/parish-ministry-report', NULL,               106, 1);

MERGE Parish.ModuleFeature AS target
USING (SELECT Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive FROM @Feature WHERE ParentId IS NULL) AS source
ON target.Id = source.Id
WHEN MATCHED THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

MERGE Parish.ModuleFeature AS target
USING (SELECT Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive FROM @Feature WHERE ParentId IS NOT NULL) AS source
ON target.Id = source.Id
WHEN MATCHED THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);
GO

-- Default rights (ParishId NULL) of the staff roles on every feature that has a page. A default that already exists is not changed.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, r.Id, f.Id, CASE WHEN r.Id IN (11, 12) AND f.Id IN (106, 108, 110) THEN 2 ELSE 1 END
FROM dbo.Role AS r
CROSS JOIN Parish.ModuleFeature AS f
WHERE r.Id IN (1, 6, 7, 11, 12)
  AND f.RoutePath IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = r.Id AND mr.FeatureId = f.Id);
GO
