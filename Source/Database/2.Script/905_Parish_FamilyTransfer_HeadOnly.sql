-- Owner request 2026-12-14: the Family Transfer page of the Member Portal (Parish.ModuleFeature 306 /family-transfer, under 300 My Family) is for the
-- Head of Family only, not for every member of role 10. A right is per role, so the rule is per person, like Cluster Dashboard (129) in script 856:
--   1 Parish.usp_Authentication_GetUser version 3: the sign-in menu leaves out 306 unless the user's member in the home parish (Parish.Member.UserId, live,
--     not archived) is Parish.Family.HeadMemberId of a live family. A member made head later sees it at the next sign-in.
--   2 Parish.usp_ModuleRight_GetAccess version 3: the same rule answers 0 (Deny) for 306, so FeatureAccessFilter refuses every MyFamilyTransferController
--     action of a non-head with 403 (the request itself was already head-only in Parish.usp_FamilyTransferRequest_Manage, script 855).
-- Everything else is the text of version 2 (script 856) unchanged. The rights rows of 306 (role 10 Member) are not changed. Staff see the Family Transfers
-- tab of Families through feature 307, which this rule does not touch.
-- Depends on 855 and 856. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

-- Parish.usp_Authentication_GetUser version 3: version 2 (script 856) plus the Head of Family rule of 306 in the menu.
CREATE OR ALTER PROCEDURE Parish.usp_Authentication_GetUser
    @Email    nvarchar(255) = NULL,
    @UserId   int           = NULL,
    @RoleId   int           = NULL,
    @Password nvarchar(40)  = NULL,
    @ParishId int           = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @Password;

    DECLARE @ClusterFeatureId int = 129, @FamilyTransferFeatureId int = 306;
    DECLARE @Id int, @HomeParishId int, @PrimaryRoleId int, @ActiveRoleId int, @ActiveParishId int, @HomeClusterId int, @IsFamilyHead bit = 0;

    IF @UserId IS NOT NULL
        SELECT @Id = u.Id, @HomeParishId = u.ParishId, @PrimaryRoleId = u.PrimaryRoleId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND (u.HasParishPortalAccess = 1 OR p.AdminUserId = u.Id);
    ELSE
        SELECT @Id = u.Id, @HomeParishId = u.ParishId, @PrimaryRoleId = u.PrimaryRoleId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND (u.HasParishPortalAccess = 1 OR p.AdminUserId = u.Id);

    SET @ActiveRoleId = @PrimaryRoleId;
    IF @Id IS NOT NULL AND @RoleId IS NOT NULL
       AND (@RoleId = @PrimaryRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = @Id AND ur.RoleId = @RoleId))
        SET @ActiveRoleId = @RoleId;

    SELECT @HomeClusterId = c.Id
    FROM dbo.ClusterParish AS cp
    INNER JOIN dbo.Cluster AS c ON c.Id = cp.ClusterId AND c.IsDeleted = 0
    WHERE cp.ParishId = @HomeParishId;

    -- Family Transfer (306) is for the Head of Family only: the user's member in the home parish heads a live family (the rule of script 855).
    IF EXISTS (SELECT 1 FROM Parish.Member AS m INNER JOIN Parish.Family AS fa ON fa.Id = m.FamilyId AND fa.IsDeleted = 0 AND fa.HeadMemberId = m.Id
               WHERE m.UserId = @Id AND m.ParishId = @HomeParishId AND m.IsDeleted = 0 AND m.IsArchived = 0)
        SET @IsFamilyHead = 1;

    SET @ActiveParishId = @HomeParishId;
    IF @Id IS NOT NULL AND @ParishId > 0 AND @ParishId <> @HomeParishId AND @HomeClusterId IS NOT NULL
       AND EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId AND p.IsDeleted = 0
                   WHERE cp.ClusterId = @HomeClusterId AND cp.ParishId = @ParishId)
       AND COALESCE((SELECT pr.AccessRight FROM Parish.ModuleRight AS pr WHERE pr.ParishId = @HomeParishId AND pr.RoleId = @ActiveRoleId AND pr.FeatureId = @ClusterFeatureId),
                    (SELECT dr.AccessRight FROM Parish.ModuleRight AS dr WHERE dr.ParishId IS NULL AND dr.RoleId = @ActiveRoleId AND dr.FeatureId = @ClusterFeatureId),
                    0) = 1
        SET @ActiveParishId = @ParishId;

    SELECT u.Id AS UserId, p.DioceseId, d.Name AS DioceseName, p.Id AS ParishId, p.Name AS ParishName, u.Email, u.FirstName,
           ISNULL(u.LastName, N'') AS LastName,
           dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) AS PasswordMatches,
           r.Id AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked
    FROM dbo.UserDetails AS u
    INNER JOIN dbo.Parish AS p ON p.Id = @ActiveParishId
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
    FROM Parish.ModuleFeature AS f
    LEFT JOIN Parish.ModuleRight AS pr ON pr.FeatureId = f.Id AND pr.ParishId = @HomeParishId AND pr.RoleId = @ActiveRoleId
    LEFT JOIN Parish.ModuleRight AS dr ON dr.FeatureId = f.Id AND dr.ParishId IS NULL AND dr.RoleId = @ActiveRoleId
    WHERE @Id IS NOT NULL
      AND f.IsActive = 1
      AND (f.Id <> @ClusterFeatureId OR @HomeClusterId IS NOT NULL)
      AND (f.Id <> @FamilyTransferFeatureId OR @IsFamilyHead = 1)
      AND (f.RoutePath IS NULL OR COALESCE(pr.AccessRight, dr.AccessRight) IN (1, 2))
    ORDER BY f.SortOrder, f.Id;
END
GO

-- Parish.usp_ModuleRight_GetAccess version 3: version 2 (script 856) plus the Head of Family rule of 306. 1 Read/Write, 2 Read Only, 0 Deny.
CREATE OR ALTER PROCEDURE Parish.usp_ModuleRight_GetAccess
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @FeatureId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ClusterFeatureId int = 129, @FamilyTransferFeatureId int = 306;
    DECLARE @AccessRight tinyint = 0, @HomeParishId int, @HomeClusterId int, @Allowed bit = 0;

    SELECT @HomeParishId = u.ParishId
    FROM dbo.UserDetails AS u
    INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
    WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
      AND (u.HasParishPortalAccess = 1 OR p.AdminUserId = u.Id)
      AND (u.PrimaryRoleId = @RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @RoleId));

    IF @HomeParishId IS NOT NULL
    BEGIN
        SELECT @HomeClusterId = c.Id
        FROM dbo.ClusterParish AS cp
        INNER JOIN dbo.Cluster AS c ON c.Id = cp.ClusterId AND c.IsDeleted = 0
        WHERE cp.ParishId = @HomeParishId;

        IF @ParishId = @HomeParishId
            SET @Allowed = 1;
        ELSE IF @HomeClusterId IS NOT NULL
             AND EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId AND p.IsDeleted = 0
                         WHERE cp.ClusterId = @HomeClusterId AND cp.ParishId = @ParishId)
             AND COALESCE((SELECT pr.AccessRight FROM Parish.ModuleRight AS pr WHERE pr.ParishId = @HomeParishId AND pr.RoleId = @RoleId AND pr.FeatureId = @ClusterFeatureId),
                          (SELECT dr.AccessRight FROM Parish.ModuleRight AS dr WHERE dr.ParishId IS NULL AND dr.RoleId = @RoleId AND dr.FeatureId = @ClusterFeatureId),
                          0) = 1
            SET @Allowed = 1;

        IF @FeatureId = @ClusterFeatureId AND @HomeClusterId IS NULL
            SET @Allowed = 0;

        -- Family Transfer (306): only the Head of Family (the user's member in the home parish heads a live family).
        IF @FeatureId = @FamilyTransferFeatureId
           AND NOT EXISTS (SELECT 1 FROM Parish.Member AS m INNER JOIN Parish.Family AS fa ON fa.Id = m.FamilyId AND fa.IsDeleted = 0 AND fa.HeadMemberId = m.Id
                           WHERE m.UserId = @UserId AND m.ParishId = @HomeParishId AND m.IsDeleted = 0 AND m.IsArchived = 0)
            SET @Allowed = 0;
    END

    IF @Allowed = 1
        SELECT @AccessRight = COALESCE(
                   (SELECT pr.AccessRight FROM Parish.ModuleRight AS pr WHERE pr.ParishId = @HomeParishId AND pr.RoleId = @RoleId AND pr.FeatureId = @FeatureId),
                   (SELECT dr.AccessRight FROM Parish.ModuleRight AS dr WHERE dr.ParishId IS NULL AND dr.RoleId = @RoleId AND dr.FeatureId = @FeatureId),
                   0);

    SELECT @AccessRight AS AccessRight;
END
GO
