-- =============================================================================================================
-- Script      : 910_Parish_DocumentCategory_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC1: the categories of the parish document library (menu Document Library, feature 320). Only the Parish Admin and
--               the Pastor reach the changes (the API checks the role, decision D1); the parish and the user are the token's.
-- Objects     :
--   Parish.usp_DocumentCategory_Manage   @ActionId in ascending order with no gaps (DefaultNumber One to Five; any other value: THROW 50001):
--     1 insert       one row Result: the new Id, or 0 the parish is gone, -99 the name exists in the parish (live rows).
--     2 update       one row Result: 1, or 0 no live category of the parish, -99 the name exists.
--     3 delete       soft delete; one row Result: 1, or 0 no live category of the parish, -4 the category holds a live document (deactivate it instead).
--     4 get by id    one row (Id, Name, Description, SortOrder, IsActive, DocumentCount: live documents) or no row.
--     5 list         adds the six default categories to a parish that never had one (Parish.usp_DocumentCategory_SeedDefaults), then one page of the live
--                    categories (@IsActive filters; @Search: the name contains it), then the total count. Sort whitelist (@SortBy; any other value =
--                    sortOrder): sortOrder, name, documents, status (active first); @SortDescending reverses; tie-breaker Name, then Id.
-- Refusals   : a refusal is checked before anything is written and ends its transaction with COMMIT (not ROLLBACK), so the procedure can run inside a
--               caller's transaction (the database test) without ending it; an error still rolls everything back (XACT_ABORT ON).
-- Indexes     : UX_DocumentCategory_Name (the parish's categories and the name check), IX_Document_CategoryId (the counts and the in-use check).
-- Plan check  : a parish holds tens of categories; the list reads one parish's rows through UX_DocumentCategory_Name (seek on ParishId). Not run at
--               100,000 rows (bounded by one parish). See Source/Tests/Database/Parish/phase-dc1-documents/db-test-909-documents.sql.
-- Depends on  : 909_Parish_DocumentCenter_Tables.sql.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_DocumentCategory_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @Description    nvarchar(250) = NULL,
    @SortOrder      int           = 0,
    @IsActive       bit           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Name = NULLIF(LTRIM(RTRIM(@Name)), N'');
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        IF EXISTS (SELECT 1 FROM Parish.DocumentCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.DocumentCategory (ParishId, Name, Description, SortOrder, IsActive, CreatedBy)
        VALUES (@ParishId, @Name, @Description, @SortOrder, ISNULL(@IsActive, 1), @UserId);

        DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);
        COMMIT TRANSACTION;
        SELECT @NewId AS Result;
        RETURN;
    END

    IF @ActionId = 2        -- update
    BEGIN
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM Parish.DocumentCategory WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.DocumentCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -99 AS Result;
            RETURN;
        END

        UPDATE Parish.DocumentCategory
        SET Name = @Name, Description = @Description, SortOrder = @SortOrder, IsActive = ISNULL(@IsActive, 1), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3        -- soft delete
    BEGIN
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM Parish.DocumentCategory WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Document WITH (UPDLOCK, HOLDLOCK) WHERE CategoryId = @Id AND IsDeleted = 0)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Parish.DocumentCategory
        SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4        -- get by id
    BEGIN
        SELECT c.Id, c.Name, c.Description, c.SortOrder, c.IsActive,
               (SELECT COUNT(1) FROM Parish.Document AS d WHERE d.CategoryId = c.Id AND d.IsDeleted = 0) AS DocumentCount
        FROM Parish.DocumentCategory AS c
        WHERE c.Id = @Id AND c.ParishId = @ParishId AND c.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5        -- list
    BEGIN
        EXEC Parish.usp_DocumentCategory_SeedDefaults @ParishId = @ParishId, @UserId = @UserId;

        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL, SortOrder int NOT NULL, IsActive bit NOT NULL, DocumentCount int NOT NULL);

        INSERT INTO @Rows (Id, Name, SortOrder, IsActive, DocumentCount)
        SELECT c.Id, c.Name, c.SortOrder, c.IsActive,
               (SELECT COUNT(1) FROM Parish.Document AS d WHERE d.CategoryId = c.Id AND d.IsDeleted = 0)
        FROM Parish.DocumentCategory AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0
          AND (@IsActive IS NULL OR c.IsActive = @IsActive)
          AND (@Search IS NULL OR c.Name LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM @Rows AS r
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'documents' AND @SortDescending = 0 THEN r.DocumentCount END ASC,
                 CASE WHEN @SortBy = N'documents' AND @SortDescending = 1 THEN r.DocumentCount END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.IsActive END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.IsActive END ASC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'name', N'documents', N'status')) AND @SortDescending = 1 THEN r.SortOrder END DESC,
                 r.SortOrder ASC, r.Name ASC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT c.Id, c.Name, c.Description, c.SortOrder, c.IsActive, r.DocumentCount
        FROM @Page AS pg
             INNER JOIN @Rows AS r ON r.Id = pg.Id
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_DocumentCategory_Manage: unknown ActionId.', 1;
END
GO
