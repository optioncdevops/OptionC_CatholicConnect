-- dbo.Parish.StateId becomes nullable (Doc/Migration/ParishAcutis, phase 4 open item; found by the owner's review of the Parish form).
-- Only some countries have states (dbo.State has rows for a few countries). The Acutis Parish form, like the Diocese form (dbo.Diocese.StateId is NULL) and the
-- user profile (dbo.UserProfile.StateId is NULL), must save a parish of a country without states, so the column accepts NULL. The rule "a state is required only
-- when the country has states, and a state must belong to the country" stays in the procedures (ParishAcutis.usp_Parish_Manage, script 038).
-- The foreign key FK_Parish_State and the index IX_Parish_StateId are kept as they are. Existing rows keep their state.
-- The Diocese portal's Parish procedure joined dbo.State with an INNER JOIN and would not find a parish without a state: script 039 changes that join.
-- Depends on: 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -I.

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Parish') AND name = N'StateId' AND is_nullable = 0)
    ALTER TABLE dbo.Parish ALTER COLUMN StateId int NULL;
GO
