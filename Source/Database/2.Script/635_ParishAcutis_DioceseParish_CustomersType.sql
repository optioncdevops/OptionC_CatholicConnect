-- Customers Type (category), Bishop Name and Parish Priest for the ParishAcutis Diocese Details and Parish Details pages, sortable grid columns, and the dashboard counts.
-- (change request of 2026-11-30)
--
-- 1. dbo.Diocese.CustomersType tinyint NOT NULL DEFAULT 1 (1 Active Customers, 2 Non-Customers, 3 Former Customers, 4 Temporarily Closed; CHECK 1 to 4) and
--    dbo.Parish.CustomersType, the same column and rule. A diocese that was closed (IsClosed = 1) starts as 4. IsClosed stays and is kept equal to
--    (CustomersType = 4) by ParishAcutis.usp_Diocese_Manage on every save, so the Diocese portal and the other readers of IsClosed keep working; a parish has no IsClosed.
-- 2. dbo.Diocese.BishopName nvarchar(150) NULL (the bishop's name typed on the diocese form) and dbo.Parish.ParishPriest nvarchar(150) NULL (the parish priest typed on the
--    parish form). The older dbo.Diocese.BishopId / dbo.Parish.PastorId (accounts) are not touched.
-- 2b. dbo.Parish.StartedOn and EstablishedOn become NULL (the dates are optional on the Parish form; dbo.Diocese already allows NULL). Existing rows keep their dates.
-- 3. Index IX_Parish_CustomersType_Name for the Customers Type filter of the Parish list (filtered like the list: main parishes that are not deleted).
-- 4. ParishAcutis.usp_Diocese_Manage version 8 and ParishAcutis.usp_Parish_Manage version 6, written on the definitions deployed on the development database on
--    2026-11-30 (the repository scripts 490, 491 and 575 are behind it; the deployed Parish text also carries @PastorIds, script 616 of another branch, kept):
--    - new parameters @CustomersType (the value on ActionId 1 and 2, the optional filter on ActionId 5) and @BishopName (Diocese) / @ParishPriest (Parish);
--      an out-of-range @CustomersType on a save ends in THROW 50002;
--    - ActionId 4 (get) and 5 (list) return CustomersType and BishopName / ParishPriest; the list search also matches them, the status text (Active / Inactive, replacing
--      Open / Closed; Inactive = Temporarily Closed) and the category text;
--    - ActionId 5 sorts by the new keys mobile, address, email, status, bishopName / parishPriest and customersType (a branch per key, every sort ends on the id);
--    - every other action, parameter, result set and code is the deployed text.
-- 5. ParishAcutis.usp_Dashboard_Manage (new): ActionId 1 = the counts of the dashboard: two result sets (dioceses, parishes), each one row: Total and one count per
--    Customers Type. Main parishes that are not deleted, dioceses that are not deleted.
-- ActionIds: usp_Dashboard_Manage 1 (summary); the two other procedures keep theirs.
-- Depends on: 616_ParishAcutis_ParishPastors.sql (this script runs AFTER it: the usp_Parish_Manage text below is that script's text plus the Customers Type and Parish Priest changes, so run in numeric order
-- 616 never overwrites them), 491_ParishAcutis_Parish_Manage_NoAdminOnEdit.sql, 575. Originally written and applied as script 607 (renumbered after the merge with dev on 2026-12-01; the text is unchanged).
-- Safe to run more than once. Run with sqlcmd -C -I -b.
GO

IF COL_LENGTH('dbo.Diocese', 'CustomersType') IS NULL
    ALTER TABLE dbo.Diocese ADD CustomersType tinyint NOT NULL CONSTRAINT DF_Diocese_CustomersType DEFAULT (1);
GO

IF COL_LENGTH('dbo.Parish', 'CustomersType') IS NULL
    ALTER TABLE dbo.Parish ADD CustomersType tinyint NOT NULL CONSTRAINT DF_Parish_CustomersType DEFAULT (1);
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Parish') AND name = N'StartedOn' AND is_nullable = 0)
    ALTER TABLE dbo.Parish ALTER COLUMN StartedOn date NULL;
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Parish') AND name = N'EstablishedOn' AND is_nullable = 0)
    ALTER TABLE dbo.Parish ALTER COLUMN EstablishedOn date NULL;
GO

IF COL_LENGTH('dbo.Diocese', 'BishopName') IS NULL
    ALTER TABLE dbo.Diocese ADD BishopName nvarchar(150) NULL;
GO

IF COL_LENGTH('dbo.Parish', 'ParishPriest') IS NULL
    ALTER TABLE dbo.Parish ADD ParishPriest nvarchar(150) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Diocese_CustomersType' AND parent_object_id = OBJECT_ID(N'dbo.Diocese'))
    ALTER TABLE dbo.Diocese ADD CONSTRAINT CK_Diocese_CustomersType CHECK (CustomersType BETWEEN 1 AND 4);
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Parish_CustomersType' AND parent_object_id = OBJECT_ID(N'dbo.Parish'))
    ALTER TABLE dbo.Parish ADD CONSTRAINT CK_Parish_CustomersType CHECK (CustomersType BETWEEN 1 AND 4);
GO

-- A diocese that was temporarily closed before this script is category 4 (only a row still at the default is moved, so a later choice is never overwritten).
UPDATE dbo.Diocese SET CustomersType = 4 WHERE IsClosed = 1 AND CustomersType = 1;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Parish_CustomersType_Name' AND object_id = OBJECT_ID(N'dbo.Parish'))
    CREATE INDEX IX_Parish_CustomersType_Name ON dbo.Parish (CustomersType, Name, Id) WHERE MainParishId IS NULL AND IsDeleted = 0;
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_Dashboard_Manage
    @ActionId int
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId = 1        -- summary: dioceses, then parishes (one row each: Total and the count of every Customers Type)
    BEGIN
        SELECT COUNT(1) AS Total,
               ISNULL(SUM(CASE WHEN d.CustomersType = 1 THEN 1 ELSE 0 END), 0) AS ActiveCustomers,
               ISNULL(SUM(CASE WHEN d.CustomersType = 2 THEN 1 ELSE 0 END), 0) AS NonCustomers,
               ISNULL(SUM(CASE WHEN d.CustomersType = 3 THEN 1 ELSE 0 END), 0) AS FormerCustomers,
               ISNULL(SUM(CASE WHEN d.CustomersType = 4 THEN 1 ELSE 0 END), 0) AS TemporarilyClosed
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0;

        SELECT COUNT(1) AS Total,
               ISNULL(SUM(CASE WHEN p.CustomersType = 1 THEN 1 ELSE 0 END), 0) AS ActiveCustomers,
               ISNULL(SUM(CASE WHEN p.CustomersType = 2 THEN 1 ELSE 0 END), 0) AS NonCustomers,
               ISNULL(SUM(CASE WHEN p.CustomersType = 3 THEN 1 ELSE 0 END), 0) AS FormerCustomers,
               ISNULL(SUM(CASE WHEN p.CustomersType = 4 THEN 1 ELSE 0 END), 0) AS TemporarilyClosed
        FROM dbo.Parish AS p
        WHERE p.MainParishId IS NULL AND p.IsDeleted = 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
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
    @CustomersType   tinyint        = NULL,
    @BishopName      nvarchar(150)  = NULL,
    @LogoFileName    nvarchar(255)  = NULL,
    @RemoveLogo      bit            = 0,
    @AdminEmail      nvarchar(255)  = NULL,
    @AdminFirstName  nvarchar(100)  = NULL,
    @AdminLastName   nvarchar(100)  = NULL,
    @AdminGender     tinyint        = NULL,
    @Password        nvarchar(40)   = NULL,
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

    -- CustomersType is the category of the diocese: 1 Active Customers, 2 Non-Customers, 3 Former Customers, 4 Temporarily Closed. A save also derives IsClosed from it
    -- (4 is closed), so the Diocese portal and the other readers of IsClosed keep working. On the list (ActionId 5) @CustomersType is the optional category filter.
    IF (@ActionId = 1 OR @ActionId = 2) AND @CustomersType IS NOT NULL
    BEGIN
        IF @CustomersType NOT BETWEEN 1 AND 4
            THROW 50002, 'Unknown CustomersType.', 1;

        SET @IsClosed = CASE WHEN @CustomersType = 4 THEN 1 ELSE 0 END;
    END

    DECLARE @AdminRoleId int = 1;
    DECLARE @NewId int, @AdminId int, @PreviousLogo nvarchar(255), @DioceseName nvarchar(250);

    DECLARE @PasswordEncrypted varbinary(512);
    IF @ActionId = 1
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

            INSERT INTO dbo.Diocese (Code, Name, Motto, StartedOn, EstablishedOn, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Email, Mobile, Phone, Fax, Website, IsClosed, CustomersType, BishopName, LogoFileName, CreatedBy)
            VALUES (@Code, @Name, @Motto, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Email, @Mobile, @Phone, @Fax, @Website, ISNULL(@IsClosed, 0), ISNULL(@CustomersType, 1), @BishopName, @LogoFileName, @CreatedBy);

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

            SELECT @PreviousLogo = LogoFileName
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

            -- The administrator account (dbo.Diocese.AdminUserId and its dbo.UserDetails row) is not read or changed by an update (script 490, admin only on add).
            UPDATE dbo.Diocese
            SET Code = @Code, Name = @Name, Motto = @Motto, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1,
                AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Email = @Email,
                Mobile = @Mobile, Phone = @Phone, Fax = @Fax, Website = @Website, IsClosed = ISNULL(@IsClosed, IsClosed), CustomersType = ISNULL(@CustomersType, CustomersType), BishopName = @BishopName,
                LogoFileName = CASE WHEN @LogoFileName IS NOT NULL THEN @LogoFileName WHEN @RemoveLogo = 1 THEN NULL ELSE LogoFileName END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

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
               OR EXISTS (SELECT 1 FROM dbo.Congregation WITH (UPDLOCK, HOLDLOCK) WHERE HomeDioceseId = @Id AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM dbo.CongregationPresence WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @Id AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM dbo.CongregationRequest WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @Id AND IsDeleted = 0)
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
               d.Email, d.Mobile, d.Phone, d.Fax, d.Website, d.IsClosed, d.CustomersType, d.BishopName,
               CAST(CASE WHEN d.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo,
               a.Email AS AdminEmail, a.FirstName AS AdminFirstName, ISNULL(a.LastName, N'') AS AdminLastName, a.Gender AS AdminGender
        FROM dbo.Diocese AS d
        LEFT JOIN dbo.UserDetails AS a ON a.Id = d.AdminUserId AND a.IsDeleted = 0
        WHERE d.Id = @Id AND d.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page is chosen on the narrow filtered index of the sort column (one branch per column, so the index order is used), then its rows
        -- are read by key.
        DECLARE @Pattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed) AND (@CustomersType IS NULL OR d.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR d.BishopName LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE d.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Code END ASC, CASE WHEN @SortDescending = 1 THEN d.Code END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'startedOn'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed) AND (@CustomersType IS NULL OR d.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR d.BishopName LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE d.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.StartedOn END ASC, CASE WHEN @SortDescending = 1 THEN d.StartedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'mobile'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed) AND (@CustomersType IS NULL OR d.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR d.BishopName LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE d.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Mobile END ASC, CASE WHEN @SortDescending = 1 THEN d.Mobile END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'address'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed) AND (@CustomersType IS NULL OR d.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR d.BishopName LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE d.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.AddressLine1 END ASC, CASE WHEN @SortDescending = 1 THEN d.AddressLine1 END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.AddressLine2 END ASC, CASE WHEN @SortDescending = 1 THEN d.AddressLine2 END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.City END ASC, CASE WHEN @SortDescending = 1 THEN d.City END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'email'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed) AND (@CustomersType IS NULL OR d.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR d.BishopName LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE d.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Email END ASC, CASE WHEN @SortDescending = 1 THEN d.Email END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'status'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed) AND (@CustomersType IS NULL OR d.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR d.BishopName LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE d.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.IsClosed END ASC, CASE WHEN @SortDescending = 1 THEN d.IsClosed END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'bishopName'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed) AND (@CustomersType IS NULL OR d.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR d.BishopName LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE d.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.BishopName END ASC, CASE WHEN @SortDescending = 1 THEN d.BishopName END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'customersType'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed) AND (@CustomersType IS NULL OR d.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR d.BishopName LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE d.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.CustomersType END ASC, CASE WHEN @SortDescending = 1 THEN d.CustomersType END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'establishedOn'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed) AND (@CustomersType IS NULL OR d.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR d.BishopName LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE d.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.EstablishedOn END ASC, CASE WHEN @SortDescending = 1 THEN d.EstablishedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed) AND (@CustomersType IS NULL OR d.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR d.BishopName LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE d.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Name END ASC, CASE WHEN @SortDescending = 1 THEN d.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT d.Id, d.Code, d.Name, d.StartedOn, d.EstablishedOn, d.Mobile, d.AddressLine1, d.AddressLine2, d.City, d.Email, d.IsClosed, d.CustomersType, d.BishopName,
               CAST(CASE WHEN pr.Hit IS NOT NULL OR vi.Hit IS NOT NULL OR us.Hit IS NOT NULL OR cg.Hit IS NOT NULL OR cp.Hit IS NOT NULL OR cr.Hit IS NOT NULL THEN 1 ELSE 0 END AS bit) AS InUse
        FROM @Page AS pg
        INNER JOIN dbo.Diocese AS d ON d.Id = pg.Id
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.Parish AS p WITH (FORCESEEK) WHERE p.DioceseId = d.Id AND p.IsDeleted = 0) AS pr
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.Vicariate AS v WITH (FORCESEEK) WHERE v.DioceseId = d.Id AND v.IsDeleted = 0) AS vi
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.UserDetails AS u WITH (FORCESEEK) WHERE u.DioceseId = d.Id AND u.IsDeleted = 0 AND u.Id <> ISNULL(d.AdminUserId, 0)) AS us
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.Congregation AS g WITH (FORCESEEK) WHERE g.HomeDioceseId = d.Id AND g.IsDeleted = 0) AS cg
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.CongregationPresence AS q WITH (FORCESEEK) WHERE q.DioceseId = d.Id AND q.IsDeleted = 0) AS cp
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.CongregationRequest AS r WITH (FORCESEEK) WHERE r.DioceseId = d.Id AND r.IsDeleted = 0) AS cr
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed) AND (@CustomersType IS NULL OR d.CustomersType = @CustomersType)
          AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR d.BishopName LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE d.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern)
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

        DECLARE @UserPattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @UserPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'email'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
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
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'status'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.IsActive END ASC, CASE WHEN @SortDescending = 1 THEN u.IsActive END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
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
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
          AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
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

CREATE OR ALTER PROCEDURE ParishAcutis.usp_Parish_Manage
    @ActionId                    int,
    @Id                          int            = NULL,
    @DioceseId                   int            = NULL,
    @Code                        nvarchar(20)   = NULL,
    @Name                        nvarchar(250)  = NULL,
    @Patron                      nvarchar(250)  = NULL,
    @StartedOn                   date           = NULL,
    @EstablishedOn               date           = NULL,
    @AddressLine1                nvarchar(255)  = NULL,
    @AddressLine2                nvarchar(255)  = NULL,
    @City                        nvarchar(100)  = NULL,
    @StateId                     int            = NULL,
    @ZipCode                     nvarchar(10)   = NULL,
    @CountryId                   int            = NULL,
    @Mobile                      nvarchar(20)   = NULL,
    @Landline                    nvarchar(20)   = NULL,
    @Email                       nvarchar(255)  = NULL,
    @Website                     nvarchar(255)  = NULL,
    @IsMemberRegistrationEnabled bit            = NULL,
    @CustomersType               tinyint        = NULL,
    @ParishPriest                nvarchar(150)  = NULL,
    @LogoFileName                nvarchar(255)  = NULL,
    @RemoveLogo                  bit            = 0,
    @PastorId                    int            = NULL,
    @AssociatePastorIds          nvarchar(max)  = NULL,
    @AssistantPastorIds          nvarchar(max)  = NULL,
    @AdminEmail                  nvarchar(255)  = NULL,
    @AdminFirstName              nvarchar(100)  = NULL,
    @AdminLastName               nvarchar(100)  = NULL,
    @AdminGender                 tinyint        = NULL,
    @Password                    nvarchar(40)   = NULL,
    @CreatedBy                   int            = NULL,
    @UpdatedBy                   int            = NULL,
    @PageNumber                  int            = 1,
    @PageSize                    int            = 10,
    @Search                      nvarchar(100)  = NULL,
    @SortBy                      nvarchar(50)   = NULL,
    @SortDescending              bit            = 0,
    @PastorIds                   nvarchar(max)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- CustomersType is the category of the parish: 1 Active Customers, 2 Non-Customers, 3 Former Customers, 4 Temporarily Closed (4 shows as Inactive). On the list
    -- (ActionId 5) @CustomersType is the optional category filter.
    IF (@ActionId = 1 OR @ActionId = 2) AND @CustomersType IS NOT NULL AND @CustomersType NOT BETWEEN 1 AND 4
        THROW 50002, 'Unknown CustomersType.', 1;

    DECLARE @AdminRoleId int = 1, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12;
    DECLARE @NewId int, @AdminId int, @PreviousLogo nvarchar(255), @ParishName nvarchar(250), @DioceseName nvarchar(250), @CurrentPastorId int;

    DECLARE @PasswordEncrypted varbinary(512);
    IF @ActionId = 1
        EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        -- Reference checks shared by insert and update. An update of a parish that does not exist (or is a mission parish) answers 0 first.
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @Id AND MainParishId IS NULL AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -12 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        DECLARE @Clergy TABLE (UserId int NULL, RoleId int NOT NULL);
        INSERT INTO @Clergy (UserId, RoleId)
        SELECT DISTINCT TRY_CAST(j.value AS int), @AssociatePastorRoleId FROM OPENJSON(ISNULL(@AssociatePastorIds, N'[]')) AS j
        UNION
        SELECT DISTINCT TRY_CAST(j.value AS int), @AssistantPastorRoleId FROM OPENJSON(ISNULL(@AssistantPastorIds, N'[]')) AS j
        UNION
        SELECT DISTINCT TRY_CAST(j.value AS int), @PastorRoleId FROM OPENJSON(ISNULL(@PastorIds, N'[]')) AS j;

        -- A person is in one list only: the same account in two of the pastor, associate and assistant lists is refused (script 616).
        IF EXISTS (SELECT 1 FROM @Clergy GROUP BY UserId HAVING COUNT(1) > 1)
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        -- The pastors (RoleId 6, not the parish priest) follow the rule of the parish priest: an active account of the diocese whose role is Pastor, free of any parish.
        IF EXISTS (SELECT 1
                   FROM @Clergy AS c
                   WHERE c.RoleId = @PastorRoleId
                     AND (NOT EXISTS (SELECT 1
                                      FROM dbo.UserDetails AS u
                                      WHERE u.Id = c.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                        AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId)))
                          OR EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.PastorId = c.UserId AND p.IsDeleted = 0)
                          OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = c.UserId)))
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        -- The pastor and the clergy are accounts of the diocese with the right role; a person holds one place only.
        IF @PastorId IS NOT NULL
           AND (NOT EXISTS (SELECT 1
                            FROM dbo.UserDetails AS u
                            WHERE u.Id = @PastorId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                              AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId)))
                OR EXISTS (SELECT 1 FROM dbo.Parish WHERE PastorId = @PastorId AND IsDeleted = 0)
                OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = @PastorId)
                OR EXISTS (SELECT 1 FROM @Clergy WHERE UserId = @PastorId))
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF EXISTS (SELECT 1
                   FROM @Clergy AS c
                   WHERE c.UserId IS NULL
                      OR NOT EXISTS (SELECT 1
                                     FROM dbo.UserDetails AS u
                                     WHERE u.Id = c.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                       AND (u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
                                            OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)))))
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND IsDeleted = 0)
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

            INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, PastorId, StartedOn, EstablishedOn, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Mobile, Landline,
                                    Email, Website, IsMemberRegistrationEnabled, CustomersType, ParishPriest, LogoFileName, CreatedBy)
            VALUES (@DioceseId, @Code, @Name, @Patron, @PastorId, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Mobile, @Landline,
                    @Email, @Website, ISNULL(@IsMemberRegistrationEnabled, 0), ISNULL(@CustomersType, 1), @ParishPriest, @LogoFileName, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, Gender, PrimaryRoleId, IsActive, HasDiocesePortalAccess, CreatedBy)
            VALUES (@DioceseId, @NewId, @AdminEmail, @PasswordEncrypted, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminGender, @AdminRoleId, 1, 0, @CreatedBy);

            SET @AdminId = CAST(SCOPE_IDENTITY() AS int);

            UPDATE dbo.Parish SET AdminUserId = @AdminId WHERE Id = @NewId;

            INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy)
            SELECT @NewId, c.UserId, c.RoleId, @CreatedBy FROM @Clergy AS c;

            IF @PastorId IS NOT NULL
                UPDATE dbo.UserDetails SET ParishId = @NewId, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @PastorId;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Parish_DioceseId_Code%' THEN -1
                            WHEN ERROR_MESSAGE() LIKE N'%UX_Parish_Email%' THEN -2
                            WHEN ERROR_MESSAGE() LIKE N'%UX_UserDetails_Email%' THEN -3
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

            SELECT @DioceseId = DioceseId, @PreviousLogo = LogoFileName
            FROM dbo.Parish WITH (UPDLOCK)
            WHERE Id = @Id AND MainParishId IS NULL AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            -- The administrator account (dbo.Parish.AdminUserId and its dbo.UserDetails row) is not read or changed by an update (script 491, admin only on add).
            UPDATE dbo.Parish
            SET Code = @Code, Name = @Name, Patron = @Patron, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2,
                City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Mobile = @Mobile, Landline = @Landline, Email = @Email, Website = @Website,
                IsMemberRegistrationEnabled = ISNULL(@IsMemberRegistrationEnabled, IsMemberRegistrationEnabled), CustomersType = ISNULL(@CustomersType, CustomersType), ParishPriest = @ParishPriest,
                LogoFileName = CASE WHEN @LogoFileName IS NOT NULL THEN @LogoFileName WHEN @RemoveLogo = 1 THEN NULL ELSE LogoFileName END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CASE WHEN @LogoFileName IS NOT NULL OR @RemoveLogo = 1 THEN @PreviousLogo END AS PreviousLogoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Parish_DioceseId_Code%' THEN -1
                            WHEN ERROR_MESSAGE() LIKE N'%UX_Parish_Email%' THEN -2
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

            SELECT @AdminId = AdminUserId, @CurrentPastorId = PastorId, @PreviousLogo = LogoFileName
            FROM dbo.Parish WITH (UPDLOCK)
            WHERE Id = @Id AND MainParishId IS NULL AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE MainParishId = @Id AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF @CurrentPastorId IS NOT NULL OR EXISTS (SELECT 1 FROM dbo.ParishClergy WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @Id AND IsDeleted = 0 AND Id <> ISNULL(@AdminId, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            -- The records of the parish: a parish that still has families or members is "referred" (the legacy refused a parish with baptisms, audit DEC-12).
            -- Seeks on UX_Family_ParishId_Code and UX_Member_ParishId_Code (both filtered on IsDeleted = 0).
            IF EXISTS (SELECT 1 FROM Parish.Family WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @Id AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM Parish.Member WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @Id AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            UPDATE dbo.Parish SET IsDeleted = 1, LogoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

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
        SELECT p.Id, p.DioceseId, d.Name AS DioceseName, p.Code, p.Name, p.Patron, p.StartedOn, p.EstablishedOn, p.AddressLine1, p.AddressLine2, p.City, p.StateId, p.ZipCode,
               p.CountryId, p.Mobile, p.Landline, p.Email, p.Website, p.IsMemberRegistrationEnabled, p.CustomersType, p.ParishPriest,
               CAST(CASE WHEN p.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo,
               LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS PastorName,
               (SELECT STRING_AGG(CAST(LTRIM(RTRIM(cu.FirstName + N' ' + ISNULL(cu.LastName, N''))) AS nvarchar(max)), N', ')
                       WITHIN GROUP (ORDER BY cu.FirstName, cu.LastName, cu.Id)
                FROM dbo.ParishClergy AS c
                INNER JOIN dbo.UserDetails AS cu ON cu.Id = c.UserId
                WHERE c.ParishId = p.Id AND c.RoleId = @PastorRoleId) AS PastorNames,
               (SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS MissionParishCount,
               (SELECT COUNT(1) FROM dbo.ParishClergy AS c WHERE c.ParishId = p.Id AND c.RoleId IN (@AssociatePastorRoleId, @AssistantPastorRoleId)) AS ClergyCount,
               a.Email AS AdminEmail, a.FirstName AS AdminFirstName, ISNULL(a.LastName, N'') AS AdminLastName, a.Gender AS AdminGender
        FROM dbo.Parish AS p
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
        LEFT JOIN dbo.UserDetails AS a ON a.Id = p.AdminUserId AND a.IsDeleted = 0
        WHERE p.Id = @Id AND p.MainParishId IS NULL AND p.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page is chosen on the narrow filtered index of the sort column (one branch per column, so the index order is used), then its rows are read by key.
        DECLARE @Pattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Code END ASC, CASE WHEN @SortDescending = 1 THEN p.Code END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'startedOn'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.StartedOn END ASC, CASE WHEN @SortDescending = 1 THEN p.StartedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'mobile'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Mobile END ASC, CASE WHEN @SortDescending = 1 THEN p.Mobile END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'address'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.AddressLine1 END ASC, CASE WHEN @SortDescending = 1 THEN p.AddressLine1 END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.AddressLine2 END ASC, CASE WHEN @SortDescending = 1 THEN p.AddressLine2 END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.City END ASC, CASE WHEN @SortDescending = 1 THEN p.City END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'email'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Email END ASC, CASE WHEN @SortDescending = 1 THEN p.Email END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'status'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN CASE WHEN p.CustomersType = 4 THEN 1 ELSE 0 END END ASC, CASE WHEN @SortDescending = 1 THEN CASE WHEN p.CustomersType = 4 THEN 1 ELSE 0 END END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'parishPriest'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.ParishPriest END ASC, CASE WHEN @SortDescending = 1 THEN p.ParishPriest END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'customersType'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.CustomersType END ASC, CASE WHEN @SortDescending = 1 THEN p.CustomersType END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'establishedOn'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.EstablishedOn END ASC, CASE WHEN @SortDescending = 1 THEN p.EstablishedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'dioceseName'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Diocese AS d
            INNER JOIN dbo.Parish AS p ON p.DioceseId = d.Id
            WHERE d.IsDeleted = 0 AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Name END ASC, CASE WHEN @SortDescending = 1 THEN d.Name END DESC, p.Name ASC, p.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Name END ASC, CASE WHEN @SortDescending = 1 THEN p.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT p.Id, p.DioceseId, d.Name AS DioceseName, p.Code, p.Name, p.StartedOn, p.EstablishedOn, p.Mobile, p.AddressLine1, p.AddressLine2, p.City, p.Email, p.CustomersType, p.ParishPriest,
               ISNULL(ms.Cnt, 0) AS MissionParishCount,
               CAST(CASE WHEN ms.Cnt > 0 OR p.PastorId IS NOT NULL OR cl.Hit IS NOT NULL OR us.Hit IS NOT NULL OR fm.Hit IS NOT NULL OR me.Hit IS NOT NULL THEN 1 ELSE 0 END AS bit) AS InUse
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS p ON p.Id = pg.Id
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        OUTER APPLY (SELECT COUNT(1) AS Cnt FROM dbo.Parish AS m WITH (FORCESEEK) WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS ms
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.ParishClergy AS c WHERE c.ParishId = p.Id) AS cl
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.UserDetails AS u WITH (FORCESEEK) WHERE u.ParishId = p.Id AND u.IsDeleted = 0 AND u.Id <> ISNULL(p.AdminUserId, 0)) AS us
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM Parish.Family AS fa WHERE fa.ParishId = p.Id AND fa.IsDeleted = 0) AS fm
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM Parish.Member AS mb WHERE mb.ParishId = p.Id AND mb.IsDeleted = 0) AS me
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS p
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@CustomersType IS NULL OR p.CustomersType = @CustomersType)
          AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR p.ParishPriest LIKE @Pattern OR CASE WHEN p.CustomersType = 4 THEN N'Inactive' ELSE N'Active' END LIKE @Pattern OR CASE p.CustomersType WHEN 1 THEN N'Active Customers' WHEN 2 THEN N'Non-Customers' WHEN 3 THEN N'Former Customers' ELSE N'Temporarily Closed' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- form options (bounded lists, returned whole)
    BEGIN
        SELECT d.Id AS DioceseId, d.Code AS DioceseCode, d.Name AS DioceseName
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0
        ORDER BY d.Name, d.Id;

        SELECT c.Id AS CountryId, c.Name AS CountryName, c.Code AS CountryCode,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName
        FROM dbo.State AS s
        WHERE s.IsActive = 1
        ORDER BY s.Name, s.Id;

        SELECT u.Id AS PersonId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS PersonName
        FROM dbo.UserDetails AS u
        WHERE @DioceseId IS NOT NULL AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId))
          AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.PastorId = u.Id AND p.IsDeleted = 0)
          AND NOT EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = u.Id)
        ORDER BY PersonName, u.Id;

        SELECT u.Id AS PersonId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS PersonName
        FROM dbo.UserDetails AS u
        WHERE @DioceseId IS NOT NULL AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
               OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)))
        ORDER BY PersonName, u.Id;
    END
    ELSE IF @ActionId = 7   -- users of a parish: the parish, one page of its accounts, the total count
    BEGIN
        SELECT @ParishName = p.Name, @DioceseName = d.Name, @AdminId = p.AdminUserId
        FROM dbo.Parish AS p
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE p.Id = @Id AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT CAST(NULL AS nvarchar(250)) AS ParishName, CAST(NULL AS nvarchar(250)) AS DioceseName WHERE 1 = 0;
            RETURN;
        END

        SELECT @ParishName AS ParishName, @DioceseName AS DioceseName;

        DECLARE @UserPattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @UserPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'email'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.Email END ASC, CASE WHEN @SortDescending = 1 THEN u.Email END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'role'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'status'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.IsActive END ASC, CASE WHEN @SortDescending = 1 THEN u.IsActive END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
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
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        WHERE u.ParishId = @Id AND u.IsDeleted = 0
          AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- logo file name
    BEGIN
        SELECT p.LogoFileName
        FROM dbo.Parish AS p
        WHERE p.Id = @Id AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND p.LogoFileName IS NOT NULL;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
