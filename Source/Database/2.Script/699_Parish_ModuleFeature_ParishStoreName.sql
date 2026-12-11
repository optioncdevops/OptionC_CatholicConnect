-- Parish Store: the menu item "Virtual Store" is renamed "Parish Store" (owner request 2026-12-08).
-- Menu row 117 keeps its id, route (/virtual-store), icon and sort order, so every right given on it (User Rights page, default rights) and the API feature check keep working; only the title changes.
-- Safe to run more than once (the update touches only a row that still has the old title). Run with sqlcmd -I.
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 117 AND Title IN (N'Virtual Store', N'Parish Store'))
    THROW 50006, 'Parish.ModuleFeature 117 is not the store menu row: run 485_Parish_VirtualStore.sql first.', 1;
GO

UPDATE Parish.ModuleFeature
SET Title = N'Parish Store'
WHERE Id = 117
  AND Title = N'Virtual Store';
GO
