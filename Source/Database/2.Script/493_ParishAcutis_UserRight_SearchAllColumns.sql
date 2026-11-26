-- ParishAcutis.usp_UserRight_Manage version 4: the two pickers of the User Rights screen (the Diocese and the Parish selectors) are searched on every field they show, not only the start of the name.
-- ActionId 4 (dioceses): @Search matches, anywhere in the text and in any case, the diocese name and its id (code), both shown in the picker.
-- ActionId 5 (parishes): @Search matches the parish name, its id (code), the diocese name and the "code - diocese" text the picker shows under the name.
-- The wildcards of the typed text are escaped (a typed % _ [ is an ordinary character) and the text is trimmed. The page and the count use the same predicate. Nothing else changes: the same
-- parameters, result sets, sorting, paging and every other ActionId (1, 2, 3) as in script 068 (ActionId 5 now joins the diocese by primary key in the page and in the count, as its rows already did).
-- Cost: a contains-match cannot use an index seek or the covering index IX_Parish_AcutisListName (name order) as a seek; the page is still read in that index order and stops at the page size
-- when a search is empty. With a search text the scan is the main parishes (up to 100,000 rows) and the plan must be checked on that volume.
-- Depends on: 068_ParishAcutis_UserRight_Parish.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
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
    @Search     nvarchar(100)             = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AcutisPortal int = 1, @DiocesePortal int = 2, @ParishPortal int = 3, @UserRightsFeatureId int = 7, @ParishUserRightsFeatureId int = 16, @AdminRoleId int = 1;
    DECLARE @Result int, @RoleName nvarchar(50), @DioceseName nvarchar(250), @ParishName nvarchar(250), @UserRoleId int, @Changed int = 0;

    IF @ActionId IN (1, 2, 3) AND ISNULL(@PortalId, 0) NOT IN (@AcutisPortal, @DiocesePortal, @ParishPortal)
        THROW 50002, 'Unknown PortalId.', 1;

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
                  WHERE r.RoleType = 2 AND r.IsDeleted = 0 AND r.ParishId = @ParishId) AS x
            ORDER BY x.Name, x.Id;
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
            SELECT @RoleName = r.Name FROM ParishAcutis.Role AS r WHERE r.Id = @RoleId AND r.IsDeleted = 0;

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
        ELSE IF @Result = 1 AND @PortalId = @ParishPortal
            SELECT f.Id AS FeatureId, f.ParentId, f.Title, CAST(f.Kind AS int) AS Kind, CAST(CASE WHEN f.RoutePath IS NULL THEN 0 ELSE 1 END AS bit) AS CanGrant,
                   CAST(COALESCE(pr.AccessRight, dr.AccessRight, 0) AS int) AS AccessRight
            FROM Parish.ModuleFeature AS f
            LEFT JOIN Parish.ModuleRight AS pr ON pr.FeatureId = f.Id AND pr.ParishId = @ParishId AND pr.RoleId = @RoleId
            LEFT JOIN Parish.ModuleRight AS dr ON dr.FeatureId = f.Id AND dr.ParishId IS NULL AND dr.RoleId = @RoleId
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

            -- The role, the diocese and the parish are read under a shared range lock held to the end: none can be deleted while the rights are written.
            IF @PortalId = @AcutisPortal
                SELECT @RoleName = r.Name FROM ParishAcutis.Role AS r WITH (HOLDLOCK) WHERE r.Id = @RoleId AND r.IsDeleted = 0;
            ELSE IF @PortalId = @ParishPortal
            BEGIN
                SELECT @ParishName = p.Name FROM dbo.Parish AS p WITH (HOLDLOCK) WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

                IF @ParishName IS NOT NULL
                    SELECT @RoleName = r.Name
                    FROM dbo.Role AS r WITH (HOLDLOCK)
                    WHERE r.Id = @RoleId AND r.IsDeleted = 0
                      AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = 2 AND r.ParishId = @ParishId));
            END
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

            IF @PortalId = @ParishPortal AND @ParishName IS NULL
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

            -- Lock-out guard of the Parish portal: the Admin role (dbo.Role 1) keeps Read/Write on the parish User Rights page in every parish.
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
