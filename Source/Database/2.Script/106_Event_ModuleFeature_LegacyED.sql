-- The Event menu on the legacy Event/Donor database optionccom_ed brought up to the final menu of the new design. Run ONLY against optionccom_ed, after 104.
-- Script 104 copied the first menu (078: 27 pages, 6 section headers). The new design later added, in scripts 096, 101 and 103: the section headers
-- 37 Registrations and 38 During & After Event, the pages 28 Attendees (/attendees), 29 Check-In (/check-in), 30 Badges (/badges), 39 Live Streaming
-- (/live-streaming) and 40 Surveys (/surveys), and restated the order of the whole menu. This script writes that final state (ids, titles, routes, icons and
-- the SortOrder of script 103), so optionccom_ed shows the same 32 pages in 8 sections as a database built from 001 to 103. They match the legacy EMS menu
-- groups "Registrations" (Manage Attendees) and "During & After Event" (Attendees List = Check-In, Print Badges, Post Event Survey) and its Live Streaming
-- entry (_GetEventMenuNavaigation.cshtml). No right rows: on optionccom_ed every active page is Read/Write for the organiser (script 104).
-- Order: script 104 writes the first menu's SortOrder again when it is re-run, so run 106 after every run of 104.
-- Depends on: 104_Event_Authentication_LegacyED.sql (Event.ModuleFeature). Safe to run more than once (absolute values). Run with sqlcmd -C -I -b -d optionccom_ed.

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int NOT NULL);
INSERT INTO @Feature (Id, Title, Kind, RoutePath, Icon, SortOrder) VALUES
    (31, N'Dashboard',            0, NULL,                     NULL,               1),
    (1,  N'Home',                 1, N'/',                     N'LayoutDashboard', 2),
    (2,  N'Events Calendar',      1, N'/events-calendar',      N'CalendarDays',    3),
    (32, N'Events',               0, NULL,                     NULL,               4),
    (3,  N'Events',               1, N'/events',               N'CalendarCheck',   5),
    (4,  N'Event Settings',       1, N'/event-settings',       N'Settings',        6),
    (5,  N'Registration Form',    1, N'/registration-form',    N'ClipboardList',   7),
    (6,  N'Tickets',              1, N'/tickets',              N'Ticket',          8),
    (7,  N'Discounts',            1, N'/discounts',            N'Percent',         9),
    (8,  N'Speakers',             1, N'/speakers',             N'Mic',             10),
    (9,  N'Sponsors',             1, N'/sponsors',             N'Handshake',       11),
    (10, N'Photo Gallery',        1, N'/photo-gallery',        N'Image',           12),
    (37, N'Registrations',        0, NULL,                     NULL,               13),
    (28, N'Attendees',            1, N'/attendees',            N'Users',           14),
    (38, N'During & After Event', 0, NULL,                     NULL,               15),
    (29, N'Check-In',             1, N'/check-in',             N'UserCheck',       16),
    (30, N'Badges',               1, N'/badges',               N'IdCard',          17),
    (40, N'Surveys',              1, N'/surveys',              N'ClipboardList',   18),
    (33, N'Event Operations',     0, NULL,                     NULL,               19),
    (11, N'Checklist',            1, N'/checklist',            N'ListChecks',      20),
    (12, N'Budgets',              1, N'/budgets',              N'Wallet',          21),
    (13, N'Donations',            1, N'/donations',            N'HeartHandshake',  22),
    (14, N'In-Kind Gifts',        1, N'/in-kind-gifts',        N'Gift',            23),
    (15, N'Contact Directory',    1, N'/contact-directory',    N'BookUser',        24),
    (39, N'Live Streaming',       1, N'/live-streaming',       N'Video',           25),
    (34, N'Data Acquisition',     0, NULL,                     NULL,               26),
    (16, N'Locations',            1, N'/locations',            N'MapPin',          27),
    (17, N'Categories',           1, N'/categories',           N'Tags',            28),
    (18, N'Event Types',          1, N'/event-types',          N'Tag',             29),
    (19, N'Task Categories',      1, N'/task-categories',      N'ListTodo',        30),
    (20, N'Statuses',             1, N'/statuses',             N'Activity',        31),
    (21, N'Offer Types',          1, N'/offer-types',          N'BadgePercent',    32),
    (22, N'Payment Types',        1, N'/payment-types',        N'CreditCard',      33),
    (23, N'Ticket Types',         1, N'/ticket-types',         N'TicketCheck',     34),
    (24, N'Countries',            1, N'/countries',            N'Globe',           35),
    (25, N'States',               1, N'/states',               N'Map',             36),
    (35, N'Settings',             0, NULL,                     NULL,               37),
    (26, N'Organization Profile', 1, N'/organization-profile', N'Building2',       38),
    (36, N'Reports',              0, NULL,                     NULL,               39),
    (27, N'Event Evaluations',    1, N'/event-evaluations',    N'ClipboardCheck',  40);

MERGE Event.ModuleFeature AS target
USING (SELECT Id, Title, Kind, RoutePath, Icon, SortOrder FROM @Feature) AS source
ON target.Id = source.Id
WHEN MATCHED THEN
    UPDATE SET Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, 1);
GO
