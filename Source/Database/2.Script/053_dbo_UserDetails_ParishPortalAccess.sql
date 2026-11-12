-- dbo.UserDetails.HasParishPortalAccess: the account may sign in to the Parish portal (the legacy CHMS dbo.UserDetails.PortalAccess,
-- "Allow Sign In Access"). It is 0 for every account until a parish screen grants it. The administrator of a parish
-- (dbo.Parish.AdminUserId, created by the Diocese or the Acutis portal) may always sign in to that parish, so the procedures that create a
-- parish do not have to set the flag (Parish.usp_Authentication_GetUser, 055_Parish_Authentication.sql).
-- The parish of an account is dbo.UserDetails.ParishId: one parish per account, as in the legacy system.
-- No new index: the sign-in reads the account through UX_UserDetails_Email or PK_UserDetails and the parish through PK_Parish.
-- Depends on: 005_dbo_UserDetails.sql, 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -I.

IF COL_LENGTH(N'dbo.UserDetails', N'HasParishPortalAccess') IS NULL
    ALTER TABLE dbo.UserDetails ADD HasParishPortalAccess bit NOT NULL CONSTRAINT DF_UserDetails_HasParishPortalAccess DEFAULT (0);
GO
