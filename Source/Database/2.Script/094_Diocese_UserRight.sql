-- Diocese.UserRightType and Diocese.usp_UserRight_Manage: the User Rights screen of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md row 5.1, phase 7, decision D17).
-- Replaces the legacy [Diocese].[ManageUserRights] (roles and modules, list, save), which looped over comma strings with System_PopString, saved new rows as Read/Write whatever was
-- chosen, took the diocese from the browser and had no transaction. It writes the same table and follows the same rules as the Acutis administrator's version
-- (ParishAcutis.usp_UserRight_Manage, PortalId 2, scripts 036 and 068), so the rules exist once in meaning; the signed-in diocese administrator may edit only the own diocese.
-- Diocese.UserRightType: the table type of the @Rights parameter (the rights to save): FeatureId (primary key: a feature appears once) and AccessRight (0 Deny, 1 Read/Write,
-- 2 Read Only; the procedure refuses anything else).
-- The diocese is always @DioceseId (the signed-in user's, from the token). The roles a diocese can give rights to: the global roles (dbo.Role.RoleType 0 or 1, no diocese, no parish)
-- and the roles the diocese added itself (RoleType 1, DioceseId = @DioceseId); every one that is not deleted (the legacy hid Pastor and Member: not reproduced).
-- The effective right of a role on a feature: the row of Diocese.ModuleRight for the diocese, else Deny (there is no default row in this table: a missing row is Deny). A save updates an
-- existing row and inserts a row only where a value other than 0 is chosen and no row exists, so the table holds only what was granted. The tree is the active Diocese.ModuleFeature rows
-- in menu order; a feature takes a right only when it is a page with a route (headers and groups cannot).
-- @ActionId, in ascending order with no gaps:
--   1 = roles of the diocese (DefaultNumber.One)   one result set: Id, Name, by name, then Id. A bounded list (tens of rows) returned whole.
--   2 = rights of a role (DefaultNumber.Two)       result 1: Result (1 ok, -1 the role is not one the diocese can edit), RoleName;
--                                                  result 2 (when 1, else empty): the active features in menu order with the effective access: FeatureId, ParentId, Title, Kind
--                                                  (0 section header, 1 top item, 2 child), CanGrant (a page with a route), AccessRight (0, 1, 2).
--   3 = save the rights of a role (DefaultNumber.Three)  one row: Result (1 done, -1 role invalid, -3 a feature is not an active page of the menu, -4 an access right is not 0, 1 or 2,
--                                                  -5 the save would take away the signed-in user's own access to User Rights through a role the user holds, -6 the Admin role (1) would
--                                                  lose Read/Write on User Rights) and Changed (rows inserted or updated). One transaction; the role is read under a lock held to the end.
-- The User Rights feature is Diocese.ModuleFeature 3; the Admin role is dbo.Role 1.
-- Depends on: 004_dbo_Role.sql, 008_Diocese_ModuleFeature.sql, 005_dbo_UserDetails.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_ModuleRight_DioceseId_RoleId_FeatureId (the tree read and the save: one seek per feature, INCLUDE AccessRight), PK_ModuleFeature (the tree, 44 rows),
-- IX_Role_Name and IX_Role_DioceseId (the role look-ups), PK_UserDetails and PK_UserRole (the own-role guard).
-- Plan check: no list action (the tree is bounded); see .claude/phases/Diocese/phase-7-administration/TEST.md (case DB-2: the read and the save on a role holding every feature).

IF TYPE_ID(N'Diocese.UserRightType') IS NULL
    EXEC (N'CREATE TYPE Diocese.UserRightType AS TABLE (FeatureId int NOT NULL PRIMARY KEY, AccessRight tinyint NOT NULL);');
GO

CREATE OR ALTER PROCEDURE Diocese.usp_UserRight_Manage
    @ActionId  int,
    @DioceseId int,
    @RoleId    int                   = NULL,
    @Rights    Diocese.UserRightType READONLY,
    @UpdatedBy int                   = NULL,
    @CreatedBy int                   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UserRightsFeatureId int = 3, @AdminRoleId int = 1;
    DECLARE @Result int, @RoleName nvarchar(50), @Changed int = 0;

    IF @ActionId = 1        -- roles of the diocese
        SELECT x.Id, x.Name
        FROM (SELECT r.Id, r.Name
              FROM dbo.Role AS r
              WHERE r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL
              UNION ALL
              SELECT r.Id, r.Name
              FROM dbo.Role AS r
              WHERE r.RoleType = 1 AND r.IsDeleted = 0 AND r.DioceseId = @DioceseId) AS x
        ORDER BY x.Name, x.Id;
    ELSE IF @ActionId = 2   -- the rights of a role: the feature tree with the effective access
    BEGIN
        SELECT @RoleName = r.Name
        FROM dbo.Role AS r
        WHERE r.Id = @RoleId AND r.IsDeleted = 0
          AND ((r.RoleType IN (0, 1) AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = 1 AND r.DioceseId = @DioceseId));

        SET @Result = CASE WHEN @RoleName IS NULL THEN -1 ELSE 1 END;

        SELECT @Result AS Result, @RoleName AS RoleName;

        IF @Result = 1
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

            -- The role is read under a shared range lock held to the end: it cannot be deleted while its rights are written.
            SELECT @RoleName = r.Name
            FROM dbo.Role AS r WITH (HOLDLOCK)
            WHERE r.Id = @RoleId AND r.IsDeleted = 0
              AND ((r.RoleType IN (0, 1) AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = 1 AND r.DioceseId = @DioceseId));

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

            IF EXISTS (SELECT 1 FROM @Rights AS r WHERE NOT EXISTS (SELECT 1 FROM Diocese.ModuleFeature AS f WHERE f.Id = r.FeatureId AND f.IsActive = 1 AND f.RoutePath IS NOT NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, 0 AS Changed;
                RETURN;
            END

            -- Lock-out guards: the signed-in user keeps Read/Write on User Rights through every role the user holds (read fresh from the user rows, never from the request), and the
            -- Admin role always keeps it, so a diocese can never lose the screen that grants rights.
            IF EXISTS (SELECT 1 FROM @Rights AS r WHERE r.FeatureId = @UserRightsFeatureId AND r.AccessRight <> 1)
            BEGIN
                IF EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Id = @UpdatedBy AND u.IsDeleted = 0 AND u.PrimaryRoleId = @RoleId)
                   OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = @UpdatedBy AND ur.RoleId = @RoleId)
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

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Changed AS Changed;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
