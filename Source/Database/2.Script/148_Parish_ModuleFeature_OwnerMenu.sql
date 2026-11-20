-- Parish portal menu of 2026-11-19 (owner decisions O3, O5, O6, O7 of Doc/Migration/OptionCDioceseApi/03-implementation-plan.md sections 4.2
-- and 4.3; Parish phase 14 step P14-A): the owner's pasted structure (sections Parish, Worship & Scheduling, Administration, Reports), the
-- working pages it left out kept in the nearest section, four rows added and the defaults of role 10 Member.
--   Renamed:  30 Parish Profile -> Parish (section header), 34 Mission Parishes -> Cluster, 89 Settings -> Worship Settings.
--   Moved:    39 Ministries (header -> group under Parish, children 40, 42, 43, 102, 44, 106, 98); 92 Worship Services, 93 Templates and
--             89 Worship Settings to the top of Worship & Scheduling (their group 59 Planning And Setup is hidden); 16, 66, 65, 17 and 67 under
--             the Administration header 2 (the header 64 General is hidden); 3 New Registrations above the Parish section.
--   New:      111 Parish 360 View (O5, page of step P14-C), 112 Notifications under Communication (the parish's notifications, among them the
--             diocese's: Diocese script 146 delivers them into Parish.Notification), and, with their legacy ids, 62 Mass Requests and 75 Mass
--             Requests (General Reports) brought back by O7 (script 120 had deleted them; pages of step P14-B).
--   Hidden:   59 Planning And Setup and 64 General (IsActive 0; ids and rights stay, no route, so nothing else changes).
-- Icons are names the shared navIcons.ts map has (an unknown name shows a dot, existing icons are kept as they are).
-- Rights (Parish.ModuleRight; ParishId NULL is the default of every parish, a parish row overrides it). A right that exists is never changed.
--   The new rows get, for every role and parish row that has one, the right of a feature like them: 62 from 57 Mass Schedule, 75 from
--   74 Member Statistics, 111 from 1 Dashboard, 112 from 21 Announcements.
--   Role 10 Member (O6, section 4.3), defaults only: Read Only on 1 Dashboard, 111 Parish 360 View, 31 Diocese, 32 Vicariate, 33 Parish,
--   34 Cluster, 101 Our Pastors, 100 Institutions, 102 Groups, 98 Activities, 57 Mass Schedule, 58 Liturgy Calendar, 63 Daily Reading,
--   61 Song Library, 112 Notifications; Read/Write on 62 Mass Requests (a member asks for a mass and sees only their own requests) and
--   90 Survey Form (answering). The registers are not granted. Every right stays editable on the User Rights page.
-- No procedure, no list, no new index: no plan check. Depends on 054, 057, 120. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

-- Parents first: a row is placed before any row that names it as its parent, so the self foreign key holds on insert.
MERGE Parish.ModuleFeature AS target
USING (VALUES
    (1,   NULL, N'Dashboard',                1, N'/',                       N'LayoutDashboard', 1,  1),
    (3,   NULL, N'New Registrations',        1, N'/registrations',          N'UserPlus',        2,  1),
    (111, NULL, N'Parish 360 View',          1, N'/parish-360',             N'Globe',           3,  1),
    (30,  NULL, N'Parish',                   0, NULL,                       NULL,               4,  1),
    (31,  NULL, N'Diocese',                  1, N'/diocese',                N'Landmark',        5,  1),
    (32,  NULL, N'Vicariate',                1, N'/vicariate',              N'Map',             6,  1),
    (33,  NULL, N'Parish',                   1, N'/parish',                 N'Church',          7,  1),
    (34,  NULL, N'Cluster',                  1, N'/mission-parishes',       N'House',           8,  1),
    (101, NULL, N'Our Pastors',              1, N'/our-pastors',            N'UserRound',       9,  1),
    (105, NULL, N'Seminarian',               1, N'/seminarians',            N'GraduationCap',   10, 1),
    (38,  NULL, N'Institute',                1, N'/institutes',             N'School',          11, 1),
    (100, NULL, N'Institutions',             1, N'/institutions',           N'University',      12, 1),
    (4,   NULL, N'People',                   1, NULL,                       N'Users',           13, 1),
    (5,   4,    N'Families',                 2, N'/families',               NULL,               14, 1),
    (6,   4,    N'Members',                  2, N'/members',                NULL,               15, 1),
    (36,  4,    N'Religious Men',            2, N'/religious-men',          NULL,               16, 1),
    (37,  4,    N'Religious Women',          2, N'/religious-women',        NULL,               17, 1),
    (7,   4,    N'Staff',                    2, N'/staff',                  NULL,               18, 1),
    (86,  4,    N'Archive Users',            2, N'/archived-members',       NULL,               19, 1),
    (8,   NULL, N'Sacramental Register',     1, NULL,                       N'BookOpen',        20, 1),
    (9,   8,    N'Baptism',                  2, N'/baptism',                NULL,               21, 1),
    (10,  8,    N'Holy Eucharist',           2, N'/eucharist',              NULL,               22, 1),
    (11,  8,    N'Confirmation',             2, N'/confirmation',           NULL,               23, 1),
    (12,  8,    N'Matrimony',                2, N'/matrimony',              NULL,               24, 1),
    (14,  8,    N'Anointing Of The Sick',    2, N'/anointing-sick',         NULL,               25, 1),
    (15,  8,    N'Bereavement And Funerals', 2, N'/funerals',               NULL,               26, 1),
    (39,  NULL, N'Ministries',               1, NULL,                       N'HeartHandshake',  27, 1),
    (40,  39,   N'Council',                  2, N'/councils',               NULL,               28, 1),
    (42,  39,   N'Associations',             2, N'/associations',           NULL,               29, 1),
    (43,  39,   N'Communities',              2, N'/communities',            NULL,               30, 1),
    (102, 39,   N'Groups',                   2, N'/ministry-groups',        NULL,               31, 1),
    (44,  39,   N'Base Community',           2, N'/base-communities',       NULL,               32, 1),
    (106, 39,   N'Programs',                 2, N'/programs',               NULL,               33, 1),
    (98,  39,   N'Activities',               2, N'/activities',             NULL,               34, 1),
    (56,  NULL, N'Worship & Scheduling',     0, NULL,                       NULL,               35, 1),
    (57,  NULL, N'Mass Schedule',            1, N'/mass-schedule',          N'CalendarClock',   36, 1),
    (58,  NULL, N'Liturgy Calendar',         1, N'/liturgy-calendar',       N'Calendar',        37, 1),
    (92,  NULL, N'Worship Services',         1, N'/worship-services',       N'ListChecks',      38, 1),
    (61,  NULL, N'Song Library',             1, N'/song-library',           N'Music',           39, 1),
    (62,  NULL, N'Mass Requests',            1, N'/mass-requests',          N'CalendarCheck',   40, 1),
    (63,  NULL, N'Daily Reading',            1, N'/daily-readings',         N'BookOpenText',    41, 1),
    (93,  NULL, N'Templates',                1, N'/worship-templates',      N'ListTodo',        42, 1),
    (60,  NULL, N'Teams And Roles',          1, N'/teams-roles',            N'UsersRound',      43, 1),
    (89,  NULL, N'Worship Settings',         1, N'/worship-settings',       N'Settings',        44, 1),
    (2,   NULL, N'Administration',           0, NULL,                       NULL,               45, 1),
    (16,  NULL, N'User Rights',              1, N'/user-rights',            N'ShieldCheck',     46, 1),
    (66,  NULL, N'Data Acquisition',         1, N'/data-acquisition',       N'Database',        47, 1),
    (65,  NULL, N'General Settings',         1, N'/general-settings',       N'Settings',        48, 1),
    (17,  NULL, N'Communication',            1, NULL,                       N'Megaphone',       49, 1),
    (18,  17,   N'Connect Cards',            2, N'/connect-cards',          NULL,               50, 1),
    (19,  17,   N'Alerts',                   2, N'/alerts',                 NULL,               51, 1),
    (20,  17,   N'Newsletters',              2, N'/newsletters',            NULL,               52, 1),
    (21,  17,   N'Announcements',            2, N'/announcements',          NULL,               53, 1),
    (91,  17,   N'Pastor Message',           2, N'/pastor-message',         NULL,               54, 1),
    (109, 17,   N'Blogs',                    2, N'/blogs',                  NULL,               55, 1),
    (110, 17,   N'Forums',                   2, N'/forums',                 NULL,               56, 1),
    (112, 17,   N'Notifications',            2, N'/notifications',          NULL,               57, 1),
    (67,  NULL, N'Church Health',            1, NULL,                       N'HeartPulse',      58, 1),
    (87,  67,   N'Survey',                   2, N'/surveys',                NULL,               59, 1),
    (88,  67,   N'Audit Report',             2, N'/audit-report',           NULL,               60, 1),
    (90,  67,   N'Survey Form',              2, N'/survey-form',            NULL,               61, 1),
    (68,  NULL, N'Reports',                  0, NULL,                       NULL,               62, 1),
    (69,  NULL, N'General Reports',          1, NULL,                       N'FileText',        63, 1),
    (70,  69,   N'Custom Reports',           2, N'/custom-reports',         NULL,               64, 1),
    (71,  69,   N'Mailing Labels',           2, N'/mailing-labels',         NULL,               65, 1),
    (72,  69,   N'Birthday Reports',         2, N'/birthday-report',        NULL,               66, 1),
    (73,  69,   N'Family Statistics',        2, N'/family-statistics',      NULL,               67, 1),
    (74,  69,   N'Member Statistics',        2, N'/member-statistics',      NULL,               68, 1),
    (75,  69,   N'Mass Requests',            2, N'/mass-request-report',    NULL,               69, 1),
    (76,  69,   N'Member Directories',       2, N'/member-directory',       NULL,               70, 1),
    (77,  69,   N'Member Notes',             2, N'/member-notes-report',    NULL,               71, 1),
    (95,  69,   N'Tags',                     2, N'/tags',                   NULL,               72, 1),
    (78,  NULL, N'Sacramental Reports',      1, NULL,                       N'BookMarked',      73, 1),
    (79,  78,   N'Baptism',                  2, N'/baptism-report',         NULL,               74, 1),
    (80,  78,   N'Holy Eucharist',           2, N'/eucharist-report',       NULL,               75, 1),
    (81,  78,   N'Confirmation',             2, N'/confirmation-report',    NULL,               76, 1),
    (82,  78,   N'Matrimony',                2, N'/matrimony-report',       NULL,               77, 1),
    (83,  78,   N'Bereavement And Funeral',  2, N'/funeral-report',         NULL,               78, 1),
    (84,  NULL, N'Custom Report',            1, NULL,                       N'FilePen',         79, 1),
    (96,  84,   N'Parish Member',            2, N'/parish-member-report',   NULL,               80, 1),
    (97,  84,   N'Parish Ministries',        2, N'/parish-ministry-report', NULL,               81, 1),
    (59,  NULL, N'Planning And Setup',       1, NULL,                       N'FolderCog',       82, 0),
    (64,  NULL, N'General',                  0, NULL,                       NULL,               83, 0)
) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, -1) <> ISNULL(source.ParentId, -1) OR target.Title <> source.Title OR target.Kind <> source.Kind
    OR ISNULL(target.RoutePath, N'') <> ISNULL(source.RoutePath, N'') OR ISNULL(target.Icon, N'') <> ISNULL(source.Icon, N'')
    OR target.SortOrder <> source.SortOrder OR target.IsActive <> source.IsActive) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

-- The new rows: the right each role (default and parish rows) has on a feature like them.
DECLARE @CopyFrom TABLE (FeatureId int NOT NULL PRIMARY KEY, SourceFeatureId int NOT NULL);
INSERT INTO @CopyFrom (FeatureId, SourceFeatureId) VALUES (62, 57), (75, 74), (111, 1), (112, 21);

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT s.ParishId, s.RoleId, c.FeatureId, s.AccessRight
FROM @CopyFrom AS c
INNER JOIN Parish.ModuleRight AS s ON s.FeatureId = c.SourceFeatureId
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr
                  WHERE mr.FeatureId = c.FeatureId AND mr.RoleId = s.RoleId
                    AND (mr.ParishId = s.ParishId OR (mr.ParishId IS NULL AND s.ParishId IS NULL)));

-- Role 10 Member: the defaults of section 4.3 (1 Read/Write, 2 Read Only).
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, 10, m.FeatureId, m.AccessRight
FROM (VALUES (1, 2), (111, 2), (31, 2), (32, 2), (33, 2), (34, 2), (101, 2), (100, 2), (102, 2), (98, 2), (57, 2), (58, 2), (63, 2), (61, 2),
             (112, 2), (62, 1), (90, 1)) AS m (FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = 10 AND mr.FeatureId = m.FeatureId);

COMMIT TRANSACTION;
GO
