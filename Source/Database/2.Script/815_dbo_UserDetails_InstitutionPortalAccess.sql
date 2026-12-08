-- =============================================================================================================
-- Script      : 815_dbo_UserDetails_InstitutionPortalAccess.sql
-- Database    : optionccom_parish
-- Schema      : dbo
-- Purpose     : Institutions, phase IN2 (Doc/Migration/Institution/README.md section 5.3, decisions IN2, IN19): dbo.UserDetails.HasInstitutionPortalAccess, the
--               account may sign in to the Institution portal (the Institution service, port 5091, its own token audience). Same pattern as
--               HasCongregationPortalAccess (350), HasParishPortalAccess (053) and HasEventPortalAccess (077). It is 0 for every existing account.
--               Set to 1 by Institution.usp_Invitation_Manage (822): a new institution account gets it with no diocese, no parish and no other portal flag (so it
--               cannot sign in to a staff portal); an e-mail that already has a live account gets it on that account (IN19: one e-mail, one account). Which
--               institutions the account opens, and with which role, is in Institution.InstitutionUser (816).
-- Indexes     : none new: the sign-in reads the account through UX_UserDetails_Email or PK_UserDetails.
-- Depends on  : 005_dbo_UserDetails.sql.
-- Re-runnable : yes (guarded ALTER TABLE). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-01, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF COL_LENGTH(N'dbo.UserDetails', N'HasInstitutionPortalAccess') IS NULL
    ALTER TABLE dbo.UserDetails ADD HasInstitutionPortalAccess bit NOT NULL CONSTRAINT DF_UserDetails_HasInstitutionPortalAccess DEFAULT (0);
GO
