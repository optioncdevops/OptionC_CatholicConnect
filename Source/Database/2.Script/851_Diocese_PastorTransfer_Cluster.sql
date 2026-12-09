-- Clusters (owner request 2026-12-08, script 848): Diocese.usp_PastorTransfer_Manage version 4 (versions 1 to 3: scripts 084, 504 and 614, applied, not edited; the rules are in
-- the header of 084 and the changes of 614).
-- Changed:
--   ActionId 1 (transfer): every move of @Moves may carry "TargetClusterId" (int, missing or null = a move to a parish, as before). With a cluster, the person goes to the
--                        cluster's main parish (the sent TargetParishId is ignored) with the chosen role and parish-priest flag, exactly as a move to that parish, and his new
--                        posting (dbo.PriestHistory) carries the ClusterId: he serves the whole cluster. New answer -9: the cluster is not a live cluster of the diocese
--                        (checked after -3; the order is now -7, -2, -3, -9, -5, -4, -6). The no-op check also compares the cluster of the open posting, so a person who serves
--                        the main parish can be posted to its cluster in the same role (and back).
--   ActionId 2 (list):   the page gains ClusterId and ClusterName (the cluster of the open posting, NULL when none); the search also finds the cluster name.
--   ActionId 4 (new):    cluster options: the live clusters of the diocese with their main parish (Id, Name, MainParishId, MainParishName, MainParishCity), for the Transfer To
--                        list when the Type is "Cluster Parish" (a bounded list, returned whole).
-- Unchanged: parameters, ActionId 3, every other result code and result set: the text of 614.
-- Depends on: 848_dbo_Cluster.sql, 614_Diocese_ParishPastors.sql (replaced). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of 614, plus PK_Cluster, IX_Cluster_List.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_PastorTransfer_Manage
    @ActionId       int,
    @DioceseId      int,
    @Moves          nvarchar(max) = NULL,
    @TransferredBy  int           = NULL,
    @ParishId       int           = NULL,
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
