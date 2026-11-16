-- The Event menu on the legacy Event/Donor database optionccom_ed without the "Event Operations" section (owner request 2026-11-16: the Event
-- Operations pages are reached from the tabs of the event's Edit page, as the per-event menu of the legacy EMS, so the menu does not list them).
-- Run ONLY against optionccom_ed, after 104 and 106, and again after every run of 106 (which writes these rows back to top items).
-- The pages stay active: the session menu is also the list of page rights (useFeatureAccess of the app, Event.usp_ModuleRight_GetAccess of the API,
-- which accepts an active feature with a route only), so a deactivated page could not be opened from a tab either. Instead:
--   * Checklist (11), Budgets (12), Donations (13), In-Kind Gifts (14) and Live Streaming (39) become children (Kind 2) of the section 33 "Event
--     Operations"; the app's menu shows children only inside a group and leaves out a section with nothing under it, so neither the section nor
--     these five pages are shown, while the session still carries them with their right;
--   * Contact Directory (15) belongs to the organisation and has no tab, so it moves to the section 35 Settings, after Organization Profile
--     (SortOrder 39; Reports 36 and Event Evaluations 27 move down by one);
--   * the check constraint of 104 (Kind 0 or 1) is widened to 0, 1 or 2 (the values of the shared MenuEntryKind: header, top item, child).
-- Depends on: 104_Event_Authentication_LegacyED.sql, 106_Event_ModuleFeature_LegacyED.sql. Safe to run more than once (absolute values).
-- Run with sqlcmd -C -I -b -d optionccom_ed.

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_EventModuleFeature_Kind' AND parent_object_id = OBJECT_ID(N'Event.ModuleFeature')
           AND definition NOT LIKE N'%(2)%')
    ALTER TABLE Event.ModuleFeature DROP CONSTRAINT CK_EventModuleFeature_Kind;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_EventModuleFeature_Kind' AND parent_object_id = OBJECT_ID(N'Event.ModuleFeature'))
    ALTER TABLE Event.ModuleFeature ADD CONSTRAINT CK_EventModuleFeature_Kind CHECK (Kind IN (0, 1, 2));
GO

UPDATE Event.ModuleFeature SET Kind = 2, ParentId = 33 WHERE Id IN (11, 12, 13, 14, 39);
UPDATE Event.ModuleFeature SET Kind = 1, ParentId = NULL, SortOrder = 39 WHERE Id = 15;
UPDATE Event.ModuleFeature SET SortOrder = 40 WHERE Id = 36;
UPDATE Event.ModuleFeature SET SortOrder = 41 WHERE Id = 27;
GO
