-- Religious Congregations, phase RC6 (Doc/Migration/ReligiousCongregation/README.md section 10, decision RC15; section 10.2 PortalUser and the Acutis CongregationUser controller):
-- the accounts of the Congregation portal. Called by two services with different scopes, always set by the server:
--   ParishAcutis (feature 10, onboarding):  @CongregationId = the congregation of the master being edited, @ScopeProvinceId NULL, @ManagedRole NULL (every account of the congregation),
--                                           inserts Provincials (@PortalRole 1) with a typed password.
--   Diocese API, PortalUser (a Provincial): @CongregationId and @ScopeProvinceId from the token, @ManagedRole 2 (only Local Superiors are changed), inserts Local Superiors
--                                           (@PortalRole 2) with a random password and an invite token (@TokenHash, valid @ExpiryMinutes).
-- An account is a dbo.UserDetails row (no diocese, no parish, PrimaryRoleId 8 Religious Men for a men's congregation, 9 Religious Women for a women's, HasCongregationPortalAccess 1)
-- plus its dbo.CongregationUser row; both are written in one transaction. The e-mail is unique among the accounts that are not deleted (UX_UserDetails_Email).
-- Rules: a Provincial of a congregation that has active provinces must have one of them (a congregation without provinces: ProvinceId NULL); a Local Superior's house is a house (not
-- deleted) of a presence (not deleted) of the congregation, inside @ScopeProvinceId when given, and the row takes the province of that presence.
-- @ActionId, in order with no gap (DefaultNumber in C#):
--   1 = insert (One)            the new UserId, or -1 congregation not found, -2 e-mail used by another account, -3 province required or not of the congregation, -4 house required or not
--                               in scope. A @TokenHash given also stores an invite token (dbo.CongregationPasswordReset).
--   2 = update (Two)            1 done, 0 not found (another congregation, outside the scope, or not @ManagedRole), -2, -3, -4. Names and e-mail; a Provincial's province (rules above);
--                               a Local Superior's house when @HouseId is given (NULL keeps it); @IsActive when given (NULL keeps it).
--   3 = deactivate (Three)      1 done (also when already inactive), 0 not found. CongregationUser.IsActive = 0 and every unused token of the account is marked used.
--   4 = get by id (Four)        one row (no row when not found): the list columns below. Read scope: @CongregationId and @ScopeProvinceId (not @ManagedRole).
--   5 = get list (Five)         one page, then the total count. Columns: Id (UserId), CongregationId, FirstName, LastName, Email, Role, ProvinceId, ProvinceName, HouseId, HouseName,
--                               PresenceId, DioceseName (the diocese of the house's presence; NULL for a Provincial), IsActive, LastSignInAt. Filters @Role, @IsActive; @Search is a
--                               prefix of the first name, last name or e-mail; @SortBy name (default), email, role, province, house, diocese, status, lastSignInAt (tie-breaker last
--                               name, first name, id).
--   6 = reset password (Six)    1 done, 0 not found (write scope). @Password given: the new password (Acutis); @TokenHash given: a new reset token, the earlier unused ones used (portal).
--   Unknown ActionId: THROW 50001.
-- Indexes relied on: IX_CongregationUser_CongregationId (CongregationId, ProvinceId), UX_CongregationUser_UserId, PK_UserDetails, UX_UserDetails_Email, PK_CongregationHouse,
-- PK_CongregationPresence, PK_Diocese, IX_CongregationProvince_CongregationId, IX_CongregationPasswordReset_UserId_CreatedAt. Plan check: db-plan-353-congregation-user.sql (RC6 TEST.md).
-- Depends on: 351_dbo_CongregationUser.sql, 117_dbo_PasswordEncryption_Passphrase.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE dbo.usp_CongregationUser_Manage
    @ActionId        int,
    @CongregationId  int,
    @ScopeProvinceId int           = NULL,
    @ManagedRole     tinyint       = NULL,
    @Id              int           = NULL,
    @PortalRole      tinyint       = NULL,
    @ProvinceId      int           = NULL,
    @HouseId         int           = NULL,
    @FirstName       nvarchar(100) = NULL,
    @LastName        nvarchar(100) = NULL,
    @Email           nvarchar(255) = NULL,
    @Password        nvarchar(40)  = NULL,
    @TokenHash       char(64)      = NULL,
    @ExpiryMinutes   int           = NULL,
    @IsActive        bit           = NULL,
    @Role            tinyint       = NULL,
    @CreatedBy       int           = NULL,
    @UpdatedBy       int           = NULL,
    @PageNumber      int           = 1,
    @PageSize        int           = 10,
    @Search          nvarchar(100) = NULL,
    @SortBy          nvarchar(50)  = NULL,
    @SortDescending  bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @Password;
    DECLARE @PasswordEncrypted varbinary(512), @HouseProvinceId int, @HouseOk bit = 0, @RowRole tinyint, @RowFound bit = 0;

    IF @ActionId = 1        -- insert
    BEGIN
        DECLARE @CongregationType tinyint, @NewId int;

        SELECT @CongregationType = c.CongregationType FROM dbo.Congregation AS c WHERE c.Id = @CongregationId AND c.IsDeleted = 0;
        IF @CongregationType IS NULL
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END;

        IF EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = @Email AND u.IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END;

        IF @PortalRole = 1
        BEGIN
            IF (@ProvinceId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.CongregationProvince AS v WHERE v.Id = @ProvinceId AND v.CongregationId = @CongregationId AND v.IsDeleted = 0))
               OR (@ProvinceId IS NULL AND EXISTS (SELECT 1 FROM dbo.CongregationProvince AS v WHERE v.CongregationId = @CongregationId AND v.IsDeleted = 0 AND v.IsActive = 1))
            BEGIN
                SELECT -3 AS Result;
                RETURN;
            END;
            SET @HouseId = NULL;
        END
        ELSE
        BEGIN
            SELECT @HouseOk = 1, @HouseProvinceId = p.ProvinceId
            FROM dbo.CongregationHouse AS h
            INNER JOIN dbo.CongregationPresence AS p ON p.Id = h.PresenceId AND p.IsDeleted = 0
            WHERE h.Id = @HouseId AND h.IsDeleted = 0 AND p.CongregationId = @CongregationId AND (@ScopeProvinceId IS NULL OR p.ProvinceId = @ScopeProvinceId);

            IF @HouseOk = 0
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END;
            SET @ProvinceId = @HouseProvinceId;
        END;

        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, HasCongregationPortalAccess, CreatedBy)
            VALUES (NULL, NULL, @Email, @PasswordEncrypted, @FirstName, @LastName, CASE WHEN @CongregationType = 1 THEN 8 ELSE 9 END, 1, 1, @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.CongregationUser (UserId, CongregationId, ProvinceId, HouseId, PortalRole, IsActive, CreatedBy)
            VALUES (@NewId, @CongregationId, @ProvinceId, @HouseId, @PortalRole, 1, @CreatedBy);

            IF @TokenHash IS NOT NULL
                INSERT INTO dbo.CongregationPasswordReset (UserId, TokenHash, ExpiresAt) VALUES (@NewId, @TokenHash, DATEADD(MINUTE, @ExpiryMinutes, @Now));

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -2 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId IN (2, 3, 6)  -- update, deactivate, reset password (write scope)
    BEGIN
        SELECT @RowFound = 1, @RowRole = cu.PortalRole
        FROM dbo.CongregationUser AS cu
        INNER JOIN dbo.UserDetails AS u ON u.Id = cu.UserId AND u.IsDeleted = 0
        WHERE cu.UserId = @Id AND cu.CongregationId = @CongregationId
          AND (@ScopeProvinceId IS NULL OR cu.ProvinceId = @ScopeProvinceId)
          AND (@ManagedRole IS NULL OR cu.PortalRole = @ManagedRole);

        IF @RowFound = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        IF @ActionId = 2
        BEGIN
            IF EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.Id <> @Id)
            BEGIN
                SELECT -2 AS Result;
                RETURN;
            END;

            IF @RowRole = 1
            BEGIN
                IF (@ProvinceId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.CongregationProvince AS v WHERE v.Id = @ProvinceId AND v.CongregationId = @CongregationId AND v.IsDeleted = 0))
                   OR (@ProvinceId IS NULL AND EXISTS (SELECT 1 FROM dbo.CongregationProvince AS v WHERE v.CongregationId = @CongregationId AND v.IsDeleted = 0 AND v.IsActive = 1))
                BEGIN
                    SELECT -3 AS Result;
                    RETURN;
                END;
            END
            ELSE IF @HouseId IS NOT NULL
            BEGIN
                SELECT @HouseOk = 1, @HouseProvinceId = p.ProvinceId
                FROM dbo.CongregationHouse AS h
                INNER JOIN dbo.CongregationPresence AS p ON p.Id = h.PresenceId AND p.IsDeleted = 0
                WHERE h.Id = @HouseId AND h.IsDeleted = 0 AND p.CongregationId = @CongregationId AND (@ScopeProvinceId IS NULL OR p.ProvinceId = @ScopeProvinceId);

                IF @HouseOk = 0
                BEGIN
                    SELECT -4 AS Result;
                    RETURN;
                END;
            END;

            BEGIN TRY
                BEGIN TRANSACTION;

                UPDATE dbo.UserDetails
                SET FirstName = @FirstName, LastName = @LastName, Email = @Email, UpdatedBy = @UpdatedBy, UpdatedAt = @Now
                WHERE Id = @Id;

                UPDATE dbo.CongregationUser
                SET ProvinceId = CASE WHEN @RowRole = 1 THEN @ProvinceId WHEN @HouseId IS NOT NULL THEN @HouseProvinceId ELSE ProvinceId END,
                    HouseId = CASE WHEN @RowRole = 2 AND @HouseId IS NOT NULL THEN @HouseId ELSE HouseId END,
                    IsActive = ISNULL(@IsActive, IsActive),
                    UpdatedBy = @UpdatedBy, UpdatedAt = @Now
                WHERE UserId = @Id;

                COMMIT TRANSACTION;
                SELECT 1 AS Result;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                IF ERROR_NUMBER() IN (2601, 2627)
                BEGIN
                    SELECT -2 AS Result;
                    RETURN;
                END;

                THROW;
            END CATCH
        END
        ELSE IF @ActionId = 3
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                UPDATE dbo.CongregationUser SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE UserId = @Id;
                UPDATE dbo.CongregationPasswordReset SET UsedAt = @Now WHERE UserId = @Id AND UsedAt IS NULL;

                COMMIT TRANSACTION;
                SELECT 1 AS Result;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                THROW;
            END CATCH
        END
        ELSE
        BEGIN
            IF @GivenPassword IS NOT NULL
                EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            BEGIN TRY
                BEGIN TRANSACTION;

                IF @PasswordEncrypted IS NOT NULL
                    UPDATE dbo.UserDetails SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE Id = @Id;

                UPDATE dbo.CongregationPasswordReset SET UsedAt = @Now WHERE UserId = @Id AND UsedAt IS NULL;

                IF @TokenHash IS NOT NULL
                    INSERT INTO dbo.CongregationPasswordReset (UserId, TokenHash, ExpiresAt) VALUES (@Id, @TokenHash, DATEADD(MINUTE, @ExpiryMinutes, @Now));

                UPDATE dbo.CongregationUser SET UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE UserId = @Id;

                COMMIT TRANSACTION;
                SELECT 1 AS Result;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                THROW;
            END CATCH
        END
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT cu.UserId AS Id, cu.CongregationId, u.FirstName, ISNULL(u.LastName, N'') AS LastName, u.Email, cu.PortalRole AS Role, cu.ProvinceId, v.Name AS ProvinceName,
               cu.HouseId, h.Name AS HouseName, h.PresenceId, d.Name AS DioceseName, cu.IsActive, cu.LastSignInAt
        FROM dbo.CongregationUser AS cu
        INNER JOIN dbo.UserDetails AS u ON u.Id = cu.UserId AND u.IsDeleted = 0
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = cu.ProvinceId
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = cu.HouseId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = h.PresenceId
        LEFT JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE cu.UserId = @Id AND cu.CongregationId = @CongregationId AND (@ScopeProvinceId IS NULL OR cu.ProvinceId = @ScopeProvinceId);
    END
    ELSE IF @ActionId = 5   -- get list
    BEGIN
        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, FirstName nvarchar(100) NOT NULL, LastName nvarchar(100) NOT NULL, Email nvarchar(255) NOT NULL, Role tinyint NOT NULL,
                             ProvinceName nvarchar(150) NULL, HouseName nvarchar(200) NULL, DioceseName nvarchar(250) NULL, IsActive bit NOT NULL, LastSignInAt datetime2(3) NULL);
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        -- The accounts of one congregation are few: read once by IX_CongregationUser_CongregationId, filtered, sorted and paged.
        INSERT INTO @Rows (Id, FirstName, LastName, Email, Role, ProvinceName, HouseName, DioceseName, IsActive, LastSignInAt)
        SELECT cu.UserId, u.FirstName, ISNULL(u.LastName, N''), u.Email, cu.PortalRole, v.Name, h.Name, d.Name, cu.IsActive, cu.LastSignInAt
        FROM dbo.CongregationUser AS cu
        INNER JOIN dbo.UserDetails AS u ON u.Id = cu.UserId AND u.IsDeleted = 0
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = cu.ProvinceId
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = cu.HouseId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = h.PresenceId
        LEFT JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE cu.CongregationId = @CongregationId AND (@ScopeProvinceId IS NULL OR cu.ProvinceId = @ScopeProvinceId)
          AND (@Role IS NULL OR cu.PortalRole = @Role)
          AND (@IsActive IS NULL OR cu.IsActive = @IsActive)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%');

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM @Rows AS r
        ORDER BY CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN r.Email END ASC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN r.Email END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN r.Role END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN r.Role END DESC,
                 CASE WHEN @SortBy = N'province' AND @SortDescending = 0 THEN r.ProvinceName END ASC,
                 CASE WHEN @SortBy = N'province' AND @SortDescending = 1 THEN r.ProvinceName END DESC,
                 CASE WHEN @SortBy = N'house' AND @SortDescending = 0 THEN r.HouseName END ASC,
                 CASE WHEN @SortBy = N'house' AND @SortDescending = 1 THEN r.HouseName END DESC,
                 CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN r.DioceseName END ASC,
                 CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN r.DioceseName END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.IsActive END DESC,
                 CASE WHEN @SortBy = N'lastSignInAt' AND @SortDescending = 0 THEN r.LastSignInAt END ASC,
                 CASE WHEN @SortBy = N'lastSignInAt' AND @SortDescending = 1 THEN r.LastSignInAt END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') NOT IN (N'email', N'role', N'province', N'house', N'diocese', N'status', N'lastSignInAt') AND @SortDescending = 1 THEN r.LastName END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') NOT IN (N'email', N'role', N'province', N'house', N'diocese', N'status', N'lastSignInAt') AND @SortDescending = 1 THEN r.FirstName END DESC,
                 r.LastName, r.FirstName, r.Id;

        SELECT cu.UserId AS Id, cu.CongregationId, u.FirstName, ISNULL(u.LastName, N'') AS LastName, u.Email, cu.PortalRole AS Role, cu.ProvinceId, v.Name AS ProvinceName,
               cu.HouseId, h.Name AS HouseName, h.PresenceId, d.Name AS DioceseName, cu.IsActive, cu.LastSignInAt
        FROM @Page AS pg
        INNER JOIN dbo.CongregationUser AS cu ON cu.UserId = pg.Id
        INNER JOIN dbo.UserDetails AS u ON u.Id = cu.UserId
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = cu.ProvinceId
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = cu.HouseId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = h.PresenceId
        LEFT JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE pg.RowNo > (@PageNumber - 1) * @PageSize AND pg.RowNo <= @PageNumber * @PageSize
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
