-- Parish.usp_UserRight_Manage version 2: a SYSTEM ROLE is read only in the Parish portal (owner decision 2026-12-01).
-- A role added in the Acutis system (dbo.Role RoleType 0, no diocese, no parish) is common to every parish; its default rights are set once on the Acutis User Rights page
-- (ParishAcutis.usp_UserRight_Manage with @ApplyToAll = 1, script 612, ParishAcutis_UserRight_ApplyToAll). A parish keeps its own roles (RoleType 2, ParishId = the parish) and gives them rights as before.
--   ActionId 1: the role list gains the column IsSystem (1 for a system role, 0 for a role of the parish).
--   ActionId 2: the header row gains the column IsSystem next to Result and RoleName. The feature tree is unchanged.
--   ActionId 3: a save for a system role is refused with Result -7 (nothing is written). Every other rule and result is as in script 057.
-- Depends on: 057_Parish_UserRight.sql, 612_ParishAcutis_UserRight_ApplyToAll.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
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
    DECLARE @Result int, @RoleName nvarchar(50), @Changed int = 0, @IsSystem bit = 0;

    IF @ActionId = 1        -- roles of the parish
        SELECT r.Id, r.Name, CAST(CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsSystem
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0
          AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = 2 AND r.ParishId = @ParishId))
        ORDER BY r.Name, r.Id;
    ELSE IF @ActionId = 2   -- the rights of a role: the feature tree with the effective access
    BEGIN
        SELECT @RoleName = r.Name, @IsSystem = CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END
        FROM dbo.Role AS r
        WHERE r.Id = @RoleId AND r.IsDeleted = 0
          AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = 2 AND r.ParishId = @ParishId));

        SET @Result = CASE WHEN @RoleName IS NULL THEN -1 ELSE 1 END;

        SELECT @Result AS Result, @RoleName AS RoleName, @IsSystem AS IsSystem;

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
            SELECT @RoleName = r.Name, @IsSystem = CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END
            FROM dbo.Role AS r WITH (HOLDLOCK)
            WHERE r.Id = @RoleId AND r.IsDeleted = 0
              AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = 2 AND r.ParishId = @ParishId));

            IF @RoleName IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, 0 AS Changed;
                RETURN;
            END

            -- A system role (added in the Acutis system, no parish) is common to every parish: only the Acutis administrator changes its rights.
            IF @IsSystem = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result, 0 AS Changed;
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
