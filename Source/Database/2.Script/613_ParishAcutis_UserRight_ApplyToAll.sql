-- ParishAcutis.usp_UserRight_Manage version 5: the User Rights page of the Acutis portal is a COMMON place for the Diocese and Parish portals (owner decision 2026-12-01).
-- A role added in the Acutis system is a SYSTEM ROLE for every diocese and every parish (dbo.Role with no diocese and no parish). The Acutis page therefore works per portal and role only,
-- with no diocese or parish selected: it calls the procedure with @PortalId 2 or 3 and @ApplyToAll = 1.
--   @ApplyToAll = 1 (portals 2 and 3 only; any other portal is refused with error 50003):
--     ActionId 1 lists only the system roles (the roles a diocese or a parish added itself are not offered).
--     ActionId 2 reads the common value of every feature: the new-diocese template (ParishAcutis.DioceseDefaultRight) and every live diocese (Diocese portal), or the parish default
--                row (Parish.ModuleRight with ParishId NULL) and every live main parish's own row (Parish portal); a feature on which they differ is returned with a NULL AccessRight.
--     ActionId 3 saves the rights for ALL dioceses (the template, then every live diocese in one set-based statement) or for ALL parishes (the default row, and the parishes' own rows of
--                the saved features are removed, so every parish follows the default). Saves of this kind run one at a time (an application lock). The Acutis Admin lock-out guards of
--                the Acutis and Parish portals stay.
--   @ApplyToAll = 0 (the default) keeps the per-diocese and per-parish behaviour of script 493: the API of this repository no longer uses it for the page, and the Diocese and Parish
--     portals refuse to change a system role themselves (scripts 614 and 615).
-- This text is the version that was already deployed to optionccom_parish by the branch that built the apply-to-all mode (the repository had no script for it); it is stored here so that
-- the repository and the database agree. ActionIds 4 (diocese picker) and 5 (parish picker) are no longer called by any API (the endpoints were removed with the pickers).
-- Depends on: 493_ParishAcutis_UserRight_SearchAllColumns.sql, 029_ParishAcutis_DioceseDefaultRight.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_UserRight_Manage
    @ActionId   int,
    @PortalId   int                       = NULL,
    @RoleId     int                       = NULL,
    @DioceseId  int                       = NULL,
    @ParishId   int                       = NULL,
    @Rights     ParishAcutis.UserRightType READONLY,
    @UpdatedBy  int                       = NULL,
    @CreatedBy  int                       = NULL,
    @PageNumber int                       = 1,
    @PageSize   int                       = 10,
    @Search     nvarchar(100)             = NULL,
    @ApplyToAll bit                       = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AcutisPortal int = 1, @DiocesePortal int = 2, @ParishPortal int = 3, @UserRightsFeatureId int = 7, @ParishUserRightsFeatureId int = 16, @AdminRoleId int = 1;
    DECLARE @Result int, @RoleName nvarchar(50), @DioceseName nvarchar(250), @ParishName nvarchar(250), @UserRoleId int, @Changed int = 0;

    SET @ApplyToAll = ISNULL(@ApplyToAll, 0);

    IF @ActionId IN (1, 2, 3) AND ISNULL(@PortalId, 0) NOT IN (@AcutisPortal, @DiocesePortal, @ParishPortal)
        THROW 50002, 'Unknown PortalId.', 1;

    IF @ActionId IN (1, 2, 3) AND @ApplyToAll = 1 AND @PortalId = @AcutisPortal
        THROW 50003, 'ApplyToAll is only for the Diocese and Parish portals.', 1;

    IF @ActionId = 1        -- roles of a portal
    BEGIN
        IF @PortalId = @AcutisPortal
            SELECT r.Id, r.Name
            FROM ParishAcutis.Role AS r
            WHERE r.IsDeleted = 0
            ORDER BY r.Name, r.Id;
        ELSE IF @PortalId = @ParishPortal
            SELECT x.Id, x.Name
            FROM (SELECT r.Id, r.Name
                  FROM dbo.Role AS r
                  WHERE r.RoleType = 0 AND r.IsDeleted = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL
                  UNION ALL
                  SELECT r.Id, r.Name
                  FROM dbo.Role AS r
                  WHERE @ApplyToAll = 0 AND r.RoleType = 2 AND r.IsDeleted = 0 AND r.ParishId = @ParishId) AS x
            ORDER BY x.Name, x.Id;
        ELSE
            SELECT x.Id, x.Name
            FROM (SELECT r.Id, r.Name
                  FROM dbo.Role AS r
                  WHERE r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND r.DioceseId IS NULL
                  UNION ALL
                  SELECT r.Id, r.Name
                  FROM dbo.Role AS r
                  WHERE @ApplyToAll = 0 AND r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND r.DioceseId = @DioceseId) AS x
            ORDER BY x.Name, x.Id;
    END
    ELSE IF @ActionId = 2   -- get the rights of a role (the feature tree with the effective access)
    BEGIN
        SET @Result = 1;

        IF @PortalId = @AcutisPortal
        BEGIN
            SELECT @RoleName = r.Name FROM ParishAcutis.Role AS r WHERE r.Id = @RoleId AND r.IsDeleted = 0;

            IF @RoleName IS NULL
                SET @Result = -1;
        END
        ELSE IF @PortalId = @ParishPortal AND @ApplyToAll = 1
        BEGIN
            SELECT @RoleName = r.Name FROM dbo.Role AS r WHERE r.Id = @RoleId AND r.IsDeleted = 0 AND r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL;

            IF @RoleName IS NULL
                SET @Result = -1;
        END
        ELSE IF @PortalId = @ParishPortal
        BEGIN
            SELECT @ParishName = p.Name FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

            IF @ParishName IS NULL
                SET @Result = -7;
            ELSE
            BEGIN
                SELECT @RoleName = r.Name
                FROM dbo.Role AS r
                WHERE r.Id = @RoleId AND r.IsDeleted = 0
                  AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = 2 AND r.ParishId = @ParishId));

                IF @RoleName IS NULL
                    SET @Result = -1;
            END
        END
        ELSE IF @ApplyToAll = 1
        BEGIN
            SELECT @RoleName = r.Name FROM dbo.Role AS r WHERE r.Id = @RoleId AND r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND r.DioceseId IS NULL;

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

        SELECT @Result AS Result, @RoleName AS RoleName, @DioceseName AS DioceseName, @ParishName AS ParishName;

        IF @Result = 1 AND @PortalId = @AcutisPortal
            SELECT f.Id AS FeatureId, f.ParentId, f.Title, CAST(f.Kind AS int) AS Kind, CAST(CASE WHEN f.RoutePath IS NULL THEN 0 ELSE 1 END AS bit) AS CanGrant,
                   CAST(ISNULL(mr.AccessRight, 0) AS int) AS AccessRight
            FROM ParishAcutis.ModuleFeature AS f
            LEFT JOIN ParishAcutis.ModuleRight AS mr ON mr.FeatureId = f.Id AND mr.RoleId = @RoleId
            WHERE f.IsActive = 1
            ORDER BY f.SortOrder, f.Id;
        ELSE IF @Result = 1 AND @PortalId = @ParishPortal AND @ApplyToAll = 1
            -- The default of the role, or NULL when a live main parish keeps an own row of another value. The own rows of the role are read once and grouped by
            -- feature (one pass, not one search per feature).
            SELECT f.Id AS FeatureId, f.ParentId, f.Title, CAST(f.Kind AS int) AS Kind, CAST(CASE WHEN f.RoutePath IS NULL THEN 0 ELSE 1 END AS bit) AS CanGrant,
                   CAST(CASE WHEN o.FeatureId IS NULL OR (o.MinAccess = ISNULL(dr.AccessRight, 0) AND o.MaxAccess = ISNULL(dr.AccessRight, 0))
                             THEN ISNULL(dr.AccessRight, 0) END AS int) AS AccessRight
            FROM Parish.ModuleFeature AS f
            LEFT JOIN Parish.ModuleRight AS dr ON dr.FeatureId = f.Id AND dr.ParishId IS NULL AND dr.RoleId = @RoleId
            LEFT JOIN (SELECT pr.FeatureId, MIN(pr.AccessRight) AS MinAccess, MAX(pr.AccessRight) AS MaxAccess
                       FROM Parish.ModuleRight AS pr
                       INNER JOIN dbo.Parish AS p ON p.Id = pr.ParishId
                       WHERE pr.RoleId = @RoleId AND p.MainParishId IS NULL AND p.IsDeleted = 0
                       GROUP BY pr.FeatureId) AS o ON o.FeatureId = f.Id
            WHERE f.IsActive = 1
            ORDER BY f.SortOrder, f.Id;
        ELSE IF @Result = 1 AND @PortalId = @ParishPortal
            SELECT f.Id AS FeatureId, f.ParentId, f.Title, CAST(f.Kind AS int) AS Kind, CAST(CASE WHEN f.RoutePath IS NULL THEN 0 ELSE 1 END AS bit) AS CanGrant,
                   CAST(COALESCE(pr.AccessRight, dr.AccessRight, 0) AS int) AS AccessRight
            FROM Parish.ModuleFeature AS f
            LEFT JOIN Parish.ModuleRight AS pr ON pr.FeatureId = f.Id AND pr.ParishId = @ParishId AND pr.RoleId = @RoleId
            LEFT JOIN Parish.ModuleRight AS dr ON dr.FeatureId = f.Id AND dr.ParishId IS NULL AND dr.RoleId = @RoleId
            WHERE f.IsActive = 1
            ORDER BY f.SortOrder, f.Id;
        ELSE IF @Result = 1 AND @ApplyToAll = 1
        BEGIN
            -- The access every live diocese and the new-diocese template share, or NULL when they differ. The rows of the role are read once and grouped by feature;
            -- a live diocese without a row is Deny, so a feature with fewer rows than live dioceses also holds a 0.
            DECLARE @LiveDioceses int = (SELECT COUNT(1) FROM dbo.Diocese AS d WHERE d.IsDeleted = 0);

            SELECT f.Id AS FeatureId, f.ParentId, f.Title, CAST(f.Kind AS int) AS Kind, CAST(CASE WHEN f.RoutePath IS NULL THEN 0 ELSE 1 END AS bit) AS CanGrant,
                   CAST(CASE WHEN v.LowAccess = v.HighAccess THEN v.LowAccess END AS int) AS AccessRight
            FROM Diocese.ModuleFeature AS f
            LEFT JOIN ParishAcutis.DioceseDefaultRight AS dd ON dd.RoleId = @RoleId AND dd.FeatureId = f.Id
            LEFT JOIN (SELECT mr.FeatureId, MIN(mr.AccessRight) AS MinAccess, MAX(mr.AccessRight) AS MaxAccess, COUNT(1) AS Dioceses
                       FROM Diocese.ModuleRight AS mr
                       INNER JOIN dbo.Diocese AS d ON d.Id = mr.DioceseId
                       WHERE mr.RoleId = @RoleId AND d.IsDeleted = 0
                       GROUP BY mr.FeatureId) AS x ON x.FeatureId = f.Id
            CROSS APPLY (SELECT CAST(ISNULL(dd.AccessRight, 0) AS int) AS Template,
                                CASE WHEN @LiveDioceses = 0 THEN ISNULL(dd.AccessRight, 0) WHEN ISNULL(x.Dioceses, 0) < @LiveDioceses THEN 0 ELSE x.MinAccess END AS DioceseLow,
                                CASE WHEN @LiveDioceses = 0 THEN ISNULL(dd.AccessRight, 0) WHEN x.FeatureId IS NULL THEN 0 ELSE x.MaxAccess END AS DioceseHigh) AS a
            CROSS APPLY (SELECT IIF(a.Template < a.DioceseLow, a.Template, a.DioceseLow) AS LowAccess, IIF(a.Template > a.DioceseHigh, a.Template, a.DioceseHigh) AS HighAccess) AS v
            WHERE f.IsActive = 1
            ORDER BY f.SortOrder, f.Id;
        END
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

            -- Saves for all dioceses or all parishes run one at a time (they lock key ranges across every diocese or parish, which two of them could share).
            IF @ApplyToAll = 1
            BEGIN
                DECLARE @LockResult int;
                EXEC @LockResult = sys.sp_getapplock @Resource = N'ParishAcutis.UserRight.ApplyToAll', @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 30000;

                IF @LockResult < 0
                    THROW 50004, 'Another save for all dioceses or all parishes is still running.', 1;
            END

            -- The role, the diocese and the parish are read under a shared range lock held to the end: none can be deleted while the rights are written.
            IF @PortalId = @AcutisPortal
                SELECT @RoleName = r.Name FROM ParishAcutis.Role AS r WITH (HOLDLOCK) WHERE r.Id = @RoleId AND r.IsDeleted = 0;
            ELSE IF @PortalId = @ParishPortal AND @ApplyToAll = 1
                SELECT @RoleName = r.Name FROM dbo.Role AS r WITH (HOLDLOCK) WHERE r.Id = @RoleId AND r.IsDeleted = 0 AND r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL;
            ELSE IF @PortalId = @ParishPortal
            BEGIN
                SELECT @ParishName = p.Name FROM dbo.Parish AS p WITH (HOLDLOCK) WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

                IF @ParishName IS NOT NULL
                    SELECT @RoleName = r.Name
                    FROM dbo.Role AS r WITH (HOLDLOCK)
                    WHERE r.Id = @RoleId AND r.IsDeleted = 0
                      AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = 2 AND r.ParishId = @ParishId));
            END
            ELSE IF @ApplyToAll = 1
                SELECT @RoleName = r.Name FROM dbo.Role AS r WITH (HOLDLOCK) WHERE r.Id = @RoleId AND r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND r.DioceseId IS NULL;
            ELSE
            BEGIN
                SELECT @DioceseName = d.Name FROM dbo.Diocese AS d WITH (HOLDLOCK) WHERE d.Id = @DioceseId AND d.IsDeleted = 0;

                IF @DioceseName IS NOT NULL
                    SELECT @RoleName = r.Name FROM dbo.Role AS r WITH (HOLDLOCK) WHERE r.Id = @RoleId AND r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND (r.DioceseId IS NULL OR r.DioceseId = @DioceseId);
            END

            IF @PortalId = @DiocesePortal AND @ApplyToAll = 0 AND @DioceseName IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, 0 AS Changed;
                RETURN;
            END

            IF @PortalId = @ParishPortal AND @ApplyToAll = 0 AND @ParishName IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result, 0 AS Changed;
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

            IF @PortalId = @ParishPortal AND EXISTS (SELECT 1 FROM @Rights AS r WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f WHERE f.Id = r.FeatureId AND f.IsActive = 1 AND f.RoutePath IS NOT NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, 0 AS Changed;
                RETURN;
            END

            -- Lock-out guards of the Acutis portal: the signed-in user keeps Read/Write on User Rights for his own role (read fresh from the user row, never
            -- from the request), and the Acutis Admin role always keeps it, so the portal can never lose the screen that grants rights.
            IF @PortalId = @AcutisPortal AND EXISTS (SELECT 1 FROM @Rights AS r WHERE r.FeatureId = @UserRightsFeatureId AND r.AccessRight <> 1)
            BEGIN
                SELECT @UserRoleId = u.RoleId FROM ParishAcutis.UserDetails AS u WHERE u.Id = @UpdatedBy AND u.IsDeleted = 0;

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

            -- Lock-out guard of the Parish portal: the Admin role (dbo.Role 1) keeps Read/Write on the parish User Rights page in every parish (one parish or all of them).
            IF @PortalId = @ParishPortal AND @RoleId = @AdminRoleId AND EXISTS (SELECT 1 FROM @Rights AS r WHERE r.FeatureId = @ParishUserRightsFeatureId AND r.AccessRight <> 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, 0 AS Changed;
                RETURN;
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
            ELSE IF @PortalId = @ParishPortal AND @ApplyToAll = 1
            BEGIN
                -- No parish keeps an own value on the saved features, so every parish follows the default. The parishes' own rows are locked before the default
                -- row, the order of the one-parish save (own rows, then the default row it reads), so the two never wait on each other ...
                DELETE pr
                FROM Parish.ModuleRight AS pr WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Rights AS r ON r.FeatureId = pr.FeatureId
                WHERE pr.ParishId IS NOT NULL AND pr.RoleId = @RoleId;

                SET @Changed = @@ROWCOUNT;

                -- ... then the default of the role in every parish (ParishId NULL; no row is Deny).
                UPDATE dr
                SET AccessRight = r.AccessRight, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                FROM Parish.ModuleRight AS dr WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Rights AS r ON r.FeatureId = dr.FeatureId
                WHERE dr.ParishId IS NULL AND dr.RoleId = @RoleId AND dr.AccessRight <> r.AccessRight;

                SET @Changed += @@ROWCOUNT;

                INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight, CreatedBy)
                SELECT NULL, @RoleId, r.FeatureId, r.AccessRight, @CreatedBy
                FROM @Rights AS r
                WHERE r.AccessRight > 0
                  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS dr WITH (UPDLOCK, HOLDLOCK) WHERE dr.ParishId IS NULL AND dr.RoleId = @RoleId AND dr.FeatureId = r.FeatureId);

                SET @Changed += @@ROWCOUNT;
            END
            ELSE IF @PortalId = @ParishPortal
            BEGIN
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
            END
            ELSE IF @ApplyToAll = 1
            BEGIN
                -- The live dioceses are read first under a range lock held to the end, before the template: a diocese being created (ParishAcutis.usp_Diocese_Manage
                -- inserts dbo.Diocese, then copies the template) either commits first and is written below, or waits at its insert until this save commits and then
                -- copies the new template. Both take dbo.Diocese before the template, so they never wait on each other.
                DECLARE @Dioceses TABLE (Id int NOT NULL PRIMARY KEY);

                INSERT INTO @Dioceses (Id)
                SELECT d.Id FROM dbo.Diocese AS d WITH (HOLDLOCK) WHERE d.IsDeleted = 0;

                -- The template a new diocese copies (a Deny is no row) ...
                DELETE dd
                FROM ParishAcutis.DioceseDefaultRight AS dd WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Rights AS r ON r.FeatureId = dd.FeatureId
                WHERE dd.RoleId = @RoleId AND r.AccessRight = 0;

                SET @Changed = @@ROWCOUNT;

                UPDATE dd
                SET AccessRight = r.AccessRight
                FROM ParishAcutis.DioceseDefaultRight AS dd WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Rights AS r ON r.FeatureId = dd.FeatureId
                WHERE dd.RoleId = @RoleId AND r.AccessRight > 0 AND dd.AccessRight <> r.AccessRight;

                SET @Changed += @@ROWCOUNT;

                INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
                SELECT @RoleId, r.FeatureId, r.AccessRight
                FROM @Rights AS r
                WHERE r.AccessRight > 0
                  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS dd WITH (UPDLOCK, HOLDLOCK) WHERE dd.RoleId = @RoleId AND dd.FeatureId = r.FeatureId);

                SET @Changed += @@ROWCOUNT;

                -- ... then every live diocese.
                UPDATE mr
                SET AccessRight = r.AccessRight, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                FROM Diocese.ModuleRight AS mr WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Rights AS r ON r.FeatureId = mr.FeatureId
                INNER JOIN @Dioceses AS d ON d.Id = mr.DioceseId
                WHERE mr.RoleId = @RoleId AND mr.AccessRight <> r.AccessRight;

                SET @Changed += @@ROWCOUNT;

                INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight, CreatedBy)
                SELECT d.Id, @RoleId, r.FeatureId, r.AccessRight, @CreatedBy
                FROM @Dioceses AS d
                CROSS JOIN @Rights AS r
                WHERE r.AccessRight > 0
                  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WITH (UPDLOCK, HOLDLOCK) WHERE mr.DioceseId = d.Id AND mr.RoleId = @RoleId AND mr.FeatureId = r.FeatureId);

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
        DECLARE @Pattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        SELECT d.Id, d.Code, d.Name
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern)
        ORDER BY d.Name, d.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- parishes: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page of ids is chosen first on the covering filtered index IX_Parish_AcutisListName (Name, Id: the order of the list), then its 20 rows get their diocese
        -- name by key: the join to dbo.Diocese is not part of the sort, so a deep page reads one index in order. A parish of a deleted diocese does not exist: the Diocese
        -- screens refuse to delete a diocese that still has parishes.
        DECLARE @ParishPattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT p.Id
        FROM dbo.Parish AS p
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
          AND (@ParishPattern IS NULL OR p.Code LIKE @ParishPattern OR p.Name LIKE @ParishPattern OR d.Name LIKE @ParishPattern OR CONCAT_WS(N' - ', NULLIF(p.Code, N''), NULLIF(d.Name, N'')) LIKE @ParishPattern)
        ORDER BY p.Name, p.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT p.Id, p.Code, p.Name, d.Name AS DioceseName
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS p ON p.Id = pg.Id
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS p
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
          AND (@ParishPattern IS NULL OR p.Code LIKE @ParishPattern OR p.Name LIKE @ParishPattern OR d.Name LIKE @ParishPattern OR CONCAT_WS(N' - ', NULLIF(p.Code, N''), NULLIF(d.Name, N'')) LIKE @ParishPattern)
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO
