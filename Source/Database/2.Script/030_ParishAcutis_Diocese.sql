-- ParishAcutis.usp_Diocese_Manage: the cross-diocese administration of the Acutis portal (Doc/Migration/ParishAcutis/MAPPING.md rows 3.1 to 3.4).
-- Replaces the legacy [acutis].[GetAllDiocesesDetails], [acutis].[SaveDioceseInfo], [acutis].[DeleteDioceseDetails] and [dbo].[GetDioceseAndParishUsersData].
-- A diocese is a row of dbo.Diocese; its portal administrator is a row of dbo.UserAccount (role 1, HasDiocesePortalAccess = 1) linked through
-- dbo.Diocese.AdminUserId (script 028); its settings row is Diocese.DioceseSetting and its rights are Diocese.ModuleRight rows copied from
-- ParishAcutis.DioceseDefaultRight (script 029).
-- @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)     one row: Result = the new Id, or -1 code exists, -2 name exists, -3 administrator e-mail exists, -4 country
--                                      invalid, -5 state does not belong to the country, -6 state required (the country has states).
--                                      ONE transaction writes the diocese, the administrator account (@PasswordHash is the PBKDF2 hash made in C#,
--                                      HashEncryption.HashPassword; no plaintext reaches SQL), the Diocese.DioceseSetting row (defaults: codes typed by
--                                      hand) and the default Diocese.ModuleRight rows (one INSERT ... SELECT). Code, name and e-mail are checked
--                                      inside the transaction (range locks) and the unique indexes UX_Diocese_Code, UX_Diocese_Name and
--                                      UX_UserAccount_Email are the last line of defence (a violation answers the same -1, -2 or -3).
--   2 = update (DefaultNumber.Two)     one row: Result = 1 updated, 0 not found, -1 .. -6 as above, -8 the diocese has no administrator account and no
--                                      password was given to create one. Changes ONLY what the form edits: the diocese columns of the form (never the
--                                      bishop, secretary, vicar general, administrator person, category, history, notes or the creator) and the
--                                      administrator account found through dbo.Diocese.AdminUserId (name, gender, e-mail; the password only when
--                                      @PasswordHash is given, never otherwise). A diocese whose administrator account is missing or deleted gets a
--                                      new one when @PasswordHash is given.
--   3 = delete (DefaultNumber.Three)   one row: Result = 1 deleted (soft delete of the diocese and of its administrator account ONLY), 0 not found,
--                                      -7 the diocese still has parishes or mission parishes, vicariates, or users other than its administrator
--                                      (nothing is changed). The legacy deleted every user of the diocese and left the parishes.
--   4 = get by id (DefaultNumber.Four) the diocese with its administrator's name, gender and e-mail (never the password, the hash or the account id),
--                                      or no row
--   5 = get list (DefaultNumber.Five)  one page, then the total count (two result sets, one round trip). Search: prefix of the code or the name. Filter
--                                      @IsClosed (NULL = all). Sort (@SortBy): name (default), code, startedOn, establishedOn; an unknown name sorts by
--                                      name; every order ends with Id (unique tie-breaker). InUse = parishes, vicariates or users other than the
--                                      administrator exist (the grid disables Delete; ActionId 3 checks it again).
--   6 = options (DefaultNumber.Six)    two result sets, bounded lists returned whole: the active countries (CountryId, CountryName, CountryCode,
--                                      HasStates) and the active states (StateId, CountryId, StateName)
--   7 = users of a diocese (DefaultNumber.Seven)  result 1: the diocese (DioceseName; no row when it does not exist or is deleted, then nothing
--                                      else), result 2: one page of its portal users (accounts of the diocese with HasDiocesePortalAccess = 1 and no
--                                      parish), result 3: the total count. NO password column. Search: prefix of the last name, first name or e-mail.
--                                      Sort: name (default), email, role, status.
--   8 = logo (DefaultNumber.Eight)     the LogoFileName of the diocese, or no row
-- Actions 1 to 3 also return PreviousLogoFileName: the logo file the service must remove from Doc_BasePath because the update replaced or removed it,
-- or because the diocese was deleted (NULL when nothing is to be removed).
-- Roles: 1 = Admin (the administrator account). Depends on: 003, 005, 007, 008, 012, 028, 029. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Diocese_Code / UX_Diocese_Name (duplicate checks, name sort), IX_Diocese_ListCode / _ListStartedOn / _ListEstablishedOn (the other sorts),
-- UX_UserAccount_Email, IX_UserAccount_DioceseUsers (users screen and the delete guard), UX_Parish_DioceseId_Code and UX_Vicariate_DioceseId_Code (the
-- delete guard), PK_Diocese, PK_DioceseSetting, UX_ModuleRight_DioceseId_RoleId_FeatureId. Plan checked on 100,000 dioceses and 100,000 users of one
-- diocese (rows inserted and rolled back): see the phase 3 TEST.md case DB-1.
CREATE OR ALTER PROCEDURE ParishAcutis.usp_Diocese_Manage
    @ActionId        int,
    @Id              int            = NULL,
    @Code            nvarchar(20)   = NULL,
    @Name            nvarchar(250)  = NULL,
    @Motto           nvarchar(50)   = NULL,
    @StartedOn       date           = NULL,
    @EstablishedOn   date           = NULL,
    @AddressLine1    nvarchar(255)  = NULL,
    @AddressLine2    nvarchar(255)  = NULL,
    @City            nvarchar(50)   = NULL,
    @StateId         int            = NULL,
    @ZipCode         nvarchar(10)   = NULL,
    @CountryId       int            = NULL,
    @Email           nvarchar(255)  = NULL,
    @Mobile          nvarchar(20)   = NULL,
    @Phone           nvarchar(20)   = NULL,
    @Fax             nvarchar(15)   = NULL,
    @Website         nvarchar(255)  = NULL,
    @IsClosed        bit            = NULL,
    @LogoFileName    nvarchar(255)  = NULL,
    @RemoveLogo      bit            = 0,
    @AdminEmail      nvarchar(255)  = NULL,
    @AdminFirstName  nvarchar(100)  = NULL,
    @AdminLastName   nvarchar(100)  = NULL,
    @AdminGender     tinyint        = NULL,
    @PasswordHash    varchar(200)   = NULL,
    @CreatedBy       int            = NULL,
    @UpdatedBy       int            = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AdminRoleId int = 1;
    DECLARE @NewId int, @AdminId int, @PreviousLogo nvarchar(255), @DioceseName nvarchar(250);

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        -- Reference checks shared by insert and update. An update of a diocese that does not exist answers 0 first.
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @Id AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE Code = @Code AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserAccount WITH (UPDLOCK, HOLDLOCK) WHERE Email = @AdminEmail AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            INSERT INTO dbo.Diocese (Code, Name, Motto, StartedOn, EstablishedOn, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Email, Mobile, Phone, Fax, Website, IsClosed, LogoFileName, CreatedBy)
            VALUES (@Code, @Name, @Motto, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Email, @Mobile, @Phone, @Fax, @Website, ISNULL(@IsClosed, 0), @LogoFileName, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.UserAccount (DioceseId, Email, PasswordHash, FirstName, LastName, PrimaryRoleId, IsActive, HasDiocesePortalAccess, Gender, CreatedBy)
            VALUES (@NewId, @AdminEmail, @PasswordHash, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminRoleId, 1, 1, @AdminGender, @CreatedBy);

            SET @AdminId = CAST(SCOPE_IDENTITY() AS int);

            UPDATE dbo.Diocese SET AdminUserId = @AdminId WHERE Id = @NewId;

            INSERT INTO Diocese.DioceseSetting (DioceseId, CreatedBy) VALUES (@NewId, @CreatedBy);

            INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight, CreatedBy)
            SELECT @NewId, d.RoleId, d.FeatureId, d.AccessRight, @CreatedBy
            FROM ParishAcutis.DioceseDefaultRight AS d;

            IF @@ROWCOUNT = 0
                THROW 50030, 'ParishAcutis.DioceseDefaultRight has no rows: a new diocese would have no rights.', 1;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Diocese_Code%' THEN -1
                            WHEN ERROR_MESSAGE() LIKE N'%UX_Diocese_Name%' THEN -2
                            WHEN ERROR_MESSAGE() LIKE N'%UX_UserAccount_Email%' THEN -3
                            ELSE -1 END AS Result,
                       CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @AdminId = AdminUserId, @PreviousLogo = LogoFileName
            FROM dbo.Diocese WITH (UPDLOCK)
            WHERE Id = @Id AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE Code = @Code AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            -- The administrator account found through the diocese; a missing or deleted one is created again when a password was given.
            IF @AdminId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.UserAccount WHERE Id = @AdminId AND IsDeleted = 0)
                SET @AdminId = NULL;

            IF @AdminId IS NULL AND @PasswordHash IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserAccount WITH (UPDLOCK, HOLDLOCK) WHERE Email = @AdminEmail AND IsDeleted = 0 AND Id <> ISNULL(@AdminId, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            UPDATE dbo.Diocese
            SET Code = @Code, Name = @Name, Motto = @Motto, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1,
                AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Email = @Email,
                Mobile = @Mobile, Phone = @Phone, Fax = @Fax, Website = @Website, IsClosed = ISNULL(@IsClosed, IsClosed),
                LogoFileName = CASE WHEN @LogoFileName IS NOT NULL THEN @LogoFileName WHEN @RemoveLogo = 1 THEN NULL ELSE LogoFileName END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            IF @AdminId IS NOT NULL
                UPDATE dbo.UserAccount
                SET Email = @AdminEmail, FirstName = @AdminFirstName, LastName = NULLIF(@AdminLastName, N''), Gender = @AdminGender,
                    PasswordHash = ISNULL(@PasswordHash, PasswordHash), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @AdminId;
            ELSE
            BEGIN
                INSERT INTO dbo.UserAccount (DioceseId, Email, PasswordHash, FirstName, LastName, PrimaryRoleId, IsActive, HasDiocesePortalAccess, Gender, CreatedBy)
                VALUES (@Id, @AdminEmail, @PasswordHash, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminRoleId, 1, 1, @AdminGender, @UpdatedBy);

                SET @AdminId = CAST(SCOPE_IDENTITY() AS int);

                UPDATE dbo.Diocese SET AdminUserId = @AdminId WHERE Id = @Id;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CASE WHEN @LogoFileName IS NOT NULL OR @RemoveLogo = 1 THEN @PreviousLogo END AS PreviousLogoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Diocese_Code%' THEN -1
                            WHEN ERROR_MESSAGE() LIKE N'%UX_Diocese_Name%' THEN -2
                            WHEN ERROR_MESSAGE() LIKE N'%UX_UserAccount_Email%' THEN -3
                            ELSE -1 END AS Result,
                       CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @AdminId = AdminUserId, @PreviousLogo = LogoFileName
            FROM dbo.Diocese WITH (UPDLOCK)
            WHERE Id = @Id AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @Id AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM dbo.Vicariate WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @Id AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM dbo.UserAccount WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @Id AND IsDeleted = 0 AND Id <> ISNULL(@AdminId, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            UPDATE dbo.Diocese SET IsDeleted = 1, LogoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            IF @AdminId IS NOT NULL
                UPDATE dbo.UserAccount SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AdminId AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @PreviousLogo AS PreviousLogoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT d.Id, d.Code, d.Name, d.Motto, d.StartedOn, d.EstablishedOn, d.AddressLine1, d.AddressLine2, d.City, d.StateId, d.ZipCode, d.CountryId,
               d.Email, d.Mobile, d.Phone, d.Fax, d.Website, d.IsClosed,
               CAST(CASE WHEN d.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo,
               a.Email AS AdminEmail, a.FirstName AS AdminFirstName, ISNULL(a.LastName, N'') AS AdminLastName, a.Gender AS AdminGender
        FROM dbo.Diocese AS d
        LEFT JOIN dbo.UserAccount AS a ON a.Id = d.AdminUserId AND a.IsDeleted = 0
        WHERE d.Id = @Id AND d.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page is chosen on the narrow filtered index of the sort column (one branch per column, so the index order is used), then its rows
        -- are read by key.
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed)
              AND (@Search IS NULL OR d.Code LIKE @Search + N'%' OR d.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Code END ASC, CASE WHEN @SortDescending = 1 THEN d.Code END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'startedOn'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed)
              AND (@Search IS NULL OR d.Code LIKE @Search + N'%' OR d.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.StartedOn END ASC, CASE WHEN @SortDescending = 1 THEN d.StartedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'establishedOn'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed)
              AND (@Search IS NULL OR d.Code LIKE @Search + N'%' OR d.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.EstablishedOn END ASC, CASE WHEN @SortDescending = 1 THEN d.EstablishedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed)
              AND (@Search IS NULL OR d.Code LIKE @Search + N'%' OR d.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Name END ASC, CASE WHEN @SortDescending = 1 THEN d.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT d.Id, d.Code, d.Name, d.StartedOn, d.EstablishedOn, d.Mobile, d.AddressLine1, d.AddressLine2, d.City, d.Email, d.IsClosed,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.DioceseId = d.Id AND p.IsDeleted = 0)
                           OR EXISTS (SELECT 1 FROM dbo.Vicariate AS v WHERE v.DioceseId = d.Id AND v.IsDeleted = 0)
                           OR EXISTS (SELECT 1 FROM dbo.UserAccount AS u WHERE u.DioceseId = d.Id AND u.IsDeleted = 0 AND u.Id <> ISNULL(d.AdminUserId, 0))
                         THEN 1 ELSE 0 END AS bit) AS InUse
        FROM @Page AS pg
        INNER JOIN dbo.Diocese AS d ON d.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed)
          AND (@Search IS NULL OR d.Code LIKE @Search + N'%' OR d.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- form options (bounded lists, returned whole)
    BEGIN
        SELECT c.Id AS CountryId, c.Name AS CountryName, c.Code AS CountryCode,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName
        FROM dbo.State AS s
        WHERE s.IsActive = 1
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 7   -- users of a diocese: the diocese, one page of its portal users, the total count
    BEGIN
        SELECT @DioceseName = d.Name, @AdminId = d.AdminUserId
        FROM dbo.Diocese AS d
        WHERE d.Id = @Id AND d.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT CAST(NULL AS nvarchar(250)) AS DioceseName WHERE 1 = 0;
            RETURN;
        END

        SELECT @DioceseName AS DioceseName;

        DECLARE @UserPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'email'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.Email END ASC, CASE WHEN @SortDescending = 1 THEN u.Email END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'role'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'status'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.IsActive END ASC, CASE WHEN @SortDescending = 1 THEN u.IsActive END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.LastName END ASC, CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id AS UserId, u.FirstName, ISNULL(u.LastName, N'') AS LastName, u.Email, u.PrimaryRoleId AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked,
               CAST(CASE WHEN u.Id = @AdminId THEN 1 ELSE 0 END AS bit) AS IsAdministrator
        FROM @UserPage AS pg
        INNER JOIN dbo.UserAccount AS u ON u.Id = pg.Id
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserAccount AS u
        WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
          AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- logo file name
    BEGIN
        SELECT d.LogoFileName
        FROM dbo.Diocese AS d
        WHERE d.Id = @Id AND d.IsDeleted = 0 AND d.LogoFileName IS NOT NULL;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
