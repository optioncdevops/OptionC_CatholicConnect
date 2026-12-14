-- Owner request 2026-12-14: household information in the Member Portal. A member whose family belongs to a household sees the household on the Family Profile;
-- the Head of Household also gets a My Household page with the families of the household and their members (read only).
--
-- Parish.ModuleFeature 313   My Household (/my-household) under 300 My Family; the script stops when 313 belongs to another row. Parish.ModuleRight: role 10
--                            Member Read Only (ParishId NULL). The My Family order becomes 301 Family Profile 1, 313 My Household 2, 304 Certificate
--                            Requests 3, 312 Sacrament Applications 4, 306 Family Transfer 5, 302 Sacramental Records 6.
-- Parish.usp_MyHousehold_Manage  the reads of the Member Portal; @ParishId is the signed-in user's parish, @UserId the user. The caller's member is the live, not
--                            archived Parish.Member of @UserId in @ParishId; its household is the live household of the parish whose current association
--                            (Parish.HouseholdFamily, EndedOn NULL) holds the member's family. The caller is Head of Household when Parish.Household.HeadMemberId
--                            is that member.
--   1 = summary (One)        the household of the caller's family, for any member (Family Profile, feature 301): code, name, Head of Household (shown only
--                            while that member is live, not archived and in a current family of the household, the rule of script 852), the address, the
--                            status, the date the caller's family joined, the counts of current families and members, and IsHead; no row when the
--                            family is in no household
--   2 = families (Two)       first a one-row IsHead flag; then, only for the Head of Household, the current families of the household (bounded per household,
--                            not paged) and the live, not archived members of those families (name, relationship, head flags, status); nothing else of a
--                            member (no date of birth, phone or e-mail) is read
-- Parish.usp_Authentication_GetUser version 4 and Parish.usp_ModuleRight_GetAccess version 4: the text of version 3 (script 881) plus the Head of Household
-- rule of 313 (the sign-in menu leaves it out, GetAccess answers 0 Deny), like the Head of Family rule of 306. A member made Head of Household later sees
-- the menu at the next sign-in.
-- Depends on 852 and 881. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 313)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (313, 300, N'My Household', 2, N'/my-household', NULL, 2, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 313 AND RoutePath = N'/my-household')
    THROW 50004, 'Parish.ModuleFeature 313 is used by another row: choose the next free id for My Household.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, 10, 313, 2
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = 10 AND mr.FeatureId = 313);

UPDATE f
SET f.SortOrder = o.SortOrder
FROM Parish.ModuleFeature AS f
     INNER JOIN (VALUES (301, 1), (313, 2), (304, 3), (312, 4), (306, 5), (302, 6)) AS o (Id, SortOrder) ON o.Id = f.Id
WHERE f.ParentId = 300 AND f.SortOrder <> o.SortOrder;
GO

-- Parish.usp_MyHousehold_Manage: the household reads of the Member Portal.
CREATE OR ALTER PROCEDURE Parish.usp_MyHousehold_Manage
    @ActionId int,
    @ParishId int,
    @UserId   int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @MemberId int, @FamilyId int, @HouseholdId int, @IsHead bit = 0;

    SELECT TOP (1) @MemberId = m.Id, @FamilyId = m.FamilyId
    FROM Parish.Member AS m
    WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
    ORDER BY m.Id;

    SELECT @HouseholdId = h.Id, @IsHead = CASE WHEN h.HeadMemberId = @MemberId THEN 1 ELSE 0 END
    FROM Parish.HouseholdFamily AS hf
         INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId
    WHERE hf.FamilyId = @FamilyId AND hf.EndedOn IS NULL AND h.ParishId = @ParishId AND h.IsDeleted = 0;

    IF @ActionId = 1
    BEGIN
        SELECT h.Id, h.Code, h.Name, hd.HeadName, hd.HeadFamilyName, h.AddressLine1, h.AddressLine2, h.City, s.Name AS StateName, h.ZipCode,
               c.Name AS CountryName, h.IsActive, h.InactiveOn, own.StartedOn AS JoinedOn,
               (SELECT COUNT(1) FROM Parish.HouseholdFamily AS hf WHERE hf.HouseholdId = h.Id AND hf.EndedOn IS NULL) AS FamilyCount,
               (SELECT COUNT(1)
                FROM Parish.HouseholdFamily AS hf
                     INNER JOIN Parish.Member AS m ON m.FamilyId = hf.FamilyId
                WHERE hf.HouseholdId = h.Id AND hf.EndedOn IS NULL AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount,
               @IsHead AS IsHead
        FROM Parish.Household AS h
             INNER JOIN Parish.HouseholdFamily AS own ON own.HouseholdId = h.Id AND own.FamilyId = @FamilyId AND own.EndedOn IS NULL
             LEFT JOIN dbo.State AS s ON s.Id = h.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = h.CountryId
             OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS HeadName, f.Name AS HeadFamilyName
                          FROM Parish.Member AS m
                               INNER JOIN Parish.HouseholdFamily AS hf ON hf.FamilyId = m.FamilyId AND hf.HouseholdId = h.Id AND hf.EndedOn IS NULL
                               INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                          WHERE m.Id = h.HeadMemberId AND m.IsDeleted = 0 AND m.IsArchived = 0) AS hd
        WHERE h.Id = @HouseholdId;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        SELECT @IsHead AS IsHead;

        SELECT f.Id, f.Code, f.Name,
               CASE WHEN fh.Id IS NOT NULL AND fh.IsDeleted = 0 AND fh.IsArchived = 0 AND fh.FamilyId = f.Id THEN LTRIM(RTRIM(fh.LastName + N', ' + fh.FirstName)) END AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount,
               f.IsActive, hf.StartedOn AS JoinedOn,
               CAST(CASE WHEN f.Id = @FamilyId THEN 1 ELSE 0 END AS bit) AS IsOwnFamily
        FROM Parish.HouseholdFamily AS hf
             INNER JOIN Parish.Family AS f ON f.Id = hf.FamilyId
             LEFT JOIN Parish.Member AS fh ON fh.Id = f.HeadMemberId
        WHERE @IsHead = 1 AND hf.HouseholdId = @HouseholdId AND hf.EndedOn IS NULL
        ORDER BY CASE WHEN f.Id = @FamilyId THEN 0 ELSE 1 END, f.Name, f.Id;

        SELECT m.Id, f.Id AS FamilyId, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, r.Name AS RelationshipName,
               CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsFamilyHead,
               CAST(CASE WHEN m.Id = @MemberId THEN 1 ELSE 0 END AS bit) AS IsHouseholdHead, m.IsActive
        FROM Parish.HouseholdFamily AS hf
             INNER JOIN Parish.Family AS f ON f.Id = hf.FamilyId
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
        WHERE @IsHead = 1 AND hf.HouseholdId = @HouseholdId AND hf.EndedOn IS NULL AND m.IsDeleted = 0 AND m.IsArchived = 0
        ORDER BY f.Name, f.Id, CASE WHEN f.HeadMemberId = m.Id THEN 0 ELSE 1 END, m.LastName, m.FirstName, m.Id;
        RETURN;
    END;

    THROW 50001, 'Parish.usp_MyHousehold_Manage: unknown @ActionId.', 1;
END
GO

-- Parish.usp_Authentication_GetUser version 4: version 3 (script 881) plus the Head of Household rule of 313 in the menu.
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
            @IsHouseholdHead bit = 0;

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
      AND (f.Id <> @MyHouseholdFeatureId OR @IsHouseholdHead = 1)
      AND (f.RoutePath IS NULL OR COALESCE(pr.AccessRight, dr.AccessRight) IN (1, 2))
    ORDER BY f.SortOrder, f.Id;
END
GO

-- Parish.usp_ModuleRight_GetAccess version 4: version 3 (script 881) plus the Head of Household rule of 313. 1 Read/Write, 2 Read Only, 0 Deny.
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
