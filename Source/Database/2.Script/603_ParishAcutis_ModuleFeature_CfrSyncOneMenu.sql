-- One menu entry "CFR Sync" (owner request 2026-11-30): the three entries "CFR Sync - Diocese" (feature 10), "CFR Sync - Parish" (feature 11) and "CFR Sync Queue" (feature 16) become one.
-- Feature 10 is renamed "CFR Sync" and moves to /cfr-sync: that page has a Diocese and a Parish switch, and both CfrSync controllers check feature 10 (ParishAcutisFeature.CfrSync).
-- Features 11 and 16 are set inactive (IsActive = 0): they leave the menu and the rights query of the sign-in, and their rows and rights stay (no delete; id 11 is never reused).
-- The CFR Sync Queue API and its background worker are not changed by this script; only its menu entry is gone.
-- Depends on: 158_ParishAcutis_CfrSync.sql and 601_ParishAcutis_CfrSyncQueue.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
GO

UPDATE ParishAcutis.ModuleFeature
SET Title = N'CFR Sync', RoutePath = N'/cfr-sync'
WHERE Id = 10 AND (Title <> N'CFR Sync' OR ISNULL(RoutePath, N'') <> N'/cfr-sync');

UPDATE ParishAcutis.ModuleFeature
SET IsActive = 0
WHERE Id IN (11, 16) AND IsActive = 1;
GO
