-- Login history (owner request 2026-12-01): who signed in to the Acutis portal, when, from which address and browser.
--   ParishAcutis.UserLoginHistory: one row per SUCCESSFUL sign-in (Id, UserId -> ParishAcutis.UserDetails ON DELETE CASCADE (accounts are soft-deleted; only test clean-up deletes rows), LoginOn UTC, IpAddress nvarchar(45), Browser nvarchar(300)), index (UserId, LoginOn DESC).
--   ParishAcutis.UserDetails.LastLoginOn datetime2 NULL (UTC): the latest sign-in of the user, NULL for a user who never signed in.
--   ParishAcutis.usp_Authentication_RecordLogin (new): @UserId, @IpAddress, @Browser. In one transaction inserts the history row and sets LastLoginOn; Result 1 when recorded,
--     0 when the user does not exist or is deleted. Called by the API after a sign-in that is allowed (correct password, active, not locked); never for a failed attempt.
--   ParishAcutis.usp_User_Manage version 7: ActionId 4 (get) and ActionId 5 (list) also return LastLoginOn; the list sorts on SortBy 'lastLoginOn'
--     (NULL, a user who never signed in, comes last when descending). Every other ActionId is unchanged from script 611.
-- Depends on: 611_ParishAcutis_User_StatusAndPassword.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
GO

IF OBJECT_ID(N'ParishAcutis.UserLoginHistory', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.UserLoginHistory
    (
        Id        bigint        IDENTITY (1, 1) NOT NULL CONSTRAINT PK_UserLoginHistory PRIMARY KEY,
        UserId    int           NOT NULL CONSTRAINT FK_UserLoginHistory_UserDetails REFERENCES ParishAcutis.UserDetails (Id) ON DELETE CASCADE,
        LoginOn   datetime2     NOT NULL CONSTRAINT DF_UserLoginHistory_LoginOn DEFAULT SYSUTCDATETIME(),
        IpAddress nvarchar(45)  NULL,
        Browser   nvarchar(300) NULL
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserLoginHistory_UserId_LoginOn' AND object_id = OBJECT_ID(N'ParishAcutis.UserLoginHistory'))
    CREATE INDEX IX_UserLoginHistory_UserId_LoginOn ON ParishAcutis.UserLoginHistory (UserId, LoginOn DESC);
GO

IF COL_LENGTH(N'ParishAcutis.UserDetails', N'LastLoginOn') IS NULL
    ALTER TABLE ParishAcutis.UserDetails ADD LastLoginOn datetime2 NULL;
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_Authentication_RecordLogin
    @UserId    int,
    @IpAddress nvarchar(45)  = NULL,
    @Browser   nvarchar(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2 = SYSUTCDATETIME();

    IF NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @UserId AND IsDeleted = 0)
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;
        INSERT INTO ParishAcutis.UserLoginHistory (UserId, LoginOn, IpAddress, Browser)
        VALUES (@UserId, @Now, NULLIF(LTRIM(RTRIM(@IpAddress)), N''), NULLIF(LTRIM(RTRIM(@Browser)), N''));
        UPDATE ParishAcutis.UserDetails SET LastLoginOn = @Now WHERE Id = @UserId;
        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_User_Manage
    @ActionId       int,
    @Id             int            = NULL,
    @Email          nvarchar(255)  = NULL,
    @Password       nvarchar(40)   = NULL,
    @FirstName      nvarchar(100)  = NULL,
    @MiddleName     nvarchar(50)   = NULL,
    @LastName       nvarchar(100)  = NULL,
    @Gender         tinyint        = NULL,
    @HomePhone      nvarchar(20)   = NULL,
    @CellPhone      nvarchar(20)   = NULL,
    @OfficePhone    nvarchar(20)   = NULL,
    @Address1       nvarchar(150)  = NULL,
    @Address2       nvarchar(150)  = NULL,
    @City           nvarchar(50)   = NULL,
    @StateId        int            = NULL,
    @CountryId      int            = NULL,
    @ZipCode        nvarchar(20)   = NULL,
    @RoleId         int            = NULL,
    @IsActive       bit            = NULL,
    @PhotoFileName  nvarchar(255)  = NULL,
    @RemovePhoto    bit            = 0,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AcutisAdminRoleId int = 1;
    DECLARE @CurrentRoleId int, @CurrentIsActive bit, @PreviousPhoto nvarchar(255), @NewId int;
    DECLARE @CallerId int = CASE WHEN @ActionId = 1 THEN @CreatedBy ELSE @UpdatedBy END;
    DECLARE @CallerIsAdmin bit = CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @CallerId AND IsDeleted = 0 AND IsActive = 1 AND RoleId = @AcutisAdminRoleId) THEN 1 ELSE 0 END;

    DECLARE @PasswordEncrypted varbinary(512);
    IF @ActionId = 1 OR @ActionId = 2 OR @ActionId = 9
        EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        -- Reference checks shared by insert and update. An update of a user that does not exist answers 0 first.
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @Id AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = @RoleId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @RoleId = @AcutisAdminRoleId AND @CallerIsAdmin = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, MiddleName, LastName, Gender, RoleId, HomePhone, CellPhone, OfficePhone,
                                                  Address1, Address2, City, StateId, CountryId, ZipCode, PhotoFileName, IsActive, CreatedBy)
            VALUES (@Email, @PasswordEncrypted, @FirstName, @MiddleName, @LastName, @Gender, @RoleId, @HomePhone, @CellPhone, @OfficePhone,
                    @Address1, @Address2, @City, @StateId, @CountryId, @ZipCode, @PhotoFileName, ISNULL(@IsActive, 1), @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentRoleId = u.RoleId, @CurrentIsActive = u.IsActive, @PreviousPhoto = u.PhotoFileName
            FROM ParishAcutis.UserDetails AS u WITH (UPDLOCK)
            WHERE u.Id = @Id AND u.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @Id = @UpdatedBy AND @RoleId <> @CurrentRoleId
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @CallerIsAdmin = 0 AND (@CurrentRoleId = @AcutisAdminRoleId OR @RoleId = @AcutisAdminRoleId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @CurrentRoleId = @AcutisAdminRoleId AND @CurrentIsActive = 1 AND (@RoleId <> @AcutisAdminRoleId OR ISNULL(@IsActive, 1) = 0)
               AND NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WITH (UPDLOCK, HOLDLOCK)
                               WHERE IsDeleted = 0 AND IsActive = 1 AND RoleId = @AcutisAdminRoleId AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            UPDATE ParishAcutis.UserDetails
            SET Email = @Email, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, Gender = @Gender, RoleId = @RoleId,
                HomePhone = @HomePhone, CellPhone = @CellPhone, OfficePhone = @OfficePhone, Address1 = @Address1, Address2 = @Address2, City = @City,
                StateId = @StateId, CountryId = @CountryId, ZipCode = @ZipCode,
                PhotoFileName = CASE WHEN @PhotoFileName IS NOT NULL THEN @PhotoFileName WHEN @RemovePhoto = 1 THEN NULL ELSE PhotoFileName END,
                IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CASE WHEN @PhotoFileName IS NOT NULL OR @RemovePhoto = 1 THEN @PreviousPhoto END AS PreviousPhotoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentRoleId = u.RoleId, @CurrentIsActive = u.IsActive, @PreviousPhoto = u.PhotoFileName
            FROM ParishAcutis.UserDetails AS u WITH (UPDLOCK)
            WHERE u.Id = @Id AND u.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @Id = @UpdatedBy
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @CurrentRoleId = @AcutisAdminRoleId AND @CallerIsAdmin = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @CurrentRoleId = @AcutisAdminRoleId AND @CurrentIsActive = 1
               AND NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WITH (UPDLOCK, HOLDLOCK)
                               WHERE IsDeleted = 0 AND IsActive = 1 AND RoleId = @AcutisAdminRoleId AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            UPDATE ParishAcutis.UserDetails
            SET IsDeleted = 1, PhotoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @PreviousPhoto AS PreviousPhotoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT u.Id AS UserId, u.FirstName, u.LastName, u.Email, u.RoleId, r.Name AS RoleName, u.IsActive, u.OfficePhone, u.LastLoginOn,
               u.MiddleName, u.Gender, u.HomePhone, u.CellPhone, u.Address1, u.Address2, u.City, u.StateId, u.CountryId, u.ZipCode,
               CAST(CASE WHEN u.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM ParishAcutis.UserDetails AS u
        INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
        WHERE u.Id = @Id AND u.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page is chosen on the narrow filtered index of the sort column (one branch per column, so the index order is used), then its rows
        -- are read by key.
        DECLARE @Pattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'email'
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM ParishAcutis.UserDetails AS u
            INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
            WHERE u.IsDeleted = 0
              AND (@Pattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @Pattern OR u.Email LIKE @Pattern OR u.OfficePhone LIKE @Pattern OR r.Name LIKE @Pattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.Email END ASC, CASE WHEN @SortDescending = 1 THEN u.Email END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'role'
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM ParishAcutis.UserDetails AS u
            INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
            WHERE u.IsDeleted = 0
              AND (@Pattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @Pattern OR u.Email LIKE @Pattern OR u.OfficePhone LIKE @Pattern OR r.Name LIKE @Pattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'lastLoginOn'
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM ParishAcutis.UserDetails AS u
            INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
            WHERE u.IsDeleted = 0
              AND (@Pattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @Pattern OR u.Email LIKE @Pattern OR u.OfficePhone LIKE @Pattern OR r.Name LIKE @Pattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.LastLoginOn END ASC, CASE WHEN @SortDescending = 1 THEN u.LastLoginOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'status'
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM ParishAcutis.UserDetails AS u
            INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
            WHERE u.IsDeleted = 0
              AND (@Pattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @Pattern OR u.Email LIKE @Pattern OR u.OfficePhone LIKE @Pattern OR r.Name LIKE @Pattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.IsActive END ASC, CASE WHEN @SortDescending = 1 THEN u.IsActive END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM ParishAcutis.UserDetails AS u
            INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
            WHERE u.IsDeleted = 0
              AND (@Pattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @Pattern OR u.Email LIKE @Pattern OR u.OfficePhone LIKE @Pattern OR r.Name LIKE @Pattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.LastName END ASC, CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id AS UserId, u.FirstName, u.LastName, u.Email, u.RoleId, r.Name AS RoleName, u.IsActive, u.OfficePhone, u.LastLoginOn
        FROM @Page AS pg
        INNER JOIN ParishAcutis.UserDetails AS u ON u.Id = pg.Id
        INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM ParishAcutis.UserDetails AS u
        INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
        WHERE u.IsDeleted = 0
          AND (@Pattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @Pattern OR u.Email LIKE @Pattern OR u.OfficePhone LIKE @Pattern OR r.Name LIKE @Pattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- roles of the Acutis portal (bounded list, returned whole)
    BEGIN
        SELECT r.Id AS RoleId, r.Name AS RoleName
        FROM ParishAcutis.Role AS r
        WHERE r.IsDeleted = 0
        ORDER BY r.Id;
    END
    ELSE IF @ActionId = 7   -- photo file name
    BEGIN
        SELECT u.PhotoFileName
        FROM ParishAcutis.UserDetails AS u
        WHERE u.Id = @Id AND u.PhotoFileName IS NOT NULL AND u.IsDeleted = 0;
    END
    ELSE IF @ActionId = 8   -- set status (activate / deactivate)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentRoleId = u.RoleId, @CurrentIsActive = u.IsActive
            FROM ParishAcutis.UserDetails AS u WITH (UPDLOCK)
            WHERE u.Id = @Id AND u.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @Id = @UpdatedBy
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @CurrentRoleId = @AcutisAdminRoleId AND @CallerIsAdmin = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @CurrentRoleId = @AcutisAdminRoleId AND @CurrentIsActive = 1 AND ISNULL(@IsActive, 1) = 0
               AND NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WITH (UPDLOCK, HOLDLOCK)
                               WHERE IsDeleted = 0 AND IsActive = 1 AND RoleId = @AcutisAdminRoleId AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            UPDATE ParishAcutis.UserDetails
            SET IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- reset password (an administrator sets the password of another account)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentRoleId = u.RoleId
            FROM ParishAcutis.UserDetails AS u WITH (UPDLOCK)
            WHERE u.Id = @Id AND u.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @Id = @UpdatedBy
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @CurrentRoleId = @AcutisAdminRoleId AND @CallerIsAdmin = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            UPDATE ParishAcutis.UserDetails
            SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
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
