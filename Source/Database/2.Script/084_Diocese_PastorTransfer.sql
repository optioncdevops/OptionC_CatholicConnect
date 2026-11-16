-- The Pastor Transfer page of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md row 3.6, phase 3), managed by Diocese.usp_PastorTransfer_Manage. Replaces the legacy
-- [Diocese].[GetPastorList] and [Diocese].[PastorTransfer] (a loop over comma-and-dollar packed strings with no transaction, whose "assistant" and "associate" columns were swapped against the
-- pastor save, that trusted a diocese id and a user id sent by the browser and never checked that the pastors and parishes belonged to that diocese).
-- Model: pastors are dbo.UserDetails accounts with PrimaryRoleId 6 (Pastor), 11 (Associate Pastor) or 12 (Assistant Pastor); dbo.Parish.PastorId is the pastor of a parish, dbo.ParishClergy
-- holds its associate (11) and assistant (12) pastors, dbo.UserDetails.ParishId is where a person serves, and dbo.PriestHistory (script 082) holds the postings, one open row per person.
-- Bishops (role 4) are not transferred. Every action is limited to @DioceseId (the signed-in user's, from the token, never the browser).
-- @ActionId, in ascending order with no gaps (DefaultNumber.One ...):
--   1 = transfer (One)      @Moves is a JSON array [{ "UserId": 12, "TargetParishId": 5, "TargetRoleId": 6 }, ...]; people who stay where they are are simply not sent. Result: ONE row with TWO columns,
--                           Result = the number of people moved (0 when every row was already in place), or a negative code below; ErrorUserId = the person the code is about (NULL when it is
--                           about no single person). All or nothing in ONE transaction. Per moved person: he leaves his current posting (Parish.PastorId cleared when he was that parish's pastor, his
--                           dbo.ParishClergy rows deleted), his open dbo.PriestHistory row is closed (DateTo = now), dbo.UserDetails.ParishId and PrimaryRoleId become the target parish and role, his
--                           clergy row of dbo.UserRole is replaced by the new role (other roles are kept), a pastor target sets Parish.PastorId, an associate or assistant target adds a
--                           dbo.ParishClergy row, and a new open dbo.PriestHistory row (parish, role, now, @TransferredBy) is written. A pastor already serving the target parish as target role is a
--                           no-op row. A target parish whose current pastor is NOT moved in the same call takes the new pastor and the previous pastor is detached (his ParishId is cleared and his
--                           open history row closed, his role stays 6); a pastor moved out while another is moved in, and a swap of two pastors between two parishes, work in one call.
--   2 = get list (Two)      two result sets: the page, then TotalCount. The active pastors, associate pastors and assistant pastors of the diocese with the parish they serve ("Name, City"), the
--                           current role and the date the open posting started (the API computes the years). @ParishId (NULL or 0 = every parish) limits the list to one parish. Search: prefix of the
--                           first or last name. Sort: firstName (default), lastName, parishName, roleName, dateFrom; every sort ends with Id.
--   3 = options (Three)     one result set: the live main parishes of the diocese (Id, Name, City), for the Transfer To lists and the filter.
-- Result codes of action 1 (the Result column): -2 a person is not a live active pastor, associate or assistant pastor of the diocese (or the UserId is missing), -3 the target role is not 6, 11
-- or 12, -4 a person appears twice in the call, -5 the target parish is not a live main parish of the diocese, -6 two pastors (role 6) are sent to the same parish, -7 the call holds no move,
-- -8 a parallel change collided with this one (nothing was saved, repeat the call). The checks run in the order -7, -2, -3, -5, -4, -6 and report the first failing person (lowest row).
-- Errors: unknown @ActionId THROW 50001, @Moves that is not a JSON array of objects THROW 50003.
-- Depends on: 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 082_Diocese_Person.sql (dbo.PriestHistory). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: PK_UserDetails, IX_UserDetails_DioceseId_PrimaryRoleId (the list), IX_Parish_PastorId, IX_ParishClergy_UserId, UX_PriestHistory_UserId_Open, IX_PriestHistory_UserId_DateFrom.
-- Plan check: see the entry of 2026-11-14 in .claude/phases/Diocese/phase-3-clergy-religious-institutes/LOG.md.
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

    IF @ActionId NOT BETWEEN 1 AND 3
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
            IsNoOp         bit NOT NULL DEFAULT (0)
        );

        BEGIN TRY
            INSERT INTO @Move (UserId, TargetParishId, TargetRoleId)
            SELECT m.UserId, m.TargetParishId, m.TargetRoleId
            FROM OPENJSON(ISNULL(@Moves, N'[]')) WITH (UserId int '$.UserId', TargetParishId int '$.TargetParishId', TargetRoleId int '$.TargetRoleId') AS m;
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

        -- -6: at most one pastor per target parish.
        SELECT TOP (1) @ErrorCode = -6, @ErrorUserId = d.UserId
        FROM (SELECT m.TargetParishId, MIN(m.RowNo) AS FirstRow, MIN(m.UserId) AS UserId
              FROM @Move AS m WHERE m.TargetRoleId = @PastorRoleId GROUP BY m.TargetParishId HAVING COUNT(*) > 1) AS d
        ORDER BY d.FirstRow;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        -- A person who already serves the target parish in the target role stays where he is.
        UPDATE m SET IsNoOp = 1
        FROM @Move AS m
        INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE u.ParishId = m.TargetParishId AND u.PrimaryRoleId = m.TargetRoleId
          AND ((m.TargetRoleId = @PastorRoleId AND EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = m.TargetParishId AND p.PastorId = m.UserId))
               OR (m.TargetRoleId <> @PastorRoleId AND EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc WHERE pc.ParishId = m.TargetParishId AND pc.UserId = m.UserId AND pc.RoleId = m.TargetRoleId)));

        DECLARE @Moved int = (SELECT COUNT(*) FROM @Move WHERE IsNoOp = 0);
        IF @Moved = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorUserId;
            RETURN;
        END

        -- The pastors the moves displace: the current pastor of a pastor target that is not himself moved in this call.
        DECLARE @Displaced TABLE (UserId int NOT NULL PRIMARY KEY, ParishId int NOT NULL);
        INSERT INTO @Displaced (UserId, ParishId)
        SELECT p.PastorId, p.Id
        FROM @Move AS m
        INNER JOIN dbo.Parish AS p ON p.Id = m.TargetParishId
        WHERE m.IsNoOp = 0 AND m.TargetRoleId = @PastorRoleId AND p.PastorId IS NOT NULL AND p.PastorId <> m.UserId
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

            -- 5. The target: the pastor of the parish, or a row of its clergy.
            UPDATE p SET PastorId = m.UserId, UpdatedBy = @TransferredBy, UpdatedAt = @Now
            FROM dbo.Parish AS p
            INNER JOIN @Move AS m ON m.TargetParishId = p.Id AND m.IsNoOp = 0 AND m.TargetRoleId = @PastorRoleId;

            INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy)
            SELECT m.TargetParishId, m.UserId, m.TargetRoleId, @TransferredBy FROM @Move AS m WHERE m.IsNoOp = 0 AND m.TargetRoleId <> @PastorRoleId;

            -- 6. The new open posting of every moved person.
            INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, DateFrom, TransferredBy)
            SELECT m.UserId, m.TargetParishId, m.TargetRoleId, @Now, @TransferredBy FROM @Move AS m WHERE m.IsNoOp = 0 ORDER BY m.RowNo;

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
        DECLARE @Prefix nvarchar(101) = CASE WHEN @Search IS NULL THEN NULL ELSE @Search + N'%' END;
        DECLARE @ParishFilter int = NULLIF(@ParishId, 0);

        IF @SortBy IN (N'lastName', N'parishName', N'roleName', N'dateFrom')
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
            LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.PriestHistory AS h ON h.UserId = u.Id AND h.DateTo IS NULL
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
              AND (@ParishFilter IS NULL OR u.ParishId = @ParishFilter)
              AND (@Prefix IS NULL OR u.FirstName LIKE @Prefix OR u.LastName LIKE @Prefix)
            ORDER BY CASE WHEN @SortBy = N'lastName' AND @SortDescending = 0 THEN u.LastName END ASC,
                     CASE WHEN @SortBy = N'lastName' AND @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortBy = N'parishName' AND @SortDescending = 0 THEN p.Name END ASC,
                     CASE WHEN @SortBy = N'parishName' AND @SortDescending = 1 THEN p.Name END DESC,
                     CASE WHEN @SortBy = N'roleName' AND @SortDescending = 0 THEN r.Name END ASC,
                     CASE WHEN @SortBy = N'roleName' AND @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN h.DateFrom END ASC,
                     CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 1 THEN h.DateFrom END DESC,
                     u.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
              AND (@ParishFilter IS NULL OR u.ParishId = @ParishFilter)
              AND (@Prefix IS NULL OR u.FirstName LIKE @Prefix OR u.LastName LIKE @Prefix)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id, u.FirstName, u.LastName, u.ParishId, CASE WHEN p.Id IS NULL THEN NULL ELSE p.Name + N', ' + p.City END AS ParishName, u.PrimaryRoleId AS RoleId, r.Name AS RoleName, h.DateFrom
        FROM @Page AS pg
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN dbo.PriestHistory AS h ON h.UserId = u.Id AND h.DateTo IS NULL
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
          AND (@ParishFilter IS NULL OR u.ParishId = @ParishFilter)
          AND (@Prefix IS NULL OR u.FirstName LIKE @Prefix OR u.LastName LIKE @Prefix)
        OPTION (RECOMPILE);
    END
    ELSE                    -- options (3)
    BEGIN
        SELECT p.Id, p.Name, p.City
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
    END
END
GO
