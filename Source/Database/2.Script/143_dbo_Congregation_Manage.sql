-- Religious Congregations, phase RC0: the procedures of the congregation master (written only by the ParishAcutis service, decision RC2).
-- dbo.usp_Congregation_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)        Result: new Id, or -99 name exists in the type, -98 home diocese not valid, -97 generalate country not valid
--   2 = update (Two)                      Result: 1 updated, 0 not found, -99 / -98 / -97 as above, -96 the type cannot change while the congregation is present in a diocese
--   3 = delete (Three)                    Result: 1 deleted (soft delete), 0 not found, -4 in use (a live presence or a live province); PreviousLogoFileName = the logo file to remove
--   4 = get by id (Four)                  one row (with LogoFileName, read only by the service to find the file), or none
--   5 = get list (Five)                   one page (filters: @CongregationType, @CanonicalRight, @IsActive; search: prefix of the name or the abbreviation; sort: name (default),
--                                         abbreviation, type, right, dioceses), then the total count
--   6 = options (Six)                     result 1: the active congregations (optional @CongregationType, prefix @Search of name or abbreviation), at most @PageSize rows by name;
--                                         result 2: the live dioceses (Id, Name; a bounded list of about 200 rows, for the home diocese select)
--   7 = set logo (Seven)                  Result: 1 set, 0 not found; PreviousLogoFileName = the replaced file to remove
--   8 = clear logo (Eight)                Result: 1 cleared, 0 not found or no logo; PreviousLogoFileName = the file to remove
-- A pontifical congregation stores no home diocese (@HomeDioceseId is ignored); a women's congregation stores no IsClerical (the validator refuses it, the CHECK guards it).
-- dbo.usp_CongregationProvince_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (One)                      Result: new Id, or -95 congregation not found, -99 name exists in the congregation, -97 country not valid, -98 state not in the country
--   2 = update (Two)                      Result: 1 updated, 0 not found, -99 / -97 / -98 as above (the congregation of a province never changes)
--   3 = delete (Three)                    Result: 1 deleted (soft delete), 0 not found, -4 in use (a live presence names it)
--   4 = get by id (Four)                  one row, or none
--   5 = get list (Five)                   the provinces of one congregation, one page (search: name prefix; sort: name (default), city, provincialSuperior, isActive), then the count
--   6 = options (Six)                     the active provinces of one congregation (Id, Name), bounded per congregation
-- Depends on: 142_dbo_Congregation.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_Congregation_CongregationType_Name (duplicate check, type-filtered name sort and options), IX_Congregation_Name / IX_Congregation_Abbreviation (unfiltered
-- name and abbreviation sorts, prefix search), IX_CongregationPresence_CongregationId and IX_CongregationProvince_CongregationId (dioceses count, in-use checks),
-- UX_CongregationProvince_CongregationId_Name (province duplicate check and list), IX_CongregationPresence_ProvinceId (province in-use check).
-- Plan check (db-plan-142-congregation.sql, 100,000 masters): the name and abbreviation sorts read the page with an ordered index seek / range scan of the covering index; the
-- type, right and dioceses sorts sort the filtered set (a sort over the whole master, accepted: a rare admin sort, measured in TEST.md T17).

CREATE OR ALTER PROCEDURE dbo.usp_Congregation_Manage
    @ActionId            int,
    @Id                  int            = NULL,
    @CongregationType    tinyint        = NULL,
    @Name                nvarchar(250)  = NULL,
    @Abbreviation        nvarchar(20)   = NULL,
    @CanonicalRight      tinyint        = NULL,
    @InstituteForm       tinyint        = NULL,
    @IsClerical          bit            = NULL,
    @HomeDioceseId       int            = NULL,
    @Founder             nvarchar(150)  = NULL,
    @FoundedPlace        nvarchar(150)  = NULL,
    @FoundedYear         smallint       = NULL,
    @Charism             nvarchar(1000) = NULL,
    @FeastDay            nvarchar(100)  = NULL,
    @GeneralateAddress   nvarchar(255)  = NULL,
    @GeneralateCity      nvarchar(100)  = NULL,
    @GeneralateCountryId int            = NULL,
    @Website             nvarchar(255)  = NULL,
    @IsActive            bit            = NULL,
    @LogoFileName        nvarchar(255)  = NULL,
    @CreatedBy           int            = NULL,
    @UpdatedBy           int            = NULL,
    @PageNumber          int            = 1,
    @PageSize            int            = 10,
    @Search              nvarchar(100)  = NULL,
    @SortBy              nvarchar(50)   = NULL,
    @SortDescending      bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @CanonicalRight = 1
            SET @HomeDioceseId = NULL;
        IF @CongregationType = 2
            SET @IsClerical = NULL;

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Congregation WHERE Id = @Id AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Congregation WHERE CongregationType = @CongregationType AND Name = @Name AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @HomeDioceseId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @HomeDioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END

        IF @GeneralateCountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @GeneralateCountryId AND IsActive = 1)
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        IF @ActionId = 2
           AND EXISTS (SELECT 1 FROM dbo.Congregation WHERE Id = @Id AND CongregationType <> @CongregationType)
           AND EXISTS (SELECT 1 FROM dbo.CongregationPresence WHERE CongregationId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -96 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsClerical, HomeDioceseId, Founder, FoundedPlace, FoundedYear,
                                          Charism, FeastDay, GeneralateAddress, GeneralateCity, GeneralateCountryId, Website, IsActive, CreatedBy)
            VALUES (@CongregationType, @Name, @Abbreviation, @CanonicalRight, @InstituteForm, @IsClerical, @HomeDioceseId, @Founder, @FoundedPlace, @FoundedYear,
                    @Charism, @FeastDay, @GeneralateAddress, @GeneralateCity, @GeneralateCountryId, @Website, ISNULL(@IsActive, 1), @CreatedBy);

            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END TRY
        BEGIN CATCH
            -- A unique index refused a row that appeared after the check (a parallel writer).
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            UPDATE dbo.Congregation
            SET CongregationType = @CongregationType, Name = @Name, Abbreviation = @Abbreviation, CanonicalRight = @CanonicalRight, InstituteForm = @InstituteForm,
                IsClerical = @IsClerical, HomeDioceseId = @HomeDioceseId, Founder = @Founder, FoundedPlace = @FoundedPlace, FoundedYear = @FoundedYear, Charism = @Charism,
                FeastDay = @FeastDay, GeneralateAddress = @GeneralateAddress, GeneralateCity = @GeneralateCity, GeneralateCountryId = @GeneralateCountryId, Website = @Website,
                IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;

            SELECT @@ROWCOUNT AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Congregation WHERE Id = @Id AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.CongregationPresence WHERE CongregationId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.CongregationProvince WHERE CongregationId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        DECLARE @DeletedLogo TABLE (LogoFileName nvarchar(255) NULL);
        UPDATE dbo.Congregation
        SET IsDeleted = 1, LogoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.LogoFileName INTO @DeletedLogo (LogoFileName)
        WHERE Id = @Id AND IsDeleted = 0;

        SELECT CAST(@@ROWCOUNT AS int) AS Result, (SELECT TOP (1) LogoFileName FROM @DeletedLogo) AS PreviousLogoFileName;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT c.Id, c.CongregationType, c.Name, c.Abbreviation, c.CanonicalRight, c.InstituteForm, c.IsClerical, c.HomeDioceseId, d.Name AS HomeDioceseName,
               c.Founder, c.FoundedPlace, c.FoundedYear, c.Charism, c.FeastDay, c.GeneralateAddress, c.GeneralateCity, c.GeneralateCountryId, co.Name AS GeneralateCountryName,
               c.Website, c.IsActive, CAST(CASE WHEN c.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo, c.LogoFileName,
               (SELECT COUNT(1) FROM dbo.CongregationPresence AS p WHERE p.CongregationId = c.Id AND p.IsDeleted = 0) AS DioceseCount,
               (SELECT COUNT(1) FROM dbo.CongregationProvince AS v WHERE v.CongregationId = c.Id AND v.IsDeleted = 0) AS ProvinceCount
        FROM dbo.Congregation AS c
        LEFT JOIN dbo.Diocese AS d ON d.Id = c.HomeDioceseId
        LEFT JOIN dbo.Country AS co ON co.Id = c.GeneralateCountryId
        WHERE c.Id = @Id AND c.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'abbreviation'
            INSERT INTO @Page (Id)
            SELECT c.Id
            FROM dbo.Congregation AS c
            WHERE c.IsDeleted = 0
              AND (@CongregationType IS NULL OR c.CongregationType = @CongregationType)
              AND (@CanonicalRight IS NULL OR c.CanonicalRight = @CanonicalRight)
              AND (@IsActive IS NULL OR c.IsActive = @IsActive)
              AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN c.Abbreviation END ASC, CASE WHEN @SortDescending = 1 THEN c.Abbreviation END DESC, c.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy IN (N'type', N'right', N'dioceses')
            INSERT INTO @Page (Id)
            SELECT c.Id
            FROM dbo.Congregation AS c
            OUTER APPLY (SELECT COUNT(1) AS DioceseCount FROM dbo.CongregationPresence AS p WHERE p.CongregationId = c.Id AND p.IsDeleted = 0 AND @SortBy = N'dioceses') AS pc
            WHERE c.IsDeleted = 0
              AND (@CongregationType IS NULL OR c.CongregationType = @CongregationType)
              AND (@CanonicalRight IS NULL OR c.CanonicalRight = @CanonicalRight)
              AND (@IsActive IS NULL OR c.IsActive = @IsActive)
              AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN c.CongregationType END ASC,
                     CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN c.CongregationType END DESC,
                     CASE WHEN @SortBy = N'right' AND @SortDescending = 0 THEN c.CanonicalRight END ASC,
                     CASE WHEN @SortBy = N'right' AND @SortDescending = 1 THEN c.CanonicalRight END DESC,
                     CASE WHEN @SortBy = N'dioceses' AND @SortDescending = 0 THEN pc.DioceseCount END ASC,
                     CASE WHEN @SortBy = N'dioceses' AND @SortDescending = 1 THEN pc.DioceseCount END DESC,
                     c.Name ASC, c.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT c.Id
            FROM dbo.Congregation AS c
            WHERE c.IsDeleted = 0
              AND (@CongregationType IS NULL OR c.CongregationType = @CongregationType)
              AND (@CanonicalRight IS NULL OR c.CanonicalRight = @CanonicalRight)
              AND (@IsActive IS NULL OR c.IsActive = @IsActive)
              AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN c.Name END ASC, CASE WHEN @SortDescending = 1 THEN c.Name END DESC, c.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT c.Id, c.CongregationType, c.Name, c.Abbreviation, c.CanonicalRight, c.IsActive,
               (SELECT COUNT(1) FROM dbo.CongregationPresence AS p WHERE p.CongregationId = c.Id AND p.IsDeleted = 0) AS DioceseCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CongregationPresence AS p WHERE p.CongregationId = c.Id AND p.IsDeleted = 0)
                           OR EXISTS (SELECT 1 FROM dbo.CongregationProvince AS v WHERE v.CongregationId = c.Id AND v.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
        FROM @Page AS pg
        INNER JOIN dbo.Congregation AS c ON c.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Congregation AS c
        WHERE c.IsDeleted = 0
          AND (@CongregationType IS NULL OR c.CongregationType = @CongregationType)
          AND (@CanonicalRight IS NULL OR c.CanonicalRight = @CanonicalRight)
          AND (@IsActive IS NULL OR c.IsActive = @IsActive)
          AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options: matching active congregations (at most @PageSize), then the live dioceses
    BEGIN
        SELECT TOP (@PageSize) c.Id, c.CongregationType, c.Name, c.Abbreviation
        FROM dbo.Congregation AS c
        WHERE c.IsDeleted = 0 AND c.IsActive = 1
          AND (@CongregationType IS NULL OR c.CongregationType = @CongregationType)
          AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
        ORDER BY c.Name, c.Id
        OPTION (RECOMPILE);

        SELECT d.Id, d.Name
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0
        ORDER BY d.Name, d.Id;
    END
    ELSE IF @ActionId = 7   -- set logo
    BEGIN
        DECLARE @ReplacedLogo TABLE (LogoFileName nvarchar(255) NULL);
        UPDATE dbo.Congregation
        SET LogoFileName = @LogoFileName, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.LogoFileName INTO @ReplacedLogo (LogoFileName)
        WHERE Id = @Id AND IsDeleted = 0;

        SELECT CAST(@@ROWCOUNT AS int) AS Result, (SELECT TOP (1) LogoFileName FROM @ReplacedLogo) AS PreviousLogoFileName;
    END
    ELSE IF @ActionId = 8   -- clear logo
    BEGIN
        DECLARE @ClearedLogo TABLE (LogoFileName nvarchar(255) NULL);
        UPDATE dbo.Congregation
        SET LogoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.LogoFileName INTO @ClearedLogo (LogoFileName)
        WHERE Id = @Id AND IsDeleted = 0 AND LogoFileName IS NOT NULL;

        SELECT CAST(@@ROWCOUNT AS int) AS Result, (SELECT TOP (1) LogoFileName FROM @ClearedLogo) AS PreviousLogoFileName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_CongregationProvince_Manage
    @ActionId           int,
    @Id                 int           = NULL,
    @CongregationId     int           = NULL,
    @Name               nvarchar(150) = NULL,
    @AddressLine1       nvarchar(255) = NULL,
    @AddressLine2       nvarchar(255) = NULL,
    @City               nvarchar(100) = NULL,
    @StateId            int           = NULL,
    @ZipCode            nvarchar(10)  = NULL,
    @CountryId          int           = NULL,
    @ProvincialSuperior nvarchar(150) = NULL,
    @Email              nvarchar(255) = NULL,
    @Phone              nvarchar(20)  = NULL,
    @Website            nvarchar(255) = NULL,
    @IsActive           bit           = NULL,
    @CreatedBy          int           = NULL,
    @UpdatedBy          int           = NULL,
    @PageNumber         int           = 1,
    @PageSize           int           = 10,
    @Search             nvarchar(100) = NULL,
    @SortBy             nvarchar(50)  = NULL,
    @SortDescending     bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ActionId = 2
        BEGIN
            SELECT @CongregationId = CongregationId FROM dbo.CongregationProvince WHERE Id = @Id AND IsDeleted = 0;
            IF @@ROWCOUNT = 0
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END
        END
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Congregation WHERE Id = @CongregationId AND IsDeleted = 0)
        BEGIN
            SELECT -95 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.CongregationProvince WHERE CongregationId = @CongregationId AND Name = @Name AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @CountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO dbo.CongregationProvince (CongregationId, Name, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, ProvincialSuperior, Email, Phone, Website, IsActive, CreatedBy)
            VALUES (@CongregationId, @Name, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @ProvincialSuperior, @Email, @Phone, @Website, ISNULL(@IsActive, 1), @CreatedBy);

            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            UPDATE dbo.CongregationProvince
            SET Name = @Name, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
                ProvincialSuperior = @ProvincialSuperior, Email = @Email, Phone = @Phone, Website = @Website, IsActive = ISNULL(@IsActive, IsActive),
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;

            SELECT @@ROWCOUNT AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.CongregationProvince WHERE Id = @Id AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.CongregationPresence WHERE ProvinceId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE dbo.CongregationProvince
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT v.Id, v.CongregationId, c.Name AS CongregationName, v.Name, v.AddressLine1, v.AddressLine2, v.City, v.StateId, v.ZipCode, v.CountryId,
               v.ProvincialSuperior, v.Email, v.Phone, v.Website, v.IsActive
        FROM dbo.CongregationProvince AS v
        INNER JOIN dbo.Congregation AS c ON c.Id = v.CongregationId
        WHERE v.Id = @Id AND v.IsDeleted = 0 AND c.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: the provinces of one congregation, one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM dbo.CongregationProvince AS v
        WHERE v.CongregationId = @CongregationId AND v.IsDeleted = 0
          AND (@Search IS NULL OR v.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN v.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN v.City END DESC,
                 CASE WHEN @SortBy = N'provincialSuperior' AND @SortDescending = 0 THEN v.ProvincialSuperior END ASC,
                 CASE WHEN @SortBy = N'provincialSuperior' AND @SortDescending = 1 THEN v.ProvincialSuperior END DESC,
                 CASE WHEN @SortBy = N'isActive' AND @SortDescending = 0 THEN v.IsActive END ASC,
                 CASE WHEN @SortBy = N'isActive' AND @SortDescending = 1 THEN v.IsActive END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') NOT IN (N'city', N'provincialSuperior', N'isActive') AND @SortDescending = 0 THEN v.Name END ASC,
                 CASE WHEN ISNULL(@SortBy, N'name') NOT IN (N'city', N'provincialSuperior', N'isActive') AND @SortDescending = 1 THEN v.Name END DESC,
                 v.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT v.Id, v.CongregationId, v.Name, v.City, s.Name AS StateName, co.Name AS CountryName, v.ProvincialSuperior, v.Email, v.Phone, v.IsActive,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CongregationPresence AS p WHERE p.ProvinceId = v.Id AND p.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
        FROM @Page AS pg
        INNER JOIN dbo.CongregationProvince AS v ON v.Id = pg.Id
        LEFT JOIN dbo.State AS s ON s.Id = v.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = v.CountryId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.CongregationProvince AS v
        WHERE v.CongregationId = @CongregationId AND v.IsDeleted = 0
          AND (@Search IS NULL OR v.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options: the active provinces of one congregation
    BEGIN
        SELECT v.Id, v.Name
        FROM dbo.CongregationProvince AS v
        WHERE v.CongregationId = @CongregationId AND v.IsDeleted = 0 AND v.IsActive = 1
        ORDER BY v.Name, v.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
