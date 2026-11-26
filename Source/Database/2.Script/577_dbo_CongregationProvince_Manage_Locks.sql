-- dbo.usp_CongregationProvince_Manage version 4: the check-then-act of the delete (in use, result -4) is one transaction with UPDLOCK, HOLDLOCK, like the Diocese, Parish and User procedures, so a presence or a portal account added at the same moment cannot slip between the check and the delete. Script 541 is version 3 (applied, not edited); every other action, parameter, result set and code is its text.
-- Depends on: 541_dbo_CongregationProvince_SearchAllColumns.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Text of version 3 follows:
-- dbo.usp_CongregationProvince_Manage version 3: the Provinces tab of a congregation (Acutis) is searched on every column it shows, not only the start of the name.
-- ActionId 5 (list): @Search matches the province name, the location (city, state, country, as the grid joins them with a comma), the provincial superior, the contact (e-mail, phone) and the status text (Active / Inactive).
-- The page query and the count now join dbo.State and dbo.Country (left joins on their keys, one row each) so they can be searched.
-- @Search matches anywhere in the text and in any case (the typed text is trimmed and its wildcards % _ [ are escaped, so they are ordinary characters). The page and the count use the
-- same predicate, so the total always matches the rows. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in the script it replaces.
-- Cost: a contains-match cannot use an index seek. The list is always limited to one congregation (a handful of provinces), so the scan is tiny.
-- Depends on: 481_dbo_CongregationProvince_Manage_V2.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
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

    DECLARE @Pattern nvarchar(202) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
        -- Version 4: the check and the delete are one transaction; the locks keep a presence or a portal account added at the same moment out of the gap.
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM dbo.CongregationProvince WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            -- Version 2: an active portal account of the province also keeps it.
            IF EXISTS (SELECT 1 FROM dbo.CongregationPresence WITH (UPDLOCK, HOLDLOCK) WHERE ProvinceId = @Id AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM dbo.CongregationUser AS cu WITH (UPDLOCK, HOLDLOCK) INNER JOIN dbo.UserDetails AS u ON u.Id = cu.UserId AND u.IsDeleted = 0 WHERE cu.ProvinceId = @Id AND cu.IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -4 AS Result;
                RETURN;
            END

            UPDATE dbo.CongregationProvince
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;

            DECLARE @DeletedRows int = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT @DeletedRows AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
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
        LEFT JOIN dbo.State AS s ON s.Id = v.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = v.CountryId
        WHERE v.CongregationId = @CongregationId AND v.IsDeleted = 0
          AND (@Pattern IS NULL OR v.Name LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(v.City, N''), NULLIF(s.Name, N''), NULLIF(co.Name, N'')) LIKE @Pattern OR v.ProvincialSuperior LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(v.Email, N''), NULLIF(v.Phone, N'')) LIKE @Pattern OR CASE WHEN v.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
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
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CongregationPresence AS p WHERE p.ProvinceId = v.Id AND p.IsDeleted = 0)
                           OR EXISTS (SELECT 1 FROM dbo.CongregationUser AS cu INNER JOIN dbo.UserDetails AS u ON u.Id = cu.UserId AND u.IsDeleted = 0
                                      WHERE cu.ProvinceId = v.Id AND cu.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS InUse
        FROM @Page AS pg
        INNER JOIN dbo.CongregationProvince AS v ON v.Id = pg.Id
        LEFT JOIN dbo.State AS s ON s.Id = v.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = v.CountryId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.CongregationProvince AS v
        LEFT JOIN dbo.State AS s ON s.Id = v.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = v.CountryId
        WHERE v.CongregationId = @CongregationId AND v.IsDeleted = 0
          AND (@Pattern IS NULL OR v.Name LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(v.City, N''), NULLIF(s.Name, N''), NULLIF(co.Name, N'')) LIKE @Pattern OR v.ProvincialSuperior LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(v.Email, N''), NULLIF(v.Phone, N'')) LIKE @Pattern OR CASE WHEN v.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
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
