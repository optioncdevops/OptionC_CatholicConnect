-- =============================================================================================================
-- Script      : 911_Parish_Document_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC1: the documents of the parish document library (menu Document Library, feature 320) and their files per language.
--               Only the Parish Admin and the Pastor reach the changes (the API checks the role, decision D1); the parish and the user are the token's.
--               The API checks the file (size, extension, content signature) and stores it under a server-chosen name before it calls actions 1 and 2;
--               it deletes that new file again when the procedure refuses.
-- Objects     :
--   Parish.usp_Document_Manage   @ActionId in ascending order with no gaps (DefaultNumber One to Nine; any other value: THROW 50001). Results (one row
--   Result) use DocumentSaveStatus: 1 done (or the new Id for an insert), 0 not found, -2 the category is not an active live category of the parish,
--   -3 the language is not active, -4 (category script), -5 the featured limit (4 published featured documents per parish) is reached, -6 the files do not
--   fit the access mode, -7 the last file of a file document, -99 the title exists in the parish (live rows).
--     1 insert       a document with its first file (@StoredFileName and its columns) or, for a Link document, with no file. Checks in this order: the
--                    parish (0), the category active (-2), the language (-3), the files fit the mode (-6: a Link has no file, View Only and View And Download
--                    have one, View Only takes .pdf, .jpg or .png), the title (-99), the featured limit when inserted published and featured (-5).
--     2 update       the document's columns (not the status: action 8); a given file adds the file of its language or replaces the current one (the old row
--                    keeps IsCurrent 0); switching to Link retires every current file. A changed category must be active (-2); an unchanged one may be
--                    inactive. Checks: 0, -2, -3, -6 (a Link with a new file; a file mode left without a file; View Only with a file that is not .pdf,
--                    .jpg or .png), -99, -5 (featured while published).
--     3 delete       soft delete (the files and the activity stay); Result 1 or 0.
--     4 get by id    no result set when there is no live document of the parish; else two: the document (every form column, CategoryName,
--                    ViewCount, DownloadCount, UpdatedAt = last change, CreatedByName) and its current files (Id, LanguageId, LanguageName,
--                    OriginalFileName, FileExtension, SizeBytes, CreatedAt) by language.
--     5 list         one page of the live documents of the parish, drafts included; filters @CategoryId, @Status, @AccessMode, @IsFeatured; @Search: the
--                    title or the keywords contain it. Sort whitelist (@SortBy): title, category, accessMode, status, publishFrom, updatedAt (honours
--                    @SortDescending); any other value or none = the last change, newest first; tie-breaker Id descending. Columns: Id, Title, CategoryId,
--                    CategoryName, AccessMode, Status, IsFeatured, PublishFrom, ExpireOn, ViewCount, DownloadCount, UpdatedAt, Languages (the names of the
--                    current files, comma separated), FileCount. Then the total count.
--     6 options      adds the default categories to a parish that never had one, then four result sets (Id, Name): the active categories (display
--                    order), the active languages, the access modes (1 View Only, 2 View And Download, 3 Link), the statuses (1 Draft, 2 Published).
--     7 remove file  retires one current file (IsCurrent 0); Result 1, 0, or -7 the last file of a View Only or View And Download document.
--     8 set status   @Status 1 Draft or 2 Published; Result 1, 0, or -5 publishing a featured document over the limit.
--     9 stored file  one row (StoredFileName, OriginalFileName, ContentType) of a file row of a live document of the parish, or no row.
-- Refusals   : a refusal is checked before anything is written and ends its transaction with COMMIT (not ROLLBACK), so the procedure can run inside a
--               caller's transaction (the database test) without ending it; an error still rolls everything back (XACT_ABORT ON).
-- Indexes     : UX_Document_Title (the title check), IX_Document_List (the list and the featured count), IX_Document_CategoryId, UX_DocumentFile_Current
--               (the files of a document), IX_DocumentActivity_Document (the counts of the page rows only).
-- Plan check  : not run at 100,000 rows; a parish holds hundreds of documents and the list reads one parish's rows through IX_Document_List (seek on
--               ParishId), the counts are read for the page rows only. See Source/Tests/Database/Parish/phase-dc1-documents/db-test-909-documents.sql.
-- Depends on  : 909_Parish_DocumentCenter_Tables.sql.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Document_Manage
    @ActionId         int,
    @ParishId         int,
    @UserId           int           = NULL,
    @Id               int           = NULL,
    @CategoryId       int           = NULL,
    @Title            nvarchar(150) = NULL,
    @Description      nvarchar(500) = NULL,
    @AccessMode       tinyint       = NULL,
    @LinkUrl          nvarchar(500) = NULL,
    @Keywords         nvarchar(300) = NULL,
    @TagText          nvarchar(50)  = NULL,
    @TagDate          date          = NULL,
    @IsFeatured       bit           = NULL,
    @PublishFrom      date          = NULL,
    @ExpireOn         date          = NULL,
    @ShowDescription  bit           = 1,
    @ShowFileType     bit           = 1,
    @ShowFileSize     bit           = 1,
    @ShowUpdatedDate  bit           = 1,
    @ShowLanguage     bit           = 1,
    @ShowUploadedBy   bit           = 0,
    @ShowTag          bit           = 1,
    @Status           tinyint       = NULL,
    @LanguageId       int           = NULL,
    @OriginalFileName nvarchar(260) = NULL,
    @StoredFileName   nvarchar(100) = NULL,
    @FileExtension    varchar(10)   = NULL,
    @ContentType      varchar(100)  = NULL,
    @SizeBytes        int           = NULL,
    @FileId           int           = NULL,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MaxFeatured int = 4, @LinkMode tinyint = 3, @ViewOnlyMode tinyint = 1, @Published tinyint = 2, @Preview tinyint = 1, @Download tinyint = 2;

    SET @Title = NULLIF(LTRIM(RTRIM(@Title)), N'');
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @LinkUrl = CASE WHEN @AccessMode = 3 THEN NULLIF(LTRIM(RTRIM(@LinkUrl)), N'') END;
    SET @Keywords = NULLIF(LTRIM(RTRIM(@Keywords)), N'');
    SET @TagText = NULLIF(LTRIM(RTRIM(@TagText)), N'');
    SET @TagDate = CASE WHEN @TagText IS NULL THEN NULL ELSE @TagDate END;
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM Parish.DocumentCategory WITH (UPDLOCK, HOLDLOCK)
                       WHERE Id = @CategoryId AND ParishId = @ParishId AND IsDeleted = 0 AND IsActive = 1)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -2 AS Result;
            RETURN;
        END

        IF @StoredFileName IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Language WHERE Id = @LanguageId AND IsActive = 1)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -3 AS Result;
            RETURN;
        END

        IF (@AccessMode = @LinkMode AND (@StoredFileName IS NOT NULL OR @LinkUrl IS NULL))
           OR (@AccessMode <> @LinkMode AND @StoredFileName IS NULL)
           OR (@AccessMode = @ViewOnlyMode AND @FileExtension NOT IN ('.pdf', '.jpg', '.png'))
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Document WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -99 AS Result;
            RETURN;
        END

        IF @IsFeatured = 1 AND @Status = @Published
           AND (SELECT COUNT(1) FROM Parish.Document WITH (UPDLOCK, HOLDLOCK)
                WHERE ParishId = @ParishId AND Status = @Published AND IsFeatured = 1 AND IsDeleted = 0) >= @MaxFeatured
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -5 AS Result;
            RETURN;
        END

        INSERT INTO Parish.Document (ParishId, CategoryId, Title, Description, AccessMode, LinkUrl, Keywords, TagText, TagDate, IsFeatured, Status, PublishFrom,
                                     ExpireOn, ShowDescription, ShowFileType, ShowFileSize, ShowUpdatedDate, ShowLanguage, ShowUploadedBy, ShowTag, CreatedBy)
        VALUES (@ParishId, @CategoryId, @Title, @Description, @AccessMode, @LinkUrl, @Keywords, @TagText, @TagDate, ISNULL(@IsFeatured, 0), ISNULL(@Status, 1),
                @PublishFrom, @ExpireOn, ISNULL(@ShowDescription, 1), ISNULL(@ShowFileType, 1), ISNULL(@ShowFileSize, 1), ISNULL(@ShowUpdatedDate, 1),
                ISNULL(@ShowLanguage, 1), ISNULL(@ShowUploadedBy, 0), ISNULL(@ShowTag, 1), @UserId);

        DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);

        IF @StoredFileName IS NOT NULL
            INSERT INTO Parish.DocumentFile (DocumentId, LanguageId, OriginalFileName, StoredFileName, FileExtension, ContentType, SizeBytes, CreatedBy)
            VALUES (@NewId, @LanguageId, @OriginalFileName, @StoredFileName, @FileExtension, @ContentType, @SizeBytes, @UserId);

        COMMIT TRANSACTION;
        SELECT @NewId AS Result;
        RETURN;
    END

    IF @ActionId = 2        -- update
    BEGIN
        DECLARE @OldCategoryId int, @OldStatus tinyint, @KeptFiles int;

        BEGIN TRANSACTION;

        SELECT @OldCategoryId = CategoryId, @OldStatus = Status
        FROM Parish.Document WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        IF @OldCategoryId IS NULL
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT 0 AS Result;
            RETURN;
        END

        IF @CategoryId <> @OldCategoryId
           AND NOT EXISTS (SELECT 1 FROM Parish.DocumentCategory WITH (UPDLOCK, HOLDLOCK)
                           WHERE Id = @CategoryId AND ParishId = @ParishId AND IsDeleted = 0 AND IsActive = 1)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -2 AS Result;
            RETURN;
        END

        IF @StoredFileName IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Language WHERE Id = @LanguageId AND IsActive = 1)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -3 AS Result;
            RETURN;
        END

        -- The current files that stay: all of them, but the one of the new file's language, which the new file replaces.
        SELECT @KeptFiles = COUNT(1)
        FROM Parish.DocumentFile WITH (UPDLOCK, HOLDLOCK)
        WHERE DocumentId = @Id AND IsCurrent = 1 AND (@StoredFileName IS NULL OR LanguageId <> @LanguageId);

        IF (@AccessMode = @LinkMode AND (@StoredFileName IS NOT NULL OR @LinkUrl IS NULL))
           OR (@AccessMode <> @LinkMode AND @KeptFiles + CASE WHEN @StoredFileName IS NULL THEN 0 ELSE 1 END = 0)
           OR (@AccessMode = @ViewOnlyMode AND @StoredFileName IS NOT NULL AND @FileExtension NOT IN ('.pdf', '.jpg', '.png'))
           OR (@AccessMode = @ViewOnlyMode AND EXISTS (SELECT 1 FROM Parish.DocumentFile
                                                       WHERE DocumentId = @Id AND IsCurrent = 1 AND (@StoredFileName IS NULL OR LanguageId <> @LanguageId)
                                                         AND FileExtension NOT IN ('.pdf', '.jpg', '.png')))
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Document WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -99 AS Result;
            RETURN;
        END

        IF @IsFeatured = 1 AND @OldStatus = @Published
           AND (SELECT COUNT(1) FROM Parish.Document WITH (UPDLOCK, HOLDLOCK)
                WHERE ParishId = @ParishId AND Status = @Published AND IsFeatured = 1 AND IsDeleted = 0 AND Id <> @Id) >= @MaxFeatured
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -5 AS Result;
            RETURN;
        END

        UPDATE Parish.Document
        SET CategoryId = @CategoryId, Title = @Title, Description = @Description, AccessMode = @AccessMode, LinkUrl = @LinkUrl, Keywords = @Keywords,
            TagText = @TagText, TagDate = @TagDate, IsFeatured = ISNULL(@IsFeatured, 0), PublishFrom = @PublishFrom, ExpireOn = @ExpireOn,
            ShowDescription = ISNULL(@ShowDescription, 1), ShowFileType = ISNULL(@ShowFileType, 1), ShowFileSize = ISNULL(@ShowFileSize, 1),
            ShowUpdatedDate = ISNULL(@ShowUpdatedDate, 1), ShowLanguage = ISNULL(@ShowLanguage, 1), ShowUploadedBy = ISNULL(@ShowUploadedBy, 0),
            ShowTag = ISNULL(@ShowTag, 1), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id;

        -- A Link document has no file; a new file retires the current file of its language.
        UPDATE Parish.DocumentFile
        SET IsCurrent = 0, RemovedBy = @UserId, RemovedAt = SYSUTCDATETIME()
        WHERE DocumentId = @Id AND IsCurrent = 1 AND (@AccessMode = @LinkMode OR (@StoredFileName IS NOT NULL AND LanguageId = @LanguageId));

        IF @StoredFileName IS NOT NULL
            INSERT INTO Parish.DocumentFile (DocumentId, LanguageId, OriginalFileName, StoredFileName, FileExtension, ContentType, SizeBytes, CreatedBy)
            VALUES (@Id, @LanguageId, @OriginalFileName, @StoredFileName, @FileExtension, @ContentType, @SizeBytes, @UserId);

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3        -- soft delete
    BEGIN
        UPDATE Parish.Document
        SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4        -- get by id
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Document WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
            RETURN;

        SELECT d.Id, d.Title, d.CategoryId, c.Name AS CategoryName, d.AccessMode, d.Status, d.IsFeatured, d.PublishFrom, d.ExpireOn,
               (SELECT COUNT(1) FROM Parish.DocumentActivity AS a WHERE a.DocumentId = d.Id AND a.ActivityType = @Preview) AS ViewCount,
               (SELECT COUNT(1) FROM Parish.DocumentActivity AS a WHERE a.DocumentId = d.Id AND a.ActivityType = @Download) AS DownloadCount,
               COALESCE(d.UpdatedAt, d.CreatedAt) AS UpdatedAt, d.Description, d.LinkUrl, d.Keywords, d.TagText, d.TagDate, d.ShowDescription, d.ShowFileType,
               d.ShowFileSize, d.ShowUpdatedDate, d.ShowLanguage, d.ShowUploadedBy, d.ShowTag,
               NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N'') AS CreatedByName
        FROM Parish.Document AS d
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = d.CreatedBy
        WHERE d.Id = @Id;

        SELECT f.Id, f.LanguageId, l.Name AS LanguageName, f.OriginalFileName, f.FileExtension, f.SizeBytes, f.CreatedAt
        FROM Parish.DocumentFile AS f
             INNER JOIN dbo.Language AS l ON l.Id = f.LanguageId
        WHERE f.DocumentId = @Id AND f.IsCurrent = 1
        ORDER BY f.LanguageId;
        RETURN;
    END

    IF @ActionId = 5        -- list
    BEGIN
        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(150) NOT NULL, CategoryName nvarchar(100) NOT NULL, AccessMode tinyint NOT NULL,
                             Status tinyint NOT NULL, PublishFrom date NULL, LastChange datetime2(3) NOT NULL);

        INSERT INTO @Rows (Id, Title, CategoryName, AccessMode, Status, PublishFrom, LastChange)
        SELECT d.Id, d.Title, c.Name, d.AccessMode, d.Status, d.PublishFrom, COALESCE(d.UpdatedAt, d.CreatedAt)
        FROM Parish.Document AS d
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
        WHERE d.ParishId = @ParishId AND d.IsDeleted = 0
          AND (@CategoryId IS NULL OR d.CategoryId = @CategoryId)
          AND (@Status IS NULL OR d.Status = @Status)
          AND (@AccessMode IS NULL OR d.AccessMode = @AccessMode)
          AND (@IsFeatured IS NULL OR d.IsFeatured = @IsFeatured)
          AND (@Search IS NULL OR d.Title LIKE N'%' + @Search + N'%' OR d.Keywords LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM @Rows AS r
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN r.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN r.Title END DESC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 0 THEN r.CategoryName END ASC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 1 THEN r.CategoryName END DESC,
                 CASE WHEN @SortBy = N'accessMode' AND @SortDescending = 0 THEN r.AccessMode END ASC,
                 CASE WHEN @SortBy = N'accessMode' AND @SortDescending = 1 THEN r.AccessMode END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.Status END DESC,
                 CASE WHEN @SortBy = N'publishFrom' AND @SortDescending = 0 THEN r.PublishFrom END ASC,
                 CASE WHEN @SortBy = N'publishFrom' AND @SortDescending = 1 THEN r.PublishFrom END DESC,
                 CASE WHEN @SortBy = N'updatedAt' AND @SortDescending = 0 THEN r.LastChange END ASC,
                 r.LastChange DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT d.Id, d.Title, d.CategoryId, r.CategoryName, d.AccessMode, d.Status, d.IsFeatured, d.PublishFrom, d.ExpireOn,
               (SELECT COUNT(1) FROM Parish.DocumentActivity AS a WHERE a.DocumentId = d.Id AND a.ActivityType = @Preview) AS ViewCount,
               (SELECT COUNT(1) FROM Parish.DocumentActivity AS a WHERE a.DocumentId = d.Id AND a.ActivityType = @Download) AS DownloadCount,
               r.LastChange AS UpdatedAt,
               (SELECT STRING_AGG(l.Name, N', ') WITHIN GROUP (ORDER BY l.Id)
                FROM Parish.DocumentFile AS f INNER JOIN dbo.Language AS l ON l.Id = f.LanguageId
                WHERE f.DocumentId = d.Id AND f.IsCurrent = 1) AS Languages,
               (SELECT COUNT(1) FROM Parish.DocumentFile AS f WHERE f.DocumentId = d.Id AND f.IsCurrent = 1) AS FileCount
        FROM @Page AS pg
             INNER JOIN @Rows AS r ON r.Id = pg.Id
             INNER JOIN Parish.Document AS d ON d.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
        RETURN;
    END

    IF @ActionId = 6        -- options
    BEGIN
        EXEC Parish.usp_DocumentCategory_SeedDefaults @ParishId = @ParishId, @UserId = @UserId;

        SELECT c.Id, c.Name
        FROM Parish.DocumentCategory AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND c.IsActive = 1
        ORDER BY c.SortOrder, c.Name, c.Id;

        SELECT l.Id, l.Name FROM dbo.Language AS l WHERE l.IsActive = 1 ORDER BY l.Id;

        SELECT v.Id, v.Name FROM (VALUES (1, N'View Only'), (2, N'View And Download'), (3, N'Link')) AS v (Id, Name) ORDER BY v.Id;

        SELECT v.Id, v.Name FROM (VALUES (1, N'Draft'), (2, N'Published')) AS v (Id, Name) ORDER BY v.Id;
        RETURN;
    END

    IF @ActionId = 7        -- remove file
    BEGIN
        DECLARE @Mode tinyint;

        BEGIN TRANSACTION;

        SELECT @Mode = d.AccessMode
        FROM Parish.Document AS d WITH (UPDLOCK, HOLDLOCK)
             INNER JOIN Parish.DocumentFile AS f WITH (UPDLOCK, HOLDLOCK) ON f.DocumentId = d.Id
        WHERE d.Id = @Id AND d.ParishId = @ParishId AND d.IsDeleted = 0 AND f.Id = @FileId AND f.IsCurrent = 1;

        IF @Mode IS NULL
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT 0 AS Result;
            RETURN;
        END

        IF @Mode <> @LinkMode AND (SELECT COUNT(1) FROM Parish.DocumentFile WITH (UPDLOCK, HOLDLOCK) WHERE DocumentId = @Id AND IsCurrent = 1) <= 1
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE Parish.DocumentFile SET IsCurrent = 0, RemovedBy = @UserId, RemovedAt = SYSUTCDATETIME() WHERE Id = @FileId;
        UPDATE Parish.Document SET UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 8        -- set status
    BEGIN
        DECLARE @Featured bit;

        BEGIN TRANSACTION;

        SELECT @Featured = IsFeatured
        FROM Parish.Document WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        IF @Featured IS NULL
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT 0 AS Result;
            RETURN;
        END

        IF @Status = @Published AND @Featured = 1
           AND (SELECT COUNT(1) FROM Parish.Document WITH (UPDLOCK, HOLDLOCK)
                WHERE ParishId = @ParishId AND Status = @Published AND IsFeatured = 1 AND IsDeleted = 0 AND Id <> @Id) >= @MaxFeatured
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -5 AS Result;
            RETURN;
        END

        UPDATE Parish.Document SET Status = @Status, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 9        -- stored file
    BEGIN
        SELECT f.StoredFileName, f.OriginalFileName, f.ContentType
        FROM Parish.DocumentFile AS f
             INNER JOIN Parish.Document AS d ON d.Id = f.DocumentId
        WHERE f.Id = @FileId AND f.DocumentId = @Id AND d.ParishId = @ParishId AND d.IsDeleted = 0;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_Document_Manage: unknown ActionId.', 1;
END
GO
