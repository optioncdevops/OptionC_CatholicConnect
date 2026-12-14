-- =============================================================================================================
-- Script      : 915_Parish_Document_Manage_DC2.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC2: re-creates Parish.usp_Document_Manage (script 911, menu Document Library, feature 320) with every DC1 action
--               unchanged in meaning and number, and adds: the notification on publish (section 9), the due-date reminder flag, the portal page rule of a
--               Link document (section 7), the who-viewed list (4.5) and the two reports (section 10). Only the Parish Admin and the Pastor reach the changes
--               (the API checks the role, decision D1); the parish and the user are the token's.
-- Objects     :
--   Parish.usp_Document_Manage   @ActionId in ascending order with no gaps (DefaultNumber One to Thirteen; any other value: THROW 50001). Results (one row
--   Result) use DocumentSaveStatus: 1 done (or the new Id for an insert), 0 not found, -2 the category is not an active live category of the parish,
--   -3 the language is not active, -4 (category script), -5 the featured limit (4 published featured documents per parish) is reached, -6 the files do not
--   fit the access mode, -7 the last file of a file document, -8 (new) a portal link that is not a page every parishioner can open, -99 the title exists.
--     1 insert       as 911, plus @RemindDue, and the -8 check after -6. When the document is inserted Published and live today (PublishFrom empty or on or
--                    before today, ExpireOn empty or on or after today) and @NotifyParishioners = 1, writes one portal notification (Parish.Notification:
--                    Title @NotifyTitle, Content the document title, LinkPath /documents, FromUserId the publisher) to every recipient of
--                    Parish.fn_DocumentRecipient but the publisher, in the same transaction. One row: Result, NotifiedCount (0 when nothing was sent).
--     2 update       as 911, plus @RemindDue, and the -8 check after -6 (an https address stays allowed). The status is not changed here (action 8).
--     3 delete       as 911 (soft delete; the files, the activity and the saved rows stay, BR-9).
--     4 get by id    as 911; the document row also carries RemindDue.
--     5 list         as 911.
--     6 options      as 911.
--     7 remove file  as 911.
--     8 set status   as 911, and when the status goes from Draft to Published, the document is live today and @NotifyParishioners = 1, writes the
--                    notifications of action 1 (once per publish: publishing a document that is already published sends nothing). One row: Result,
--                    NotifiedCount.
--     9 stored file  as 911.
--    10 activity     who previewed or downloaded one live (not deleted) document of the parish (4.5): no result set when the document is not one of the
--                    parish; else one page (Id, UserId, UserName, ActivityType 1 Preview / 2 Download, LanguageName of the file, CreatedAt UTC) and the
--                    total count. Filter @ActivityType; @Search: the user's first or last name contains it (on the rows of one document only). Sort
--                    whitelist (@SortBy): createdAt (the default and any other value, newest first unless @SortDescending = 0 and the key is given),
--                    userName, activityType; tie-breaker Id descending.
--    11 portal pages the pages a Link document may open (Id, Title, RoutePath) from Parish.fn_DocumentPortalPage(@ParishId, Member role 10), by title.
--                    A bounded list (tens of menu rows), returned whole.
--    12 activity report  per live (not deleted) document of the parish, drafts included: Id, Title, CategoryName, Status, PreviewCount, DownloadCount,
--                    UserCount (distinct users), LastActivityAt, counted between @StartDate and @EndDate (whole days, compared with the UTC time of the
--                    activity). Filters @CategoryId; @Search: the title contains it. Sort whitelist: previews (the default and any other value: most
--                    previews first), downloads, users, title, category, lastActivity (honour @SortDescending; the default is descending); tie-breaker
--                    Title, then Id. One page, then the total count.
--    13 expiring     the published, not deleted documents of the parish whose ExpireOn is between today and today + 30 days: Id, Title, CategoryName,
--                    Status, IsFeatured, ExpireOn, DaysLeft. Filter @CategoryId; @Search: the title contains it. Sort whitelist: expireOn (the default and
--                    any other value: soonest first), title; tie-breaker Id. One page, then the total count.
-- Refusals   : a refusal is checked before anything is written and ends its transaction with COMMIT (not ROLLBACK), so the procedure can run inside a
--               caller's transaction (the database test) without ending it; an error still rolls everything back (XACT_ABORT ON).
-- Indexes     : UX_Document_Title, IX_Document_List (the list, the featured count, the expiring report: seek on ParishId and Status), IX_Document_CategoryId,
--               UX_DocumentFile_Current, IX_DocumentActivity_Document (the counts of the page rows), IX_DocumentActivity_DocumentTime (script 914: the
--               who-viewed list and the activity report, a seek per document and period), IX_UserDetails_ParishId (the recipients),
--               UX_ModuleRight_ParishId_RoleId_FeatureId (the portal pages).
-- Plan check  : not run at 100,000 rows (written, NOT applied: DC2 waits for the owner's approval). A parish holds hundreds of documents; every list reads
--               one parish's rows through IX_Document_List, the activity rows of one document or of the parish's documents in the period through
--               IX_DocumentActivity_DocumentTime. See Source/Tests/Database/Parish/phase-dc2-documents/db-test-914-documents-dc2.sql.
-- Depends on  : 909, 911, 914 (Parish.fn_DocumentPortalPage, Parish.fn_DocumentRecipient, the RemindDue column), 081_Parish_NotificationRequest.sql.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Document_Manage
    @ActionId           int,
    @ParishId           int,
    @UserId             int           = NULL,
    @Id                 int           = NULL,
    @CategoryId         int           = NULL,
    @Title              nvarchar(150) = NULL,
    @Description        nvarchar(500) = NULL,
    @AccessMode         tinyint       = NULL,
    @LinkUrl            nvarchar(500) = NULL,
    @Keywords           nvarchar(300) = NULL,
    @TagText            nvarchar(50)  = NULL,
    @TagDate            date          = NULL,
    @IsFeatured         bit           = NULL,
    @PublishFrom        date          = NULL,
    @ExpireOn           date          = NULL,
    @ShowDescription    bit           = 1,
    @ShowFileType       bit           = 1,
    @ShowFileSize       bit           = 1,
    @ShowUpdatedDate    bit           = 1,
    @ShowLanguage       bit           = 1,
    @ShowUploadedBy     bit           = 0,
    @ShowTag            bit           = 1,
    @Status             tinyint       = NULL,
    @LanguageId         int           = NULL,
    @OriginalFileName   nvarchar(260) = NULL,
    @StoredFileName     nvarchar(100) = NULL,
    @FileExtension      varchar(10)   = NULL,
    @ContentType        varchar(100)  = NULL,
    @SizeBytes          int           = NULL,
    @FileId             int           = NULL,
    @RemindDue          bit           = 0,
    @NotifyParishioners bit           = 0,
    @NotifyTitle        nvarchar(200) = NULL,
    @ActivityType       tinyint       = NULL,
    @StartDate          date          = NULL,
    @EndDate            date          = NULL,
    @PageNumber         int           = 1,
    @PageSize           int           = 10,
    @Search             nvarchar(100) = NULL,
    @SortBy             nvarchar(50)  = NULL,
    @SortDescending     bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MaxFeatured int = 4, @LinkMode tinyint = 3, @ViewOnlyMode tinyint = 1, @Published tinyint = 2, @Draft tinyint = 1, @Preview tinyint = 1, @Download tinyint = 2;
    DECLARE @MemberRoleId int = 10, @ExpiringDays int = 30, @CenterLink nvarchar(200) = N'/documents', @Today date = CAST(SYSDATETIME() AS date);
    DECLARE @Notified int = 0;

    SET @Title = NULLIF(LTRIM(RTRIM(@Title)), N'');
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @LinkUrl = CASE WHEN @AccessMode = 3 THEN NULLIF(LTRIM(RTRIM(@LinkUrl)), N'') END;
    SET @Keywords = NULLIF(LTRIM(RTRIM(@Keywords)), N'');
    SET @TagText = NULLIF(LTRIM(RTRIM(@TagText)), N'');
    SET @TagDate = CASE WHEN @TagText IS NULL THEN NULL ELSE @TagDate END;
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @NotifyTitle = NULLIF(LTRIM(RTRIM(@NotifyTitle)), N'');

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM Parish.DocumentCategory WITH (UPDLOCK, HOLDLOCK)
                       WHERE Id = @CategoryId AND ParishId = @ParishId AND IsDeleted = 0 AND IsActive = 1)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -2 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        IF @StoredFileName IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Language WHERE Id = @LanguageId AND IsActive = 1)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -3 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        IF (@AccessMode = @LinkMode AND (@StoredFileName IS NOT NULL OR @LinkUrl IS NULL))
           OR (@AccessMode <> @LinkMode AND @StoredFileName IS NULL)
           OR (@AccessMode = @ViewOnlyMode AND @FileExtension NOT IN ('.pdf', '.jpg', '.png'))
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -6 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        IF @AccessMode = @LinkMode AND LEFT(@LinkUrl, 1) = N'/'
           AND NOT EXISTS (SELECT 1 FROM Parish.fn_DocumentPortalPage(@ParishId, @MemberRoleId) AS pp WHERE pp.RoutePath = @LinkUrl)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -8 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Document WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -99 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        IF @IsFeatured = 1 AND @Status = @Published
           AND (SELECT COUNT(1) FROM Parish.Document WITH (UPDLOCK, HOLDLOCK)
                WHERE ParishId = @ParishId AND Status = @Published AND IsFeatured = 1 AND IsDeleted = 0) >= @MaxFeatured
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -5 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        INSERT INTO Parish.Document (ParishId, CategoryId, Title, Description, AccessMode, LinkUrl, Keywords, TagText, TagDate, IsFeatured, Status, PublishFrom,
                                     ExpireOn, ShowDescription, ShowFileType, ShowFileSize, ShowUpdatedDate, ShowLanguage, ShowUploadedBy, ShowTag, RemindDue, CreatedBy)
        VALUES (@ParishId, @CategoryId, @Title, @Description, @AccessMode, @LinkUrl, @Keywords, @TagText, @TagDate, ISNULL(@IsFeatured, 0), ISNULL(@Status, 1),
                @PublishFrom, @ExpireOn, ISNULL(@ShowDescription, 1), ISNULL(@ShowFileType, 1), ISNULL(@ShowFileSize, 1), ISNULL(@ShowUpdatedDate, 1),
                ISNULL(@ShowLanguage, 1), ISNULL(@ShowUploadedBy, 0), ISNULL(@ShowTag, 1), ISNULL(@RemindDue, 0), @UserId);

        DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);

        IF @StoredFileName IS NOT NULL
            INSERT INTO Parish.DocumentFile (DocumentId, LanguageId, OriginalFileName, StoredFileName, FileExtension, ContentType, SizeBytes, CreatedBy)
            VALUES (@NewId, @LanguageId, @OriginalFileName, @StoredFileName, @FileExtension, @ContentType, @SizeBytes, @UserId);

        -- Section 9: the optional notification of a document published and live today, once, in the same transaction.
        IF ISNULL(@NotifyParishioners, 0) = 1 AND @Status = @Published AND @NotifyTitle IS NOT NULL
           AND (@PublishFrom IS NULL OR @PublishFrom <= @Today) AND (@ExpireOn IS NULL OR @ExpireOn >= @Today)
        BEGIN
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT @ParishId, r.UserId, @UserId, @NotifyTitle, @Title, @CenterLink
            FROM Parish.fn_DocumentRecipient(@ParishId) AS r
            WHERE r.UserId <> ISNULL(@UserId, 0);
            SET @Notified = @@ROWCOUNT;
        END

        COMMIT TRANSACTION;
        SELECT @NewId AS Result, @Notified AS NotifiedCount;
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

        IF @AccessMode = @LinkMode AND LEFT(@LinkUrl, 1) = N'/'
           AND NOT EXISTS (SELECT 1 FROM Parish.fn_DocumentPortalPage(@ParishId, @MemberRoleId) AS pp WHERE pp.RoutePath = @LinkUrl)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -8 AS Result;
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
            ShowTag = ISNULL(@ShowTag, 1), RemindDue = ISNULL(@RemindDue, 0), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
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
               d.ShowFileSize, d.ShowUpdatedDate, d.ShowLanguage, d.ShowUploadedBy, d.ShowTag, d.RemindDue,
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
        DECLARE @Featured bit, @CurrentStatus tinyint, @DocTitle nvarchar(150), @DocPublishFrom date, @DocExpireOn date, @CategoryLive bit;

        BEGIN TRANSACTION;

        SELECT @Featured = d.IsFeatured, @CurrentStatus = d.Status, @DocTitle = d.Title, @DocPublishFrom = d.PublishFrom, @DocExpireOn = d.ExpireOn,
               @CategoryLive = CASE WHEN c.IsActive = 1 AND c.IsDeleted = 0 THEN 1 ELSE 0 END
        FROM Parish.Document AS d WITH (UPDLOCK, HOLDLOCK)
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
        WHERE d.Id = @Id AND d.ParishId = @ParishId AND d.IsDeleted = 0;

        IF @Featured IS NULL
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT 0 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        IF @Status = @Published AND @Featured = 1
           AND (SELECT COUNT(1) FROM Parish.Document WITH (UPDLOCK, HOLDLOCK)
                WHERE ParishId = @ParishId AND Status = @Published AND IsFeatured = 1 AND IsDeleted = 0 AND Id <> @Id) >= @MaxFeatured
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -5 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        UPDATE Parish.Document SET Status = @Status, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

        -- Section 9: notify once, when a draft becomes published and is live today.
        IF ISNULL(@NotifyParishioners, 0) = 1 AND @Status = @Published AND @CurrentStatus = @Draft AND @NotifyTitle IS NOT NULL AND @CategoryLive = 1
           AND (@DocPublishFrom IS NULL OR @DocPublishFrom <= @Today) AND (@DocExpireOn IS NULL OR @DocExpireOn >= @Today)
        BEGIN
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT @ParishId, r.UserId, @UserId, @NotifyTitle, @DocTitle, @CenterLink
            FROM Parish.fn_DocumentRecipient(@ParishId) AS r
            WHERE r.UserId <> ISNULL(@UserId, 0);
            SET @Notified = @@ROWCOUNT;
        END

        COMMIT TRANSACTION;
        SELECT 1 AS Result, @Notified AS NotifiedCount;
        RETURN;
    END

    IF @ActionId = 9        -- stored file
    BEGIN
        SELECT f.StoredFileName, f.OriginalFileName, f.ContentType
        FROM Parish.DocumentFile AS f
             INNER JOIN Parish.Document AS d ON d.Id = f.DocumentId
        WHERE f.Id = @FileId AND f.DocumentId = @Id AND d.ParishId = @ParishId AND d.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 10       -- who previewed or downloaded one document
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Document WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
            RETURN;

        DECLARE @Acts TABLE (Id bigint NOT NULL PRIMARY KEY, UserName nvarchar(250) NOT NULL, ActivityType tinyint NOT NULL, CreatedAt datetime2(3) NOT NULL);

        INSERT INTO @Acts (Id, UserName, ActivityType, CreatedAt)
        SELECT a.Id, ISNULL(NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N''), N''), a.ActivityType, a.CreatedAt
        FROM Parish.DocumentActivity AS a
             INNER JOIN dbo.UserDetails AS u ON u.Id = a.UserId
        WHERE a.DocumentId = @Id
          AND (@ActivityType IS NULL OR a.ActivityType = @ActivityType)
          AND (@Search IS NULL OR u.FirstName LIKE N'%' + @Search + N'%' OR u.LastName LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);

        DECLARE @ActPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id bigint NOT NULL);
        INSERT INTO @ActPage (Id)
        SELECT x.Id
        FROM @Acts AS x
        ORDER BY CASE WHEN @SortBy = N'userName' AND @SortDescending = 0 THEN x.UserName END ASC,
                 CASE WHEN @SortBy = N'userName' AND @SortDescending = 1 THEN x.UserName END DESC,
                 CASE WHEN @SortBy = N'activityType' AND @SortDescending = 0 THEN x.ActivityType END ASC,
                 CASE WHEN @SortBy = N'activityType' AND @SortDescending = 1 THEN x.ActivityType END DESC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 0 THEN x.CreatedAt END ASC,
                 x.CreatedAt DESC, x.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id, a.UserId, x.UserName, a.ActivityType, l.Name AS LanguageName, a.CreatedAt
        FROM @ActPage AS pg
             INNER JOIN @Acts AS x ON x.Id = pg.Id
             INNER JOIN Parish.DocumentActivity AS a ON a.Id = pg.Id
             INNER JOIN Parish.DocumentFile AS f ON f.Id = a.DocumentFileId
             INNER JOIN dbo.Language AS l ON l.Id = f.LanguageId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Acts;
        RETURN;
    END

    IF @ActionId = 11       -- the portal pages a Link document may open (bounded: the menu rows)
    BEGIN
        SELECT pp.Id, pp.Title, pp.RoutePath
        FROM Parish.fn_DocumentPortalPage(@ParishId, @MemberRoleId) AS pp
        ORDER BY pp.Title, pp.Id;
        RETURN;
    END

    IF @ActionId = 12       -- activity report of a period
    BEGIN
        DECLARE @From datetime2(3) = CAST(@StartDate AS datetime2(3)), @To datetime2(3) = DATEADD(day, 1, CAST(@EndDate AS datetime2(3)));

        DECLARE @Report TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(150) NOT NULL, CategoryName nvarchar(100) NOT NULL, PreviewCount int NOT NULL,
                               DownloadCount int NOT NULL, UserCount int NOT NULL, LastActivityAt datetime2(3) NULL);

        INSERT INTO @Report (Id, Title, CategoryName, PreviewCount, DownloadCount, UserCount, LastActivityAt)
        SELECT d.Id, d.Title, c.Name, ISNULL(x.PreviewCount, 0), ISNULL(x.DownloadCount, 0), ISNULL(x.UserCount, 0), x.LastActivityAt
        FROM Parish.Document AS d
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
             OUTER APPLY (SELECT SUM(CASE WHEN a.ActivityType = @Preview THEN 1 ELSE 0 END) AS PreviewCount,
                                 SUM(CASE WHEN a.ActivityType = @Download THEN 1 ELSE 0 END) AS DownloadCount,
                                 COUNT(DISTINCT a.UserId) AS UserCount, MAX(a.CreatedAt) AS LastActivityAt
                          FROM Parish.DocumentActivity AS a
                          WHERE a.DocumentId = d.Id AND a.CreatedAt >= @From AND a.CreatedAt < @To) AS x
        WHERE d.ParishId = @ParishId AND d.IsDeleted = 0
          AND (@CategoryId IS NULL OR d.CategoryId = @CategoryId)
          AND (@Search IS NULL OR d.Title LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);

        DECLARE @ReportPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        INSERT INTO @ReportPage (Id)
        SELECT r.Id
        FROM @Report AS r
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN r.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN r.Title END DESC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 0 THEN r.CategoryName END ASC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 1 THEN r.CategoryName END DESC,
                 CASE WHEN @SortBy = N'downloads' AND @SortDescending = 0 THEN r.DownloadCount END ASC,
                 CASE WHEN @SortBy = N'downloads' AND @SortDescending = 1 THEN r.DownloadCount END DESC,
                 CASE WHEN @SortBy = N'users' AND @SortDescending = 0 THEN r.UserCount END ASC,
                 CASE WHEN @SortBy = N'users' AND @SortDescending = 1 THEN r.UserCount END DESC,
                 CASE WHEN @SortBy = N'lastActivity' AND @SortDescending = 0 THEN r.LastActivityAt END ASC,
                 CASE WHEN @SortBy = N'lastActivity' AND @SortDescending = 1 THEN r.LastActivityAt END DESC,
                 CASE WHEN @SortBy = N'previews' AND @SortDescending = 0 THEN r.PreviewCount END ASC,
                 r.PreviewCount DESC, r.Title ASC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.Title, r.CategoryName, d.Status, r.PreviewCount, r.DownloadCount, r.UserCount, r.LastActivityAt
        FROM @ReportPage AS pg
             INNER JOIN @Report AS r ON r.Id = pg.Id
             INNER JOIN Parish.Document AS d ON d.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Report;
        RETURN;
    END

    IF @ActionId = 13       -- documents expiring in the next 30 days
    BEGIN
        DECLARE @Until date = DATEADD(day, @ExpiringDays, @Today);

        DECLARE @Expiring TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(150) NOT NULL, ExpireOn date NOT NULL);

        INSERT INTO @Expiring (Id, Title, ExpireOn)
        SELECT d.Id, d.Title, d.ExpireOn
        FROM Parish.Document AS d
        WHERE d.ParishId = @ParishId AND d.Status = @Published AND d.IsDeleted = 0
          AND d.ExpireOn >= @Today AND d.ExpireOn <= @Until
          AND (@CategoryId IS NULL OR d.CategoryId = @CategoryId)
          AND (@Search IS NULL OR d.Title LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);

        DECLARE @ExpiringPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        INSERT INTO @ExpiringPage (Id)
        SELECT e.Id
        FROM @Expiring AS e
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN e.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN e.Title END DESC,
                 CASE WHEN @SortBy = N'expireOn' AND @SortDescending = 1 THEN e.ExpireOn END DESC,
                 e.ExpireOn ASC, e.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT d.Id, d.Title, c.Name AS CategoryName, d.Status, d.IsFeatured, d.ExpireOn, DATEDIFF(day, @Today, d.ExpireOn) AS DaysLeft
        FROM @ExpiringPage AS pg
             INNER JOIN Parish.Document AS d ON d.Id = pg.Id
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Expiring;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_Document_Manage: unknown ActionId.', 1;
END
GO
