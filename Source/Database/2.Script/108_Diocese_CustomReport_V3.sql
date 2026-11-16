-- Version 3 of Diocese.usp_CustomReport_Manage (103 and 107 stay as applied). Script 107 gave the default order (by code) plain statements but kept "r.Id" as a second sort key; the plan
-- (SET STATISTICS PROFILE) still showed UX_CustomReport_DioceseId_TypeId_Name, a recomputation of the persisted Code for each of 100,000 rows and a top-10 sort, because the second key
-- stops the optimizer from reading UX_CustomReport_DioceseId_Code in order. Code is unique among the live rows of a diocese, so the tie-breaker is dropped for this order only. Nothing
-- else changes. Depends on 103 and 107. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Plan check: see TEST.md of phase 9.

CREATE OR ALTER PROCEDURE Diocese.usp_CustomReport_Manage
    @ActionId       int,
    @DioceseId      int,
    @Id             int            = NULL,
    @TypeId         tinyint        = NULL,
    @Name           nvarchar(100)  = NULL,
    @Description    nvarchar(500)  = NULL,
    @Columns        nvarchar(max)  = NULL,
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

    IF @ActionId NOT BETWEEN 1 AND 6
        THROW 50001, 'Unknown ActionId.', 1;

    IF @Columns IS NOT NULL AND (ISJSON(@Columns) = 0 OR LEFT(LTRIM(@Columns), 1) <> N'[')
        THROW 50003, 'Columns is not a JSON array.', 1;

    DECLARE @MaxColumns int = 40, @MinType tinyint = 4, @MaxType tinyint = 7;

    IF @ActionId = 6        -- the column catalogue of a type
    BEGIN
        SELECT c.Id, c.Category, c.Label, c.ValueKind
        FROM Diocese.CustomReportColumnCatalog AS c
        WHERE c.TypeId = @TypeId AND c.IsActive = 1
        ORDER BY c.CategoryOrder, c.SortOrder, c.Id;
        RETURN;
    END

    IF @ActionId = 5        -- list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        -- The default order (by code) has its own plain statements. Code is unique among the live rows of a diocese, so it is its own tie-breaker: with ", r.Id" added the optimizer chose
        -- UX_CustomReport_DioceseId_TypeId_Name, recomputed the persisted Code of every row and sorted (1,034 reads, 262 ms at 100,000 reports); with the column alone it reads
        -- UX_CustomReport_DioceseId_Code in order and stops after the page.
        IF (@SortBy IS NULL OR @SortBy NOT IN (N'name', N'type', N'description')) AND @SortDescending = 0
            INSERT INTO @Page (Id)
            SELECT r.Id
            FROM Diocese.CustomReport AS r
            WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND (@Search IS NULL OR r.Name LIKE @Search + N'%' OR r.Code LIKE @Search + N'%')
            ORDER BY r.Code ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy IS NULL OR @SortBy NOT IN (N'name', N'type', N'description')
            INSERT INTO @Page (Id)
            SELECT r.Id
            FROM Diocese.CustomReport AS r
            WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND (@Search IS NULL OR r.Name LIKE @Search + N'%' OR r.Code LIKE @Search + N'%')
            ORDER BY r.Code DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
        INSERT INTO @Page (Id)
            SELECT r.Id
            FROM Diocese.CustomReport AS r
            WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND (@Search IS NULL OR r.Name LIKE @Search + N'%' OR r.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN r.Name END ASC,
                     CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN r.TypeId END ASC,
                     CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN r.TypeId END DESC,
                     CASE WHEN @SortBy = N'description' AND @SortDescending = 0 THEN r.Description END ASC,
                     CASE WHEN @SortBy = N'description' AND @SortDescending = 1 THEN r.Description END DESC,
                     CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'name', N'type', N'description')) AND @SortDescending = 1 THEN r.Code END DESC,
                     CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'name', N'type', N'description') THEN r.Code END ASC,
                     r.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT r.Id, r.Code, r.TypeId, CASE r.TypeId WHEN 4 THEN N'Pastor' WHEN 5 THEN N'Staff' WHEN 6 THEN N'Religious Men' ELSE N'Religious Women' END AS TypeName, r.Name, r.Description
        FROM @Page AS pg
        INNER JOIN Diocese.CustomReport AS r ON r.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.CustomReport AS r
        WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND (@Search IS NULL OR r.Name LIKE @Search + N'%' OR r.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4        -- get by id: the row, then its column ids in display order
    BEGIN
        SELECT r.Id, r.Code, r.TypeId, CASE r.TypeId WHEN 4 THEN N'Pastor' WHEN 5 THEN N'Staff' WHEN 6 THEN N'Religious Men' ELSE N'Religious Women' END AS TypeName, r.Name, r.Description
        FROM Diocese.CustomReport AS r
        WHERE r.Id = @Id AND r.DioceseId = @DioceseId AND r.IsDeleted = 0;

        SELECT cc.ColumnId
        FROM Diocese.CustomReportColumn AS cc
        INNER JOIN Diocese.CustomReport AS r ON r.Id = cc.ReportId AND r.DioceseId = @DioceseId AND r.IsDeleted = 0
        WHERE cc.ReportId = @Id
        ORDER BY cc.SortOrder, cc.ColumnId;
        RETURN;
    END

    IF @ActionId = 3        -- delete (soft)
    BEGIN
        UPDATE Diocese.CustomReport SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    -- Insert (1) and update (2).
    IF @ActionId = 2
    BEGIN
        SELECT @TypeId = r.TypeId FROM Diocese.CustomReport AS r WHERE r.Id = @Id AND r.DioceseId = @DioceseId AND r.IsDeleted = 0;

        IF @TypeId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END
    END
    ELSE IF @TypeId IS NULL OR @TypeId NOT BETWEEN @MinType AND @MaxType
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    SET @Name = LTRIM(RTRIM(@Name));

    -- The columns: 1 to @MaxColumns distinct ids, each an active catalogue column of the type; the display order is the order of the array.
    DECLARE @Chosen TABLE (ColumnId int NOT NULL PRIMARY KEY, SortOrder smallint NOT NULL);
    DECLARE @Given int = (SELECT COUNT(1) FROM OPENJSON(ISNULL(@Columns, N'[]')));

    INSERT INTO @Chosen (ColumnId, SortOrder)
    SELECT c.Id, MIN(CAST(j.[key] AS smallint))
    FROM OPENJSON(ISNULL(@Columns, N'[]')) AS j
    INNER JOIN Diocese.CustomReportColumnCatalog AS c ON c.Id = TRY_CAST(j.value AS int) AND c.TypeId = @TypeId AND c.IsActive = 1
    GROUP BY c.Id;

    IF @Given NOT BETWEEN 1 AND @MaxColumns OR (SELECT COUNT(1) FROM @Chosen) <> @Given
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM Diocese.CustomReport WHERE DioceseId = @DioceseId AND TypeId = @TypeId AND Name = @Name AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
    BEGIN
        SELECT -99 AS Result;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO Diocese.CustomReport (DioceseId, TypeId, Name, Description, CreatedBy) VALUES (@DioceseId, @TypeId, @Name, @Description, @CreatedBy);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE Diocese.CustomReport SET Name = @Name, Description = @Description, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
            DELETE FROM Diocese.CustomReportColumn WHERE ReportId = @Id;
        END

        INSERT INTO Diocese.CustomReportColumn (ReportId, ColumnId, SortOrder) SELECT @Id, x.ColumnId, x.SortOrder FROM @Chosen AS x;

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- A unique index refused a row that appeared after the check (a parallel writer): report it, nothing is saved.
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO

