-- Event UI review 2026-11-19 (owner request): the sidebar group of the ten lookup lists (Locations, Categories, Event Types, Statuses, Offer Types, Payment Types, Task Categories,
-- Ticket Types, Countries, States) was titled "Data Acquisition", a technical name taken from the legacy menu. The group header (feature 34, Kind 0, no route) is renamed "Setup".
-- Run ONLY against optionccom_ed (Event.ModuleFeature of the Event service; the Parish, Diocese and ParishAcutis menus keep their own titles).
-- Order: scripts 104 and 106 write the title "Data Acquisition" back when they are re-run (104 inserts it, 106 merges it), so run 145 after every run of 104 or 106 (the same rule as 139 and 140).
-- Depends on: 104_Event_Authentication_LegacyED.sql (Event.ModuleFeature). Changes the title only: the id, the route (none), the order, the rights and the child pages are untouched.
-- Absolute value, guarded by the id: safe to run more than once (the second run updates no row). Run with sqlcmd -C -I -b -d optionccom_ed.

UPDATE Event.ModuleFeature SET Title = N'Setup' WHERE Id = 34 AND Kind = 0 AND Title <> N'Setup';
GO
