-- Religious Congregations, phase RC6 (Doc/Migration/ReligiousCongregation/README.md section 10, decisions RC15 to RC17): dbo.UserDetails.HasCongregationPortalAccess, the account may
-- sign in to the Congregation portal (the Diocese service's second JWT scheme "Congregation"). Same pattern as HasParishPortalAccess (053) and HasEventPortalAccess (077).
-- It is 0 for every existing account. A congregation account is created with 1 by dbo.usp_CongregationUser_Manage (script 353) and has no diocese, no parish and no
-- HasDiocesePortalAccess / HasParishPortalAccess, so it cannot sign in to any staff portal; its portal role, congregation, province and house are in dbo.CongregationUser (351).
-- No new index: the sign-in reads the account through UX_UserDetails_Email or PK_UserDetails.
-- Depends on: 005_dbo_UserDetails.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

IF COL_LENGTH(N'dbo.UserDetails', N'HasCongregationPortalAccess') IS NULL
    ALTER TABLE dbo.UserDetails ADD HasCongregationPortalAccess bit NOT NULL CONSTRAINT DF_UserDetails_HasCongregationPortalAccess DEFAULT (0);
GO
