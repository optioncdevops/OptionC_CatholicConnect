-- The menu of the Donor app, per role (Donor phase 0, PHASE.md 2.1 and 1.1 "D-B.31"). The legacy database-driven menu was broken
-- (Donor.Menu_List and Donor.Org_Menu_List had 0 rows); the real legacy menu was static per role in
-- ECOSystem/Views/Shared/_LayoutMenu.cshtml (SwitchRoleId 1 SuperAdmin, 2 Admin, 3 Donor). This script seeds that menu into the reused
-- legacy table Donor.Menu_List (legacy table, reused: name and columns kept). Donor.Org_Menu_List is not used.
-- Columns written: RoleId (1 SuperAdmin, 2 Admin, 3 Donor), Menu_Id (the stable id of the entry and its position in the menu; 1xx
-- SuperAdmin, 2xx Admin, 3xx Donor, since the legacy table had no ids to keep), M_P_Id (the Menu_Id of the parent group, 0 for a top
-- entry), Menu_Name (Title Case), Routing (the route path of the new app in kebab-case; '' for a group), Icons (a lucide icon name),
-- IsDeleted = 0, Live_Flag = 1, Staging_Flag = 1. Area_Name, Controller_Name and Action_Name (MVC) stay NULL.
-- Left out of the legacy layout: nothing Volunteer, EMS or eForms is in it. Kept: "In Hand Cash/Gift/Check" (Admin), which the legacy
-- showed only when the session flag HaveDMSOrgAccess was 1; that gate belongs to phase 2 (the In Hand page) and is not applied here.
-- UX_Menu_List_RoleId_Menu_Id: one entry per role and id (the MERGE key and the menu read of Donor.usp_Authentication_GetUser, script
-- 005), with the displayed columns in INCLUDE. The table had 0 rows, so the unique index cannot fail on existing data.
-- Objects: UX_Menu_List_RoleId_Menu_Id, the seed rows. ActionIds: none. Indexes relied on: UX_Menu_List_RoleId_Menu_Id.
-- Plan check: the menu read is a range seek on (RoleId) of a table of 45 rows (8 SuperAdmin, 22 Admin, 15 Donor).
-- Depends on: the legacy Donor.Menu_List. Safe to run more than once: a MERGE on (RoleId, Menu_Id) inserts the missing rows and
-- brings the existing ones back to these values; rows of other ids are not touched. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Menu_List_RoleId_Menu_Id' AND object_id = OBJECT_ID(N'Donor.Menu_List'))
    CREATE UNIQUE INDEX UX_Menu_List_RoleId_Menu_Id ON Donor.Menu_List (RoleId, Menu_Id) INCLUDE (M_P_Id, Menu_Name, Routing, Icons, IsDeleted, Live_Flag);
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

MERGE Donor.Menu_List WITH (HOLDLOCK) AS target
USING (VALUES
    -- SuperAdmin (legacy SwitchRoleId 1)
    (1, 101, 0,   'Home',                              '/dashboard',                        'house'),
    (1, 102, 0,   'Administration',                    '',                                  'users'),
    (1, 103, 102, 'Add Organization',                  '/add-organization',                 'building-2'),
    (1, 104, 102, 'Organization Access Rights',        '/organization-access-rights',       'user-cog'),
    (1, 105, 102, 'General Settings',                  '/general-settings',                 'settings'),
    (1, 106, 102, 'Default Survey',                    '/default-survey',                   'list-checks'),
    (1, 107, 0,   'Reports',                           '',                                  'file-bar-chart'),
    (1, 108, 107, 'Survey Report',                     '/default-survey-report',            'notebook-text'),
    -- Admin (legacy SwitchRoleId 2)
    (2, 201, 0,   'Home',                              '/dashboard',                        'house'),
    (2, 202, 0,   'Administration',                    '',                                  'users'),
    (2, 203, 202, 'Donor Details',                     '/donors',                           'user-round'),
    (2, 204, 202, 'Charitable Organization Donation',  '/charitable-organization-donation', 'hand-heart'),
    (2, 205, 202, 'Event Details',                     '/events',                           'calendar-days'),
    (2, 206, 202, 'Donation Details',                  '/donations',                        'dollar-sign'),
    (2, 207, 202, 'In Hand Cash/Gift/Check',           '/in-hand',                          'gift'),
    (2, 208, 0,   'Settings',                          '',                                  'settings'),
    (2, 209, 208, 'Event Settings',                    '/event-settings',                   'cog'),
    (2, 210, 0,   'Pledges',                           '/pledges',                          'thumbs-up'),
    (2, 211, 0,   'Feedback',                          '/feedback',                         'notebook-pen'),
    (2, 212, 0,   'Survey Details',                    '/surveys',                          'clipboard-check'),
    (2, 213, 0,   'Reports',                           '',                                  'file-bar-chart'),
    (2, 214, 213, 'Donor List',                        '/donor-report',                     'list-checks'),
    (2, 215, 213, 'Donation By Individual',            '/individual-donation-report',       'user'),
    (2, 216, 213, 'Donation By Family',                '/family-donation-report',           'users-round'),
    (2, 217, 213, 'Donor Groups',                      '/group-details-report',             'users'),
    (2, 218, 213, 'Event Based Donation',              '/event-donation-summary',           'notepad-text'),
    (2, 219, 213, 'Failed Donation',                   '/failed-donation',                  'circle-dollar-sign'),
    (2, 220, 213, 'Organization Based Donation',       '/organization-donation-summary',    'school'),
    (2, 221, 213, 'Giving Tree',                       '/giving-tree',                      'layers'),
    (2, 222, 213, 'Survey Report',                     '/survey-report',                    'notebook-text'),
    -- Donor (legacy SwitchRoleId 3)
    (3, 301, 0,   'Home',                              '/dashboard',                        'house'),
    (3, 302, 0,   'My Information',                    '',                                  'user'),
    (3, 303, 302, 'My Profile',                        '/profile',                          'user-round'),
    (3, 304, 302, 'Group Details',                     '/groups',                           'users'),
    (3, 305, 302, 'Organization Details',              '/organization',                     'school'),
    (3, 306, 0,   'Events',                            '/events',                           'calendar-days'),
    (3, 307, 0,   'Feedback',                          '/feedback',                         'notebook-pen'),
    (3, 308, 0,   'Survey',                            '/surveys',                          'circle-help'),
    (3, 309, 0,   'Subscribe',                         '/subscription',                     'bell'),
    (3, 310, 0,   'My Activities',                     '',                                  'layout-grid'),
    (3, 311, 310, 'My Wishlist',                       '/wishlist',                         'heart'),
    (3, 312, 310, 'My Commitments',                    '/my-commitments',                   'handshake'),
    (3, 313, 310, 'My Giving',                         '/my-giving',                        'hand-coins'),
    (3, 314, 310, 'Invited Tree View',                 '/invited-tree',                     'network'),
    (3, 315, 310, 'Failed Donation',                   '/failed-donation',                  'circle-dollar-sign')
) AS source (RoleId, Menu_Id, M_P_Id, Menu_Name, Routing, Icons)
ON target.RoleId = source.RoleId AND target.Menu_Id = source.Menu_Id
WHEN MATCHED AND (target.M_P_Id <> source.M_P_Id OR target.Menu_Name <> source.Menu_Name OR target.Routing <> source.Routing
                  OR ISNULL(target.Icons, '') <> source.Icons OR target.IsDeleted <> 0 OR target.Live_Flag <> 1 OR target.Staging_Flag <> 1) THEN
    UPDATE SET target.M_P_Id = source.M_P_Id, target.Menu_Name = source.Menu_Name, target.Routing = source.Routing, target.Icons = source.Icons,
               target.IsDeleted = 0, target.Live_Flag = 1, target.Staging_Flag = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Menu_Id, M_P_Id, RoleId, Menu_Name, Routing, Live_Flag, Staging_Flag, IsDeleted, Icons)
    VALUES (source.Menu_Id, source.M_P_Id, source.RoleId, source.Menu_Name, source.Routing, 1, 1, 0, source.Icons);

PRINT CONCAT(@@ROWCOUNT, ' menu row(s) inserted or brought back to the seed values.');
GO
