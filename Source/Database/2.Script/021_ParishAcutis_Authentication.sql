-- Sign-in, session menu, access check and password change of the Acutis portal (Doc/Migration/ParishAcutis, phase 0).
-- Replaces the legacy [Acutis].[UserAuthentication], [acutis].[UpdatePassword] (the change branch) and the client-side menu handling.
-- Not carried over on purpose: password decryption in SQL (the hash is verified in C#), different answers for an unknown e-mail and a wrong
-- password, the anonymous change of any user's password, the one-time "transfer" sign-in, and the menu query on a failed sign-in.
-- Depends on: 019_dbo_Role_Acutis.sql, 020_ParishAcutis_ModuleFeature.sql. Safe to run more than once. Run against the CatholicConnect database.
-- Indexes: UX_UserAccount_Email (sign-in look-up), PK_UserAccount, UX_AcutisModuleRight_RoleId_FeatureId (menu, access).
-- Plan checked 2026-11-09: the account look-up (e-mail or id) is an index seek, the role is a key look-up, the menu reads the 9-row feature
-- table and seeks the rights (see .claude/phases/ParishAcutis/phase-0-foundation/TEST.md, case DB-3).

-- ParishAcutis.usp_Authentication_GetUser: one Acutis account with the menu of its role, in two result sets (one round trip).
--   Look-up by @UserId when given (session refresh, password change), otherwise by @Email (sign-in). Only accounts that are not deleted and
--   have the Acutis portal flag are found; IsActive and IsLocked are returned so the service can answer after the password check.
--   Result 1: the account (no row when not found). Result 2: the menu of the account's role: features with Read/Write (1) or Read Only (2),
--   plus the headers and groups (AccessRight 1, no route of their own). No row at all when the account is not found.
CREATE OR ALTER PROCEDURE ParishAcutis.usp_Authentication_GetUser
    @Email  nvarchar(255) = NULL,
    @UserId int           = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Id int, @RoleId int;

    IF @UserId IS NOT NULL
        SELECT @Id = u.Id, @RoleId = u.PrimaryRoleId
        FROM dbo.UserAccount AS u
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.HasAcutisPortalAccess = 1;
    ELSE
        SELECT @Id = u.Id, @RoleId = u.PrimaryRoleId
        FROM dbo.UserAccount AS u
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.HasAcutisPortalAccess = 1;

    SELECT u.Id AS UserId, u.Email, u.FirstName, ISNULL(u.LastName, N'') AS LastName, u.PasswordHash,
           r.Id AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked
    FROM dbo.UserAccount AS u
    INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
    WHERE u.Id = @Id;

    SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder,
           CASE WHEN f.RoutePath IS NULL THEN CAST(1 AS tinyint) ELSE mr.AccessRight END AS AccessRight
    FROM ParishAcutis.ModuleFeature AS f
    LEFT JOIN ParishAcutis.ModuleRight AS mr ON mr.FeatureId = f.Id AND mr.RoleId = @RoleId
    WHERE @Id IS NOT NULL
      AND f.IsActive = 1
      AND (f.RoutePath IS NULL OR mr.AccessRight IN (1, 2))
    ORDER BY f.SortOrder, f.Id;
END
GO

-- ParishAcutis.usp_ModuleRight_GetAccess: the access of the signed-in user to one feature: 1 Read/Write, 2 Read Only, 0 Deny (also when
-- there is no row). Called before every Acutis API action by the access filter. The account is read fresh, not trusted from the token: it
-- must still be active, unlocked, not deleted, hold the Acutis flag and have @RoleId as its role, otherwise the answer is 0.
CREATE OR ALTER PROCEDURE ParishAcutis.usp_ModuleRight_GetAccess
    @UserId    int,
    @RoleId    int,
    @FeatureId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ISNULL((SELECT mr.AccessRight
                   FROM ParishAcutis.ModuleRight AS mr
                   WHERE mr.RoleId = @RoleId AND mr.FeatureId = @FeatureId
                     AND EXISTS (SELECT 1
                                 FROM dbo.UserAccount AS u
                                 WHERE u.Id = @UserId AND u.PrimaryRoleId = @RoleId AND u.HasAcutisPortalAccess = 1
                                   AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0)),
                  CAST(0 AS tinyint)) AS AccessRight;
END
GO

-- ParishAcutis.usp_Authentication_ChangePassword: stores a new password hash for an Acutis account that is not deleted.
-- The service has checked the current password first. Returns RowsAffected (0 = no such account).
CREATE OR ALTER PROCEDURE ParishAcutis.usp_Authentication_ChangePassword
    @UserId       int,
    @PasswordHash varchar(200),
    @UpdatedBy    int
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.UserAccount
    SET PasswordHash = @PasswordHash, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
    WHERE Id = @UserId AND IsDeleted = 0 AND HasAcutisPortalAccess = 1;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO
