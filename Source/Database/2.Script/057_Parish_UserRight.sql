-- Parish.UserRightType and Parish.usp_UserRight_Manage: the User Rights screen of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md row 1.1,
-- phase 1). Replaces the legacy [Parish].[ManageUserRights] (ActionId 2 roles and modules, 1 list, 3 save), which looped over two comma strings
-- with System_PopString, only UPDATEd rows that already existed (the insert was commented out, so a right without a row could never be granted),
-- showed a missing row as Read/Write while the menu treated it as no access, hid the Pastor role, had no transaction and took the parish from the
-- browser.
-- Parish.UserRightType: the table type of the @Rights parameter (the rights to save): FeatureId (primary key: a feature appears once) and AccessRight
-- (0 Deny, 1 Read/Write, 2 Read Only; the procedure refuses anything else).
-- The parish is always @ParishId (the signed-in user's parish from the token, decision P2). The roles a parish can edit: the global roles
-- (dbo.Role.RoleType 0, no diocese, no parish) and the parish's own roles (RoleType 2, ParishId = @ParishId).
-- The effective right of a role on a feature (decision P4): the parish row of Parish.ModuleRight when there is one, else the default row (ParishId
-- NULL), else Deny. A save writes parish rows: an existing parish row is updated, and a parish row is inserted only where the value differs from the
-- effective default, so the table holds only what a parish changed.
-- @ActionId, in ascending order with no gaps:
--   1 = roles of the parish (DefaultNumber.One)    one result set: Id, Name, by name. A bounded list returned whole.
--   2 = rights of a role (DefaultNumber.Two)       result 1: Result (1 ok, -1 the role is not one the parish can edit), RoleName;
--                                                  result 2 (when 1): the active features in menu order with the effective access: FeatureId, ParentId,
--                                                  Title, Kind, CanGrant (a page with a route), AccessRight (0, 1, 2), IsParishRight (a parish row exists).
--   3 = save the rights of a role (DefaultNumber.Three)  one row: Result (1 done, -1 role invalid, -3 a feature is not a page of the portal, -4 an access
--                                                  right is not 0, 1 or 2, -5 the save would take away the signed-in user's own access to User Rights
--                                                  through a role the user holds, -6 the Admin role (1) would lose Read/Write on User Rights) and
--                                                  Changed (rows inserted or updated). One transaction; the role is read under a lock held to the end.
-- Depends on: 054_Parish_ModuleFeature.sql, 056_dbo_Role_ParishId.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: PK_Role and IX_Role_ParishId (the role look-ups), PK_ParishModuleFeature (the tree, at most 110 rows),
-- UX_ModuleRight_ParishId_RoleId_FeatureId (the parish and the default rows: two seeks per feature), PK_UserDetails and PK_UserRole (the own-role guard).
-- Plan check: see .claude/phases/Parish/phase-1-administration/TEST.md (no list action: the tree is bounded).

IF TYPE_ID(N'Parish.UserRightType') IS NULL
    EXEC (N'CREATE TYPE Parish.UserRightType AS TABLE (FeatureId int NOT NULL PRIMARY KEY, AccessRight tinyint NOT NULL);');
GO

CREATE OR ALTER PROCEDURE Parish.usp_UserRight_Manage
    @ActionId  int,
    @ParishId  int,
    @RoleId    int                  = NULL,
    @Rights    Parish.UserRightType READONLY,
    @UpdatedBy int                  = NULL,
    @CreatedBy int                  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UserRightsFeatureId int = 16, @AdminRoleId int = 1;
    DECLARE @Result int, @RoleName nvarchar(50), @Changed int = 0;

    IF @ActionId = 1        -- roles of the parish
        SELECT r.Id, r.Name
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0
          AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = 2 AND r.ParishId = @ParishId))
        ORDER BY r.Name, r.Id;
    ELSE IF @ActionId = 2   -- the rights of a role: the feature tree with the effective access
    BEGIN
        SELECT @RoleName = r.Name
        FROM dbo.Role AS r
        WHERE r.Id = @RoleId AND r.IsDeleted = 0
          AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = 2 AND r.ParishId = @ParishId));

        SET @Result = CASE WHEN @RoleName IS NULL THEN -1 ELSE 1 END;

        SELECT @Result AS Result, @RoleName AS RoleName;

        IF @Result = 1
            SELECT f.Id AS FeatureId, f.ParentId, f.Title, CAST(f.Kind AS int) AS Kind, CAST(CASE WHEN f.RoutePath IS NULL THEN 0 ELSE 1 END AS bit) AS CanGrant,
                   CAST(COALESCE(pr.AccessRight, dr.AccessRight, 0) AS int) AS AccessRight, CAST(CASE WHEN pr.Id IS NULL THEN 0 ELSE 1 END AS bit) AS IsParishRight
            FROM Parish.ModuleFeature AS f
            LEFT JOIN Parish.ModuleRight AS pr ON pr.FeatureId = f.Id AND pr.ParishId = @ParishId AND pr.RoleId = @RoleId
            LEFT JOIN Parish.ModuleRight AS dr ON dr.FeatureId = f.Id AND dr.ParishId IS NULL AND dr.RoleId = @RoleId
            WHERE f.IsActive = 1
            ORDER BY f.SortOrder, f.Id;
        ELSE
            SELECT CAST(NULL AS int) AS FeatureId, CAST(NULL AS int) AS ParentId, CAST(NULL AS nvarchar(100)) AS Title, CAST(NULL AS int) AS Kind, CAST(NULL AS bit) AS CanGrant,
                   CAST(NULL AS int) AS AccessRight, CAST(NULL AS bit) AS IsParishRight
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
              AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = 2 AND r.ParishId = @ParishId));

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

            IF EXISTS (SELECT 1 FROM @Rights AS r WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f WHERE f.Id = r.FeatureId AND f.IsActive = 1 AND f.RoutePath IS NOT NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, 0 AS Changed;
                RETURN;
            END

            -- Lock-out guards: the signed-in user keeps Read/Write on User Rights through every role the user holds (read fresh from the user rows, never
            -- from the request), and the Admin role always keeps it, so a parish can never lose the screen that grants rights.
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

            UPDATE pr
            SET AccessRight = r.AccessRight, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            FROM Parish.ModuleRight AS pr WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN @Rights AS r ON r.FeatureId = pr.FeatureId
            WHERE pr.ParishId = @ParishId AND pr.RoleId = @RoleId AND pr.AccessRight <> r.AccessRight;

            SET @Changed = @@ROWCOUNT;

            INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight, CreatedBy)
            SELECT @ParishId, @RoleId, r.FeatureId, r.AccessRight, @CreatedBy
            FROM @Rights AS r
            LEFT JOIN Parish.ModuleRight AS dr ON dr.FeatureId = r.FeatureId AND dr.ParishId IS NULL AND dr.RoleId = @RoleId
            WHERE r.AccessRight <> ISNULL(dr.AccessRight, 0)
              AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS pr WITH (UPDLOCK, HOLDLOCK) WHERE pr.ParishId = @ParishId AND pr.RoleId = @RoleId AND pr.FeatureId = r.FeatureId);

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
