-- AIAssistant.usp_TenantUser_Manage: the users Acutis staff allow to use the assistant, chosen on the Add page of an AI Customer. Safe to run more than once.
-- Depends on 003. The users come from dbo.UserDetails; the "candidates" of an account are its own scope:
--   a parish account: the users of that parish; a diocese account: the users of the diocese with no parish, plus the users of every parish of the diocese
--   when the account's ApplyToChildParishes = 1. Inactive and deleted users are never candidates. A user outside that scope can never be allowed (no row is written).
-- @ActionId, in ascending order with no gaps: 1 = allow or stop allowing one user (DefaultNumber.One), 2 = replace the allowed set with a list (Two),
--   3 = RESERVED (Three; a user is stopped with IsAllowed = 0, the row and its dates are kept: the action ends in THROW),
--   4 = get the ids of the allowed users (Four), 5 = get the candidate list (Five): one page, then the total count.
-- Rows are never deleted: revoking sets IsAllowed = 0, RevokedBy and RevokedOn; allowing again clears them and sets GrantedBy and GrantedOn.
-- Every change writes a TenantAiAccountEvent row and bumps ConfigVersion. The audit columns come from the signed-in user, never from the request.
-- Indexes used: UX_TenantAiUserAccess_Account_User, IX_TenantAiUserAccess_UserId; dbo.UserDetails by DioceseId / ParishId (existing indexes).
CREATE OR ALTER PROCEDURE AIAssistant.usp_TenantUser_Manage
    @ActionId       int,
    @AccountId      int           = NULL,
    @UserId         int           = NULL,
    @IsAllowed      bit           = NULL,
    @Language       nvarchar(10)  = NULL,
    @UserIds        nvarchar(max) = NULL,   -- comma separated user ids for ActionId 2
    @ParishId       int           = NULL,   -- list filter: only the users of this parish
    @OnlyAllowed    bit           = NULL,   -- list filter: only the allowed users
    @GrantedBy      int           = NULL,
    @RevokedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- allow or stop allowing one user
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Rows int = 0;

            IF EXISTS (SELECT 1
                       FROM AIAssistant.TenantAiAccount AS a
                       INNER JOIN dbo.UserDetails AS u ON u.Id = @UserId AND u.IsActive = 1 AND u.IsDeleted = 0
                       WHERE a.Id = @AccountId
                         AND ((a.TenantType = 2 AND u.ParishId = a.ParishId)
                           OR (a.TenantType = 1 AND u.DioceseId = a.DioceseId AND (u.ParishId IS NULL OR a.ApplyToChildParishes = 1))))
            BEGIN
                MERGE AIAssistant.TenantAiUserAccess AS target
                USING (SELECT @AccountId AS AccountId, @UserId AS UserId) AS source
                ON target.AccountId = source.AccountId AND target.UserId = source.UserId
                WHEN MATCHED AND (target.IsAllowed <> @IsAllowed OR ISNULL(target.Language, N'') <> ISNULL(@Language, N'')) THEN
                    UPDATE SET IsAllowed = @IsAllowed, Language = @Language,
                               GrantedBy = CASE WHEN @IsAllowed = 1 THEN @GrantedBy ELSE target.GrantedBy END,
                               GrantedOn = CASE WHEN @IsAllowed = 1 AND target.IsAllowed = 0 THEN SYSUTCDATETIME() ELSE target.GrantedOn END,
                               RevokedBy = CASE WHEN @IsAllowed = 0 THEN @RevokedBy ELSE NULL END,
                               RevokedOn = CASE WHEN @IsAllowed = 0 THEN SYSUTCDATETIME() ELSE NULL END
                WHEN NOT MATCHED BY TARGET THEN
                    INSERT (AccountId, UserId, IsAllowed, Language, GrantedBy, RevokedBy, RevokedOn)
                    VALUES (@AccountId, @UserId, @IsAllowed, @Language, @GrantedBy, CASE WHEN @IsAllowed = 0 THEN @RevokedBy END, CASE WHEN @IsAllowed = 0 THEN SYSUTCDATETIME() END);
                SET @Rows = @@ROWCOUNT;

                IF @Rows > 0
                BEGIN
                    INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy)
                    VALUES (@AccountId, CASE WHEN @IsAllowed = 1 THEN N'UserAllowed' ELSE N'UserStopped' END, CONCAT(N'User ', @UserId), CASE WHEN @IsAllowed = 1 THEN @GrantedBy ELSE @RevokedBy END);
                    UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
                END;
            END;
            COMMIT TRANSACTION;
            SELECT @Rows AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- replace the allowed set with the list
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Wanted TABLE (UserId int NOT NULL PRIMARY KEY);
            INSERT INTO @Wanted (UserId)
            SELECT DISTINCT TRY_CAST(value AS int) FROM STRING_SPLIT(ISNULL(@UserIds, N''), N',') WHERE TRY_CAST(value AS int) IS NOT NULL;

            DECLARE @Candidate TABLE (UserId int NOT NULL PRIMARY KEY);
            INSERT INTO @Candidate (UserId)
            SELECT u.Id
            FROM AIAssistant.TenantAiAccount AS a
            INNER JOIN dbo.UserDetails AS u ON u.IsActive = 1 AND u.IsDeleted = 0
            WHERE a.Id = @AccountId
              AND ((a.TenantType = 2 AND u.ParishId = a.ParishId)
                OR (a.TenantType = 1 AND u.DioceseId = a.DioceseId AND (u.ParishId IS NULL OR a.ApplyToChildParishes = 1)));

            DECLARE @Changed TABLE (UserId int NOT NULL, NowAllowed bit NOT NULL);

            -- stop the allowed users that are not in the list
            UPDATE x SET IsAllowed = 0, RevokedBy = @RevokedBy, RevokedOn = SYSUTCDATETIME()
            OUTPUT inserted.UserId, inserted.IsAllowed INTO @Changed (UserId, NowAllowed)
            FROM AIAssistant.TenantAiUserAccess AS x
            WHERE x.AccountId = @AccountId AND x.IsAllowed = 1 AND NOT EXISTS (SELECT 1 FROM @Wanted AS w WHERE w.UserId = x.UserId);

            -- allow again the stopped users that are in the list and in scope
            UPDATE x SET IsAllowed = 1, GrantedBy = @GrantedBy, GrantedOn = SYSUTCDATETIME(), RevokedBy = NULL, RevokedOn = NULL
            OUTPUT inserted.UserId, inserted.IsAllowed INTO @Changed (UserId, NowAllowed)
            FROM AIAssistant.TenantAiUserAccess AS x
            WHERE x.AccountId = @AccountId AND x.IsAllowed = 0 AND EXISTS (SELECT 1 FROM @Wanted AS w INNER JOIN @Candidate AS c ON c.UserId = w.UserId WHERE w.UserId = x.UserId);

            -- allow the new users that are in the list and in scope
            INSERT INTO AIAssistant.TenantAiUserAccess (AccountId, UserId, IsAllowed, GrantedBy)
            OUTPUT inserted.UserId, inserted.IsAllowed INTO @Changed (UserId, NowAllowed)
            SELECT @AccountId, w.UserId, 1, @GrantedBy
            FROM @Wanted AS w
            INNER JOIN @Candidate AS c ON c.UserId = w.UserId
            WHERE NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiUserAccess AS x WHERE x.AccountId = @AccountId AND x.UserId = w.UserId);

            DECLARE @ChangedCount int = (SELECT COUNT(1) FROM @Changed);
            IF @ChangedCount > 0
            BEGIN
                INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy)
                SELECT @AccountId, CASE WHEN NowAllowed = 1 THEN N'UserAllowed' ELSE N'UserStopped' END, CONCAT(N'User ', UserId), CASE WHEN NowAllowed = 1 THEN @GrantedBy ELSE @RevokedBy END
                FROM @Changed;
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            END;
            COMMIT TRANSACTION;
            SELECT @ChangedCount AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved: a user is stopped, never deleted
        THROW 50003, 'A user is stopped with IsAllowed = 0 and the row is kept; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- ids of the allowed users
        SELECT UserId FROM AIAssistant.TenantAiUserAccess WHERE AccountId = @AccountId AND IsAllowed = 1 ORDER BY UserId;
    ELSE IF @ActionId = 5   -- candidate list: one page, then the total count
    BEGIN
        ;WITH Candidate AS
        (
            SELECT u.Id AS UserId, LTRIM(CONCAT(u.FirstName, N' ', u.LastName)) AS FullName, u.Email, r.Name AS RoleName, u.ParishId, p.Name AS ParishName,
                   CAST(ISNULL(x.IsAllowed, 0) AS bit) AS IsAllowed, x.Language
            FROM AIAssistant.TenantAiAccount AS a
            INNER JOIN dbo.UserDetails AS u ON u.IsActive = 1 AND u.IsDeleted = 0
                   AND ((a.TenantType = 2 AND u.ParishId = a.ParishId)
                     OR (a.TenantType = 1 AND u.DioceseId = a.DioceseId AND (u.ParishId IS NULL OR a.ApplyToChildParishes = 1)))
            LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId
            LEFT JOIN AIAssistant.TenantAiUserAccess AS x ON x.AccountId = a.Id AND x.UserId = u.Id
            WHERE a.Id = @AccountId
              AND (@ParishId IS NULL OR u.ParishId = @ParishId)
              AND (@OnlyAllowed IS NULL OR @OnlyAllowed = 0 OR x.IsAllowed = 1)
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        )
        SELECT c.UserId, c.FullName, c.Email, c.RoleName, c.ParishId, c.ParishName, c.IsAllowed, c.Language
        FROM Candidate AS c
        ORDER BY CASE WHEN @SortBy = N'FullName' AND @SortDescending = 1 THEN c.FullName END DESC,
                 CASE WHEN ISNULL(@SortBy, N'FullName') = N'FullName' AND @SortDescending = 0 THEN c.FullName END ASC,
                 CASE WHEN @SortBy = N'Email' AND @SortDescending = 1 THEN c.Email END DESC,
                 CASE WHEN @SortBy = N'Email' AND @SortDescending = 0 THEN c.Email END ASC,
                 CASE WHEN @SortBy = N'RoleName' AND @SortDescending = 1 THEN c.RoleName END DESC,
                 CASE WHEN @SortBy = N'RoleName' AND @SortDescending = 0 THEN c.RoleName END ASC,
                 c.UserId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.TenantAiAccount AS a
        INNER JOIN dbo.UserDetails AS u ON u.IsActive = 1 AND u.IsDeleted = 0
               AND ((a.TenantType = 2 AND u.ParishId = a.ParishId)
                 OR (a.TenantType = 1 AND u.DioceseId = a.DioceseId AND (u.ParishId IS NULL OR a.ApplyToChildParishes = 1)))
        LEFT JOIN AIAssistant.TenantAiUserAccess AS x ON x.AccountId = a.Id AND x.UserId = u.Id
        WHERE a.Id = @AccountId
          AND (@ParishId IS NULL OR u.ParishId = @ParishId)
          AND (@OnlyAllowed IS NULL OR @OnlyAllowed = 0 OR x.IsAllowed = 1)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
