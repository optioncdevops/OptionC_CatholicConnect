-- Sign-in, session menu, access check and password change of the Acutis portal (Doc/Migration/ParishAcutis, phase 0).
-- Replaces the legacy [Acutis].[UserAuthentication], [acutis].[UpdatePassword] (the change branch) and the client-side menu handling.
-- Not carried over on purpose: password decryption in SQL (the hash is verified in C#), different answers for an unknown e-mail and a wrong
-- password, the anonymous change of any user's password, the one-time "transfer" sign-in, and the menu query on a failed sign-in.
-- Depends on: 019_dbo_Role_Acutis.sql, 020_ParishAcutis_ModuleFeature.sql. Safe to run more than once. Run against the CatholicConnect database.
-- Indexes: UX_UserDetails_Email (sign-in look-up), PK_UserDetails, UX_AcutisModuleRight_RoleId_FeatureId (menu, access).
-- Plan checked 2026-11-09: the account look-up (e-mail or id) is an index seek, the role is a key look-up, the menu reads the 9-row feature
-- table and seeks the rights (see .claude/phases/ParishAcutis/phase-0-foundation/TEST.md, case DB-3).

-- ParishAcutis.usp_Authentication_GetUser: one Acutis account with the menu of its role, in two result sets (one round trip).
--   Look-up by @UserId when given (session refresh, password change), otherwise by @Email (sign-in). Only accounts that are not deleted and
--   have the Acutis portal flag are found; IsActive and IsLocked are returned so the service can answer after the password check.
--   Result 1: the account (no row when not found). Result 2: the menu of the account's role: features with Read/Write (1) or Read Only (2),
--   plus the headers and groups (AccessRight 1, no route of their own). No row at all when the account is not found.
-- The text of this version of ParishAcutis.usp_Authentication_GetUser was removed on 2026-11-11: it named dbo.UserDetails.PasswordHash, which script 050 drops, so it could no longer be created. The current version is script 045; the removed text is in the git history.

-- ParishAcutis.usp_ModuleRight_GetAccess: the access of the signed-in user to one feature: 1 Read/Write, 2 Read Only, 0 Deny (also when
-- there is no row). Called before every Acutis API action by the access filter. The account is read fresh, not trusted from the token: it
-- must still be active, unlocked, not deleted, hold the Acutis flag and have @RoleId as its role, otherwise the answer is 0.
-- The text of this version of ParishAcutis.usp_ModuleRight_GetAccess was removed on 2026-11-11: it read the Acutis users from dbo.UserDetails (HasAcutisPortalAccess) and their roles from dbo.Role, which script 051 moves to ParishAcutis.UserDetails and ParishAcutis.Role. The current version is script 051; the removed text is in the git history.

-- ParishAcutis.usp_Authentication_ChangePassword: stores a new password hash for an Acutis account that is not deleted.
-- The service has checked the current password first. Returns RowsAffected (0 = no such account).
-- The text of this version of ParishAcutis.usp_Authentication_ChangePassword was removed on 2026-11-11: it named dbo.UserDetails.PasswordHash, which script 050 drops, so it could no longer be created. The current version is script 045; the removed text is in the git history.
