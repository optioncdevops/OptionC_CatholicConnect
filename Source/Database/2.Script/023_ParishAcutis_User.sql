-- ParishAcutis.usp_User_Manage: the Acutis User Details screens (Doc/Migration/ParishAcutis/MAPPING.md rows 1.1 to 1.4). Replaces the legacy
-- [dbo].[ManageAcutisUserDetails] (28 parameters: list, save, delete) and [dbo].[GetAcutisUserDetails]. An Acutis user is a row of dbo.UserAccount
-- with HasAcutisPortalAccess = 1, DioceseId NULL and ParishId NULL, plus its ParishAcutis.UserProfile row.
-- @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)     one row: Result = the new Id, or -1 e-mail exists, -2 role is not an Acutis role, -3 country invalid,
--                                      -4 state does not belong to the country, -5 state required (the country has states).
--                                      Account and profile are written in one transaction; the e-mail is checked inside it (range lock) and the
--                                      unique index UX_UserAccount_Email is the last line of defence (a violation answers -1). The status is honoured.
--                                      @PasswordHash is the PBKDF2 hash made in C# (HashEncryption.HashPassword); no plaintext reaches SQL.
--   2 = update (DefaultNumber.Two)     one row: Result = 1 updated, 0 not found, -1 .. -5 as above, -6 the last active Acutis Admin may not be
--                                      deactivated or moved to another role. Changes ONLY the columns the form edits (e-mail, names, gender, role,
--                                      status, the profile columns, the photo); never the password, the creator or the other flags (the legacy
--                                      rewrote every column and replaced the creator). A user without a profile row gets one.
--   3 = delete (DefaultNumber.Three)   one row: Result = 1 deleted (soft delete), 0 not found, -7 the signed-in user (@UpdatedBy) may not delete
--                                      himself, -6 the last active Acutis Admin may not be deleted.
--   4 = get by id (DefaultNumber.Four) the user with its profile (no password, no hash), or no row
--   5 = get list (DefaultNumber.Five)  one page, then the total count (two result sets, one round trip). Search: prefix of the last name, the
--                                      first name or the e-mail. Sort (@SortBy): name (default: last name, first name), email, role, status; an
--                                      unknown name sorts by name; every order ends with Id (unique tie-breaker).
--   6 = roles (DefaultNumber.Six)      the Acutis roles (role type 4), a bounded list returned whole
--   7 = photo (DefaultNumber.Seven)    the PhotoFileName of the user, or no row
-- Actions 1 to 3 also return PreviousPhotoFileName: the photo file the service must remove from Doc_BasePath because the update replaced or removed
-- it, or because the user was deleted (NULL when nothing is to be removed).
-- Roles: 36 = Acutis Admin (script 019). Depends on: 002, 005, 019, 022. Safe to run more than once. Run against the CatholicConnect database.
-- Indexes: IX_UserAccount_AcutisName / _AcutisFirstName / _AcutisEmail (the list), UX_UserAccount_Email (duplicate check), PK_UserAccount,
-- PK_UserProfile. Plan checked 2026-11-09 on 100,000 Acutis users (rows inserted and rolled back), see the phase 1 TEST.md case DB-2.
CREATE OR ALTER PROCEDURE ParishAcutis.usp_User_Manage
    @ActionId       int,
    @Id             int            = NULL,
    @Email          nvarchar(255)  = NULL,
    @PasswordHash   varchar(200)   = NULL,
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

    DECLARE @AcutisRoleType tinyint = 4, @AcutisAdminRoleId int = 36;
    DECLARE @CurrentRoleId int, @CurrentIsActive bit, @PreviousPhoto nvarchar(255), @NewId int;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        -- Reference checks shared by insert and update. An update of a user that does not exist answers 0 first.
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.UserAccount WHERE Id = @Id AND IsDeleted = 0 AND HasAcutisPortalAccess = 1)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Id = @RoleId AND RoleType = @AcutisRoleType AND IsDeleted = 0)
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

            IF EXISTS (SELECT 1 FROM dbo.UserAccount WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            INSERT INTO dbo.UserAccount (Email, PasswordHash, FirstName, LastName, PrimaryRoleId, IsActive, HasAcutisPortalAccess, Gender, CreatedBy)
            VALUES (@Email, @PasswordHash, @FirstName, @LastName, @RoleId, ISNULL(@IsActive, 1), 1, @Gender, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO ParishAcutis.UserProfile (UserId, MiddleName, HomePhone, CellPhone, OfficePhone, Address1, Address2, City, StateId, CountryId, ZipCode, PhotoFileName)
            VALUES (@NewId, @MiddleName, @HomePhone, @CellPhone, @OfficePhone, @Address1, @Address2, @City, @StateId, @CountryId, @ZipCode, @PhotoFileName);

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

            SELECT @CurrentRoleId = u.PrimaryRoleId, @CurrentIsActive = u.IsActive, @PreviousPhoto = p.PhotoFileName
            FROM dbo.UserAccount AS u WITH (UPDLOCK)
            LEFT JOIN ParishAcutis.UserProfile AS p ON p.UserId = u.Id
            WHERE u.Id = @Id AND u.IsDeleted = 0 AND u.HasAcutisPortalAccess = 1;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserAccount WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @CurrentRoleId = @AcutisAdminRoleId AND @CurrentIsActive = 1 AND (@RoleId <> @AcutisAdminRoleId OR ISNULL(@IsActive, 1) = 0)
               AND NOT EXISTS (SELECT 1 FROM dbo.UserAccount WITH (UPDLOCK, HOLDLOCK)
                               WHERE HasAcutisPortalAccess = 1 AND IsDeleted = 0 AND IsActive = 1 AND PrimaryRoleId = @AcutisAdminRoleId AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            UPDATE dbo.UserAccount
            SET Email = @Email, FirstName = @FirstName, LastName = @LastName, Gender = @Gender, PrimaryRoleId = @RoleId,
                IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            UPDATE ParishAcutis.UserProfile
            SET MiddleName = @MiddleName, HomePhone = @HomePhone, CellPhone = @CellPhone, OfficePhone = @OfficePhone, Address1 = @Address1,
                Address2 = @Address2, City = @City, StateId = @StateId, CountryId = @CountryId, ZipCode = @ZipCode,
                PhotoFileName = CASE WHEN @PhotoFileName IS NOT NULL THEN @PhotoFileName WHEN @RemovePhoto = 1 THEN NULL ELSE PhotoFileName END
            WHERE UserId = @Id;

            IF @@ROWCOUNT = 0
                INSERT INTO ParishAcutis.UserProfile (UserId, MiddleName, HomePhone, CellPhone, OfficePhone, Address1, Address2, City, StateId, CountryId, ZipCode, PhotoFileName)
                VALUES (@Id, @MiddleName, @HomePhone, @CellPhone, @OfficePhone, @Address1, @Address2, @City, @StateId, @CountryId, @ZipCode, @PhotoFileName);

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

            SELECT @CurrentRoleId = u.PrimaryRoleId, @CurrentIsActive = u.IsActive, @PreviousPhoto = p.PhotoFileName
            FROM dbo.UserAccount AS u WITH (UPDLOCK)
            LEFT JOIN ParishAcutis.UserProfile AS p ON p.UserId = u.Id
            WHERE u.Id = @Id AND u.IsDeleted = 0 AND u.HasAcutisPortalAccess = 1;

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

            IF @CurrentRoleId = @AcutisAdminRoleId AND @CurrentIsActive = 1
               AND NOT EXISTS (SELECT 1 FROM dbo.UserAccount WITH (UPDLOCK, HOLDLOCK)
                               WHERE HasAcutisPortalAccess = 1 AND IsDeleted = 0 AND IsActive = 1 AND PrimaryRoleId = @AcutisAdminRoleId AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            UPDATE dbo.UserAccount SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            UPDATE ParishAcutis.UserProfile SET PhotoFileName = NULL WHERE UserId = @Id;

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
        SELECT u.Id AS UserId, u.FirstName, u.LastName, u.Email, u.PrimaryRoleId AS RoleId, r.Name AS RoleName, u.IsActive, p.OfficePhone,
               p.MiddleName, u.Gender, p.HomePhone, p.CellPhone, p.Address1, p.Address2, p.City, p.StateId, p.CountryId, p.ZipCode,
               CAST(CASE WHEN p.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM dbo.UserAccount AS u
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN ParishAcutis.UserProfile AS p ON p.UserId = u.Id
        WHERE u.Id = @Id AND u.IsDeleted = 0 AND u.HasAcutisPortalAccess = 1;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page is chosen on the narrow filtered index of the sort column (one branch per column, so the index order is used), then its rows
        -- are read by key.
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'email'
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            WHERE u.HasAcutisPortalAccess = 1 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.Email END ASC, CASE WHEN @SortDescending = 1 THEN u.Email END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'role'
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.HasAcutisPortalAccess = 1 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'status'
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            WHERE u.HasAcutisPortalAccess = 1 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.IsActive END ASC, CASE WHEN @SortDescending = 1 THEN u.IsActive END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            WHERE u.HasAcutisPortalAccess = 1 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.LastName END ASC, CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id AS UserId, u.FirstName, u.LastName, u.Email, u.PrimaryRoleId AS RoleId, r.Name AS RoleName, u.IsActive, p2.OfficePhone
        FROM @Page AS pg
        INNER JOIN dbo.UserAccount AS u ON u.Id = pg.Id
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN ParishAcutis.UserProfile AS p2 ON p2.UserId = u.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserAccount AS u
        WHERE u.HasAcutisPortalAccess = 1 AND u.IsDeleted = 0
          AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- roles of the Acutis portal (bounded list, returned whole)
    BEGIN
        SELECT r.Id AS RoleId, r.Name AS RoleName
        FROM dbo.Role AS r
        WHERE r.RoleType = @AcutisRoleType AND r.IsDeleted = 0
        ORDER BY r.Id;
    END
    ELSE IF @ActionId = 7   -- photo file name
    BEGIN
        SELECT p.PhotoFileName
        FROM ParishAcutis.UserProfile AS p
        INNER JOIN dbo.UserAccount AS u ON u.Id = p.UserId
        WHERE p.UserId = @Id AND p.PhotoFileName IS NOT NULL AND u.IsDeleted = 0 AND u.HasAcutisPortalAccess = 1;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
