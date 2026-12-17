-- No sign-in to the Parish portal for a member under 18 (QA defect DEF-003, owner decision 2026-12-16).
--   Parish.fn_IsUnderAgeMember (new): 1 when the account belongs to a live member (Parish.Member.UserId) whose birth date is less than 18 years before today (UTC).
--     A member without a birth date, and an account that belongs to no member (staff, priests, parish admin), gives 0. It is called once per request with one user id.
--   Parish.usp_Authentication_GetUser version 5: version 4 (script 906) plus the rule: such an account is returned with IsActive = 0 and the new column IsUnderAge = 1,
--     so sign-in, session, role switch, parish switch and the launch from CFR all refuse it.
--   Parish.usp_ModuleRight_GetAccess version 5: version 4 (script 906) plus the rule: no access right, so a session that is already open stops working too.
-- No account is changed or deleted: the same account works again on the member's 18th birthday. The family import has its own rule (script 937).
-- Index: UX_Member_UserId (script 064). Depends on 064 and 906. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER FUNCTION Parish.fn_IsUnderAgeMember (@UserId int)
RETURNS bit
AS
BEGIN
    DECLARE @MinimumAge int = 18;

    RETURN CASE WHEN EXISTS (SELECT 1 FROM Parish.Member AS m
                             WHERE m.UserId = @UserId AND m.IsDeleted = 0 AND m.DateOfBirth > DATEADD(YEAR, -@MinimumAge, CAST(SYSUTCDATETIME() AS date)))
                THEN 1 ELSE 0 END;
END
GO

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

    DECLARE @ClusterFeatureId int = 129, @FamilyTransferFeatureId int = 306, @MyHouseholdFeatureId int = 313;
    DECLARE @Id int, @HomeParishId int, @PrimaryRoleId int, @ActiveRoleId int, @ActiveParishId int, @HomeClusterId int, @IsFamilyHead bit = 0,
            @IsHouseholdHead bit = 0, @IsUnderAge bit;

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

    -- No sign-in for a member under 18: the account reads as not active, and IsUnderAge tells the API why.
    SET @IsUnderAge = Parish.fn_IsUnderAgeMember(@Id);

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

    -- My Household (313) is for the Head of Household only: the user's member in the home parish is the head of the live household its family belongs to.
    IF EXISTS (SELECT 1 FROM Parish.Member AS m
                    INNER JOIN Parish.HouseholdFamily AS hf ON hf.FamilyId = m.FamilyId AND hf.EndedOn IS NULL
                    INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId AND h.ParishId = m.ParishId AND h.IsDeleted = 0 AND h.HeadMemberId = m.Id
               WHERE m.UserId = @Id AND m.ParishId = @HomeParishId AND m.IsDeleted = 0 AND m.IsArchived = 0)
        SET @IsHouseholdHead = 1;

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
           r.Id AS RoleId, r.Name AS RoleName,
           CASE WHEN @IsUnderAge = 1 THEN CAST(0 AS bit) ELSE u.IsActive END AS IsActive, u.IsLocked, @IsUnderAge AS IsUnderAge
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
      AND (f.Id <> @MyHouseholdFeatureId OR @IsHouseholdHead = 1)
      AND (f.RoutePath IS NULL OR COALESCE(pr.AccessRight, dr.AccessRight) IN (1, 2))
    ORDER BY f.SortOrder, f.Id;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ModuleRight_GetAccess
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @FeatureId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ClusterFeatureId int = 129, @FamilyTransferFeatureId int = 306, @MyHouseholdFeatureId int = 313;
    DECLARE @AccessRight tinyint = 0, @HomeParishId int, @HomeClusterId int, @Allowed bit = 0;

    SELECT @HomeParishId = u.ParishId
    FROM dbo.UserDetails AS u
    INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
    WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
      AND (u.HasParishPortalAccess = 1 OR p.AdminUserId = u.Id)
      AND (u.PrimaryRoleId = @RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @RoleId))
      AND Parish.fn_IsUnderAgeMember(u.Id) = 0;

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

        -- My Household (313): only the Head of Household (the user's member in the home parish heads the live household its family belongs to).
        IF @FeatureId = @MyHouseholdFeatureId
           AND NOT EXISTS (SELECT 1 FROM Parish.Member AS m
                                INNER JOIN Parish.HouseholdFamily AS hf ON hf.FamilyId = m.FamilyId AND hf.EndedOn IS NULL
                                INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId AND h.ParishId = m.ParishId AND h.IsDeleted = 0 AND h.HeadMemberId = m.Id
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
