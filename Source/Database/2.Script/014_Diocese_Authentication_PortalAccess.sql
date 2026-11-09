-- Sign-in and access check of the Diocese portal, now limited to accounts with dbo.UserAccount.HasDiocesePortalAccess = 1 (the legacy
-- IsFromDiocese rule). A parish administrator account (created by the Parish screen) is not found by the Diocese sign-in, so it gets the
-- same "Invalid Email Or Password." answer as an unknown e-mail, and has no access to any Diocese feature even with a token.
-- Replaces the definitions of Diocese.usp_Authentication_GetUser and Diocese.usp_ModuleRight_GetAccess in 009_Diocese_Authentication.sql.
-- Depends on: 012_dbo_UserAccount_PortalAccess.sql. Safe to run more than once. Run against the CatholicConnect database.

-- Diocese.usp_Authentication_GetUser: one account with its held roles and its menu, in three result sets (one round trip).
--   Look-up by @UserId when given (role switch, password change), otherwise by @Email (sign-in). Only accounts that are not deleted and
--   belong to a diocese that is not deleted are found; IsActive and IsLocked are returned so the service can answer after the password check.
--   @RoleId: the role to sign in with; it is used only when the account holds it (primary role or dbo.UserRole), otherwise the primary role.
--   Result 1: the account (no row when not found). Result 2: the roles the account holds. Result 3: the menu of the active role in the
--   account's diocese: features with Read/Write (1) or Read Only (2), plus the headers and groups (AccessRight 1, no route of their own).
CREATE OR ALTER PROCEDURE Diocese.usp_Authentication_GetUser
    @Email  nvarchar(255) = NULL,
    @UserId int           = NULL,
    @RoleId int           = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Id int, @DioceseId int, @PrimaryRoleId int, @ActiveRoleId int;

    IF @UserId IS NOT NULL
        SELECT @Id = u.Id, @DioceseId = u.DioceseId, @PrimaryRoleId = u.PrimaryRoleId
        FROM dbo.UserAccount AS u
        INNER JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.HasDiocesePortalAccess = 1;
    ELSE
        SELECT @Id = u.Id, @DioceseId = u.DioceseId, @PrimaryRoleId = u.PrimaryRoleId
        FROM dbo.UserAccount AS u
        INNER JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.HasDiocesePortalAccess = 1;

    SET @ActiveRoleId = @PrimaryRoleId;
    IF @Id IS NOT NULL AND @RoleId IS NOT NULL
       AND (@RoleId = @PrimaryRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = @Id AND ur.RoleId = @RoleId))
        SET @ActiveRoleId = @RoleId;

    SELECT u.Id AS UserId, u.DioceseId, d.Name AS DioceseName, u.Email, u.FirstName, u.LastName, u.PasswordHash,
           r.Id AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked
    FROM dbo.UserAccount AS u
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

-- Diocese.usp_ModuleRight_GetAccess: the access of the signed-in user to one feature: 1 Read/Write, 2 Read Only, 0 Deny (also when there
-- is no row). Called before every Diocese API action by the access filter. The account is read fresh, not trusted from the token: it must
-- still be active, unlocked, not deleted, in @DioceseId and hold @RoleId (primary role or dbo.UserRole), otherwise the answer is 0.
CREATE OR ALTER PROCEDURE Diocese.usp_ModuleRight_GetAccess
    @DioceseId int,
    @UserId    int,
    @RoleId    int,
    @FeatureId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ISNULL((SELECT mr.AccessRight
                   FROM Diocese.ModuleRight AS mr
                   WHERE mr.DioceseId = @DioceseId AND mr.RoleId = @RoleId AND mr.FeatureId = @FeatureId
                     AND EXISTS (SELECT 1
                                 FROM dbo.UserAccount AS u
                                 WHERE u.Id = @UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasDiocesePortalAccess = 1
                                   AND (u.PrimaryRoleId = @RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @RoleId)))),
                  CAST(0 AS tinyint)) AS AccessRight;
END
GO

