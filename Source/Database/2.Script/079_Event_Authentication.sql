-- Sign-in, access check and password change of the Event portal. The password is encrypted and compared in SQL Server
-- (042_dbo_PasswordEncryption.sql); no procedure returns it, encrypted or not. The password parameters are copied into local variables
-- before any query uses them, so the cached plans never record a typed password as a sniffed parameter value.
-- Legacy: the EMS sign-in and [EMS].[GetEMSRoleAndAccess] (E-B.146), the organiser password change (E-A.5). Not carried over: the password
-- returned by the API and compared in the browser, the universal and static-token bypasses, the role taken from the request, the
-- different answers for an unknown e-mail and a wrong password, the password change of any user without the current password.
-- Who may sign in (decision EV1, the tenant is the parish): an account that is not deleted, belongs to a parish that is not deleted, and
-- either has HasEventPortalAccess = 1 or is the administrator of that parish (dbo.Parish.AdminUserId).
-- The effective right of a role on a feature: the row of the parish when there is one, otherwise the default row (ParishId NULL),
-- otherwise Deny.
-- Depends on: 042_dbo_PasswordEncryption.sql, 077_dbo_UserDetails_EventPortalAccess.sql, 078_Event_ModuleFeature.sql.
-- Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_UserDetails_Email (sign-in look-up), PK_UserDetails, PK_Parish, PK_UserRole, UX_ModuleRight_ParishId_RoleId_FeatureId
-- (two seeks per feature: the parish row and the default row). No list, so no paging; the menu is at most the 33 feature rows.
-- Plan check: see .claude/phases/Event/phase-0-foundation/TEST.md.

-- Event.usp_Authentication_GetUser: one account with its held roles and its menu, in three result sets (one round trip).
--   Look-up by @UserId when given (session, role switch, password change), otherwise by @Email (sign-in).
--   @Password: the password typed on the sign-in form, or NULL. Result 1 carries PasswordMatches = 1 only when it is exactly the account's
--   password (dbo.fn_PasswordMatches), so an unknown e-mail and a wrong password look the same to the service.
--   @RoleId: the role to work with; it is used only when the account holds it (primary role or dbo.UserRole), otherwise the primary role.
--   Result 1: the account (no row when not found). Result 2: the roles the account holds. Result 3: the menu of the active role in the
--   account's parish: active pages with Read/Write (1) or Read Only (2), plus the section headers (AccessRight 1, no route).
CREATE OR ALTER PROCEDURE Event.usp_Authentication_GetUser
    @Email    nvarchar(255) = NULL,
    @UserId   int           = NULL,
    @RoleId   int           = NULL,
    @Password nvarchar(40)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @Password;

    DECLARE @Id int, @ParishId int, @PrimaryRoleId int, @ActiveRoleId int;

    IF @UserId IS NOT NULL
        SELECT @Id = u.Id, @ParishId = u.ParishId, @PrimaryRoleId = u.PrimaryRoleId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND (u.HasEventPortalAccess = 1 OR p.AdminUserId = u.Id);
    ELSE
        SELECT @Id = u.Id, @ParishId = u.ParishId, @PrimaryRoleId = u.PrimaryRoleId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND (u.HasEventPortalAccess = 1 OR p.AdminUserId = u.Id);

    SET @ActiveRoleId = @PrimaryRoleId;
    IF @Id IS NOT NULL AND @RoleId IS NOT NULL
       AND (@RoleId = @PrimaryRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = @Id AND ur.RoleId = @RoleId))
        SET @ActiveRoleId = @RoleId;

    SELECT u.Id AS UserId, p.DioceseId, d.Name AS DioceseName, p.Id AS ParishId, p.Name AS ParishName, u.Email, u.FirstName,
           ISNULL(u.LastName, N'') AS LastName,
           dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) AS PasswordMatches,
           r.Id AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked
    FROM dbo.UserDetails AS u
    INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId
    INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
    INNER JOIN dbo.Role AS r ON r.Id = @ActiveRoleId
    WHERE u.Id = @Id;

    SELECT r.Id AS RoleId, r.Name AS RoleName
    FROM dbo.Role AS r
    WHERE r.IsDeleted = 0
      AND (r.Id = @PrimaryRoleId OR r.Id IN (SELECT ur.RoleId FROM dbo.UserRole AS ur WHERE ur.UserId = @Id))
    ORDER BY r.Name, r.Id;

    SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder,
           CASE WHEN f.RoutePath IS NULL THEN CAST(1 AS tinyint) ELSE COALESCE(pr.AccessRight, dr.AccessRight) END AS AccessRight
    FROM Event.ModuleFeature AS f
    LEFT JOIN Event.ModuleRight AS pr ON pr.FeatureId = f.Id AND pr.ParishId = @ParishId AND pr.RoleId = @ActiveRoleId
    LEFT JOIN Event.ModuleRight AS dr ON dr.FeatureId = f.Id AND dr.ParishId IS NULL AND dr.RoleId = @ActiveRoleId
    WHERE @Id IS NOT NULL
      AND f.IsActive = 1
      AND (f.RoutePath IS NULL OR COALESCE(pr.AccessRight, dr.AccessRight) IN (1, 2))
    ORDER BY f.SortOrder, f.Id;
END
GO

-- Event.usp_ModuleRight_GetAccess: the access of the signed-in user to one feature: 1 Read/Write, 2 Read Only, 0 Deny (also when there
-- is no right row). Called before every Event API action by the access filter. The account is read fresh, not trusted from the token: it
-- must still be active, unlocked, not deleted, in @ParishId (a parish that is not deleted), allowed to use the Event portal, and hold
-- @RoleId (primary role or dbo.UserRole); otherwise the answer is 0.
CREATE OR ALTER PROCEDURE Event.usp_ModuleRight_GetAccess
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @FeatureId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @AccessRight tinyint;
    SET @AccessRight = 0;

    IF EXISTS (SELECT 1
               FROM dbo.UserDetails AS u
               INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
               WHERE u.Id = @UserId AND u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
                 AND (u.HasEventPortalAccess = 1 OR p.AdminUserId = u.Id)
                 AND (u.PrimaryRoleId = @RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @RoleId)))
        SELECT @AccessRight = COALESCE(
                   (SELECT pr.AccessRight FROM Event.ModuleRight AS pr WHERE pr.ParishId = @ParishId AND pr.RoleId = @RoleId AND pr.FeatureId = @FeatureId),
                   (SELECT dr.AccessRight FROM Event.ModuleRight AS dr WHERE dr.ParishId IS NULL AND dr.RoleId = @RoleId AND dr.FeatureId = @FeatureId),
                   0);

    SELECT @AccessRight AS AccessRight;
END
GO

-- Event.usp_Authentication_ChangePassword: replaces the password of an Event portal account that is not deleted, but only when
-- @CurrentPassword is exactly its present password (checked here, in the database). The new password is encrypted with
-- dbo.usp_Password_Encrypt. Returns RowsAffected: 1 changed, 0 not changed (the current password is wrong, or there is no such account;
-- the service has read the account just before, so 0 means a wrong current password).
CREATE OR ALTER PROCEDURE Event.usp_Authentication_ChangePassword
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

    UPDATE u
    SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
    FROM dbo.UserDetails AS u
    INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
    WHERE u.Id = @UserId AND u.IsDeleted = 0 AND (u.HasEventPortalAccess = 1 OR p.AdminUserId = u.Id)
      AND dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) = 1;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO
