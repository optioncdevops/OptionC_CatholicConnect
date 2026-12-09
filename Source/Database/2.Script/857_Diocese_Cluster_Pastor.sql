-- Cluster pastor and Pastor Transfer type filter (owner request 2026-12-08, after scripts 848 to 856).
--   1 Diocese.usp_Cluster_PostPastor (new): posts a pastor to a cluster as its parish priest, or releases the cluster's parish priest. It is called only by
--     Diocese.usp_Cluster_Manage inside its transaction and opens none of its own. The parish priest of a cluster is the open dbo.PriestHistory posting with that
--     ClusterId and IsParishPriest = 1 (the posting Pastor Transfer makes for a cluster, script 851). Posting a pastor does what a Pastor Transfer to the cluster does:
--     the cluster's current parish priest (if another person, or the same person when the main parish changed) leaves (dbo.Parish.PastorId cleared, open posting closed,
--     dbo.UserDetails.ParishId NULL, role kept); the new pastor becomes the parish priest of the main parish (dbo.Parish.PastorId), his account gets the main parish as its
--     parish, the Pastor role (6, also in dbo.UserRole) and Parish portal sign-in (HasParishPortalAccess = 1, so he can sign in to the Parish portal and open the Cluster
--     Dashboard, script 856), and a new open posting with the ClusterId. @PastorId NULL only releases. Nothing changes when the same pastor already serves the same main parish.
--   2 Diocese.usp_Cluster_Manage version 2 (version 1: script 850, applied, not edited). New parameter @PastorId (the "Parish Priest" field of the cluster form; NULL = none).
--     ActionIds unchanged (1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 form lists). Changed:
--       1, 2: new answers -10 a parish added to the cluster already has a parish priest (dbo.Parish.PastorId; ParishName names it; the parishes already in this cluster
--             are kept as they are), or, with a pastor, the main parish has another parish priest; -11 the pastor is not an active Pastor of the diocese who serves no
--             parish (not a parish priest, not in dbo.ParishClergy), and not the cluster's own parish priest. Order: 0, -7, -6, -5, -4, -8, -10, -11, then -3 / -99 (insert).
--             -8 (main parish locked) now ignores the cluster's own parish priest, who moves with the main parish. After the save the pastor is posted (point 1); an update
--             with @PastorId NULL releases the current parish priest.
--       3:    -9 (clergy serve) ignores the cluster's parish priest; the delete releases him (point 1) before the cluster is deleted.
--       4:    the first result set adds PastorId, PastorName (the cluster's parish priest, NULL when none).
--       6:    result set 1 adds HasParishPriest (dbo.Parish.PastorId is set); new result set 3: the pastors the form can choose: Id, Name, ClusterId (the cluster whose parish
--             priest he is, NULL for a free pastor); free = an active Pastor of the diocese who serves no parish. The form offers the free pastors and the cluster's own one.
--   3 Diocese.usp_PastorTransfer_Manage version 5 (version 4: script 851, applied, not edited). New parameter @TransferType (the Type filter of the page, replacing its
--     Parish filter): ActionId 2 lists 1 = the people whose open posting is not to a live cluster (parish postings and people without a posting), 2 = the people posted to
--     a live cluster; NULL or 0 = everyone. @ParishId stays and still filters, but the page no longer sends it. Every other part is the text of 851.
-- Depends on: 848_dbo_Cluster.sql, 850_Diocese_Cluster_Manage.sql, 851_Diocese_PastorTransfer_Cluster.sql, 053_dbo_UserDetails_ParishPortalAccess.sql. Safe to run more
-- than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of 850 and 851; IX_PriestHistory_ClusterId_Open for the cluster's parish priest. Tests: Source/Tests/Database/Diocese/cluster/db-test-857-cluster-pastor.sql.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Cluster_PostPastor
    @ClusterId    int,
    @MainParishId int = NULL,
    @PastorId     int = NULL,
    @ByUserId     int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PastorRoleId int = 6;
    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @CurrentPastorId int, @CurrentParishId int;

    SELECT TOP (1) @CurrentPastorId = h.UserId, @CurrentParishId = h.ParishId
    FROM dbo.PriestHistory AS h
    WHERE h.ClusterId = @ClusterId AND h.DateTo IS NULL AND h.IsParishPriest = 1
    ORDER BY h.DateFrom DESC, h.Id DESC;

    IF ISNULL(@CurrentPastorId, 0) = ISNULL(@PastorId, 0) AND (@PastorId IS NULL OR @CurrentParishId = @MainParishId)
        RETURN;

    -- The current parish priest of the cluster leaves: he keeps his role but no parish, as a displaced parish priest of Pastor Transfer.
    IF @CurrentPastorId IS NOT NULL
    BEGIN
        UPDATE dbo.Parish SET PastorId = NULL, UpdatedBy = @ByUserId, UpdatedAt = @Now WHERE PastorId = @CurrentPastorId;

        UPDATE dbo.PriestHistory SET DateTo = CASE WHEN DateFrom > @Now THEN DateFrom ELSE @Now END
        WHERE UserId = @CurrentPastorId AND DateTo IS NULL;

        UPDATE dbo.UserDetails SET ParishId = NULL, UpdatedBy = @ByUserId, UpdatedAt = @Now WHERE Id = @CurrentPastorId;
    END

    -- The new pastor becomes the parish priest of the main parish for the whole cluster.
    IF @PastorId IS NOT NULL
    BEGIN
        UPDATE dbo.PriestHistory SET DateTo = CASE WHEN DateFrom > @Now THEN DateFrom ELSE @Now END
        WHERE UserId = @PastorId AND DateTo IS NULL;

        UPDATE dbo.Parish SET PastorId = @PastorId, UpdatedBy = @ByUserId, UpdatedAt = @Now WHERE Id = @MainParishId;

        UPDATE dbo.UserDetails
        SET ParishId = @MainParishId, PrimaryRoleId = @PastorRoleId, HasParishPortalAccess = 1, UpdatedBy = @ByUserId, UpdatedAt = @Now
        WHERE Id = @PastorId;

        IF NOT EXISTS (SELECT 1 FROM dbo.UserRole WHERE UserId = @PastorId AND RoleId = @PastorRoleId)
            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy) VALUES (@PastorId, @PastorRoleId, @ByUserId);

        INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, IsParishPriest, ClusterId, DateFrom, TransferredBy)
        VALUES (@PastorId, @MainParishId, @PastorRoleId, 1, @ClusterId, @Now, @ByUserId);
    END
END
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
    @PastorId       int           = NULL,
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
    DECLARE @PastorRoleId int = 6, @CurrentPastorId int;

    -- Script 857: the parish priest of the cluster (the open parish priest posting with this ClusterId), for the update, delete and get by id.
    IF @Id IS NOT NULL
        SELECT TOP (1) @CurrentPastorId = h.UserId
        FROM dbo.PriestHistory AS h
        INNER JOIN dbo.Cluster AS c ON c.Id = h.ClusterId AND c.DioceseId = @DioceseId
        WHERE h.ClusterId = @Id AND h.DateTo IS NULL AND h.IsParishPriest = 1
        ORDER BY h.DateFrom DESC, h.Id DESC;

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
                       WHERE h.ClusterId = @Id AND h.DateTo IS NULL AND NOT (h.IsParishPriest = 1 AND h.UserId = ISNULL(@CurrentPastorId, 0)))
        BEGIN
            SELECT -8 AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
            RETURN;
        END

        -- Script 857: a parish added to the cluster has no parish priest; the parishes already in this cluster are kept as they are.
        SELECT TOP (1) @ErrorParishName = p.Name
        FROM @Parish AS x
        INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId
        WHERE p.PastorId IS NOT NULL AND p.PastorId <> ISNULL(@CurrentPastorId, 0)
          AND NOT EXISTS (SELECT 1 FROM dbo.ClusterParish AS cp WHERE cp.ClusterId = ISNULL(@Id, 0) AND cp.ParishId = x.ParishId)
        ORDER BY p.Name, p.Id;
        IF @ErrorParishName IS NULL AND @PastorId IS NOT NULL
            SELECT @ErrorParishName = p.Name
            FROM dbo.Parish AS p
            WHERE p.Id = @MainParishId AND p.PastorId IS NOT NULL AND p.PastorId <> @PastorId AND p.PastorId <> ISNULL(@CurrentPastorId, 0);
        IF @ErrorParishName IS NOT NULL
        BEGIN
            SELECT -10 AS Result, @ErrorParishName AS ParishName;
            RETURN;
        END

        -- Script 857: the pastor is the cluster's own parish priest, or an active Pastor of the diocese who serves no parish.
        IF @PastorId IS NOT NULL AND @PastorId <> ISNULL(@CurrentPastorId, 0)
           AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                           WHERE u.Id = @PastorId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                             AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId))
                             AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.PastorId = u.Id AND p.IsDeleted = 0)
                             AND NOT EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = u.Id))
        BEGIN
            SELECT -11 AS Result, CAST(NULL AS nvarchar(250)) AS ParishName;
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

            EXEC Diocese.usp_Cluster_PostPastor @ClusterId = @NewId, @MainParishId = @MainParishId, @PastorId = @PastorId, @ByUserId = @CreatedBy;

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

            EXEC Diocese.usp_Cluster_PostPastor @ClusterId = @Id, @MainParishId = @MainParishId, @PastorId = @PastorId, @ByUserId = @UpdatedBy;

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
                   WHERE h.ClusterId = @Id AND h.DateTo IS NULL AND NOT (h.IsParishPriest = 1 AND h.UserId = ISNULL(@CurrentPastorId, 0)))
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            EXEC Diocese.usp_Cluster_PostPastor @ClusterId = @Id, @PastorId = NULL, @ByUserId = @UpdatedBy;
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
        SELECT c.Id, c.Code, c.Name, c.MainParishId, mp.Name AS MainParishName, c.Notes,
               pu.Id AS PastorId, LTRIM(RTRIM(pu.FirstName + N' ' + ISNULL(pu.LastName, N''))) AS PastorName
        FROM dbo.Cluster AS c
        INNER JOIN dbo.Parish AS mp ON mp.Id = c.MainParishId
        LEFT JOIN dbo.UserDetails AS pu ON pu.Id = @CurrentPastorId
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
        SELECT p.Id, p.Name + N' (' + p.City + N')' AS Name, cp.ClusterId, CAST(CASE WHEN p.PastorId IS NULL THEN 0 ELSE 1 END AS bit) AS HasParishPriest
        FROM dbo.Parish AS p
        LEFT JOIN dbo.ClusterParish AS cp ON cp.ParishId = p.Id
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;

        SELECT ISNULL(s.IsAutoCode, CAST(0 AS bit)) AS IsAutoCode, s.MissionParishPrefix AS Prefix
        FROM (SELECT @DioceseId AS DioceseId) AS d
        LEFT JOIN Diocese.DioceseSetting AS s ON s.DioceseId = d.DioceseId;

        -- Script 857: the pastors of the Parish Priest field: the free ones (ClusterId NULL) and the parish priest of each live cluster (its ClusterId).
        SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, cl.ClusterId
        FROM dbo.UserDetails AS u
        OUTER APPLY (SELECT TOP (1) h.ClusterId
                     FROM dbo.PriestHistory AS h
                     INNER JOIN dbo.Cluster AS k ON k.Id = h.ClusterId AND k.IsDeleted = 0
                     WHERE h.UserId = u.Id AND h.DateTo IS NULL AND h.IsParishPriest = 1
                     ORDER BY h.DateFrom DESC, h.Id DESC) AS cl
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId))
          AND (cl.ClusterId IS NOT NULL
               OR (NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.PastorId = u.Id AND p.IsDeleted = 0)
                   AND NOT EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = u.Id)))
        ORDER BY Name, u.Id;
    END
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_PastorTransfer_Manage
    @ActionId       int,
    @DioceseId      int,
    @Moves          nvarchar(max) = NULL,
    @TransferredBy  int           = NULL,
    @ParishId       int           = NULL,
    @TransferType   int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 4
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12;
    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1        -- transfer
    BEGIN
        IF @Moves IS NOT NULL AND (ISJSON(@Moves) = 0 OR LEFT(LTRIM(@Moves), 1) <> N'[')
            THROW 50003, 'The moves are not a JSON array.', 1;

        DECLARE @Move TABLE
        (
            RowNo          int IDENTITY (1, 1) PRIMARY KEY,
            UserId         int NULL,
            TargetParishId int NULL,
            TargetRoleId   int NULL,
            TargetClusterId int NULL,
            IsParishPriest bit NOT NULL DEFAULT (0),
            IsNoOp         bit NOT NULL DEFAULT (0)
        );

        BEGIN TRY
            -- Script 614: "AsParishPriest" says whether a role 6 move makes the person the parish priest (missing = true, the meaning before 614) or one of the pastors
            -- of the parish (a dbo.ParishClergy row 6). It means nothing for roles 11 and 12.
            -- Script 851: "TargetClusterId" posts the person to a cluster (its main parish, resolved below); missing or null = a move to TargetParishId.
            INSERT INTO @Move (UserId, TargetParishId, TargetRoleId, TargetClusterId, IsParishPriest)
            SELECT m.UserId, m.TargetParishId, m.TargetRoleId, m.TargetClusterId, CASE WHEN m.TargetRoleId = @PastorRoleId AND ISNULL(m.AsParishPriest, 1) = 1 THEN 1 ELSE 0 END
            FROM OPENJSON(ISNULL(@Moves, N'[]'))
                 WITH (UserId int '$.UserId', TargetParishId int '$.TargetParishId', TargetRoleId int '$.TargetRoleId', TargetClusterId int '$.TargetClusterId',
                       AsParishPriest bit '$.AsParishPriest') AS m;
        END TRY
        BEGIN CATCH
            THROW 50003, 'The moves are not valid JSON objects.', 1;
        END CATCH

        DECLARE @ErrorCode int, @ErrorUserId int;

        IF NOT EXISTS (SELECT 1 FROM @Move)
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS int) AS ErrorUserId;
            RETURN;
        END

        -- -2: the person must be a live active pastor, associate or assistant pastor of this diocese.
        SELECT TOP (1) @ErrorCode = -2, @ErrorUserId = m.UserId
        FROM @Move AS m
        WHERE m.UserId IS NULL
           OR NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                          WHERE u.Id = m.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                            AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId))
        ORDER BY m.RowNo;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        -- -3: the target role.
        SELECT TOP (1) @ErrorCode = -3, @ErrorUserId = m.UserId
        FROM @Move AS m
        WHERE m.TargetRoleId IS NULL OR m.TargetRoleId NOT IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
        ORDER BY m.RowNo;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        -- -9 (script 851): a cluster target must be a live cluster of this diocese; the move then goes to the cluster's main parish.
        SELECT TOP (1) @ErrorCode = -9, @ErrorUserId = m.UserId
        FROM @Move AS m
        WHERE m.TargetClusterId IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM dbo.Cluster AS c WHERE c.Id = m.TargetClusterId AND c.DioceseId = @DioceseId AND c.IsDeleted = 0)
        ORDER BY m.RowNo;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        UPDATE m SET TargetParishId = c.MainParishId
        FROM @Move AS m
        INNER JOIN dbo.Cluster AS c ON c.Id = m.TargetClusterId;

        -- -5: the target parish must be a live main parish of this diocese.
        SELECT TOP (1) @ErrorCode = -5, @ErrorUserId = m.UserId
        FROM @Move AS m
        WHERE m.TargetParishId IS NULL
           OR NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = m.TargetParishId AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0)
        ORDER BY m.RowNo;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        -- -4: a person at most once.
        SELECT TOP (1) @ErrorCode = -4, @ErrorUserId = d.UserId
        FROM (SELECT m.UserId, MIN(m.RowNo) AS FirstRow FROM @Move AS m GROUP BY m.UserId HAVING COUNT(*) > 1) AS d
        ORDER BY d.FirstRow;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        -- -6: at most one parish priest per target parish (any number of pastors that are not the parish priest).
        SELECT TOP (1) @ErrorCode = -6, @ErrorUserId = d.UserId
        FROM (SELECT m.TargetParishId, MIN(m.RowNo) AS FirstRow, MIN(m.UserId) AS UserId
              FROM @Move AS m WHERE m.IsParishPriest = 1 GROUP BY m.TargetParishId HAVING COUNT(*) > 1) AS d
        ORDER BY d.FirstRow;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        -- A person who already serves the target parish in the target role, as its parish priest or not as asked, stays where he is (a pastor of the parish can be made
        -- its parish priest and the parish priest one of its pastors). Script 851: the open posting must also be for the same cluster (or for none), so a person of
        -- the main parish can be posted to its cluster in the same role, and back.
        UPDATE m SET IsNoOp = 1
        FROM @Move AS m
        INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE u.ParishId = m.TargetParishId AND u.PrimaryRoleId = m.TargetRoleId
          AND ISNULL((SELECT h.ClusterId FROM dbo.PriestHistory AS h WHERE h.UserId = m.UserId AND h.DateTo IS NULL), 0) = ISNULL(m.TargetClusterId, 0)
          AND ((m.IsParishPriest = 1 AND EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = m.TargetParishId AND p.PastorId = m.UserId))
               OR (m.IsParishPriest = 0 AND EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc WHERE pc.ParishId = m.TargetParishId AND pc.UserId = m.UserId AND pc.RoleId = m.TargetRoleId)));

        DECLARE @Moved int = (SELECT COUNT(*) FROM @Move WHERE IsNoOp = 0);
        IF @Moved = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorUserId;
            RETURN;
        END

        -- The parish priests the moves displace: the current parish priest of a parish priest target that is not himself moved in this call.
        DECLARE @Displaced TABLE (UserId int NOT NULL PRIMARY KEY, ParishId int NOT NULL);
        INSERT INTO @Displaced (UserId, ParishId)
        SELECT p.PastorId, p.Id
        FROM @Move AS m
        INNER JOIN dbo.Parish AS p ON p.Id = m.TargetParishId
        WHERE m.IsNoOp = 0 AND m.IsParishPriest = 1 AND p.PastorId IS NOT NULL AND p.PastorId <> m.UserId
          AND NOT EXISTS (SELECT 1 FROM @Move AS o WHERE o.IsNoOp = 0 AND o.UserId = p.PastorId);

        BEGIN TRY
            BEGIN TRANSACTION;

            -- 1. Every moved person leaves his current posting.
            UPDATE p SET PastorId = NULL, UpdatedBy = @TransferredBy, UpdatedAt = @Now
            FROM dbo.Parish AS p
            WHERE p.PastorId IN (SELECT m.UserId FROM @Move AS m WHERE m.IsNoOp = 0);

            DELETE pc FROM dbo.ParishClergy AS pc WHERE pc.UserId IN (SELECT m.UserId FROM @Move AS m WHERE m.IsNoOp = 0);

            -- 2. The open posting of every moved and displaced person is closed.
            UPDATE h SET DateTo = CASE WHEN h.DateFrom > @Now THEN h.DateFrom ELSE @Now END
            FROM dbo.PriestHistory AS h
            WHERE h.DateTo IS NULL
              AND (h.UserId IN (SELECT m.UserId FROM @Move AS m WHERE m.IsNoOp = 0) OR h.UserId IN (SELECT d.UserId FROM @Displaced AS d));

            -- 3. A displaced pastor keeps role 6 but no parish.
            UPDATE u SET ParishId = NULL, UpdatedBy = @TransferredBy, UpdatedAt = @Now
            FROM dbo.UserDetails AS u
            INNER JOIN @Displaced AS d ON d.UserId = u.Id AND u.ParishId = d.ParishId;

            -- 4. The account of a moved person: parish, role, and the clergy row of dbo.UserRole.
            UPDATE u SET ParishId = m.TargetParishId, PrimaryRoleId = m.TargetRoleId, UpdatedBy = @TransferredBy, UpdatedAt = @Now
            FROM dbo.UserDetails AS u
            INNER JOIN @Move AS m ON m.UserId = u.Id AND m.IsNoOp = 0;

            DELETE ur FROM dbo.UserRole AS ur
            WHERE ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId) AND ur.UserId IN (SELECT m.UserId FROM @Move AS m WHERE m.IsNoOp = 0);

            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy)
            SELECT m.UserId, m.TargetRoleId, @TransferredBy FROM @Move AS m WHERE m.IsNoOp = 0;

            -- 5. The target: the parish priest of the parish, or a row of its clergy (a pastor that is not the parish priest, an associate or an assistant pastor).
            UPDATE p SET PastorId = m.UserId, UpdatedBy = @TransferredBy, UpdatedAt = @Now
            FROM dbo.Parish AS p
            INNER JOIN @Move AS m ON m.TargetParishId = p.Id AND m.IsNoOp = 0 AND m.IsParishPriest = 1;

            INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy)
            SELECT m.TargetParishId, m.UserId, m.TargetRoleId, @TransferredBy FROM @Move AS m WHERE m.IsNoOp = 0 AND m.IsParishPriest = 0;

            -- 6. The new open posting of every moved person, marked as a parish priest posting or not, with the cluster he serves (script 851; NULL for a parish move).
            INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, IsParishPriest, ClusterId, DateFrom, TransferredBy)
            SELECT m.UserId, m.TargetParishId, m.TargetRoleId, m.IsParishPriest, m.TargetClusterId, @Now, @TransferredBy FROM @Move AS m WHERE m.IsNoOp = 0 ORDER BY m.RowNo;

            COMMIT TRANSACTION;
            SELECT @Moved AS Result, CAST(NULL AS int) AS ErrorUserId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            -- A unique key refused a row that a parallel writer created after the checks: nothing was saved.
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -8 AS Result, CAST(NULL AS int) AS ErrorUserId;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @ParishFilter int = NULLIF(@ParishId, 0);
        DECLARE @TypeFilter int = NULLIF(@TransferType, 0);   -- script 857: 1 not posted to a live cluster, 2 posted to a live cluster

        IF @SortBy IN (N'lastName', N'parishName', N'roleName', N'dateFrom')
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
            LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.PriestHistory AS h ON h.UserId = u.Id AND h.DateTo IS NULL
            LEFT JOIN dbo.Cluster AS cl ON cl.Id = h.ClusterId AND cl.IsDeleted = 0
            CROSS APPLY (SELECT CAST(h.DateFrom AS date) AS S, CAST(SYSUTCDATETIME() AS date) AS E) AS t
            CROSS APPLY (SELECT CASE WHEN DATEADD(year, DATEDIFF(year, t.S, t.E), t.S) > t.E THEN DATEDIFF(year, t.S, t.E) - 1 ELSE DATEDIFF(year, t.S, t.E) END AS Y) AS yy
            CROSS APPLY (SELECT DATEADD(year, yy.Y, t.S) AS AfterYears) AS ay
            CROSS APPLY (SELECT CASE WHEN DATEADD(month, DATEDIFF(month, ay.AfterYears, t.E), ay.AfterYears) > t.E THEN DATEDIFF(month, ay.AfterYears, t.E) - 1 ELSE DATEDIFF(month, ay.AfterYears, t.E) END AS M) AS mm
            CROSS APPLY (SELECT DATEDIFF(day, DATEADD(month, mm.M, ay.AfterYears), t.E) AS D) AS dd
            CROSS APPLY (SELECT CASE WHEN t.S IS NULL OR t.E < t.S THEN NULL ELSE RTRIM(CONCAT(CASE WHEN yy.Y > 0 THEN CONCAT(yy.Y, CASE WHEN yy.Y = 1 THEN N' Year ' ELSE N' Years ' END) END, CASE WHEN mm.M > 0 THEN CONCAT(mm.M, CASE WHEN mm.M = 1 THEN N' Month ' ELSE N' Months ' END) END, CASE WHEN dd.D > 0 OR (yy.Y = 0 AND mm.M = 0) THEN CONCAT(dd.D, CASE WHEN dd.D = 1 THEN N' Day' ELSE N' Days' END) END)) END AS Txt) AS yt
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
              AND (@ParishFilter IS NULL OR u.ParishId = @ParishFilter)
              AND (@TypeFilter IS NULL OR (@TypeFilter = 1 AND cl.Id IS NULL) OR (@TypeFilter = 2 AND cl.Id IS NOT NULL))
              AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN p.Id IS NULL THEN NULL ELSE p.Name + N', ' + p.City END LIKE @Pattern OR CASE WHEN p.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END LIKE @Pattern OR yt.Txt LIKE @Pattern OR cl.Name LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'lastName' AND @SortDescending = 0 THEN u.LastName END ASC,
                     CASE WHEN @SortBy = N'lastName' AND @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortBy = N'parishName' AND @SortDescending = 0 THEN p.Name END ASC,
                     CASE WHEN @SortBy = N'parishName' AND @SortDescending = 1 THEN p.Name END DESC,
                     CASE WHEN @SortBy = N'roleName' AND @SortDescending = 0 THEN CASE WHEN p.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END END ASC,
                     CASE WHEN @SortBy = N'roleName' AND @SortDescending = 1 THEN CASE WHEN p.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END END DESC,
                     CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN h.DateFrom END ASC,
                     CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 1 THEN h.DateFrom END DESC,
                     u.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
            LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.PriestHistory AS h ON h.UserId = u.Id AND h.DateTo IS NULL
            LEFT JOIN dbo.Cluster AS cl ON cl.Id = h.ClusterId AND cl.IsDeleted = 0
            CROSS APPLY (SELECT CAST(h.DateFrom AS date) AS S, CAST(SYSUTCDATETIME() AS date) AS E) AS t
            CROSS APPLY (SELECT CASE WHEN DATEADD(year, DATEDIFF(year, t.S, t.E), t.S) > t.E THEN DATEDIFF(year, t.S, t.E) - 1 ELSE DATEDIFF(year, t.S, t.E) END AS Y) AS yy
            CROSS APPLY (SELECT DATEADD(year, yy.Y, t.S) AS AfterYears) AS ay
            CROSS APPLY (SELECT CASE WHEN DATEADD(month, DATEDIFF(month, ay.AfterYears, t.E), ay.AfterYears) > t.E THEN DATEDIFF(month, ay.AfterYears, t.E) - 1 ELSE DATEDIFF(month, ay.AfterYears, t.E) END AS M) AS mm
            CROSS APPLY (SELECT DATEDIFF(day, DATEADD(month, mm.M, ay.AfterYears), t.E) AS D) AS dd
            CROSS APPLY (SELECT CASE WHEN t.S IS NULL OR t.E < t.S THEN NULL ELSE RTRIM(CONCAT(CASE WHEN yy.Y > 0 THEN CONCAT(yy.Y, CASE WHEN yy.Y = 1 THEN N' Year ' ELSE N' Years ' END) END, CASE WHEN mm.M > 0 THEN CONCAT(mm.M, CASE WHEN mm.M = 1 THEN N' Month ' ELSE N' Months ' END) END, CASE WHEN dd.D > 0 OR (yy.Y = 0 AND mm.M = 0) THEN CONCAT(dd.D, CASE WHEN dd.D = 1 THEN N' Day' ELSE N' Days' END) END)) END AS Txt) AS yt
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
              AND (@ParishFilter IS NULL OR u.ParishId = @ParishFilter)
              AND (@TypeFilter IS NULL OR (@TypeFilter = 1 AND cl.Id IS NULL) OR (@TypeFilter = 2 AND cl.Id IS NOT NULL))
              AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN p.Id IS NULL THEN NULL ELSE p.Name + N', ' + p.City END LIKE @Pattern OR CASE WHEN p.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END LIKE @Pattern OR yt.Txt LIKE @Pattern OR cl.Name LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id, u.FirstName, u.LastName, u.ParishId, CASE WHEN p.Id IS NULL THEN NULL ELSE p.Name + N', ' + p.City END AS ParishName, u.PrimaryRoleId AS RoleId, r.Name AS RoleName,
               CAST(CASE WHEN p.PastorId = u.Id THEN 1 ELSE 0 END AS bit) AS IsParishPriest, h.DateFrom, cl.Id AS ClusterId, cl.Name AS ClusterName
        FROM @Page AS pg
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN dbo.PriestHistory AS h ON h.UserId = u.Id AND h.DateTo IS NULL
        LEFT JOIN dbo.Cluster AS cl ON cl.Id = h.ClusterId AND cl.IsDeleted = 0
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN dbo.PriestHistory AS h ON h.UserId = u.Id AND h.DateTo IS NULL
        LEFT JOIN dbo.Cluster AS cl ON cl.Id = h.ClusterId AND cl.IsDeleted = 0
        CROSS APPLY (SELECT CAST(h.DateFrom AS date) AS S, CAST(SYSUTCDATETIME() AS date) AS E) AS t
        CROSS APPLY (SELECT CASE WHEN DATEADD(year, DATEDIFF(year, t.S, t.E), t.S) > t.E THEN DATEDIFF(year, t.S, t.E) - 1 ELSE DATEDIFF(year, t.S, t.E) END AS Y) AS yy
        CROSS APPLY (SELECT DATEADD(year, yy.Y, t.S) AS AfterYears) AS ay
        CROSS APPLY (SELECT CASE WHEN DATEADD(month, DATEDIFF(month, ay.AfterYears, t.E), ay.AfterYears) > t.E THEN DATEDIFF(month, ay.AfterYears, t.E) - 1 ELSE DATEDIFF(month, ay.AfterYears, t.E) END AS M) AS mm
        CROSS APPLY (SELECT DATEDIFF(day, DATEADD(month, mm.M, ay.AfterYears), t.E) AS D) AS dd
        CROSS APPLY (SELECT CASE WHEN t.S IS NULL OR t.E < t.S THEN NULL ELSE RTRIM(CONCAT(CASE WHEN yy.Y > 0 THEN CONCAT(yy.Y, CASE WHEN yy.Y = 1 THEN N' Year ' ELSE N' Years ' END) END, CASE WHEN mm.M > 0 THEN CONCAT(mm.M, CASE WHEN mm.M = 1 THEN N' Month ' ELSE N' Months ' END) END, CASE WHEN dd.D > 0 OR (yy.Y = 0 AND mm.M = 0) THEN CONCAT(dd.D, CASE WHEN dd.D = 1 THEN N' Day' ELSE N' Days' END) END)) END AS Txt) AS yt
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
          AND (@ParishFilter IS NULL OR u.ParishId = @ParishFilter)
          AND (@TypeFilter IS NULL OR (@TypeFilter = 1 AND cl.Id IS NULL) OR (@TypeFilter = 2 AND cl.Id IS NOT NULL))
          AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN p.Id IS NULL THEN NULL ELSE p.Name + N', ' + p.City END LIKE @Pattern OR CASE WHEN p.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END LIKE @Pattern OR yt.Txt LIKE @Pattern OR cl.Name LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- options
    BEGIN
        SELECT p.Id, p.Name, p.City
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
    END
    ELSE                    -- cluster options (4, script 851)
    BEGIN
        SELECT c.Id, c.Name, c.MainParishId, mp.Name AS MainParishName, mp.City AS MainParishCity
        FROM dbo.Cluster AS c
        INNER JOIN dbo.Parish AS mp ON mp.Id = c.MainParishId AND mp.IsDeleted = 0
        WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0
        ORDER BY c.Name, c.Id;
    END
END
GO
