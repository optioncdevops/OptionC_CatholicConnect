-- Sign-in and password change of the Diocese portal with the password encrypted in SQL Server (042_dbo_PasswordEncryption.sql): the password is
-- checked in the database and the procedures never return it, encrypted or not.
-- Replaces the definitions of Diocese.usp_Authentication_GetUser (014_Diocese_Authentication_PortalAccess.sql) and
-- Diocese.usp_Authentication_ChangePassword (009_Diocese_Authentication.sql).
-- The password parameters are copied into local variables before any query uses them, so the cached plans never record a typed password as a
-- sniffed parameter value.
-- Depends on: 014_Diocese_Authentication_PortalAccess.sql, 042_dbo_PasswordEncryption.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_UserDetails_Email (sign-in look-up), PK_UserDetails, UX_ModuleRight_DioceseId_RoleId_FeatureId (menu); unchanged from script 014.

-- Diocese.usp_Authentication_GetUser version 3: one account with its held roles and its menu, in three result sets (one round trip).
--   Look-up by @UserId when given (session, role switch, password change), otherwise by @Email (sign-in). Only accounts that are not deleted, have
--   the Diocese portal flag and belong to a diocese that is not deleted are found.
--   @Password: the password typed on the sign-in form, or NULL. Result 1 carries PasswordMatches = 1 only when the account has a password and it is
--   exactly @Password (dbo.fn_PasswordMatches), so an unknown e-mail, an account without a password and a wrong password look the same to the service.
--   @RoleId: the role to sign in with; it is used only when the account holds it (primary role or dbo.UserRole), otherwise the primary role.
--   Result 1: the account (no row when not found). Result 2: the roles the account holds. Result 3: the menu of the active role in the
--   account's diocese: features with Read/Write (1) or Read Only (2), plus the headers and groups (AccessRight 1, no route of their own).
CREATE OR ALTER PROCEDURE Diocese.usp_Authentication_GetUser
    @Email    nvarchar(255) = NULL,
    @UserId   int           = NULL,
    @RoleId   int           = NULL,
    @Password nvarchar(40)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @Password;

    DECLARE @Id int, @DioceseId int, @PrimaryRoleId int, @ActiveRoleId int;

    IF @UserId IS NOT NULL
        SELECT @Id = u.Id, @DioceseId = u.DioceseId, @PrimaryRoleId = u.PrimaryRoleId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.HasDiocesePortalAccess = 1;
    ELSE
        SELECT @Id = u.Id, @DioceseId = u.DioceseId, @PrimaryRoleId = u.PrimaryRoleId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.HasDiocesePortalAccess = 1;

    SET @ActiveRoleId = @PrimaryRoleId;
    IF @Id IS NOT NULL AND @RoleId IS NOT NULL
       AND (@RoleId = @PrimaryRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = @Id AND ur.RoleId = @RoleId))
        SET @ActiveRoleId = @RoleId;

    SELECT u.Id AS UserId, u.DioceseId, d.Name AS DioceseName, u.Email, u.FirstName, u.LastName,
           dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) AS PasswordMatches,
           r.Id AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked
    FROM dbo.UserDetails AS u
    INNER JOIN dbo.Diocese AS d ON d.Id = u.DioceseId
    INNER JOIN dbo.Role AS r ON r.Id = @ActiveRoleId
    WHERE u.Id = @Id;

    SELECT r.Id AS RoleId, r.Name AS RoleName
    FROM dbo.Role AS r
    WHERE r.IsDeleted = 0
      AND (r.Id = @PrimaryRoleId OR r.Id IN (SELECT ur.RoleId FROM dbo.UserRole AS ur WHERE ur.UserId = @Id))
    ORDER BY r.Name, r.Id;

    SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder,
           CASE WHEN f.RoutePath IS NULL THEN CAST(1 AS tinyint) ELSE mr.AccessRight END AS AccessRight
    FROM Diocese.ModuleFeature AS f
    LEFT JOIN Diocese.ModuleRight AS mr ON mr.FeatureId = f.Id AND mr.DioceseId = @DioceseId AND mr.RoleId = @ActiveRoleId
    WHERE @Id IS NOT NULL
      AND f.IsActive = 1
      AND (f.RoutePath IS NULL OR mr.AccessRight IN (1, 2))
    ORDER BY f.SortOrder, f.Id;
END
GO

-- Diocese.usp_Authentication_ChangePassword version 2: replaces the password of a Diocese portal account that is not deleted, but only when
-- @CurrentPassword is exactly its present password (checked here, in the database). The new password is encrypted with dbo.usp_Password_Encrypt.
-- Returns RowsAffected: 1 changed, 0 not changed (the current password is wrong, or there is no such account; the service has read the account
-- just before, so 0 means a wrong current password).
CREATE OR ALTER PROCEDURE Diocese.usp_Authentication_ChangePassword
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

    UPDATE dbo.UserDetails
    SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
    WHERE Id = @UserId AND IsDeleted = 0 AND HasDiocesePortalAccess = 1
      AND dbo.fn_PasswordMatches(PasswordEncrypted, @GivenPassword) = 1;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO
