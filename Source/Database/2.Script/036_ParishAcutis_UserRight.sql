-- ParishAcutis.UserRightType and ParishAcutis.usp_UserRight_Manage: the User Rights screen of the Acutis portal, for the Acutis portal and the Diocese portal
-- (Doc/Migration/ParishAcutis/MAPPING.md row 5.1, decision D-A4; phase 5). Replaces the legacy [Acutis].[ManageUserRights ] (ActionId 1, 2, 3), which looped over a comma
-- string with System_PopString, inserted rights WITHOUT the diocese (302 orphan rows), had no transaction, treated a missing right as Read/Write and re-read
-- "SELECT *" of dbo.Diocese and dbo.Roles on every change. The Parish portal rights (MAPPING 5.2) stay Blocked: the Parish service has no rights table.
-- ParishAcutis.UserRightType: the table type of the @Rights parameter (the rights to save): FeatureId (primary key: a feature appears once) and AccessRight
-- (0 Deny, 1 Read/Write, 2 Read Only; the procedure refuses anything else).
-- @PortalId: 1 = the Acutis portal (ParishAcutis.ModuleFeature / ModuleRight, key (RoleId, FeatureId), roles of dbo.Role.RoleType 4),
--            2 = the Diocese portal (Diocese.ModuleFeature / ModuleRight, key (DioceseId, RoleId, FeatureId), roles of RoleType 0 or 1 that are global or added by that diocese).
-- @ActionId, in ascending order with no gaps:
--   1 = roles of a portal (DefaultNumber.One)     one result set: Id, Name of the roles the portal can give rights to (for the Diocese portal: global roles plus those of @DioceseId),
--                                                  by name. A bounded list (tens of rows) returned whole.
--   2 = get the rights (DefaultNumber.Two)        result 1 (one row): Result (1 ok, -1 the role does not belong to the portal, -2 the diocese does not exist, is deleted or was not
--                                                  given), RoleName, DioceseName; result 2: the feature tree of the portal with the EFFECTIVE access of the role (a feature with no
--                                                  right row is 0 Deny): FeatureId, ParentId, Title, Kind (0 section header, 1 top item, 2 child), CanGrant (the feature is a page: it has
--                                                  a route; headers and groups cannot take a right), AccessRight; in menu order. Empty when Result is not 1.
--   3 = save the rights (DefaultNumber.Three)     all of @Rights in ONE transaction (SET XACT_ABORT ON): checks first (role and diocese belong together, every feature exists in the
--                                                  portal, is active and is a page, every AccessRight is 0..2, the signed-in user (@UpdatedBy) does not take away the User Rights
--                                                  access (feature 7) of his own role and nobody lowers role 36 Acutis Admin below Read/Write on feature 7), then one set-based UPDATE
--                                                  of the rows that exist and one INSERT of the missing rows that grant something; the scope columns are ALWAYS written and the audit
--                                                  columns are stamped from @UpdatedBy / @CreatedBy. A Deny with no row writes no row (a missing row is Deny). Re-running the same
--                                                  save changes nothing. Result row: Result (1 done, -1 role, -2 diocese, -3 feature not valid, -4 access right not valid, -5 own User
--                                                  Rights access, -6 the Acutis Admin floor) and Changed (rows inserted or updated).
--   4 = dioceses (DefaultNumber.Four)             result 1: one page of the dioceses that are not deleted (Id, Code, Name; search: prefix of the name; by name, then Id), result 2:
--                                                  the total count. The page selector of the Diocese portal; never the whole table.
-- Not reproduced on purpose: the parishes of the Parish portal (no rights table), the "main menu" filter that only listed menus that already had a row, the inner join that showed an
-- empty grid for a role with no rows, the Read/Write default of a missing row, the SELECT * of dbo.Diocese and dbo.Roles on every change.
-- Depends on: 004_dbo_Role.sql, 008_Diocese_ModuleFeature.sql, 019_dbo_Role_Acutis.sql, 020_ParishAcutis_ModuleFeature.sql, 026_dbo_SupportData_Schema.sql, 031_dbo_Diocese_ListIndexes.sql.
-- Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_AcutisModuleRight_RoleId_FeatureId and UX_ModuleRight_DioceseId_RoleId_FeatureId (the tree read and the save: one seek per feature, both INCLUDE AccessRight),
-- IX_Role_Name and IX_Role_DioceseId (roles), IX_Diocese_ListName (the diocese page). Plan check: see the phase 5 TEST.md (case DB-2).

IF TYPE_ID(N'ParishAcutis.UserRightType') IS NULL
    CREATE TYPE ParishAcutis.UserRightType AS TABLE
    (
        FeatureId   int     NOT NULL PRIMARY KEY,
        AccessRight tinyint NOT NULL
    );
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_UserRight_Manage
    @ActionId   int,
    @PortalId   int                       = NULL,
    @RoleId     int                       = NULL,
    @DioceseId  int                       = NULL,
    @Rights     ParishAcutis.UserRightType READONLY,
    @UpdatedBy  int                       = NULL,
    @CreatedBy  int                       = NULL,
    @PageNumber int                       = 1,
    @PageSize   int                       = 10,
    @Search     nvarchar(100)             = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AcutisPortal int = 1, @DiocesePortal int = 2, @AcutisRoleType tinyint = 4, @UserRightsFeatureId int = 7, @AdminRoleId int = 36;
    DECLARE @Result int, @RoleName nvarchar(50), @DioceseName nvarchar(250), @UserRoleId int, @Changed int = 0;

    IF @ActionId IN (1, 2, 3) AND ISNULL(@PortalId, 0) NOT IN (@AcutisPortal, @DiocesePortal)
        THROW 50002, 'Unknown PortalId.', 1;

    IF @ActionId = 1        -- roles of a portal
    BEGIN
        IF @PortalId = @AcutisPortal
            SELECT r.Id, r.Name
            FROM dbo.Role AS r
            WHERE r.RoleType = @AcutisRoleType AND r.IsDeleted = 0 AND r.DioceseId IS NULL
            ORDER BY r.Name, r.Id;
        ELSE
            SELECT x.Id, x.Name
            FROM (SELECT r.Id, r.Name
                  FROM dbo.Role AS r
                  WHERE r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND r.DioceseId IS NULL
                  UNION ALL
                  SELECT r.Id, r.Name
                  FROM dbo.Role AS r
                  WHERE r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND r.DioceseId = @DioceseId) AS x
            ORDER BY x.Name, x.Id;
    END
    ELSE IF @ActionId = 2   -- get the rights of a role (the feature tree with the effective access)
    BEGIN
        SET @Result = 1;

        IF @PortalId = @AcutisPortal
        BEGIN
            SELECT @RoleName = r.Name FROM dbo.Role AS r WHERE r.Id = @RoleId AND r.RoleType = @AcutisRoleType AND r.IsDeleted = 0 AND r.DioceseId IS NULL;

            IF @RoleName IS NULL
                SET @Result = -1;
        END
        ELSE
        BEGIN
            SELECT @DioceseName = d.Name FROM dbo.Diocese AS d WHERE d.Id = @DioceseId AND d.IsDeleted = 0;

            IF @DioceseName IS NULL
                SET @Result = -2;
            ELSE
            BEGIN
                SELECT @RoleName = r.Name FROM dbo.Role AS r WHERE r.Id = @RoleId AND r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND (r.DioceseId IS NULL OR r.DioceseId = @DioceseId);

                IF @RoleName IS NULL
                    SET @Result = -1;
            END
        END

        SELECT @Result AS Result, @RoleName AS RoleName, @DioceseName AS DioceseName;

        IF @Result = 1 AND @PortalId = @AcutisPortal
            SELECT f.Id AS FeatureId, f.ParentId, f.Title, CAST(f.Kind AS int) AS Kind, CAST(CASE WHEN f.RoutePath IS NULL THEN 0 ELSE 1 END AS bit) AS CanGrant,
                   CAST(ISNULL(mr.AccessRight, 0) AS int) AS AccessRight
            FROM ParishAcutis.ModuleFeature AS f
            LEFT JOIN ParishAcutis.ModuleRight AS mr ON mr.FeatureId = f.Id AND mr.RoleId = @RoleId
            WHERE f.IsActive = 1
            ORDER BY f.SortOrder, f.Id;
        ELSE IF @Result = 1
            SELECT f.Id AS FeatureId, f.ParentId, f.Title, CAST(f.Kind AS int) AS Kind, CAST(CASE WHEN f.RoutePath IS NULL THEN 0 ELSE 1 END AS bit) AS CanGrant,
                   CAST(ISNULL(mr.AccessRight, 0) AS int) AS AccessRight
            FROM Diocese.ModuleFeature AS f
            LEFT JOIN Diocese.ModuleRight AS mr ON mr.FeatureId = f.Id AND mr.DioceseId = @DioceseId AND mr.RoleId = @RoleId
            WHERE f.IsActive = 1
            ORDER BY f.SortOrder, f.Id;
        ELSE
            SELECT CAST(NULL AS int) AS FeatureId, CAST(NULL AS int) AS ParentId, CAST(NULL AS nvarchar(100)) AS Title, CAST(NULL AS int) AS Kind, CAST(NULL AS bit) AS CanGrant,
                   CAST(NULL AS int) AS AccessRight
            WHERE 1 = 0;
    END
    ELSE IF @ActionId = 3   -- save the rights of a role
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The role (and the diocese) are read under a shared range lock held to the end: neither can be deleted while the rights are written.
            IF @PortalId = @AcutisPortal
                SELECT @RoleName = r.Name FROM dbo.Role AS r WITH (HOLDLOCK) WHERE r.Id = @RoleId AND r.RoleType = @AcutisRoleType AND r.IsDeleted = 0 AND r.DioceseId IS NULL;
            ELSE
            BEGIN
                SELECT @DioceseName = d.Name FROM dbo.Diocese AS d WITH (HOLDLOCK) WHERE d.Id = @DioceseId AND d.IsDeleted = 0;

                IF @DioceseName IS NOT NULL
                    SELECT @RoleName = r.Name FROM dbo.Role AS r WITH (HOLDLOCK) WHERE r.Id = @RoleId AND r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND (r.DioceseId IS NULL OR r.DioceseId = @DioceseId);
            END

            IF @PortalId = @DiocesePortal AND @DioceseName IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, 0 AS Changed;
                RETURN;
            END

            IF @RoleName IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, 0 AS Changed;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM @Rights AS r WHERE r.AccessRight > 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -4 AS Result, 0 AS Changed;
                RETURN;
            END

            IF @PortalId = @AcutisPortal AND EXISTS (SELECT 1 FROM @Rights AS r WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS f WHERE f.Id = r.FeatureId AND f.IsActive = 1 AND f.RoutePath IS NOT NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, 0 AS Changed;
                RETURN;
            END

            IF @PortalId = @DiocesePortal AND EXISTS (SELECT 1 FROM @Rights AS r WHERE NOT EXISTS (SELECT 1 FROM Diocese.ModuleFeature AS f WHERE f.Id = r.FeatureId AND f.IsActive = 1 AND f.RoutePath IS NOT NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, 0 AS Changed;
                RETURN;
            END

            -- Lock-out guards of the Acutis portal: the signed-in user keeps Read/Write on User Rights for his own role (read fresh from the account, never from the request), and
            -- the Acutis Admin role always keeps it, so the portal can never lose the screen that grants rights.
            IF @PortalId = @AcutisPortal AND EXISTS (SELECT 1 FROM @Rights AS r WHERE r.FeatureId = @UserRightsFeatureId AND r.AccessRight <> 1)
            BEGIN
                SELECT @UserRoleId = u.PrimaryRoleId FROM dbo.UserAccount AS u WHERE u.Id = @UpdatedBy AND u.IsDeleted = 0 AND u.HasAcutisPortalAccess = 1;

                IF @RoleId = @UserRoleId
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -5 AS Result, 0 AS Changed;
                    RETURN;
                END

                IF @RoleId = @AdminRoleId
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -6 AS Result, 0 AS Changed;
                    RETURN;
                END
            END

            IF @PortalId = @AcutisPortal
            BEGIN
                UPDATE mr
                SET AccessRight = r.AccessRight, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                FROM ParishAcutis.ModuleRight AS mr WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Rights AS r ON r.FeatureId = mr.FeatureId
                WHERE mr.RoleId = @RoleId AND mr.AccessRight <> r.AccessRight;

                SET @Changed = @@ROWCOUNT;

                INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy)
                SELECT @RoleId, r.FeatureId, r.AccessRight, @CreatedBy
                FROM @Rights AS r
                WHERE r.AccessRight > 0
                  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WITH (UPDLOCK, HOLDLOCK) WHERE mr.RoleId = @RoleId AND mr.FeatureId = r.FeatureId);

                SET @Changed += @@ROWCOUNT;
            END
            ELSE
            BEGIN
                UPDATE mr
                SET AccessRight = r.AccessRight, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                FROM Diocese.ModuleRight AS mr WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Rights AS r ON r.FeatureId = mr.FeatureId
                WHERE mr.DioceseId = @DioceseId AND mr.RoleId = @RoleId AND mr.AccessRight <> r.AccessRight;

                SET @Changed = @@ROWCOUNT;

                INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight, CreatedBy)
                SELECT @DioceseId, @RoleId, r.FeatureId, r.AccessRight, @CreatedBy
                FROM @Rights AS r
                WHERE r.AccessRight > 0
                  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WITH (UPDLOCK, HOLDLOCK) WHERE mr.DioceseId = @DioceseId AND mr.RoleId = @RoleId AND mr.FeatureId = r.FeatureId);

                SET @Changed += @@ROWCOUNT;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Changed AS Changed;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- dioceses: one page, then the total count (two result sets, one round trip)
    BEGIN
        SELECT d.Id, d.Code, d.Name
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0 AND (@Search IS NULL OR d.Name LIKE @Search + N'%')
        ORDER BY d.Name, d.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0 AND (@Search IS NULL OR d.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
