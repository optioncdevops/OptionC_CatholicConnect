-- Diocese portal menu of 2026-11-19 (owner decisions O3 and O10 of Doc/Migration/OptionCDioceseApi/03-implementation-plan.md section 4.1): the
-- owner's pasted structure (sections Diocese, Communication, Administration, Reports), the working pages it left out kept under the nearest
-- section (Programs, General Settings, Data Acquisition), and 14 new rows for the legacy OptionC school system pages and the all-ministries page.
--   Renamed:  7 Church Profile -> Diocese, 8 Diocese -> Diocese Profile, 11 Mission Parish -> Cluster, 13 Members -> Directory,
--             14 Pastors Details -> Parish Clergy, 17 Staff Details -> Staff Directory.
--   Moved:    18 Ministries (header -> group under Diocese, children 19, 20, 21, 22, 39, 41); 4 Communication (group -> section header, its
--             children 5 and 6 become top items); 35 and 36 into Administration; 34 Settings hidden (IsActive 0, its id stays reserved).
--   New:      45 Diocese Directory, 46 Catholic Schools (group) > 47 Catholic Schools, 48 Catholic School Directory, 49 Student Search,
--             50 Ministries (every ministry body, a Kind filter), 51 Notification, 52 Data Request, 53 School Group List, 54 File Library,
--             55 Training, 56 Scholarships, 57 Support, 58 School Reports. The school rows open pages that call the legacy API through the
--             Diocese API's LegacyDioceseController (allow-list Application/Constants/LegacyDioceseEndpoints.cs, same feature ids).
-- No feature id is removed, so every Diocese.ModuleRight row keeps its meaning. Icons are names the shared navIcons.ts map already has.
-- Rights: role 1 (Admin) gets Read/Write on the 13 new routed rows in every diocese where it has a right today, and in the template
-- ParishAcutis.DioceseDefaultRight that a new diocese copies; 50 Ministries gets the right each role already has on 19 Council. A right that
-- exists is never changed. A diocese not linked in LegacyDioceseApi:Dioceses still shows the school rows; their pages answer 409
-- "This Diocese Is Not Linked To The School System." (Rights are edited afterwards on the User Rights pages.)
-- No procedure, no list, no new index: no plan check. Depends on 008, 029, 094. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

MERGE Diocese.ModuleFeature AS target
USING (VALUES
    (1,  NULL, N'Dashboard',                 1, N'/',                          N'LayoutDashboard', 1,  1),
    (7,  NULL, N'Diocese',                   0, NULL,                          NULL,               2,  1),
    (8,  NULL, N'Diocese Profile',           1, N'/diocese',                   N'Landmark',        3,  1),
    (45, NULL, N'Diocese Directory',         1, N'/diocese-directory',         N'BookUser',        4,  1),
    (9,  NULL, N'Vicariate',                 1, N'/vicariates',                N'Map',             5,  1),
    (10, NULL, N'Parish',                    1, N'/parishes',                  N'Church',          6,  1),
    (11, NULL, N'Cluster',                   1, N'/mission-parishes',          N'House',           7,  1),
    (12, NULL, N'Institutes',                1, N'/institutes',                N'School',          8,  1),
    (46, NULL, N'Catholic Schools',          1, NULL,                          N'Building',        9,  1),
    (47, 46,   N'Catholic Schools',          2, N'/catholic-schools',          NULL,               10, 1),
    (48, 46,   N'Catholic School Directory', 2, N'/catholic-school-directory', NULL,               11, 1),
    (49, 46,   N'Student Search',            2, N'/student-search',            NULL,               12, 1),
    (13, NULL, N'Directory',                 1, NULL,                          N'Users',           13, 1),
    (14, 13,   N'Parish Clergy',             2, N'/priests',                   NULL,               14, 1),
    (15, 13,   N'Religious Men',             2, N'/religious-men',             NULL,               15, 1),
    (16, 13,   N'Religious Women',           2, N'/religious-women',           NULL,               16, 1),
    (43, 13,   N'Seminarians',               2, N'/seminarians',               NULL,               17, 1),
    (17, 13,   N'Staff Directory',           2, N'/staff',                     NULL,               18, 1),
    (33, 13,   N'Transfer',                  2, N'/pastor-transfer',           NULL,               19, 1),
    (18, NULL, N'Ministries',                1, NULL,                          N'HeartHandshake',  20, 1),
    (50, 18,   N'Ministries',                2, N'/ministries',                NULL,               21, 1),
    (19, 18,   N'Council',                   2, N'/councils',                  NULL,               22, 1),
    (20, 18,   N'Commissions',               2, N'/commissions',               NULL,               23, 1),
    (21, 18,   N'Associations',              2, N'/associations',              NULL,               24, 1),
    (22, 18,   N'Communities',               2, N'/communities',               NULL,               25, 1),
    (39, 18,   N'Groups',                    2, N'/ministry-groups',           NULL,               26, 1),
    (41, 18,   N'Programs',                  2, N'/programs',                  NULL,               27, 1),
    (4,  NULL, N'Communication',             0, NULL,                          NULL,               28, 1),
    (5,  NULL, N'Announcements',             1, N'/announcements',             N'Megaphone',       29, 1),
    (6,  NULL, N'Bishop''s Message',         1, N'/bishop-message',            N'Mic',             30, 1),
    (51, NULL, N'Notification',              1, N'/notifications',             N'Globe',           31, 1),
    (52, NULL, N'Data Request',              1, N'/data-requests',             N'ClipboardCheck',  32, 1),
    (2,  NULL, N'Administration',            0, NULL,                          NULL,               33, 1),
    (53, NULL, N'School Group List',         1, N'/school-groups',             N'Group',           34, 1),
    (54, NULL, N'File Library',              1, N'/file-library',              N'BookOpen',        35, 1),
    (55, NULL, N'Training',                  1, N'/training',                  N'CalendarCheck',   36, 1),
    (3,  NULL, N'User Rights',               1, N'/user-rights',               N'ShieldCheck',     37, 1),
    (40, NULL, N'Diocese Calendar',          1, N'/diocese-calendar',          N'CalendarDays',    38, 1),
    (56, NULL, N'Scholarships',              1, N'/scholarships',              N'Wallet',          39, 1),
    (35, NULL, N'General Settings',          1, N'/settings',                  N'Settings',        40, 1),
    (36, NULL, N'Data Acquisition',          1, N'/data-acquisition',          N'Database',        41, 1),
    (57, NULL, N'Support',                   1, N'/support',                   N'UserCheck',       42, 1),
    (23, NULL, N'Reports',                   0, NULL,                          NULL,               43, 1),
    (24, NULL, N'Sacramental Reports',       1, NULL,                          N'BookOpen',        44, 1),
    (25, 24,   N'Baptism',                   2, N'/reports/baptism',           NULL,               45, 1),
    (26, 24,   N'Holy Eucharist',            2, N'/reports/eucharist',         NULL,               46, 1),
    (27, 24,   N'Confirmation',              2, N'/reports/confirmation',      NULL,               47, 1),
    (28, 24,   N'Matrimony',                 2, N'/reports/matrimony',         NULL,               48, 1),
    (29, 24,   N'Anointing Of The Sick',     2, N'/reports/anointing',         NULL,               49, 1),
    (30, 24,   N'Bereavement And Funeral',   2, N'/reports/funerals',          NULL,               50, 1),
    (31, NULL, N'General Reports',           1, NULL,                          N'FileText',        51, 1),
    (42, 31,   N'Custom Report',             2, N'/reports/custom',            NULL,               52, 1),
    (32, 31,   N'Parish Details',            2, N'/reports/directory',         NULL,               53, 1),
    (37, 31,   N'Institute Report',          2, N'/reports/institutes',        NULL,               54, 1),
    (44, 31,   N'Pastor Transfer',           2, N'/reports/pastor-transfer',   NULL,               55, 1),
    (58, NULL, N'School Reports',            1, N'/school-reports',            N'ClipboardList',   56, 1),
    (34, NULL, N'Settings',                  0, NULL,                          NULL,               57, 0)
) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, -1) <> ISNULL(source.ParentId, -1) OR target.Title <> source.Title OR target.Kind <> source.Kind
    OR ISNULL(target.RoutePath, N'') <> ISNULL(source.RoutePath, N'') OR ISNULL(target.Icon, N'') <> ISNULL(source.Icon, N'')
    OR target.SortOrder <> source.SortOrder OR target.IsActive <> source.IsActive) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

-- Rows this script does not list (another branch's menu rows, e.g. 70 to 72 "Religious Congregations" seen on the development database on
-- 2026-11-19) are left as they are: the script places only its own rows, so it stays re-runnable next to other branches' scripts.

-- Existing dioceses: role 1 Read/Write on the new routed rows where it has a right today.
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT d.DioceseId, 1, f.Id, 1
FROM (SELECT DISTINCT DioceseId FROM Diocese.ModuleRight WHERE RoleId = 1) AS d
CROSS JOIN Diocese.ModuleFeature AS f
WHERE f.Id IN (45, 47, 48, 49, 51, 52, 53, 54, 55, 56, 57, 58)
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = d.DioceseId AND mr.RoleId = 1 AND mr.FeatureId = f.Id);

-- Existing dioceses: 50 Ministries gets the right each role has on 19 Council.
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT c.DioceseId, c.RoleId, 50, c.AccessRight
FROM Diocese.ModuleRight AS c
WHERE c.FeatureId = 19
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = c.DioceseId AND mr.RoleId = c.RoleId AND mr.FeatureId = 50);

-- New dioceses: the same rows in the template ParishAcutis.DioceseDefaultRight.
INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM Diocese.ModuleFeature AS f
WHERE f.Id IN (45, 47, 48, 49, 51, 52, 53, 54, 55, 56, 57, 58)
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS dr WHERE dr.RoleId = 1 AND dr.FeatureId = f.Id);

INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT c.RoleId, 50, c.AccessRight
FROM ParishAcutis.DioceseDefaultRight AS c
WHERE c.FeatureId = 19
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS dr WHERE dr.RoleId = c.RoleId AND dr.FeatureId = 50);

COMMIT TRANSACTION;
GO
