-- =============================================================================================================
-- Script      : 912_Parish_DocumentCenter_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC1: what the parishioners of the signed-in user's parish read (menu Documents Center under My Family, feature 321,
--               every role Read Only, decision D2). The parish and the user are the token's. Only live documents are shown: Status 2 Published, not
--               deleted, the category active and not deleted, PublishFrom empty or on or before today, ExpireOn empty or on or after today (today =
--               CAST(SYSDATETIME() AS date), the server's day). A detail the document hides (D4 Show flags) is returned as NULL. View Only files are
--               previewed and never downloaded (D3).
-- Objects     :
--   Parish.usp_DocumentCenter_Manage   @ActionId in ascending order with no gaps (DefaultNumber One to Four; any other value: THROW 50001). A read-mostly
--   feature procedure: its ActionIds do not follow the insert/update/delete/get/list meaning of the Manage default (recorded as a known deviation).
--     1 summary      three result sets: the active categories (Id, Name, Description, DocumentCount = live documents, zero included) in display order; up
--                    to 4 live featured documents, newest change first (the document columns below); the languages (DocumentId, Id, Name, FileName) of
--                    the current files of those documents that show their language; the languages (Id, Name) that the current files of every live
--                    document of the parish are in (the Language filter of the page).
--     2 list         one page of the live documents; filters @CategoryId, @LanguageId (a current file in that language), @FileType (pdf: .pdf; word: .doc,
--                    .docx; excel: .xls, .xlsx; image: .jpg, .png; a current file of that type); a Link document has no file, so a language or file type
--                    filter leaves it out. @Search: the title, the description when shown, or the keywords contain it. Sort whitelist (@SortBy):
--                    relevant (the default and any other value: a title that starts with the search first, then the featured, then the newest change,
--                    then Id), newest (the newest change first, then Id), title (honours @SortDescending, then Id). Three result sets: the page, the
--                    languages (DocumentId, Id, Name, FileName) of the page documents that show their language, the total count.
--                    Document columns: Id, Title, CategoryId, CategoryName, AccessMode, IsFeatured, LinkUrl (Link documents), Description (ShowDescription),
--                    FileType (ShowFileType: the extension without the dot of the default file), FileSizeBytes (ShowFileSize, default file),
--                    UpdatedAt (ShowUpdatedDate: the last change), UploadedBy (ShowUploadedBy: the first and last name of the author), TagText (ShowTag
--                    and the tag date empty or not past), FileName (View And Download only: the original name of the default file, for the saved download;
--                    FileName of a language row: the original name of that language's file, View And Download only). The default file is the current English file (dbo.Language 1), else the lowest language id.
--     3 file         the file of a live document for @ActivityType 1 preview or 2 download: one row (Result, DocumentId, FileId, StoredFileName,
--                    OriginalFileName, ContentType) with Result 1 allowed, -6 a Link document (no file), -7 a View Only document asked for a download;
--                    the file is the current one of @LanguageId, or the default file when @LanguageId is NULL. No row: no live document of the parish
--                    or no current file in that language.
--     4 activity     records one preview or download (@Id document, @FileId file, @ActivityType) by @UserId when the file belongs to a document of the
--                    parish; one row Result 1, or 0.
-- Indexes     : IX_Document_List (seek on ParishId and Status 2), UX_DocumentCategory_Name, UX_DocumentFile_Current (the default file and the filters),
--               IX_DocumentActivity_Document.
-- Plan check  : not run at 100,000 rows; a parish holds hundreds of documents and every action reads one parish's published rows through
--               IX_Document_List. See Source/Tests/Database/Parish/phase-dc1-documents/db-test-909-documents.sql.
-- Depends on  : 909_Parish_DocumentCenter_Tables.sql.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_DocumentCenter_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @FileId         int           = NULL,
    @CategoryId     int           = NULL,
    @LanguageId     int           = NULL,
    @FileType       varchar(10)   = NULL,
    @ActivityType   tinyint       = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSDATETIME() AS date);
    DECLARE @Published tinyint = 2, @LinkMode tinyint = 3, @ViewOnlyMode tinyint = 1, @Download tinyint = 2, @DownloadMode tinyint = 2, @DefaultLanguageId int = 1, @MaxFeatured int = 4;

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @FileType = NULLIF(LTRIM(RTRIM(@FileType)), '');

    -- The live documents of the parish.
    DECLARE @Live TABLE (Id int NOT NULL PRIMARY KEY, CategoryId int NOT NULL, IsFeatured bit NOT NULL, Title nvarchar(150) NOT NULL, LastChange datetime2(3) NOT NULL);

    IF @ActionId IN (1, 2)
        INSERT INTO @Live (Id, CategoryId, IsFeatured, Title, LastChange)
        SELECT d.Id, d.CategoryId, d.IsFeatured, d.Title, COALESCE(d.UpdatedAt, d.CreatedAt)
        FROM Parish.Document AS d
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
        WHERE d.ParishId = @ParishId AND d.Status = @Published AND d.IsDeleted = 0
          AND c.IsActive = 1 AND c.IsDeleted = 0
          AND (d.PublishFrom IS NULL OR d.PublishFrom <= @Today)
          AND (d.ExpireOn IS NULL OR d.ExpireOn >= @Today)
          AND (@ActionId = 1 OR (
                   (@CategoryId IS NULL OR d.CategoryId = @CategoryId)
               AND (@Search IS NULL OR d.Title LIKE N'%' + @Search + N'%' OR (d.ShowDescription = 1 AND d.Description LIKE N'%' + @Search + N'%')
                    OR d.Keywords LIKE N'%' + @Search + N'%')
               AND (@LanguageId IS NULL OR EXISTS (SELECT 1 FROM Parish.DocumentFile AS f WHERE f.DocumentId = d.Id AND f.IsCurrent = 1 AND f.LanguageId = @LanguageId))
               AND (@FileType IS NULL OR EXISTS (SELECT 1 FROM Parish.DocumentFile AS f
                                                 WHERE f.DocumentId = d.Id AND f.IsCurrent = 1
                                                   AND ((@FileType = 'pdf' AND f.FileExtension = '.pdf')
                                                     OR (@FileType = 'word' AND f.FileExtension IN ('.doc', '.docx'))
                                                     OR (@FileType = 'excel' AND f.FileExtension IN ('.xls', '.xlsx'))
                                                     OR (@FileType = 'image' AND f.FileExtension IN ('.jpg', '.png')))))))
        OPTION (RECOMPILE);

    IF @ActionId IN (1, 2)
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @ActionId = 1
        BEGIN
            SELECT c.Id, c.Name, c.Description, (SELECT COUNT(1) FROM @Live AS l WHERE l.CategoryId = c.Id) AS DocumentCount
            FROM Parish.DocumentCategory AS c
            WHERE c.ParishId = @ParishId AND c.IsActive = 1 AND c.IsDeleted = 0
            ORDER BY c.SortOrder, c.Name, c.Id;

            INSERT INTO @Page (Id)
            SELECT TOP (@MaxFeatured) l.Id FROM @Live AS l WHERE l.IsFeatured = 1 ORDER BY l.LastChange DESC, l.Id DESC;
        END
        ELSE
            INSERT INTO @Page (Id)
            SELECT l.Id
            FROM @Live AS l
            ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN l.Title END ASC,
                     CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN l.Title END DESC,
                     CASE WHEN @SortBy = N'newest' THEN l.LastChange END DESC,
                     CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'title', N'newest')) AND @Search IS NOT NULL AND l.Title LIKE @Search + N'%' THEN 0 ELSE 1 END ASC,
                     CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'title', N'newest')) THEN l.IsFeatured END DESC,
                     l.LastChange DESC, l.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT d.Id, d.Title, d.CategoryId, c.Name AS CategoryName, d.AccessMode, d.IsFeatured, d.LinkUrl,
               CASE WHEN d.ShowDescription = 1 THEN d.Description END AS Description,
               CASE WHEN d.ShowFileType = 1 THEN SUBSTRING(df.FileExtension, 2, 9) END AS FileType,
               CASE WHEN d.ShowFileSize = 1 THEN df.SizeBytes END AS FileSizeBytes,
               CASE WHEN d.ShowUpdatedDate = 1 THEN COALESCE(d.UpdatedAt, d.CreatedAt) END AS UpdatedAt,
               CASE WHEN d.ShowUploadedBy = 1 THEN NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N'') END AS UploadedBy,
               CASE WHEN d.ShowTag = 1 AND (d.TagDate IS NULL OR d.TagDate >= @Today) THEN d.TagText END AS TagText,
               CASE WHEN d.AccessMode = @DownloadMode THEN df.OriginalFileName END AS FileName
        FROM @Page AS pg
             INNER JOIN Parish.Document AS d ON d.Id = pg.Id
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = d.CreatedBy
             OUTER APPLY (SELECT TOP (1) f.FileExtension, f.SizeBytes, f.OriginalFileName
                          FROM Parish.DocumentFile AS f
                          WHERE f.DocumentId = d.Id AND f.IsCurrent = 1
                          ORDER BY CASE WHEN f.LanguageId = @DefaultLanguageId THEN 0 ELSE 1 END, f.LanguageId) AS df
        ORDER BY pg.RowNo;

        SELECT f.DocumentId, l.Id, l.Name, CASE WHEN d.AccessMode = @DownloadMode THEN f.OriginalFileName END AS FileName
        FROM @Page AS pg
             INNER JOIN Parish.Document AS d ON d.Id = pg.Id AND d.ShowLanguage = 1
             INNER JOIN Parish.DocumentFile AS f ON f.DocumentId = d.Id AND f.IsCurrent = 1
             INNER JOIN dbo.Language AS l ON l.Id = f.LanguageId
        ORDER BY pg.RowNo, l.Id;

        IF @ActionId = 1
            SELECT l.Id, l.Name
            FROM dbo.Language AS l
            WHERE EXISTS (SELECT 1 FROM @Live AS lv INNER JOIN Parish.DocumentFile AS f ON f.DocumentId = lv.Id AND f.IsCurrent = 1 WHERE f.LanguageId = l.Id)
            ORDER BY l.Id;

        IF @ActionId = 2
            SELECT COUNT(1) AS TotalCount FROM @Live;
        RETURN;
    END

    IF @ActionId = 3        -- the file to preview or download
    BEGIN
        DECLARE @Mode tinyint;

        SELECT @Mode = d.AccessMode
        FROM Parish.Document AS d
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
        WHERE d.Id = @Id AND d.ParishId = @ParishId AND d.Status = @Published AND d.IsDeleted = 0
          AND c.IsActive = 1 AND c.IsDeleted = 0
          AND (d.PublishFrom IS NULL OR d.PublishFrom <= @Today)
          AND (d.ExpireOn IS NULL OR d.ExpireOn >= @Today);

        IF @Mode IS NULL
            RETURN;

        IF @Mode = @LinkMode OR (@Mode = @ViewOnlyMode AND @ActivityType = @Download)
        BEGIN
            SELECT CASE WHEN @Mode = @LinkMode THEN -6 ELSE -7 END AS Result, @Id AS DocumentId, 0 AS FileId, CAST(N'' AS nvarchar(100)) AS StoredFileName,
                   CAST(N'' AS nvarchar(260)) AS OriginalFileName, CAST('' AS varchar(100)) AS ContentType;
            RETURN;
        END

        SELECT TOP (1) 1 AS Result, f.DocumentId, f.Id AS FileId, f.StoredFileName, f.OriginalFileName, f.ContentType
        FROM Parish.DocumentFile AS f
        WHERE f.DocumentId = @Id AND f.IsCurrent = 1 AND (@LanguageId IS NULL OR f.LanguageId = @LanguageId)
        ORDER BY CASE WHEN f.LanguageId = @DefaultLanguageId THEN 0 ELSE 1 END, f.LanguageId;
        RETURN;
    END

    IF @ActionId = 4        -- record a preview or a download
    BEGIN
        INSERT INTO Parish.DocumentActivity (DocumentId, DocumentFileId, UserId, ActivityType)
        SELECT f.DocumentId, f.Id, @UserId, @ActivityType
        FROM Parish.DocumentFile AS f
             INNER JOIN Parish.Document AS d ON d.Id = f.DocumentId
        WHERE f.Id = @FileId AND f.DocumentId = @Id AND d.ParishId = @ParishId AND d.IsDeleted = 0 AND @UserId IS NOT NULL;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_DocumentCenter_Manage: unknown ActionId.', 1;
END
GO
