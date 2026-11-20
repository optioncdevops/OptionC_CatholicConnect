-- Owner decision O15 (2026-11-19, Doc/Migration/OptionCDioceseApi/03-implementation-plan.md): the link of a diocese to the legacy OptionC school system is kept on
-- dbo.Diocese and edited only on the Acutis Diocese form; it replaces the LegacyDioceseApi:Dioceses map of the Diocese API settings. Security is at diocese level:
-- every account of a linked diocese reaches the school pages (with its menu rights), all acting as the one legacy user of the link.
-- dbo.Diocese gains:
--   LegacyDioceseId int NULL   the legacy diocese (the DioceseID and OrgId claims of the legacy token and the forced dioceseId of every forwarded call)
--   LegacyUserId    int NULL   the legacy user the calls are made as (the UserId and SiteLoginID claims and the forced siteLoginId)
--   CK_Diocese_LegacyLink      both NULL (not linked) or both > 0
--   UX_Diocese_LegacyDioceseId unique (LegacyDioceseId) WHERE LegacyDioceseId IS NOT NULL AND IsDeleted = 0: two live dioceses never share one legacy diocese
-- ParishAcutis.usp_Diocese_Manage version 4 (the Acutis Diocese form): the text of script 047 with only these changes, every other ActionId, result and code unchanged:
--   1 = insert (DefaultNumber.One)    also @LegacyDioceseId, @LegacyUserId (both NULL = not linked); -9 when a live diocese already has @LegacyDioceseId (checked first, then
--                                     the unique index in the CATCH)
--   2 = update (Two)                  also @LegacyDioceseId, @LegacyUserId, always written (both NULL removes the link); -9 as for the insert, another live diocese only
--   3 = delete (Three)                unchanged (a deleted diocese frees its legacy diocese through the filter of the index)
--   4 = get by id (Four)              also returns LegacyDioceseId, LegacyUserId
--   5 = get list (Five), 6 = form options (Six), 7 = users of a diocese (Seven), 8 = logo file name (Eight): unchanged
--   Result codes: the new id, 1, 0, -1 code used, -2 name used, -3 administrator e-mail used, -4 country, -5 state, -6 state required, -7 in use, -8 administrator password
--   required, -9 legacy diocese id used by another diocese.
-- Diocese.usp_LegacyLink_Get (@DioceseId, always UserContextData.DioceseId of the token): LegacyDioceseId, LegacyUserId of the diocese when it is live (IsDeleted = 0),
-- not closed (IsClosed = 0: a temporarily closed diocese cannot be signed in to by the Acutis "sign in as" either, script 076, so its school pages answer "not linked")
-- and both columns are set; no row otherwise. A seek on PK_Diocese, no ActionId (one purpose).
-- The Diocese portal's own Diocese Profile save (Diocese.usp_Diocese_UpdateProfile, script 035) names its columns and does not touch these two: a diocese administrator
-- can never change the link of the own diocese. No other object changes.
-- Depends on: 003_dbo_Diocese.sql, 047_ParishAcutis_Diocese_PasswordEncrypted.sql. Safe to run more than once. Run with sqlcmd -C -I -b (the filtered index needs QUOTED_IDENTIFIER ON).

IF COL_LENGTH(N'dbo.Diocese', N'LegacyDioceseId') IS NULL
    ALTER TABLE dbo.Diocese ADD LegacyDioceseId int NULL;
GO

IF COL_LENGTH(N'dbo.Diocese', N'LegacyUserId') IS NULL
    ALTER TABLE dbo.Diocese ADD LegacyUserId int NULL;
GO

IF OBJECT_ID(N'dbo.CK_Diocese_LegacyLink', N'C') IS NULL
    ALTER TABLE dbo.Diocese WITH CHECK ADD CONSTRAINT CK_Diocese_LegacyLink
        CHECK ((LegacyDioceseId IS NULL AND LegacyUserId IS NULL) OR (LegacyDioceseId IS NOT NULL AND LegacyUserId IS NOT NULL AND LegacyDioceseId > 0 AND LegacyUserId > 0));
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Diocese') AND name = N'UX_Diocese_LegacyDioceseId')
    CREATE UNIQUE INDEX UX_Diocese_LegacyDioceseId ON dbo.Diocese (LegacyDioceseId) WHERE LegacyDioceseId IS NOT NULL AND IsDeleted = 0;
GO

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
    @Password        nvarchar(40)   = NULL,
    @LegacyDioceseId int            = NULL,
    @LegacyUserId    int            = NULL,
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

    DECLARE @PasswordEncrypted varbinary(512);
    IF @ActionId = 1 OR @ActionId = 2
        EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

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

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @AdminEmail AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF @LegacyDioceseId IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE LegacyDioceseId = @LegacyDioceseId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            INSERT INTO dbo.Diocese (Code, Name, Motto, StartedOn, EstablishedOn, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Email, Mobile, Phone, Fax, Website, IsClosed, LogoFileName, LegacyDioceseId, LegacyUserId, CreatedBy)
            VALUES (@Code, @Name, @Motto, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Email, @Mobile, @Phone, @Fax, @Website, ISNULL(@IsClosed, 0), @LogoFileName, @LegacyDioceseId, @LegacyUserId, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, HasDiocesePortalAccess, Gender, CreatedBy)
            VALUES (@NewId, @AdminEmail, @PasswordEncrypted, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminRoleId, 1, 1, @AdminGender, @CreatedBy);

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
                            WHEN ERROR_MESSAGE() LIKE N'%UX_UserDetails_Email%' THEN -3
                            WHEN ERROR_MESSAGE() LIKE N'%UX_Diocese_LegacyDioceseId%' THEN -9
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
            IF @AdminId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @AdminId AND IsDeleted = 0)
                SET @AdminId = NULL;

            IF @AdminId IS NULL AND @PasswordEncrypted IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @AdminEmail AND IsDeleted = 0 AND Id <> ISNULL(@AdminId, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF @LegacyDioceseId IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE LegacyDioceseId = @LegacyDioceseId AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            UPDATE dbo.Diocese
            SET Code = @Code, Name = @Name, Motto = @Motto, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1,
                AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Email = @Email,
                Mobile = @Mobile, Phone = @Phone, Fax = @Fax, Website = @Website, IsClosed = ISNULL(@IsClosed, IsClosed),
                LogoFileName = CASE WHEN @LogoFileName IS NOT NULL THEN @LogoFileName WHEN @RemoveLogo = 1 THEN NULL ELSE LogoFileName END,
                LegacyDioceseId = @LegacyDioceseId, LegacyUserId = @LegacyUserId,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            IF @AdminId IS NOT NULL
                UPDATE dbo.UserDetails
                SET Email = @AdminEmail, FirstName = @AdminFirstName, LastName = NULLIF(@AdminLastName, N''), Gender = @AdminGender,
                    PasswordEncrypted = ISNULL(@PasswordEncrypted, PasswordEncrypted), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @AdminId;
            ELSE
            BEGIN
                INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, HasDiocesePortalAccess, Gender, CreatedBy)
                VALUES (@Id, @AdminEmail, @PasswordEncrypted, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminRoleId, 1, 1, @AdminGender, @UpdatedBy);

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
                            WHEN ERROR_MESSAGE() LIKE N'%UX_UserDetails_Email%' THEN -3
                            WHEN ERROR_MESSAGE() LIKE N'%UX_Diocese_LegacyDioceseId%' THEN -9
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
               OR EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @Id AND IsDeleted = 0 AND Id <> ISNULL(@AdminId, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            UPDATE dbo.Diocese SET IsDeleted = 1, LogoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            IF @AdminId IS NOT NULL
                UPDATE dbo.UserDetails SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AdminId AND IsDeleted = 0;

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
               a.Email AS AdminEmail, a.FirstName AS AdminFirstName, ISNULL(a.LastName, N'') AS AdminLastName, a.Gender AS AdminGender,
               d.LegacyDioceseId, d.LegacyUserId
        FROM dbo.Diocese AS d
        LEFT JOIN dbo.UserDetails AS a ON a.Id = d.AdminUserId AND a.IsDeleted = 0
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
               CAST(CASE WHEN pr.Hit IS NOT NULL OR vi.Hit IS NOT NULL OR us.Hit IS NOT NULL THEN 1 ELSE 0 END AS bit) AS InUse
        FROM @Page AS pg
        INNER JOIN dbo.Diocese AS d ON d.Id = pg.Id
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.Parish AS p WITH (FORCESEEK) WHERE p.DioceseId = d.Id AND p.IsDeleted = 0) AS pr
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.Vicariate AS v WITH (FORCESEEK) WHERE v.DioceseId = d.Id AND v.IsDeleted = 0) AS vi
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.UserDetails AS u WITH (FORCESEEK) WHERE u.DioceseId = d.Id AND u.IsDeleted = 0 AND u.Id <> ISNULL(d.AdminUserId, 0)) AS us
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
            FROM dbo.UserDetails AS u
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.Email END ASC, CASE WHEN @SortDescending = 1 THEN u.Email END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'role'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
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
            FROM dbo.UserDetails AS u
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.IsActive END ASC, CASE WHEN @SortDescending = 1 THEN u.IsActive END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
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
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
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

CREATE OR ALTER PROCEDURE Diocese.usp_LegacyLink_Get
    @DioceseId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT d.LegacyDioceseId, d.LegacyUserId
    FROM dbo.Diocese AS d
    WHERE d.Id = @DioceseId AND d.IsDeleted = 0 AND d.IsClosed = 0 AND d.LegacyDioceseId IS NOT NULL AND d.LegacyUserId IS NOT NULL;
END
GO
