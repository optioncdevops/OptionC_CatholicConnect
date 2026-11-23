-- The Event menu on the legacy Event/Donor database optionccom_ed (Events workflow review 2026-11-23, item 4 "one home for each page"): the sidebar keeps the cross-event pages and the
-- tab row keeps the pages of one event.
-- Run ONLY against optionccom_ed, after 104, 106, 109, 139, 140 and 145, and again after every run of 106, 109, 139 or 140 (they put pages back into the menu).
--   * Event Settings (4), Attendees (28), Check-In (29) and Badges (30) are pages of one event and are already tabs of the event band, so they become children (Kind 2) of the
--     section 33 "Event Operations", as the other per-event pages are (scripts 139 and 140): the app's menu shows children only inside a group and leaves out a section with
--     nothing under it, so they leave the sidebar while the session still carries them with their right (useFeatureAccess accepts an active feature with a route).
--     The sections 37 "Registrations" and 38 "During & After Event" then hold nothing and are left out too.
--   * Event Evaluations (27) is moved from the Reports section under Events (SortOrder 7, right after Event Settings 6 and before the section 37), so it no longer sits at the
--     bottom of the sidebar; its section 36 "Reports" then holds nothing and is left out.
-- The front end keeps Events highlighted on every event page (NAV_ACTIVE_FOR in nav.ts of the event app).
-- Needs the check constraint of 109 (Kind 0, 1 or 2). Absolute values: safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

UPDATE Event.ModuleFeature SET Kind = 2, ParentId = 33, IsActive = 1 WHERE Id IN (4, 28, 29, 30);
GO
UPDATE Event.ModuleFeature SET Kind = 1, ParentId = NULL, SortOrder = 7, IsActive = 1 WHERE Id = 27;
GO
