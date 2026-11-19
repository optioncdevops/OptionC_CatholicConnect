-- The Event menu on the legacy Event/Donor database optionccom_ed (owner request 2026-11-18): every page of the event's tab row is a tab only, not a sidebar link.
-- Run ONLY against optionccom_ed, after 104, 106, 109 and 139, and again after every run of 106, 109 or 139 (they put pages back into the menu).
--   * Checklist (11), Budgets (12), Donations (13), In-Kind Gifts (14) and Live Streaming (39) become children (Kind 2) of the section 33 "Event
--     Operations" again, as Registration Form, Tickets, Discounts, Speakers, Sponsors and Photo Gallery already are (script 139): the app's menu shows
--     children only inside a group and leaves out a section with nothing under it, so neither the section nor these pages show in the sidebar, while the
--     session still carries them with their right (useFeatureAccess and Event.usp_ModuleRight_GetAccess accept an active feature with a route only).
-- Needs the check constraint of 109 (Kind 0, 1 or 2). Absolute values: safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

UPDATE Event.ModuleFeature SET Kind = 2, ParentId = 33, IsActive = 1 WHERE Id IN (5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 39);
GO
