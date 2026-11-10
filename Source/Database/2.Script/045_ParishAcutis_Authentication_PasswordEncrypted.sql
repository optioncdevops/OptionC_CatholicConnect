-- Sign-in and password change of the Acutis portal with the password encrypted in SQL Server (042_dbo_PasswordEncryption.sql): the password is
-- checked in the database and the procedures never return it, encrypted or not.
-- Replaces the definitions of ParishAcutis.usp_Authentication_GetUser and ParishAcutis.usp_Authentication_ChangePassword (021_ParishAcutis_Authentication.sql).
-- The password parameters are copied into local variables before any query uses them, so the cached plans never record a typed password as a
-- sniffed parameter value.
-- Depends on: 021_ParishAcutis_Authentication.sql, 042_dbo_PasswordEncryption.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_UserAccount_Email (sign-in look-up), PK_UserAccount, UX_AcutisModuleRight_RoleId_FeatureId (menu); unchanged from script 021.

-- ParishAcutis.usp_Authentication_GetUser version 2: one Acutis account with the menu of its role, in two result sets (one round trip).
--   Look-up by @UserId when given (session refresh, password change), otherwise by @Email (sign-in). Only accounts that are not deleted and
--   have the Acutis portal flag are found.
--   @Password: the password typed on the sign-in form, or NULL. Result 1 carries PasswordMatches = 1 only when the account has a password and it is
--   exactly @Password (dbo.fn_PasswordMatches), so an unknown e-mail, an account without a password and a wrong password look the same to the service.
--   Result 1: the account (no row when not found). Result 2: the menu of the account's role: features with Read/Write (1) or Read Only (2),
--   plus the headers and groups (AccessRight 1, no route of their own). No row at all when the account is not found.
CREATE OR ALTER PROCEDURE ParishAcutis.usp_Authentication_GetUser
    @Email    nvarchar(255) = NULL,
    @UserId   int           = NULL,
    @Password nvarchar(40)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @Password;

    DECLARE @Id int, @RoleId int;

    IF @UserId IS NOT NULL
        SELECT @Id = u.Id, @RoleId = u.PrimaryRoleId
        FROM dbo.UserAccount AS u
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.HasAcutisPortalAccess = 1;
    ELSE
        SELECT @Id = u.Id, @RoleId = u.PrimaryRoleId
        FROM dbo.UserAccount AS u
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.HasAcutisPortalAccess = 1;

    SELECT u.Id AS UserId, u.Email, u.FirstName, ISNULL(u.LastName, N'') AS LastName,
           dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) AS PasswordMatches,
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

-- ParishAcutis.usp_Authentication_ChangePassword version 2: replaces the password of an Acutis account that is not deleted, but only when
-- @CurrentPassword is exactly its present password (checked here, in the database). The new password is encrypted with dbo.usp_Password_Encrypt.
-- Returns RowsAffected: 1 changed, 0 not changed (the current password is wrong, or there is no such account; the service has read the account
-- just before, so 0 means a wrong current password).
CREATE OR ALTER PROCEDURE ParishAcutis.usp_Authentication_ChangePassword
    @UserId          int,
    @CurrentPassword nvarchar(40),
    @NewPassword     nvarchar(40),
    @UpdatedBy       int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40), @PasswordEncrypted varbinary(512);
    SET @GivenPassword = @CurrentPassword;
    EXEC dbo.usp_Password_Encrypt @Password = @NewPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

    UPDATE dbo.UserAccount
    SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
    WHERE Id = @UserId AND IsDeleted = 0 AND HasAcutisPortalAccess = 1
      AND dbo.fn_PasswordMatches(PasswordEncrypted, @GivenPassword) = 1;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO
