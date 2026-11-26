-- Diocese.usp_Institute_Manage version 2: the Institutes grid is searched on every column it shows, not only the start of the name or the id.
-- ActionId 5 (list): @Search now matches, anywhere in the text and in any case, the id (code), name, Manage By as the grid shows it (Religious Men / Religious Women) and the status text
-- (Active / Inactive). The wildcards of the typed text are escaped (same approach as 168_Diocese_Parish_SearchAllColumns.sql). The page and the count use the same predicate. Nothing else
-- changes: the same parameters, result sets, sorting, paging and every other ActionId as in script 080.
-- Cost: a contains-match cannot use an index seek; the list is always limited to one diocese's institutes (a few tens of rows), so the scan is bounded.
-- Depends on: 080_Diocese_Institute.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Institute_Manage
    @ActionId       int,
    @DioceseId      int,
    @Id             int           = NULL,
    @Code           nvarchar(15)  = NULL,
    @Name           nvarchar(250) = NULL,
    @ManageBy       tinyint       = NULL,
    @IsActive       bit           = NULL,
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

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Diocese.Institute WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Diocese.Institute WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Diocese.Institute WHERE DioceseId = @DioceseId AND Name = @Name AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy, IsActive, CreatedBy)
            VALUES (@DioceseId, @Code, @Name, @ManageBy, ISNULL(@IsActive, 1), @CreatedBy);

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
            UPDATE Diocese.Institute
            SET Code = @Code, Name = @Name, ManageBy = @ManageBy, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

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
        UPDATE Diocese.Institute
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT i.Id, i.Code, i.Name, i.ManageBy, i.IsActive
        FROM Diocese.Institute AS i
        WHERE i.Id = @Id AND i.DioceseId = @DioceseId AND i.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT i.Id
            FROM Diocese.Institute AS i
            WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0
              AND (@Pattern IS NULL OR i.Code LIKE @Pattern OR i.Name LIKE @Pattern OR CASE i.ManageBy WHEN 1 THEN N'Religious Men' WHEN 2 THEN N'Religious Women' END LIKE @Pattern OR CASE WHEN i.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN i.Code END ASC, CASE WHEN @SortDescending = 1 THEN i.Code END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy IN (N'manageBy', N'isActive')
            INSERT INTO @Page (Id)
            SELECT i.Id
            FROM Diocese.Institute AS i
            WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0
              AND (@Pattern IS NULL OR i.Code LIKE @Pattern OR i.Name LIKE @Pattern OR CASE i.ManageBy WHEN 1 THEN N'Religious Men' WHEN 2 THEN N'Religious Women' END LIKE @Pattern OR CASE WHEN i.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'manageBy' AND @SortDescending = 0 THEN i.ManageBy END ASC,
                     CASE WHEN @SortBy = N'manageBy' AND @SortDescending = 1 THEN i.ManageBy END DESC,
                     CASE WHEN @SortBy = N'isActive' AND @SortDescending = 0 THEN i.IsActive END ASC,
                     CASE WHEN @SortBy = N'isActive' AND @SortDescending = 1 THEN i.IsActive END DESC,
                     i.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT i.Id
            FROM Diocese.Institute AS i
            WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0
              AND (@Pattern IS NULL OR i.Code LIKE @Pattern OR i.Name LIKE @Pattern OR CASE i.ManageBy WHEN 1 THEN N'Religious Men' WHEN 2 THEN N'Religious Women' END LIKE @Pattern OR CASE WHEN i.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN i.Name END ASC, CASE WHEN @SortDescending = 1 THEN i.Name END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT i.Id, i.Code, i.Name, i.ManageBy, i.IsActive
        FROM @Page AS p
        INNER JOIN Diocese.Institute AS i ON i.Id = p.Id
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Institute AS i
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0
          AND (@Pattern IS NULL OR i.Code LIKE @Pattern OR i.Name LIKE @Pattern OR CASE i.ManageBy WHEN 1 THEN N'Religious Men' WHEN 2 THEN N'Religious Women' END LIKE @Pattern OR CASE WHEN i.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
