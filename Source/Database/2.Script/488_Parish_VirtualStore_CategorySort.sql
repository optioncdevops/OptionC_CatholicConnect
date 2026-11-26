-- 488_Parish_VirtualStore_CategorySort.sql: fixes the order of the category list of the Virtual Store (found by the end-to-end test e2e-phase15-virtual-store.ps1).
-- Parish.usp_StoreCategory_Manage ActionId 5 (list), sorted by Display Order, listed the categories WITHOUT a display order first (SQL Server sorts NULL lowest); a blank Display
-- Order must come last, as it does in the options, the member chips and the overview. The sort key now puts the blank ones last in both directions, and the categories with the
-- same display order follow in name order. Nothing else changes: the parameters, the ActionIds and the result sets are those of script 485. Safe to run more than once.
-- Numbered 488 because 485 to 487 are also used by other scripts on origin/rea_diocese.
-- Parish.usp_StoreCategory_Manage: the categories of the store of the signed-in parish.
-- @ActionId, in ascending order with no gaps: 1 = insert (DefaultNumber.One), 2 = update (Two), 3 = delete (Three), 4 = get by id (Four), 5 = list (Five),
--                                             6 = options (Six)
CREATE OR ALTER PROCEDURE Parish.usp_StoreCategory_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @Description    nvarchar(500) = NULL,
    @DisplayOrder   smallint      = NULL,
    @IsInUse        bit           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The name without the spaces around it and with one space between words.
    SET @Name = REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Name)), N' ', NCHAR(1) + NCHAR(2)), NCHAR(2) + NCHAR(1), N''), NCHAR(1) + NCHAR(2), N' ');
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        IF EXISTS (SELECT 1 FROM Parish.StoreCategory WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        BEGIN TRY
            INSERT INTO Parish.StoreCategory (ParishId, Name, Description, DisplayOrder, IsInUse, CreatedBy)
            VALUES (@ParishId, @Name, @Description, @DisplayOrder, ISNULL(@IsInUse, 1), @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreCategory_Name%'
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.StoreCategory WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        IF EXISTS (SELECT 1 FROM Parish.StoreCategory WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        BEGIN TRY
            -- UpdatedBy and UpdatedAt change only when a value really changes.
            UPDATE Parish.StoreCategory
            SET Name = @Name, Description = @Description, DisplayOrder = @DisplayOrder, IsInUse = ISNULL(@IsInUse, IsInUse), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0
              AND EXISTS (SELECT @Name, @Description, @DisplayOrder, ISNULL(@IsInUse, IsInUse)
                          EXCEPT
                          SELECT Name, Description, DisplayOrder, IsInUse);
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreCategory_Name%'
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.StoreCategory WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        -- A category with any item, an archived one too, is kept: set In Use to No instead.
        IF EXISTS (SELECT 1 FROM Parish.StoreItem WHERE CategoryId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END;

        UPDATE Parish.StoreCategory SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT c.Id, c.Name, c.Description, c.DisplayOrder, c.IsInUse, ISNULL(n.PublishedItems, 0) AS PublishedItems, ISNULL(n.TotalItems, 0) AS TotalItems
        FROM Parish.StoreCategory AS c
        OUTER APPLY (SELECT COUNT(1) AS TotalItems, SUM(CASE WHEN i.PublishStatus = 2 THEN 1 ELSE 0 END) AS PublishedItems
                     FROM Parish.StoreItem AS i WHERE i.CategoryId = c.Id AND i.IsDeleted = 0) AS n
        WHERE c.Id = @Id AND c.ParishId = @ParishId AND c.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count (the categories of a parish are a few dozen rows)
    BEGIN
        SELECT c.Id, c.Name, c.Description, c.DisplayOrder, c.IsInUse, ISNULL(n.PublishedItems, 0) AS PublishedItems, ISNULL(n.TotalItems, 0) AS TotalItems
        FROM Parish.StoreCategory AS c
        OUTER APPLY (SELECT COUNT(1) AS TotalItems, SUM(CASE WHEN i.PublishStatus = 2 THEN 1 ELSE 0 END) AS PublishedItems
                     FROM Parish.StoreItem AS i WHERE i.CategoryId = c.Id AND i.IsDeleted = 0) AS n
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'order' AND c.DisplayOrder IS NULL THEN 1 ELSE 0 END,
                 CASE WHEN @SortBy = N'order' AND @SortDescending = 1 THEN c.DisplayOrder END DESC,
                 CASE WHEN @SortBy = N'order' AND @SortDescending = 0 THEN c.DisplayOrder END ASC,
                 CASE WHEN @SortBy = N'order' THEN c.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN c.Name END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 0 THEN c.Name END ASC,
                 c.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreCategory AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options: the categories in use (a short list, unpaged)
    BEGIN
        SELECT c.Id, c.Name
        FROM Parish.StoreCategory AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND c.IsInUse = 1
        ORDER BY CASE WHEN c.DisplayOrder IS NULL THEN 1 ELSE 0 END, c.DisplayOrder, c.Name, c.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
