-- Diocese.usp_Cluster_Manage: the Cluster screens of the Diocese portal (menu 11 "Cluster", route /clusters; owner request 2026-12-08). A cluster (dbo.Cluster, script 848)
-- groups two or more live main parishes of @DioceseId, the signed-in user's diocese, one of which is its main parish; a parish is in at most one cluster.
-- @ParishIds is a JSON array of parish ids, for example [5, 8, 12]; a repeated id counts once. The main parish must be one of them.
-- @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)      Result: the new Id, or a code below. Codes: -99 the Id exists in the diocese, -7 fewer than two parishes, -6 a parish is not a live
--                                       main parish of the diocese, -5 the main parish is not one of the parishes, -4 a parish is already in another cluster (ParishName
--                                       names it), -3 the Id is required (the diocese does not generate Ids). Every answer is ONE row: Result, ParishName (NULL unless -4).
--   2 = update (DefaultNumber.Two)      Result: 1, 0 not found, -7, -6, -5, -4, -8 the main parish cannot change while clergy serve the cluster (open postings of
--                                       dbo.PriestHistory with this ClusterId). The Id (Code) is not changed. The parish rows are replaced by the new list.
--   3 = delete (DefaultNumber.Three)    soft delete; the parish rows are removed so the parishes are free again. Result: 1, 0 not found, -9 clergy serve the cluster.
--   4 = get by id (DefaultNumber.Four)  three result sets: 1 the cluster (none when not found), 2 its parishes (main parish first), 3 the clergy serving it now.
--   5 = get list (DefaultNumber.Five)   one page, then the total count. Filter @ParishId (NULL or 0 = every cluster): the cluster that holds that parish. Search: anywhere in
--                                       the Id, the name or the name of a parish of the cluster. Sort: code, name (default), mainParishName, parishCount; every sort ends with Id.
--   6 = form lists (DefaultNumber.Six)  1 the live main parishes "Name (City)" with the cluster each is in (ClusterId, NULL when free; bounded list, returned whole),
--                                       2 the code setting (IsAutoCode, Prefix = Diocese.DioceseSetting.MissionParishPrefix, shown as "Cluster Id Prefix").
-- An automatic Id comes from Diocese.CodeCounter, CodeKind 5 (never reused).
-- Errors: unknown @ActionId THROW 50001, @ParishIds that is not a JSON array THROW 50003.
-- Depends on: 848_dbo_Cluster.sql, 013_dbo_Parish.sql, 007_Diocese_Setting.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_Cluster_DioceseId_Code, IX_Cluster_List, PK_ClusterParish, UX_ClusterParish_ParishId, IX_Parish_List, IX_PriestHistory_ClusterId_Open.
-- Plan check: Source/Tests/Database/Diocese/cluster/db-plan-850-cluster.sql (100,000 clusters, rolled back).

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Cluster_Manage
    @ActionId       int,
    @DioceseId      int,
    @Id             int           = NULL,
    @Code           nvarchar(20)  = NULL,
    @Name           nvarchar(250) = NULL,
    @MainParishId   int           = NULL,
    @ParishIds      nvarchar(max) = NULL,
    @Notes          nvarchar(max) = NULL,
    @ParishId       int           = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 6
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @ClusterCodeKind tinyint = 5;
    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @ErrorParishName nvarchar(250);

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ParishIds IS NOT NULL AND (ISJSON(@ParishIds) = 0 OR LEFT(LTRIM(@ParishIds), 1) <> N'[')
            THROW 50003, 'The parishes are not a JSON array.', 1;

        DECLARE @Parish TABLE (ParishId int NOT NULL PRIMARY KEY);

        BEGIN TRY
            INSERT INTO @Parish (ParishId)
            SELECT DISTINCT TRY_CAST(j.[value] AS int)
            FROM OPENJSON(ISNULL(@ParishIds, N'[]')) AS j
            WHERE TRY_CAST(j.[value] AS int) IS NOT NULL;
        END TRY
        BEGIN CATCH
            THROW 50003, 'The parishes are not valid parish ids.', 1;
        END CATCH

        DECLARE @CurrentMainParishId int;
        IF @ActionId = 2
        BEGIN
            SELECT @CurrentMainParishId = MainParishId FROM dbo.Cluster WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
            IF @@ROWCOUNT = 0
            BEGIN
                SELECT 0 AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
                RETURN;
            END
        END

        IF (SELECT COUNT(*) FROM @Parish) < 2
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Parish AS x
                   WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = x.ParishId AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0))
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
            RETURN;
        END

        IF @MainParishId IS NULL OR NOT EXISTS (SELECT 1 FROM @Parish WHERE ParishId = @MainParishId)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
            RETURN;
        END

        SELECT TOP (1) @ErrorParishName = p.Name
        FROM @Parish AS x
        INNER JOIN dbo.ClusterParish AS cp ON cp.ParishId = x.ParishId
        INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId
        WHERE cp.ClusterId <> ISNULL(@Id, 0)
        ORDER BY p.Name, p.Id;
        IF @ErrorParishName IS NOT NULL
        BEGIN
            SELECT -4 AS Result, @ErrorParishName AS ParishName;
            RETURN;
        END

        IF @ActionId = 2 AND @MainParishId <> @CurrentMainParishId
           AND EXISTS (SELECT 1 FROM dbo.PriestHistory AS h INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.IsDeleted = 0
                       WHERE h.ClusterId = @Id AND h.DateTo IS NULL)
        BEGIN
            SELECT -8 AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        DECLARE @IsAutoCode bit = 0, @Prefix nvarchar(15), @NextNumber int;
        SELECT @IsAutoCode = IsAutoCode, @Prefix = MissionParishPrefix FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;

        IF @IsAutoCode = 0 AND (@Code IS NULL OR LTRIM(RTRIM(@Code)) = N'')
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Diocese.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE DioceseId = @DioceseId AND CodeKind = @ClusterCodeKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Diocese.CodeCounter (DioceseId, CodeKind, LastNumber) VALUES (@DioceseId, @ClusterCodeKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));
            END

            IF EXISTS (SELECT 1 FROM dbo.Cluster WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -99 AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
                RETURN;
            END

            INSERT INTO dbo.Cluster (DioceseId, Code, Name, MainParishId, Notes, CreatedBy)
            VALUES (@DioceseId, @Code, @Name, @MainParishId, @Notes, @CreatedBy);

            DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.ClusterParish (ClusterId, ParishId, CreatedBy)
            SELECT @NewId, x.ParishId, @CreatedBy FROM @Parish AS x;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            -- A parallel writer took the Id or one of the parishes after the checks: nothing was saved.
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_ClusterParish_ParishId%' THEN -4 ELSE -99 END AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE dbo.Cluster
            SET Name = @Name, MainParishId = @MainParishId, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = @Now
            WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

            DELETE cp FROM dbo.ClusterParish AS cp
            WHERE cp.ClusterId = @Id AND NOT EXISTS (SELECT 1 FROM @Parish AS x WHERE x.ParishId = cp.ParishId);

            INSERT INTO dbo.ClusterParish (ClusterId, ParishId, CreatedBy)
            SELECT @Id, x.ParishId, @UpdatedBy
            FROM @Parish AS x
            WHERE NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ClusterId = @Id AND cp.ParishId = x.ParishId);

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -4 AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Cluster WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.PriestHistory AS h INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.IsDeleted = 0
                   WHERE h.ClusterId = @Id AND h.DateTo IS NULL)
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            UPDATE dbo.Cluster SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
            DELETE FROM dbo.ClusterParish WHERE ClusterId = @Id;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id: the cluster, its parishes, its clergy
    BEGIN
        SELECT c.Id, c.Code, c.Name, c.MainParishId, mp.Name AS MainParishName, c.Notes
        FROM dbo.Cluster AS c
        INNER JOIN dbo.Parish AS mp ON mp.Id = c.MainParishId
        WHERE c.Id = @Id AND c.DioceseId = @DioceseId AND c.IsDeleted = 0;

        SELECT p.Id AS ParishId, p.Name AS ParishName, p.City, CAST(CASE WHEN p.Id = c.MainParishId THEN 1 ELSE 0 END AS bit) AS IsMainParish
        FROM dbo.Cluster AS c
        INNER JOIN dbo.ClusterParish AS cp ON cp.ClusterId = c.Id
        INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId AND p.IsDeleted = 0
        WHERE c.Id = @Id AND c.DioceseId = @DioceseId AND c.IsDeleted = 0
        ORDER BY CASE WHEN p.Id = c.MainParishId THEN 0 ELSE 1 END, p.Name, p.Id;

        SELECT h.UserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, h.RoleId,
               CASE WHEN h.IsParishPriest = 1 THEN N'Parish Priest' ELSE r.Name END AS RoleName, h.DateFrom
        FROM dbo.Cluster AS c
        INNER JOIN dbo.PriestHistory AS h ON h.ClusterId = c.Id AND h.DateTo IS NULL
        INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.IsDeleted = 0
        INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
        WHERE c.Id = @Id AND c.DioceseId = @DioceseId AND c.IsDeleted = 0
        ORDER BY h.IsParishPriest DESC, h.RoleId, Name, h.UserId;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @ParishFilter int = NULLIF(@ParishId, 0);
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT c.Id
        FROM dbo.Cluster AS c
        INNER JOIN dbo.Parish AS mp ON mp.Id = c.MainParishId
        CROSS APPLY (SELECT COUNT(1) AS ParishCount FROM dbo.ClusterParish AS cp WHERE cp.ClusterId = c.Id) AS pc
        WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0
          AND (@ParishFilter IS NULL OR EXISTS (SELECT 1 FROM dbo.ClusterParish AS f WHERE f.ClusterId = c.Id AND f.ParishId = @ParishFilter))
          AND (@Pattern IS NULL OR c.Code LIKE @Pattern OR c.Name LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.ClusterParish AS s INNER JOIN dbo.Parish AS sp ON sp.Id = s.ParishId WHERE s.ClusterId = c.Id AND sp.Name LIKE @Pattern))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN c.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN c.Code END DESC,
                 CASE WHEN @SortBy = N'mainParishName' AND @SortDescending = 0 THEN mp.Name END ASC,
                 CASE WHEN @SortBy = N'mainParishName' AND @SortDescending = 1 THEN mp.Name END DESC,
                 CASE WHEN @SortBy = N'parishCount' AND @SortDescending = 0 THEN pc.ParishCount END ASC,
                 CASE WHEN @SortBy = N'parishCount' AND @SortDescending = 1 THEN pc.ParishCount END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN c.Name END DESC,
                 c.Name ASC,
                 c.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT c.Id, c.Code, c.Name, c.MainParishId, mp.Name AS MainParishName, pc.ParishCount, pn.ParishNames, pr.PriestName
        FROM @Page AS pg
        INNER JOIN dbo.Cluster AS c ON c.Id = pg.Id
        INNER JOIN dbo.Parish AS mp ON mp.Id = c.MainParishId
        CROSS APPLY (SELECT COUNT(1) AS ParishCount FROM dbo.ClusterParish AS cp WHERE cp.ClusterId = c.Id) AS pc
        CROSS APPLY (SELECT STRING_AGG(CAST(p.Name AS nvarchar(max)), N', ') WITHIN GROUP (ORDER BY p.Name) AS ParishNames
                     FROM dbo.ClusterParish AS cp INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId WHERE cp.ClusterId = c.Id) AS pn
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS PriestName
                     FROM dbo.PriestHistory AS h INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.IsDeleted = 0
                     WHERE h.ClusterId = c.Id AND h.DateTo IS NULL AND h.IsParishPriest = 1
                     ORDER BY h.DateFrom DESC, h.Id DESC) AS pr
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Cluster AS c
        WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0
          AND (@ParishFilter IS NULL OR EXISTS (SELECT 1 FROM dbo.ClusterParish AS f WHERE f.ClusterId = c.Id AND f.ParishId = @ParishFilter))
          AND (@Pattern IS NULL OR c.Code LIKE @Pattern OR c.Name LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.ClusterParish AS s INNER JOIN dbo.Parish AS sp ON sp.Id = s.ParishId WHERE s.ClusterId = c.Id AND sp.Name LIKE @Pattern))
        OPTION (RECOMPILE);
    END
    ELSE                    -- form lists (6)
    BEGIN
        SELECT p.Id, p.Name + N' (' + p.City + N')' AS Name, cp.ClusterId
        FROM dbo.Parish AS p
        LEFT JOIN dbo.ClusterParish AS cp ON cp.ParishId = p.Id
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;

        SELECT ISNULL(s.IsAutoCode, CAST(0 AS bit)) AS IsAutoCode, s.MissionParishPrefix AS Prefix
        FROM (SELECT @DioceseId AS DioceseId) AS d
        LEFT JOIN Diocese.DioceseSetting AS s ON s.DioceseId = d.DioceseId;
    END
END
GO
