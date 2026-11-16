-- dbo.UserDetails.HasEventPortalAccess: the account may sign in to the Event portal (the staff of a parish who organise its events).
-- It is 0 for every account until an Event screen grants it. The administrator of a parish (dbo.Parish.AdminUserId, created by the
-- Diocese or the Acutis portal) may always sign in to the Event portal of that parish, so the procedures that create a parish do not have
-- to set the flag (Event.usp_Authentication_GetUser, 079_Event_Authentication.sql).
-- The tenant of the Event portal is the parish (decision EV1 of Doc/Migration/Event/README.md): the parish of an account is
-- dbo.UserDetails.ParishId, one parish per account.
-- No new index: the sign-in reads the account through UX_UserDetails_Email or PK_UserDetails and the parish through PK_Parish.
-- Depends on: 005_dbo_UserDetails.sql, 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -I.

IF COL_LENGTH(N'dbo.UserDetails', N'HasEventPortalAccess') IS NULL
    ALTER TABLE dbo.UserDetails ADD HasEventPortalAccess bit NOT NULL CONSTRAINT DF_UserDetails_HasEventPortalAccess DEFAULT (0);
GO
