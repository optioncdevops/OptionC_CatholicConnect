-- The Event menu on the legacy Event/Donor database optionccom_ed (owner request 2026-11-18).
-- Run ONLY against optionccom_ed, after 104, 106 and 109, and again after every run of 106 or 109 (106 writes the rows back to top items, 109 hides the five).
--   * Registration Form (5), Tickets (6), Discounts (7), Speakers (8), Sponsors (9) and Photo Gallery (10) are NOT menu links: they open only from the
--     tabs of the event's Edit page. As in script 109 they become children (Kind 2) of the section 33 "Event Operations": the app's menu shows children
--     only inside a group, so they are left out, while the session still carries them with their right (useFeatureAccess and Event.usp_ModuleRight_GetAccess
--     accept an active feature with a route only, so they stay active);
--   * Checklist (11), Budgets (12), Donations (13), In-Kind Gifts (14) and Live Streaming (39) are menu links again (Kind 1, no parent) under the section
--     header 33 "Event Operations" (script 109 had hidden them); their SortOrder (20 to 23 and 25) is unchanged, so the section sits between During &
--     After Event and Data Acquisition as in script 106; they stay Edit tabs too;
--   * Contact Directory (15) stays under Settings (script 109).
-- Needs the check constraint of 109 (Kind 0, 1 or 2). Absolute values: safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

UPDATE Event.ModuleFeature SET Kind = 2, ParentId = 33, IsActive = 1 WHERE Id IN (5, 6, 7, 8, 9, 10);
UPDATE Event.ModuleFeature SET Kind = 1, ParentId = NULL, IsActive = 1 WHERE Id IN (11, 12, 13, 14, 39);
UPDATE Event.ModuleFeature SET IsActive = 1 WHERE Id = 33;
GO
