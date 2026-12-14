-- =============================================================================================================
-- Script      : 916_Parish_DocumentCenter_Manage_DC2.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC2: re-creates Parish.usp_DocumentCenter_Manage (script 912, menu Documents Center, feature 321, every role Read
--               Only, decision D2) with every DC1 action unchanged in number, and adds Saved (the star, section 5.4), My Downloads (5.5, BR-10) and the office
--               phone of the empty state (5.3). The parish and the user are the token's. Live = Status 2 Published, not deleted, the category active and not
--               deleted, PublishFrom empty or on or before today, ExpireOn empty or on or after today (today = CAST(SYSDATETIME() AS date), the server's day).
-- Objects     :
--   Parish.usp_DocumentCenter_Manage   @ActionId in ascending order with no gaps (DefaultNumber One to Seven; any other value: THROW 50001). A read-mostly
--   feature procedure: its ActionIds do not follow the insert/update/delete/get/list meaning of the Manage default (recorded as a known deviation in DC1).
--     1 summary      as 912 (the categories; up to 4 featured live documents; their languages; the languages of every live document), the document rows
--                    now with IsSaved, and a fifth result set of one row: SavedCount (the live documents the user saved), DownloadCount (the user's
--                    downloads of the last 90 days of documents of the parish, the rows of action 7).
--     2 list         as 912 (filters, search, sort), plus @SavedOnly (1: only the documents the user saved) and IsSaved on every row. Four result sets: the
--                    page, the languages of the page documents, the total count, and one row OfficePhone: the parish office phone (dbo.Parish.Landline,
--                    else dbo.Parish.Mobile, trimmed, NULL when empty) only when the total count is 0 (the empty state of 5.3), else NULL.
--     3 file         as 912.
--     4 activity     as 912.
--     5 save         stars a live document of the parish for @UserId (idempotent: saving it again changes nothing). One row Result: 1, or 0 no live
--                    document of the parish (nothing written).
--     6 unsave       removes the user's star of a document of the parish (idempotent: Result 1 even when there was none; the document need not be live).
--     7 my downloads the user's own downloads (ActivityType 2) of the last 90 days (UTC time of the activity) of documents of the parish, deleted documents
--                    included (BR-10). @Search: the title contains it. Sort whitelist: newest (the default and any other value: the latest first), title
--                    (honours @SortDescending); tie-breaker the activity Id descending. One page: ActivityId, Id (the document), Title, CategoryName,
--                    DownloadedAt, LanguageId (the file's language while the document still has a current file in it, else NULL), LanguageName (the
--                    file's language), CanDownloadAgain (the document is live and still View And Download); then the total count.
-- Indexes     : IX_Document_List (seek on ParishId and Status 2), UX_DocumentCategory_Name, UX_DocumentFile_Current, IX_DocumentActivity_Document,
--               PK_DocumentSaved (UserId, DocumentId: the IsSaved flag, the Saved filter, the save and unsave), IX_DocumentActivity_User (UserId, CreatedAt:
--               My Downloads, a seek on the user and the 90 days), PK_Parish (the office phone).
-- Plan check  : not run at 100,000 rows (written, NOT applied: DC2 waits for the owner's approval). A parish holds hundreds of documents and every action
--               reads one parish's published rows through IX_Document_List; My Downloads reads one user's rows of 90 days.
--               See Source/Tests/Database/Parish/phase-dc2-documents/db-test-914-documents-dc2.sql.
-- Depends on  : 909, 912, 914 (Parish.DocumentSaved), 013_dbo_Parish.sql.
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
    @SavedOnly      bit           = 0,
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
    DECLARE @DownloadDays int = 90;
    DECLARE @Since datetime2(3) = DATEADD(day, -@DownloadDays, SYSUTCDATETIME());

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @FileType = NULLIF(LTRIM(RTRIM(@FileType)), '');
    SET @SavedOnly = ISNULL(@SavedOnly, 0);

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
               AND (@SavedOnly = 0 OR EXISTS (SELECT 1 FROM Parish.DocumentSaved AS s WHERE s.UserId = @UserId AND s.DocumentId = d.Id))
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
               CASE WHEN d.AccessMode = @DownloadMode THEN df.OriginalFileName END AS FileName,
               CAST(CASE WHEN s.DocumentId IS NULL THEN 0 ELSE 1 END AS bit) AS IsSaved
        FROM @Page AS pg
             INNER JOIN Parish.Document AS d ON d.Id = pg.Id
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = d.CreatedBy
             LEFT JOIN Parish.DocumentSaved AS s ON s.UserId = @UserId AND s.DocumentId = d.Id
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
        BEGIN
            SELECT l.Id, l.Name
            FROM dbo.Language AS l
            WHERE EXISTS (SELECT 1 FROM @Live AS lv INNER JOIN Parish.DocumentFile AS f ON f.DocumentId = lv.Id AND f.IsCurrent = 1 WHERE f.LanguageId = l.Id)
            ORDER BY l.Id;

            SELECT (SELECT COUNT(1) FROM @Live AS lv INNER JOIN Parish.DocumentSaved AS s ON s.DocumentId = lv.Id WHERE s.UserId = @UserId) AS SavedCount,
                   (SELECT COUNT(1)
                    FROM Parish.DocumentActivity AS a
                         INNER JOIN Parish.Document AS d ON d.Id = a.DocumentId
                    WHERE a.UserId = @UserId AND a.CreatedAt >= @Since AND a.ActivityType = @Download AND d.ParishId = @ParishId) AS DownloadCount;
        END

        IF @ActionId = 2
        BEGIN
            DECLARE @Total int = (SELECT COUNT(1) FROM @Live);
            SELECT @Total AS TotalCount;

            SELECT CASE WHEN @Total = 0 THEN COALESCE(NULLIF(LTRIM(RTRIM(p.Landline)), N''), NULLIF(LTRIM(RTRIM(p.Mobile)), N'')) END AS OfficePhone
            FROM (SELECT 1 AS One) AS o
                 LEFT JOIN dbo.Parish AS p ON p.Id = @ParishId;
        END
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
    END

    IF @ActionId = 5        -- save (star) a live document
    BEGIN
        IF @UserId IS NULL
           OR NOT EXISTS (SELECT 1
                          FROM Parish.Document AS d
                               INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
                          WHERE d.Id = @Id AND d.ParishId = @ParishId AND d.Status = @Published AND d.IsDeleted = 0
                            AND c.IsActive = 1 AND c.IsDeleted = 0
                            AND (d.PublishFrom IS NULL OR d.PublishFrom <= @Today)
                            AND (d.ExpireOn IS NULL OR d.ExpireOn >= @Today))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        INSERT INTO Parish.DocumentSaved (UserId, DocumentId)
        SELECT @UserId, @Id
        WHERE NOT EXISTS (SELECT 1 FROM Parish.DocumentSaved WITH (UPDLOCK, HOLDLOCK) WHERE UserId = @UserId AND DocumentId = @Id);

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 6        -- unsave
    BEGIN
        DELETE s
        FROM Parish.DocumentSaved AS s
             INNER JOIN Parish.Document AS d ON d.Id = s.DocumentId
        WHERE s.UserId = @UserId AND s.DocumentId = @Id AND d.ParishId = @ParishId;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 7        -- my downloads of the last 90 days
    BEGIN
        DECLARE @Downloads TABLE (ActivityId bigint NOT NULL PRIMARY KEY, Title nvarchar(150) NOT NULL, DownloadedAt datetime2(3) NOT NULL);

        INSERT INTO @Downloads (ActivityId, Title, DownloadedAt)
        SELECT a.Id, d.Title, a.CreatedAt
        FROM Parish.DocumentActivity AS a
             INNER JOIN Parish.Document AS d ON d.Id = a.DocumentId
        WHERE a.UserId = @UserId AND a.CreatedAt >= @Since AND a.ActivityType = @Download AND d.ParishId = @ParishId
          AND (@Search IS NULL OR d.Title LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);

        DECLARE @DownloadPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ActivityId bigint NOT NULL);
        INSERT INTO @DownloadPage (ActivityId)
        SELECT x.ActivityId
        FROM @Downloads AS x
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN x.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN x.Title END DESC,
                 x.DownloadedAt DESC, x.ActivityId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id AS ActivityId, d.Id, d.Title, c.Name AS CategoryName, a.CreatedAt AS DownloadedAt,
               CASE WHEN cf.Id IS NOT NULL THEN f.LanguageId END AS LanguageId, l.Name AS LanguageName,
               CAST(CASE WHEN d.AccessMode = @DownloadMode AND d.Status = @Published AND d.IsDeleted = 0 AND c.IsActive = 1 AND c.IsDeleted = 0
                              AND (d.PublishFrom IS NULL OR d.PublishFrom <= @Today) AND (d.ExpireOn IS NULL OR d.ExpireOn >= @Today)
                              AND EXISTS (SELECT 1 FROM Parish.DocumentFile AS x WHERE x.DocumentId = d.Id AND x.IsCurrent = 1)
                         THEN 1 ELSE 0 END AS bit) AS CanDownloadAgain
        FROM @DownloadPage AS pg
             INNER JOIN Parish.DocumentActivity AS a ON a.Id = pg.ActivityId
             INNER JOIN Parish.Document AS d ON d.Id = a.DocumentId
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
             INNER JOIN Parish.DocumentFile AS f ON f.Id = a.DocumentFileId
             INNER JOIN dbo.Language AS l ON l.Id = f.LanguageId
             LEFT JOIN Parish.DocumentFile AS cf ON cf.DocumentId = d.Id AND cf.LanguageId = f.LanguageId AND cf.IsCurrent = 1
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Downloads;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_DocumentCenter_Manage: unknown ActionId.', 1;
END
GO
