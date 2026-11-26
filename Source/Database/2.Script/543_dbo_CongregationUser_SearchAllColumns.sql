-- dbo.usp_CongregationUser_Manage version 2: the Users tab of a congregation (Acutis and the Congregation portal) is searched on every column it shows, not only the start of the name.
-- ActionId 5 (list): @Search matches the full name (first and last), e-mail, role text (Provincial / Local Superior), province, house, diocese, the last sign-in date (MM/DD/YYYY, the UTC date) and the status text (Active / Inactive).
-- @Search matches anywhere in the text and in any case (the typed text is trimmed and its wildcards % _ [ are escaped, so they are ordinary characters). The page and the count use the
-- same predicate, so the total always matches the rows. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in the script it replaces.
-- Cost: a contains-match is not SARGable; the accounts of one congregation (and province scope) are few and are read once by IX_CongregationUser_CongregationId first.
-- Depends on: 353_dbo_CongregationUser_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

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

    DECLARE @Pattern nvarchar(202) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
          AND (@Pattern IS NULL OR LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) LIKE @Pattern OR u.Email LIKE @Pattern OR CASE cu.PortalRole WHEN 1 THEN N'Provincial' WHEN 2 THEN N'Local Superior' ELSE N'' END LIKE @Pattern OR v.Name LIKE @Pattern OR h.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), cu.LastSignInAt, 101) LIKE @Pattern OR CASE WHEN cu.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern);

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
