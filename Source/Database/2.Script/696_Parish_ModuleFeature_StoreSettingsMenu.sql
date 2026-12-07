-- Parish Store: Store Settings moves out of the Virtual Store tabs into the Administration menu, as its own page (/store-settings, owner request 2026-12-04).
-- Menu row 118 "Store Settings" was a child of 117 Virtual Store with a route marker (/virtual-store/settings, not drawn in the sidebar). It becomes a top link of the Administration section (Kind 1, no parent,
-- route /store-settings, icon Settings). The id stays 118, so every right already given on it (User Rights page, default rights) keeps working and the API checks the same feature. 126 Store Online Payment
-- stays a child row of 117 (its section is part of the Store Settings page). SortOrder 48, the same as 117 and 127 Report Settings: the menu orders by SortOrder, then Id, so it comes right after 117 and before 127.
-- Safe to run more than once (the update touches only a row that is not yet in the new form). Run with sqlcmd -I.
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 118 AND Title = N'Store Settings')
    THROW 50005, 'Parish.ModuleFeature 118 is not Store Settings: run 485_Parish_VirtualStore.sql first.', 1;
GO

UPDATE Parish.ModuleFeature
SET ParentId = NULL, Kind = 1, RoutePath = N'/store-settings', Icon = N'Settings', SortOrder = 48
WHERE Id = 118
  AND (ParentId IS NOT NULL OR Kind <> 1 OR RoutePath IS NULL OR RoutePath <> N'/store-settings' OR Icon IS NULL OR Icon <> N'Settings' OR SortOrder <> 48);
GO
