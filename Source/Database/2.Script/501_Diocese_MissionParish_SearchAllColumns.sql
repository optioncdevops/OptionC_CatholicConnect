-- Diocese.usp_MissionParish_Manage version 3: the Cluster (mission parish) grid is searched on every column it shows, not only the start of the name or the id.
-- ActionId 5 (list): @Search now matches, anywhere in the text and in any case, the id (code), name, parish name, patron, establishment date as the grid shows it (MM/DD/YYYY) and mobile number.
-- The wildcards of the typed text are escaped (same approach as 168_Diocese_Parish_SearchAllColumns.sql). The page and the count use the same predicate (the count now joins the parish, an
-- inner join on the main parish key, as the page does). Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in script 068.
-- Cost: a contains-match cannot use an index seek; the list is always limited to one diocese's mission parishes (and optionally one parish), so the scan is bounded.
-- Depends on: 068_Diocese_Parish_FamilyGuard.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_MissionParish_Manage
    @ActionId       int,
    @DioceseId      int,
    @Id             int           = NULL,
    @MainParishId   int           = NULL,
    @Code           nvarchar(20)  = NULL,
    @Name           nvarchar(250) = NULL,
    @Patron         nvarchar(250) = NULL,
    @StartedOn      date          = NULL,
    @EstablishedOn  date          = NULL,
    @AddressLine1   nvarchar(255) = NULL,
    @AddressLine2   nvarchar(255) = NULL,
    @City           nvarchar(100) = NULL,
    @StateId        int           = NULL,
    @ZipCode        nvarchar(10)  = NULL,
    @CountryId      int           = NULL,
    @Mobile         nvarchar(20)  = NULL,
    @Landline       nvarchar(20)  = NULL,
    @Email          nvarchar(255) = NULL,
    @Website        nvarchar(255) = NULL,
    @History        nvarchar(max) = NULL,
    @Notes          nvarchar(max) = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MissionParishCodeKind tinyint = 3;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @Id AND DioceseId = @DioceseId AND MainParishId IS NOT NULL AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @MainParishId AND DioceseId = @DioceseId AND MainParishId IS NULL AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Parish WHERE Email = @Email AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        DECLARE @IsAutoCode bit = 0, @Prefix nvarchar(15), @NextNumber int;
        SELECT @IsAutoCode = IsAutoCode, @Prefix = MissionParishPrefix FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;

        IF @IsAutoCode = 0 AND (@Code IS NULL OR LTRIM(RTRIM(@Code)) = N'')
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Diocese.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE DioceseId = @DioceseId AND CodeKind = @MissionParishCodeKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Diocese.CodeCounter (DioceseId, CodeKind, LastNumber) VALUES (@DioceseId, @MissionParishCodeKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -99 AS Result;
                RETURN;
            END

            INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                    Mobile, Landline, Email, Website, History, Notes, CreatedBy)
            VALUES (@DioceseId, @MainParishId, @Code, @Name, @Patron, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId,
                    @Mobile, @Landline, @Email, @Website, @History, @Notes, @CreatedBy);

            DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);
            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        UPDATE dbo.Parish
        SET MainParishId = @MainParishId, Name = @Name, Patron = @Patron, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1,
            AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Mobile = @Mobile, Landline = @Landline,
            Email = @Email, Website = @Website, History = @History, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND MainParishId IS NOT NULL AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @Id AND DioceseId = @DioceseId AND MainParishId IS NOT NULL AND IsDeleted = 0)
           AND EXISTS (SELECT 1 FROM Parish.Family WHERE MissionParishId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        UPDATE dbo.Parish
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND MainParishId IS NOT NULL AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT m.Id, m.Code, m.Name, m.MainParishId, mp.Name AS MainParishName, m.Patron, m.StartedOn, m.EstablishedOn, m.AddressLine1, m.AddressLine2,
               m.City, m.StateId, m.ZipCode, m.CountryId, m.Mobile, m.Landline, m.Email, m.Website, m.History, m.Notes
        FROM dbo.Parish AS m
        INNER JOIN dbo.Parish AS mp ON mp.Id = m.MainParishId
        WHERE m.Id = @Id AND m.DioceseId = @DioceseId AND m.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM dbo.Parish AS m
        INNER JOIN dbo.Parish AS mp ON mp.Id = m.MainParishId
        WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0
          AND (@MainParishId IS NULL OR m.MainParishId = @MainParishId)
          AND (@Pattern IS NULL OR m.Code LIKE @Pattern OR m.Name LIKE @Pattern OR mp.Name LIKE @Pattern OR m.Patron LIKE @Pattern OR CONVERT(varchar(10), m.EstablishedOn, 101) LIKE @Pattern OR m.Mobile LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN m.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN m.Code END DESC,
                 CASE WHEN @SortBy = N'mainParishName' AND @SortDescending = 0 THEN mp.Name END ASC,
                 CASE WHEN @SortBy = N'mainParishName' AND @SortDescending = 1 THEN mp.Name END DESC,
                 CASE WHEN @SortBy = N'patron' AND @SortDescending = 0 THEN m.Patron END ASC,
                 CASE WHEN @SortBy = N'patron' AND @SortDescending = 1 THEN m.Patron END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN m.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN m.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.Name END DESC,
                 m.Name ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Code, m.Name, m.MainParishId, mp.Name AS MainParishName, m.Patron, m.EstablishedOn, m.Mobile
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS m ON m.Id = pg.Id
        INNER JOIN dbo.Parish AS mp ON mp.Id = m.MainParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS m
        INNER JOIN dbo.Parish AS mp ON mp.Id = m.MainParishId
        WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0
          AND (@MainParishId IS NULL OR m.MainParishId = @MainParishId)
          AND (@Pattern IS NULL OR m.Code LIKE @Pattern OR m.Name LIKE @Pattern OR mp.Name LIKE @Pattern OR m.Patron LIKE @Pattern OR CONVERT(varchar(10), m.EstablishedOn, 101) LIKE @Pattern OR m.Mobile LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- form lists
    BEGIN
        SELECT p.Id, p.Name + N' (' + p.City + N')' AS Name
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;

        SELECT c.Id, c.Name FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;

        SELECT s.Id, s.CountryId, s.Name FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT ISNULL(s.IsAutoCode, CAST(0 AS bit)) AS IsAutoCode, s.MissionParishPrefix AS Prefix
        FROM (SELECT @DioceseId AS DioceseId) AS d
        LEFT JOIN Diocese.DioceseSetting AS s ON s.DioceseId = d.DioceseId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
