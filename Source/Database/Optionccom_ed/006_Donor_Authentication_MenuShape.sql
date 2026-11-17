-- Donor.usp_Authentication_GetUser version 2: the menu (result 4) uses the shared frontend's menu meaning (Donor phase 0 verification,
-- 2026-11-14). Version 1 (script 005) sent Kind 0 group / 1 page and AccessRight 2, but the shared app reads Kind 0 section header,
-- 1 top item (a link, or a group when it has no route), 2 child of a group, and AccessRight 1 Read/Write, 2 Read Only
-- (src/app/types/session.ts). Now: Kind 1 for a top entry (M_P_Id = 0), 2 for a child; AccessRight 1 for every entry (the menu is per role,
-- so a role that sees an entry may use it). Results 1 to 3 and every rule of version 1 are unchanged (see the header of 005).
-- Depends on: 005_Donor_Authentication.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

CREATE OR ALTER PROCEDURE Donor.usp_Authentication_GetUser
    @Email    varchar(50)  = NULL,
    @Password nvarchar(50) = NULL,
    @UserId   int          = NULL,
    @OrgId    int          = NULL,
    @RoleId   int          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(50);
    SET @GivenPassword = @Password;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Id int, @PasswordMatches bit, @IsDeactivated bit, @ActiveRoleId int, @ActiveOrgId int, @AdminOrgCount int, @RequiresOrganization bit;
    DECLARE @Membership TABLE (OrgId int NOT NULL, RoleId int NOT NULL, IsHome bit NOT NULL, IsDMSAccess bit NOT NULL, IsActive bit NOT NULL, OrganizationName varchar(250) NOT NULL);
    DECLARE @Role TABLE (RoleId int NOT NULL PRIMARY KEY);
    DECLARE @RoleName TABLE (RoleId int NOT NULL PRIMARY KEY, RoleName varchar(20) NOT NULL);

    INSERT INTO @RoleName (RoleId, RoleName) VALUES (1, 'Super Admin'), (2, 'Admin'), (3, 'Donor');
    SET @ActiveOrgId = 0;
    SET @RequiresOrganization = 0;

    IF @UserId IS NOT NULL
        SELECT @Id = u.UserId, @PasswordMatches = CAST(0 AS bit)
        FROM dbo.UserDetails AS u
        WHERE u.UserId = @UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL);
    ELSE
        SELECT TOP (1) @Id = u.UserId, @PasswordMatches = dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword)
        FROM dbo.UserDetails AS u
        WHERE u.Email = @Email AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
        ORDER BY dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) DESC, u.UserId;

    INSERT INTO @Membership (OrgId, RoleId, IsHome, IsDMSAccess, IsActive, OrganizationName)
    SELECT m.OrgId, m.RoleId, m.IsHome, m.IsDMSAccess, m.IsActive, m.OrganizationName
    FROM Donor.fn_UserMembership(@Id, @Today) AS m;

    SET @IsDeactivated = CASE WHEN EXISTS (SELECT 1 FROM @Membership WHERE IsDMSAccess = 1) THEN 0 ELSE 1 END;

    IF @Id IS NOT NULL AND @IsDeactivated = 0
        INSERT INTO @Role (RoleId)
        SELECT 1 WHERE EXISTS (SELECT 1 FROM @Membership WHERE RoleId = 1)
        UNION ALL
        SELECT 2 WHERE EXISTS (SELECT 1 FROM @Membership WHERE RoleId = 2 AND IsActive = 1)
        UNION ALL
        SELECT 3 WHERE EXISTS (SELECT 1 FROM @Membership WHERE IsActive = 1);

    SET @ActiveRoleId = CASE WHEN EXISTS (SELECT 1 FROM @Role WHERE RoleId = @RoleId) THEN @RoleId ELSE (SELECT MIN(RoleId) FROM @Role) END;

    IF @ActiveRoleId = 2
    BEGIN
        SELECT @AdminOrgCount = COUNT(DISTINCT OrgId) FROM @Membership WHERE RoleId = 2 AND IsActive = 1;

        IF EXISTS (SELECT 1 FROM @Membership WHERE RoleId = 2 AND IsActive = 1 AND OrgId = @OrgId)
            SET @ActiveOrgId = @OrgId;
        ELSE IF @AdminOrgCount = 1
            SELECT @ActiveOrgId = MIN(OrgId) FROM @Membership WHERE RoleId = 2 AND IsActive = 1;
        ELSE
            SET @RequiresOrganization = 1;
    END
    ELSE IF @ActiveRoleId = 3
    BEGIN
        SELECT @ActiveOrgId = MIN(OrgId) FROM @Membership WHERE IsHome = 1 AND IsActive = 1;

        IF @ActiveOrgId IS NULL
            SELECT @ActiveOrgId = MIN(OrgId) FROM @Membership WHERE IsActive = 1;
    END;

    IF @UserId IS NULL AND @PasswordMatches = 1 AND @ActiveRoleId IS NOT NULL
        UPDATE dbo.UserDetails
        SET LastLoginDate = GETDATE(), JoinedDate = ISNULL(JoinedDate, GETDATE())
        WHERE UserId = @Id;

    SELECT u.UserId, u.Email, u.FirstName, ISNULL(u.LastName, '') AS LastName,
           ISNULL(@ActiveRoleId, 0) AS RoleId, ISNULL(n.RoleName, '') AS RoleName,
           ISNULL(@ActiveOrgId, 0) AS OrganizationId,
           ISNULL((SELECT TOP (1) m.OrganizationName FROM @Membership AS m WHERE m.OrgId = @ActiveOrgId), '') AS OrganizationName,
           @PasswordMatches AS PasswordMatches, @IsDeactivated AS IsDeactivated,
           CAST(CASE WHEN @ActiveRoleId IS NULL THEN 0 ELSE 1 END AS bit) AS CanSignIn, @RequiresOrganization AS RequiresOrganization
    FROM dbo.UserDetails AS u
    LEFT JOIN @RoleName AS n ON n.RoleId = @ActiveRoleId
    WHERE u.UserId = @Id;

    SELECT r.RoleId, n.RoleName
    FROM @Role AS r
    INNER JOIN @RoleName AS n ON n.RoleId = r.RoleId
    ORDER BY r.RoleId;

    SELECT m.OrgId AS OrganizationId, m.OrganizationName
    FROM @Membership AS m
    WHERE @RequiresOrganization = 1 AND m.RoleId = 2 AND m.IsActive = 1
    GROUP BY m.OrgId, m.OrganizationName
    ORDER BY m.OrganizationName, m.OrgId;

    SELECT ml.Menu_Id AS FeatureId, NULLIF(ml.M_P_Id, 0) AS ParentId, ml.Menu_Name AS Title,
           CAST(CASE WHEN ISNULL(ml.M_P_Id, 0) = 0 THEN 1 ELSE 2 END AS tinyint) AS Kind, NULLIF(ml.Routing, '') AS RoutePath, ml.Icons AS Icon,
           ml.Menu_Id AS SortOrder, CAST(1 AS tinyint) AS AccessRight
    FROM Donor.Menu_List AS ml
    WHERE @ActiveRoleId IS NOT NULL AND @RequiresOrganization = 0
      AND ml.RoleId = @ActiveRoleId AND ml.IsDeleted = 0 AND ml.Live_Flag = 1
    ORDER BY ml.Menu_Id;
END
GO
