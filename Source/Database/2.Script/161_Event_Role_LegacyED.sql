-- Event: roles of the staff (owner request 2026-11-25: "the user rights is there, the role is there, but the role adding page is not available and the user creating page has no role").
-- Until now the portal knew ONE role, 2 "Event Manager" (script 160 header). This script gives each organisation its own roles: a Roles page (add, rename, delete) and a Role on the
-- staff user (add and edit). The rights of a role are set on the Role Rights page of script 160. Run ONLY against optionccom_ed, after 104, 130 and 160, and again after every run of
-- 104, 130 or 160 (each re-creates a procedure or function changed here). Run with sqlcmd -C -I -b -d optionccom_ed. Safe to run more than once. NOT APPLIED: written only.
--
-- A role is a row of Event.Role. The built-in role 2 "Event Manager" (ParishId NULL, IsBuiltIn = 1) belongs to every organisation and cannot be renamed or deleted; a role an organiser
-- adds has ParishId = the organisation (the tenant slot of the API) and an id from 1000 up, so it never meets a legacy EMSRoleId. The role of a staff member is dbo.UserDetails.EMSRoleId
-- (home organisation) or dbo.Ref_EventManagerDetails.EMSRoleId (member of another organisation), as before; the account is staff, and may sign in, when that id is a live role of the
-- organisation. The legacy EMS portal still admits only role 2, so a custom role changes nothing there.
--
-- Rights of a custom role: a page with no Event.ModuleRight row is None (0) for a custom role and Read/Write (1) for role 2, as before. So a new role sees no page until the organiser
-- sets its rights on Role Rights. The role of the signed-in user is the one of the active membership; sign-in, the access check and the menu use it.
--
-- Objects:
--   Event.Role                          the table: RoleId (identity from 1000), ParishId (NULL = built-in), RoleName, IsBuiltIn, IsDeleted, CreatedBy, CreatedDate, ModifiedDate.
--                                       Unique filtered index (ParishId, RoleName) of the live roles; the built-in row 2 is inserted with IDENTITY_INSERT.
--   Event.fn_OrganizationRole(@OrgId)   the live roles of one organisation: the built-in role and its own (RoleId, RoleName, IsBuiltIn).
--   Event.fn_UserMembership             re-created (104): any live role of the organisation, and two new columns RoleId, RoleName.
--   Event.fn_OrganizationStaff          re-created (130): any live role of the organisation, and two new columns RoleId, RoleName.
--   Event.usp_ModuleRight_GetAccess     re-created (160): the user must hold @RoleId in @ParishId; a page with no row is 1 for role 2 and 0 for any other role.
--   Event.usp_Authentication_GetUser    re-created (160): RoleId and RoleName are the role of the active membership; the menu uses that role.
--   Event.usp_RoleRight_Manage          re-created (160): the roles whose rights can be edited are the roles of the organisation; the default of a page is as above.
--   Event.usp_User_Manage               re-created (130): @RoleId on insert and update, RoleId and RoleName in the by-id and list rows, sort roleName, new results -7 and -8.
--   Event.usp_Role_Manage               new (@ActionId, @ParishId, @UserId, @Id, @RoleName, paging):
--     1 = insert (DefaultNumber.One)        Result = the new id, or 0 / -1 / -6.
--     2 = update, rename (Two)              Result 1, or 0 / -1 / -2 / -6.
--     3 = delete (Three)                    soft delete; the rights rows of the role in the organisation are removed; Result 1, or 0 / -2 / -3.
--     4 = by id (Four)                      RoleId, RoleName, IsBuiltIn, UserCount; none when the role is not one of the organisation.
--     5 = list (Five)                       two result sets: one page (RoleId, RoleName, IsBuiltIn, UserCount, CreatedDate), the total count; prefix search on the name;
--                                           sort roleName (default), userCount, createdDate (an unknown name falls back to the default).
--     6 = options (Six)                     RoleId, RoleName of every live role of the organisation by name (the Role pick lists; at most a few dozen rows).
--     any other value THROWs 50001.
--   Result codes: > 0 the new id, 1 done, 0 not found (not a role of the organisation, or the organisation does not exist), -1 the name is used by a live role of the organisation (any
--   letter case), -2 the built-in role (read only), -3 staff still hold the role, -6 the name is empty.
--   Result codes added to Event.usp_User_Manage: -7 the role is not a live role of the organisation, -8 the user changes his own role. -4 now means "the last Event Manager (role 2) of
--   the organisation" on delete and when the role of the last Event Manager is changed.
--   Event.ModuleFeature row 44 "Roles"  Kind 1, /roles, icon UserCheck, in the Settings section right after Users (41); the later rows move down by one, only the first time.
-- Indexes: Event.Role has a handful of rows per organisation; UX_Role_ParishId_RoleName serves the name check, IX_Role_ParishId the lists. The staff count per role is one seek of
-- IX_UserDetails_OrgId_LastName per role of the list. Paged as every list (OFFSET / FETCH, total count in the second result set).
-- Depends on: 104, 130, 160 and Donor script 001 (dbo.usp_Password_Encrypt).
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Event.Role', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Role
    (
        RoleId       int IDENTITY(1000, 1) NOT NULL,
        ParishId     int           NULL,
        RoleName     nvarchar(50)  NOT NULL,
        IsBuiltIn    bit           NOT NULL CONSTRAINT DF_EventRole_IsBuiltIn DEFAULT (0),
        IsDeleted    bit           NOT NULL CONSTRAINT DF_EventRole_IsDeleted DEFAULT (0),
        CreatedBy    int           NULL,
        CreatedDate  datetime      NOT NULL CONSTRAINT DF_EventRole_CreatedDate DEFAULT (GETDATE()),
        ModifiedDate datetime      NULL,
        CONSTRAINT PK_EventRole PRIMARY KEY CLUSTERED (RoleId),
        CONSTRAINT FK_EventRole_Organizations FOREIGN KEY (ParishId) REFERENCES dbo.Organizations (OrganizationId)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Role_ParishId_RoleName' AND object_id = OBJECT_ID(N'Event.Role'))
    CREATE UNIQUE INDEX UX_Role_ParishId_RoleName ON Event.Role (ParishId, RoleName) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Role_ParishId' AND object_id = OBJECT_ID(N'Event.Role'))
    CREATE INDEX IX_Role_ParishId ON Event.Role (ParishId) INCLUDE (RoleName, IsBuiltIn, IsDeleted, CreatedDate);
GO
-- The built-in role of the portal (the legacy EMS role 2).
IF NOT EXISTS (SELECT 1 FROM Event.Role WHERE RoleId = 2)
BEGIN
    SET IDENTITY_INSERT Event.Role ON;
    INSERT INTO Event.Role (RoleId, ParishId, RoleName, IsBuiltIn, IsDeleted) VALUES (2, NULL, N'Event Manager', 1, 0);
    SET IDENTITY_INSERT Event.Role OFF;
END
GO

-- Event.fn_OrganizationRole: the live roles of one organisation: the built-in role and the roles the organisation added.
CREATE OR ALTER FUNCTION Event.fn_OrganizationRole (@OrgId int)
RETURNS TABLE
AS
RETURN
(
    SELECT r.RoleId, r.RoleName, r.IsBuiltIn
    FROM Event.Role AS r
    WHERE r.IsDeleted = 0 AND (r.ParishId IS NULL OR r.ParishId = @OrgId)
);
GO

-- Event.fn_UserMembership: the staff memberships (IsEMSAccess = 1, a live role of the organisation) of one account that is not deleted, with the role and the licence state of
-- the organisation on @Today. Script 104 admitted role 2 only.
CREATE OR ALTER FUNCTION Event.fn_UserMembership (@UserId int, @Today date)
RETURNS TABLE
AS
RETURN
(
    SELECT m.OrgId, m.IsHome, ISNULL(o.OrganizationName, '') AS OrganizationName,
           CAST(CASE WHEN o.IsEMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today
                     THEN 1 ELSE 0 END AS bit) AS IsActive,
           ro.RoleId, ro.RoleName
    FROM
    (
        SELECT u.OrgId, CAST(1 AS bit) AS IsHome, CAST(u.EMSRoleId AS int) AS RoleId
        FROM dbo.UserDetails AS u
        WHERE u.UserId = @UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL) AND u.IsEMSAccess = 1
        UNION ALL
        SELECT r.OrgId, CAST(0 AS bit), CAST(r.EMSRoleId AS int)
        FROM dbo.Ref_EventManagerDetails AS r
        INNER JOIN dbo.UserDetails AS u ON u.UserId = r.UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
        WHERE r.UserId = @UserId AND r.IsEMSAccess = 1
    ) AS m
    INNER JOIN Event.Role AS ro ON ro.RoleId = m.RoleId AND ro.IsDeleted = 0 AND (ro.ParishId IS NULL OR ro.ParishId = m.OrgId)
    LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrgId
);
GO

-- Event.fn_OrganizationStaff: the staff of one organisation: the home staff (OrgId = @OrgId, IsEMSAccess = 1, a live role of the organisation) with IsHome = 1, then the other
-- accounts that belong to it through a Ref_EventManagerDetails row (IsHome = 0, once per user). RoleId and RoleName are the role in this organisation. A deleted account is never staff.
CREATE OR ALTER FUNCTION Event.fn_OrganizationStaff (@OrgId int)
RETURNS TABLE
AS
RETURN
(
    SELECT u.UserId, CAST(1 AS bit) AS IsHome, ro.RoleId, ro.RoleName
    FROM dbo.UserDetails AS u
    INNER JOIN Event.Role AS ro ON ro.RoleId = u.EMSRoleId AND ro.IsDeleted = 0 AND (ro.ParishId IS NULL OR ro.ParishId = @OrgId)
    WHERE u.OrgId = @OrgId AND u.IsEMSAccess = 1 AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
    UNION ALL
    SELECT k.UserId, CAST(0 AS bit), ro.RoleId, ro.RoleName
    FROM (SELECT r.UserId, MIN(CAST(r.EMSRoleId AS int)) AS RoleId
          FROM dbo.Ref_EventManagerDetails AS r
          WHERE r.OrgId = @OrgId AND r.IsEMSAccess = 1
          GROUP BY r.UserId) AS k
    INNER JOIN dbo.UserDetails AS u ON u.UserId = k.UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
    INNER JOIN Event.Role AS ro ON ro.RoleId = k.RoleId AND ro.IsDeleted = 0 AND (ro.ParishId IS NULL OR ro.ParishId = @OrgId)
    WHERE NOT (u.OrgId = @OrgId AND u.IsEMSAccess = 1
               AND EXISTS (SELECT 1 FROM Event.Role AS h WHERE h.RoleId = u.EMSRoleId AND h.IsDeleted = 0 AND (h.ParishId IS NULL OR h.ParishId = @OrgId)))
);
GO

-- Event.usp_ModuleRight_GetAccess: the access of the signed-in user to one feature: 0 Deny, 1 Read/Write, 2 Read Only. The account is read fresh: it must still hold @RoleId in
-- @ParishId (the organisation id) with an active licence, and the feature must be an active page. The right is the organisation row of Event.ModuleRight, else the default row, else
-- 1 for role 2 and 0 for a custom role.
CREATE OR ALTER PROCEDURE Event.usp_ModuleRight_GetAccess
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @FeatureId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @AccessRight tinyint;
    SET @AccessRight = 0;

    IF EXISTS (SELECT 1 FROM Event.fn_UserMembership(@UserId, @Today) AS m WHERE m.OrgId = @ParishId AND m.IsActive = 1 AND m.RoleId = @RoleId)
       AND EXISTS (SELECT 1 FROM Event.ModuleFeature AS f WHERE f.Id = @FeatureId AND f.IsActive = 1 AND f.RoutePath IS NOT NULL)
    BEGIN
        SET @AccessRight = CASE WHEN @RoleId = 2 THEN 1 ELSE 0 END;
        SELECT TOP (1) @AccessRight = r.AccessRight
        FROM Event.ModuleRight AS r
        WHERE r.FeatureId = @FeatureId AND r.RoleId = @RoleId AND (r.ParishId = @ParishId OR r.ParishId IS NULL)
        ORDER BY CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END;
    END;

    SELECT @AccessRight AS AccessRight;
END
GO

-- Event.usp_Authentication_GetUser: the procedure of script 160 with the role of the active membership instead of the fixed role 2 (result sets 1 and 2) and the menu of that role.
CREATE OR ALTER PROCEDURE Event.usp_Authentication_GetUser
    @Email    nvarchar(255) = NULL,
    @UserId   int           = NULL,
    @RoleId   int           = NULL,
    @Password nvarchar(40)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40), @EmailText varchar(255);
    SET @GivenPassword = @Password;
    SET @EmailText = CONVERT(varchar(255), @Email);

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Id int, @OrgId int, @IsActive bit, @HeldRoleId int, @HeldRoleName nvarchar(50);

    IF @UserId IS NOT NULL
        SELECT @Id = u.UserId
        FROM dbo.UserDetails AS u
        WHERE u.UserId = @UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND EXISTS (SELECT 1 FROM Event.fn_UserMembership(u.UserId, @Today));
    ELSE
        SELECT TOP (1) @Id = u.UserId
        FROM dbo.UserDetails AS u
        WHERE u.Email = @EmailText AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND EXISTS (SELECT 1 FROM Event.fn_UserMembership(u.UserId, @Today))
        ORDER BY dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) DESC, u.UserId;

    SELECT @OrgId = COALESCE(MIN(CASE WHEN m.IsHome = 1 THEN m.OrgId END), MIN(m.OrgId))
    FROM Event.fn_UserMembership(@Id, @Today) AS m
    WHERE m.IsActive = 1;

    SET @IsActive = CASE WHEN @OrgId IS NULL THEN 0 ELSE 1 END;

    -- The role in the active organisation (the home membership first).
    SELECT TOP (1) @HeldRoleId = m.RoleId, @HeldRoleName = m.RoleName
    FROM Event.fn_UserMembership(@Id, @Today) AS m
    WHERE m.OrgId = @OrgId
    ORDER BY m.IsHome DESC, m.RoleId;

    SELECT u.UserId, 0 AS DioceseId, CAST(N'' AS nvarchar(250)) AS DioceseName, ISNULL(@OrgId, 0) AS ParishId,
           ISNULL(o.OrganizationName, '') AS ParishName, u.Email, u.FirstName, ISNULL(u.LastName, '') AS LastName,
           dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) AS PasswordMatches,
           ISNULL(@HeldRoleId, 2) AS RoleId, ISNULL(@HeldRoleName, N'Event Manager') AS RoleName, @IsActive AS IsActive, CAST(0 AS bit) AS IsLocked
    FROM dbo.UserDetails AS u
    LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = @OrgId
    WHERE u.UserId = @Id;

    SELECT @HeldRoleId AS RoleId, @HeldRoleName AS RoleName
    WHERE @IsActive = 1 AND @HeldRoleId IS NOT NULL;

    SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder, CAST(a.AccessRight AS tinyint) AS AccessRight
    FROM Event.ModuleFeature AS f
    CROSS APPLY
    (
        SELECT CASE WHEN f.Kind = 0 THEN 1
                    ELSE ISNULL((SELECT TOP (1) CAST(r.AccessRight AS int)
                                 FROM Event.ModuleRight AS r
                                 WHERE r.FeatureId = f.Id AND r.RoleId = @HeldRoleId AND (r.ParishId = @OrgId OR r.ParishId IS NULL)
                                 ORDER BY CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END),
                                CASE WHEN @HeldRoleId = 2 THEN 1 ELSE 0 END) END AS AccessRight
    ) AS a
    WHERE @IsActive = 1 AND f.IsActive = 1 AND a.AccessRight <> 0
    ORDER BY f.SortOrder, f.Id;
END
GO

-- Event.usp_RoleRight_Manage: the Role Rights page (script 160) with the roles of the organisation.
CREATE OR ALTER PROCEDURE Event.usp_RoleRight_Manage
    @ActionId int,
    @ParishId int,
    @RoleId   int           = NULL,
    @Rights   nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        SELECT ro.RoleId, ro.RoleName FROM Event.fn_OrganizationRole(@ParishId) AS ro ORDER BY ro.RoleName, ro.RoleId;
        RETURN;
    END;

    IF @ActionId = 2
    BEGIN
        SELECT f.Id AS FeatureId, f.Title,
               ISNULL(p.Title, ISNULL(h.Title, N'')) AS GroupTitle,
               f.RoutePath,
               CAST(a.AccessRight AS int) AS AccessRight
        FROM Event.ModuleFeature AS f
        LEFT JOIN Event.ModuleFeature AS p ON p.Id = f.ParentId
        OUTER APPLY (SELECT TOP (1) s.Title FROM Event.ModuleFeature AS s WHERE s.Kind = 0 AND s.SortOrder < f.SortOrder ORDER BY s.SortOrder DESC) AS h
        CROSS APPLY
        (
            SELECT ISNULL((SELECT TOP (1) r.AccessRight
                           FROM Event.ModuleRight AS r
                           WHERE r.FeatureId = f.Id AND r.RoleId = @RoleId AND (r.ParishId = @ParishId OR r.ParishId IS NULL)
                           ORDER BY CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END),
                          CASE WHEN @RoleId = 2 THEN 1 ELSE 0 END) AS AccessRight
        ) AS a
        WHERE f.Kind <> 0 AND f.IsActive = 1 AND f.RoutePath IS NOT NULL
          AND EXISTS (SELECT 1 FROM Event.fn_OrganizationRole(@ParishId) AS ro WHERE ro.RoleId = @RoleId)
        ORDER BY f.SortOrder, f.Id;
        RETURN;
    END;

    IF @ActionId = 3
    BEGIN
        DECLARE @Result int = 1;
        DECLARE @Wanted TABLE (FeatureId int NOT NULL PRIMARY KEY, AccessRight tinyint NOT NULL);

        IF NOT EXISTS (SELECT 1 FROM Event.fn_OrganizationRole(@ParishId) AS ro WHERE ro.RoleId = @RoleId)
            SET @Result = -1;
        ELSE
        BEGIN
            INSERT INTO @Wanted (FeatureId, AccessRight)
            SELECT j.FeatureId, j.AccessRight
            FROM OPENJSON(ISNULL(@Rights, N'[]')) WITH (FeatureId int '$.FeatureId', AccessRight tinyint '$.AccessRight') AS j;

            IF EXISTS (SELECT 1 FROM @Wanted AS w WHERE NOT EXISTS (SELECT 1 FROM Event.ModuleFeature AS f WHERE f.Id = w.FeatureId AND f.Kind <> 0 AND f.IsActive = 1 AND f.RoutePath IS NOT NULL))
                SET @Result = -2;
            ELSE
            BEGIN TRY
                BEGIN TRANSACTION;

                UPDATE r
                SET AccessRight = w.AccessRight
                FROM Event.ModuleRight AS r
                INNER JOIN @Wanted AS w ON w.FeatureId = r.FeatureId
                WHERE r.ParishId = @ParishId AND r.RoleId = @RoleId AND r.AccessRight <> w.AccessRight;

                INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
                SELECT @ParishId, @RoleId, w.FeatureId, w.AccessRight
                FROM @Wanted AS w
                WHERE NOT EXISTS (SELECT 1 FROM Event.ModuleRight AS r WHERE r.ParishId = @ParishId AND r.RoleId = @RoleId AND r.FeatureId = w.FeatureId);

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                THROW;
            END CATCH;
        END;

        SELECT @Result AS Result;
        RETURN;
    END;

    THROW 50001, N'Event.usp_RoleRight_Manage: unknown @ActionId.', 1;
END
GO

-- Event.usp_Role_Manage: the Roles page (actions in the header of this script).
CREATE OR ALTER PROCEDURE Event.usp_Role_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @RoleName       nvarchar(50)  = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Name nvarchar(50) = LTRIM(RTRIM(@RoleName)), @SearchText nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');
    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;
    DECLARE @NewId int, @IsBuiltIn bit;

    IF @ActionId IN (2, 3)
    BEGIN
        -- Rename and delete: the role must be a live role of the organisation; the built-in role is read only (-2).
        SELECT @IsBuiltIn = ro.IsBuiltIn FROM Event.fn_OrganizationRole(@ParishId) AS ro WHERE ro.RoleId = @Id;

        IF @IsBuiltIn IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @IsBuiltIn = 1
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @ParishId)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @Name IS NULL OR LEN(@Name) = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Event.Role WITH (UPDLOCK, HOLDLOCK) WHERE IsDeleted = 0 AND (ParishId IS NULL OR ParishId = @ParishId) AND RoleName = @Name)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO Event.Role (ParishId, RoleName, IsBuiltIn, IsDeleted, CreatedBy, CreatedDate) VALUES (@ParishId, @Name, 0, 0, @UserId, GETDATE());
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update: the name
    BEGIN
        IF @Name IS NULL OR LEN(@Name) = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Event.Role WITH (UPDLOCK, HOLDLOCK) WHERE IsDeleted = 0 AND (ParishId IS NULL OR ParishId = @ParishId) AND RoleName = @Name AND RoleId <> @Id)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            UPDATE Event.Role SET RoleName = @Name, ModifiedDate = GETDATE() WHERE RoleId = @Id AND ParishId = @ParishId AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft): refused while staff hold the role
    BEGIN
        IF EXISTS (SELECT 1 FROM Event.fn_OrganizationStaff(@ParishId) AS s WHERE s.RoleId = @Id)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Event.Role SET IsDeleted = 1, ModifiedDate = GETDATE() WHERE RoleId = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            DELETE FROM Event.ModuleRight WHERE ParishId = @ParishId AND RoleId = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- by id
    BEGIN
        SELECT ro.RoleId, ro.RoleName, ro.IsBuiltIn, (SELECT COUNT(1) FROM Event.fn_OrganizationStaff(@ParishId) AS s WHERE s.RoleId = ro.RoleId) AS UserCount
        FROM Event.fn_OrganizationRole(@ParishId) AS ro
        WHERE ro.RoleId = @Id;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        WITH c AS
        (
            SELECT r.RoleId, r.RoleName, r.IsBuiltIn, r.CreatedDate, ISNULL(n.UserCount, 0) AS UserCount
            FROM Event.Role AS r
            LEFT JOIN (SELECT s.RoleId, COUNT(1) AS UserCount FROM Event.fn_OrganizationStaff(@ParishId) AS s GROUP BY s.RoleId) AS n ON n.RoleId = r.RoleId
            WHERE r.IsDeleted = 0 AND (r.ParishId IS NULL OR r.ParishId = @ParishId)
              AND (@SearchText IS NULL OR r.RoleName LIKE @SearchText + N'%')
        )
        SELECT c.RoleId, c.RoleName, c.IsBuiltIn, c.UserCount, c.CreatedDate
        FROM c
        ORDER BY
            CASE WHEN @SortBy = N'userCount' AND @SortDescending = 0 THEN c.UserCount END ASC,
            CASE WHEN @SortBy = N'userCount' AND @SortDescending = 1 THEN c.UserCount END DESC,
            CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 0 THEN c.CreatedDate END ASC,
            CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 1 THEN c.CreatedDate END DESC,
            CASE WHEN @SortDescending = 0 THEN c.RoleName END ASC,
            CASE WHEN @SortDescending = 1 THEN c.RoleName END DESC,
            c.RoleId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.fn_OrganizationRole(@ParishId) AS ro
        WHERE (@SearchText IS NULL OR ro.RoleName LIKE @SearchText + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options
    BEGIN
        SELECT ro.RoleId, ro.RoleName FROM Event.fn_OrganizationRole(@ParishId) AS ro ORDER BY ro.RoleName, ro.RoleId;
    END
    ELSE
        THROW 50001, N'Event.usp_Role_Manage: unknown @ActionId.', 1;
END
GO

-- Event.usp_User_Manage: the procedure of script 130 with the role. @RoleId is a live role of the organisation on insert (-7 otherwise) and on update, where the user may not change
-- his own role (-8) and the last Event Manager keeps role 2 (-4). Delete refuses the last Event Manager (-4) instead of the last member of the staff. The by-id and list rows carry
-- RoleId and RoleName; the list sorts also by roleName.
CREATE OR ALTER PROCEDURE Event.usp_User_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @FirstName      nvarchar(50)  = NULL,
    @LastName       nvarchar(50)  = NULL,
    @Email          nvarchar(50)  = NULL,
    @Phone          nvarchar(20)  = NULL,
    @RoleId         int           = NULL,
    @Password       nvarchar(40)  = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(40) = @Password, @PasswordEncrypted varbinary(512);
    DECLARE @FirstText varchar(50), @LastText varchar(50), @EmailText varchar(50), @PhoneText varchar(128), @SearchText varchar(100);
    DECLARE @NewId int, @IsHome bit, @CurrentRoleId int, @ManagerCount int, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @FirstText = LTRIM(RTRIM(@FirstName));
    SET @LastText = NULLIF(LTRIM(RTRIM(@LastName)), N'');
    SET @EmailText = LTRIM(RTRIM(@Email));
    SET @PhoneText = NULLIF(LTRIM(RTRIM(@Phone)), N'');
    SET @SearchText = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId IN (2, 3, 6)
    BEGIN
        -- Update, delete and set password: the target must be staff of the organisation, and must belong to it (home). 0 not found, -5 read only.
        SELECT @IsHome = s.IsHome, @CurrentRoleId = s.RoleId FROM Event.fn_OrganizationStaff(@ParishId) AS s WHERE s.UserId = @Id;

        IF @IsHome IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @IsHome = 0
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @ParishId)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Event.fn_OrganizationRole(@ParishId) AS ro WHERE ro.RoleId = @RoleId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @GivenPassword IS NULL OR LEN(@GivenPassword) = 0
           OR CONVERT(nvarchar(50), @FirstText) <> LTRIM(RTRIM(@FirstName)) COLLATE SQL_Latin1_General_CP1_CS_AS
           OR (@LastText IS NOT NULL AND CONVERT(nvarchar(50), @LastText) <> LTRIM(RTRIM(@LastName)) COLLATE SQL_Latin1_General_CP1_CS_AS)
           OR CONVERT(nvarchar(50), @EmailText) <> LTRIM(RTRIM(@Email)) COLLATE SQL_Latin1_General_CP1_CS_AS
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @EmailText AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @EmailText AND IsDeleted = 1)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, PhoneNumber, CreatedDate, CreatedBy, SharedBy,
                                         DMSRoleId, VMSRoleId, EMSRoleId, IsDMSAccess, IsEMSAccess, IsVMSAccess, IsOptionCUser, OptionCUserId, JoinedDate,
                                         IsDeleted, IsLastInsertedRow)
            VALUES (@ParishId, 0, @FirstText, @LastText, @EmailText, @PasswordEncrypted, @PhoneText, GETDATE(), @UserId, 0,
                    0, 0, @RoleId, 0, 1, 0, 0, 0, GETDATE(),
                    0, 0);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update: first name, last name, phone, role
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.fn_OrganizationRole(@ParishId) AS ro WHERE ro.RoleId = @RoleId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @RoleId <> @CurrentRoleId AND @Id = @UserId
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF @RoleId <> @CurrentRoleId AND @CurrentRoleId = 2
        BEGIN
            SELECT @ManagerCount = COUNT(1) FROM Event.fn_OrganizationStaff(@ParishId) AS s WHERE s.RoleId = 2;

            IF @ManagerCount <= 1
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END
        END

        IF CONVERT(nvarchar(50), @FirstText) <> LTRIM(RTRIM(@FirstName)) COLLATE SQL_Latin1_General_CP1_CS_AS
           OR (@LastText IS NOT NULL AND CONVERT(nvarchar(50), @LastText) <> LTRIM(RTRIM(@LastName)) COLLATE SQL_Latin1_General_CP1_CS_AS)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        UPDATE dbo.UserDetails
        SET FirstName = @FirstText, LastName = @LastText, PhoneNumber = @PhoneText, EMSRoleId = @RoleId, ModifiedDate = GETDATE()
        WHERE UserId = @Id AND OrgId = @ParishId;

        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 3   -- delete (soft): not himself, not the last Event Manager of the organisation
    BEGIN
        IF @Id = @UserId
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @CurrentRoleId = 2
        BEGIN
            SELECT @ManagerCount = COUNT(1) FROM Event.fn_OrganizationStaff(@ParishId) AS s WHERE s.RoleId = 2;

            IF @ManagerCount <= 1
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END
        END

        UPDATE dbo.UserDetails
        SET IsDeleted = 1, ModifiedDate = GETDATE()
        WHERE UserId = @Id AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL);

        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 4   -- by id
    BEGIN
        SELECT u.UserId, u.FirstName, ISNULL(u.LastName, '') AS LastName, u.Email, ISNULL(u.PhoneNumber, '') AS Phone, s.IsHome AS IsHomeOrganization,
               CAST(CASE WHEN u.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsCurrentUser, u.CreatedDate, s.RoleId, s.RoleName
        FROM Event.fn_OrganizationStaff(@ParishId) AS s
        INNER JOIN dbo.UserDetails AS u ON u.UserId = s.UserId
        WHERE s.UserId = @Id;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        -- As script 130: the home staff and the other members are each cut to the first @Offset + @PageSize rows in the requested order, then merged and paged. The role name is
        -- joined from Event.Role (a handful of rows). The sort is a CASE whitelist folded by OPTION (RECOMPILE); an unknown name falls back to the default; UserId is the tie-breaker.
        DECLARE @Top bigint = @Offset + @PageSize;

        WITH h AS
        (
            SELECT TOP (@Top) u.UserId, u.FirstName, u.LastName, u.Email, u.PhoneNumber, u.CreatedDate, CAST(1 AS bit) AS IsHome, ro.RoleId, ro.RoleName
            FROM dbo.UserDetails AS u
            INNER JOIN Event.Role AS ro ON ro.RoleId = u.EMSRoleId AND ro.IsDeleted = 0 AND (ro.ParishId IS NULL OR ro.ParishId = @ParishId)
            WHERE u.OrgId = @ParishId AND u.IsEMSAccess = 1 AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@SearchText IS NULL OR u.FirstName LIKE @SearchText + '%' OR u.LastName LIKE @SearchText + '%' OR u.Email LIKE @SearchText + '%')
            ORDER BY
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN u.FirstName END DESC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 0 THEN u.PhoneNumber END ASC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 1 THEN u.PhoneNumber END DESC,
                CASE WHEN @SortBy = N'roleName' AND @SortDescending = 0 THEN ro.RoleName END ASC,
                CASE WHEN @SortBy = N'roleName' AND @SortDescending = 1 THEN ro.RoleName END DESC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 0 THEN u.CreatedDate END ASC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 1 THEN u.CreatedDate END DESC,
                CASE WHEN @SortDescending = 0 THEN u.LastName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                u.UserId
        ),
        m AS
        (
            SELECT TOP (@Top) u.UserId, u.FirstName, u.LastName, u.Email, u.PhoneNumber, u.CreatedDate, CAST(0 AS bit) AS IsHome, ro.RoleId, ro.RoleName
            FROM (SELECT r.UserId, MIN(CAST(r.EMSRoleId AS int)) AS RoleId FROM dbo.Ref_EventManagerDetails AS r WHERE r.OrgId = @ParishId AND r.IsEMSAccess = 1 GROUP BY r.UserId) AS k
            INNER JOIN dbo.UserDetails AS u ON u.UserId = k.UserId
            INNER JOIN Event.Role AS ro ON ro.RoleId = k.RoleId AND ro.IsDeleted = 0 AND (ro.ParishId IS NULL OR ro.ParishId = @ParishId)
            WHERE (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND NOT (u.OrgId = @ParishId AND u.IsEMSAccess = 1
                       AND EXISTS (SELECT 1 FROM Event.Role AS hr WHERE hr.RoleId = u.EMSRoleId AND hr.IsDeleted = 0 AND (hr.ParishId IS NULL OR hr.ParishId = @ParishId)))
              AND (@SearchText IS NULL OR u.FirstName LIKE @SearchText + '%' OR u.LastName LIKE @SearchText + '%' OR u.Email LIKE @SearchText + '%')
            ORDER BY
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN u.FirstName END DESC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 0 THEN u.PhoneNumber END ASC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 1 THEN u.PhoneNumber END DESC,
                CASE WHEN @SortBy = N'roleName' AND @SortDescending = 0 THEN ro.RoleName END ASC,
                CASE WHEN @SortBy = N'roleName' AND @SortDescending = 1 THEN ro.RoleName END DESC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 0 THEN u.CreatedDate END ASC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 1 THEN u.CreatedDate END DESC,
                CASE WHEN @SortDescending = 0 THEN u.LastName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                u.UserId
        )
        SELECT p.UserId, p.FirstName, ISNULL(p.LastName, '') AS LastName, p.Email, ISNULL(p.PhoneNumber, '') AS Phone, p.IsHome AS IsHomeOrganization,
               CAST(CASE WHEN p.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsCurrentUser, p.CreatedDate, p.RoleId, p.RoleName
        FROM (SELECT h.UserId, h.FirstName, h.LastName, h.Email, h.PhoneNumber, h.CreatedDate, h.IsHome, h.RoleId, h.RoleName FROM h
              UNION ALL
              SELECT m.UserId, m.FirstName, m.LastName, m.Email, m.PhoneNumber, m.CreatedDate, m.IsHome, m.RoleId, m.RoleName FROM m) AS p
        ORDER BY
            CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN p.FirstName END DESC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN p.Email END ASC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN p.Email END DESC,
            CASE WHEN @SortBy = N'phone' AND @SortDescending = 0 THEN p.PhoneNumber END ASC,
            CASE WHEN @SortBy = N'phone' AND @SortDescending = 1 THEN p.PhoneNumber END DESC,
            CASE WHEN @SortBy = N'roleName' AND @SortDescending = 0 THEN p.RoleName END ASC,
            CASE WHEN @SortBy = N'roleName' AND @SortDescending = 1 THEN p.RoleName END DESC,
            CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 0 THEN p.CreatedDate END ASC,
            CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 1 THEN p.CreatedDate END DESC,
            CASE WHEN @SortDescending = 0 THEN p.LastName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.LastName END DESC,
            CASE WHEN @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.FirstName END DESC,
            p.UserId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.fn_OrganizationStaff(@ParishId) AS s
        INNER JOIN dbo.UserDetails AS u ON u.UserId = s.UserId
        WHERE (@SearchText IS NULL OR u.FirstName LIKE @SearchText + '%' OR u.LastName LIKE @SearchText + '%' OR u.Email LIKE @SearchText + '%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- set password
    BEGIN
        IF @GivenPassword IS NULL OR LEN(@GivenPassword) = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        UPDATE dbo.UserDetails
        SET PasswordEncrypted = @PasswordEncrypted, ModifiedDate = GETDATE()
        WHERE UserId = @Id AND OrgId = @ParishId;

        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- The Roles page: after Users (41) in the Settings section; the later rows move down by one, once. Role 2 reads it by the default (Read/Write).
IF NOT EXISTS (SELECT 1 FROM Event.ModuleFeature WHERE Id = 44)
BEGIN
    DECLARE @After int = (SELECT SortOrder FROM Event.ModuleFeature WHERE Id = 41);
    IF @After IS NULL THROW 50000, N'Script 161 needs the Users page (41) of script 130: run the earlier Event scripts first.', 1;
    UPDATE Event.ModuleFeature SET SortOrder = SortOrder + 1 WHERE SortOrder > @After;
    INSERT INTO Event.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
    VALUES (44, NULL, N'Roles', 1, N'/roles', N'UserCheck', @After + 1, 1);
END
GO
