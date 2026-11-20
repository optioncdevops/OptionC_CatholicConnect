-- Religious Congregations, phase RC0: dbo.usp_Congregation_Manage version 2 (version 1 is script 143, which describes every action, its parameters and its result codes; they are
-- unchanged). Only the "dioceses" sort of action 5 changes: the plan check at 100,000 masters (db-plan-142-congregation.sql, P4) read 106,000 pages with one presence count per
-- master (1.3 s); the live presences are now counted once per congregation and joined. The type and right sorts no longer carry the count.
-- Depends on: 142_dbo_Congregation.sql, 143_dbo_Congregation_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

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
        ELSE IF @SortBy = N'dioceses'
            -- The live presences are counted once per congregation (one pass over IX_CongregationPresence_CongregationId) and joined, instead of one count per master.
            INSERT INTO @Page (Id)
            SELECT c.Id
            FROM dbo.Congregation AS c
            LEFT JOIN (SELECT p.CongregationId, COUNT(1) AS DioceseCount FROM dbo.CongregationPresence AS p WHERE p.IsDeleted = 0 GROUP BY p.CongregationId) AS pc ON pc.CongregationId = c.Id
            WHERE c.IsDeleted = 0
              AND (@CongregationType IS NULL OR c.CongregationType = @CongregationType)
              AND (@CanonicalRight IS NULL OR c.CanonicalRight = @CanonicalRight)
              AND (@IsActive IS NULL OR c.IsActive = @IsActive)
              AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN ISNULL(pc.DioceseCount, 0) END ASC, CASE WHEN @SortDescending = 1 THEN ISNULL(pc.DioceseCount, 0) END DESC, c.Name ASC, c.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy IN (N'type', N'right')
            INSERT INTO @Page (Id)
            SELECT c.Id
            FROM dbo.Congregation AS c
            WHERE c.IsDeleted = 0
              AND (@CongregationType IS NULL OR c.CongregationType = @CongregationType)
              AND (@CanonicalRight IS NULL OR c.CanonicalRight = @CanonicalRight)
              AND (@IsActive IS NULL OR c.IsActive = @IsActive)
              AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN c.CongregationType END ASC,
                     CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN c.CongregationType END DESC,
                     CASE WHEN @SortBy = N'right' AND @SortDescending = 0 THEN c.CanonicalRight END ASC,
                     CASE WHEN @SortBy = N'right' AND @SortDescending = 1 THEN c.CanonicalRight END DESC,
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
