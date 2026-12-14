-- =============================================================================================================
-- Script      : 919_Parish_Document_Manage_DC3.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC3: re-creates Parish.usp_Document_Manage (scripts 911 and 915, menu Document Library, feature 320) with every
--               DC1 and DC2 action unchanged in number, parameters and result shape (columns are only added at the end of a row or as new result sets),
--               and adds the household-private documents (A), the personalised PDF forms (B) and the Online Form access mode 4 (C). Only the Parish Admin
--               and the Pastor reach it (the API checks the role, decision D1); the parish and the user are the token's.
-- Objects     :
--   Parish.usp_Document_Manage   @ActionId in ascending order with no gaps (DefaultNumber One to Fifteen; any other value: THROW 50001). New parameters:
--   @Audience (1 All Parishioners, the default; 2 Selected Families), @AudienceFamilyIds (Parish.IdType), @IsPersonalised (kept only for modes 1 and 2),
--   @FieldMap (Parish.DocumentFieldMapType). Results use DocumentSaveStatus as 915, plus -9 a Selected Families document without a family or with a
--   family that is not a live family of the parish, -10 a personalised document with a file that is not a PDF (or a field map of a document that is not
--   personalised or a file that is not a PDF), -11 an Online Form published without an active field.
--     1 insert       as 915; mode 4 takes no file and no link (-6); then -9, -10, -11 (a new online form has no field yet: it is saved as a draft);
--                    writes the audience families; the notification goes to Parish.fn_DocumentAudienceRecipient (only the chosen families' users for
--                    a Selected Families document). One row: Result, NotifiedCount.
--     2 update       as 915; -9, -10, -11 (a published online form keeps an active field); switching to mode 4 retires the current files (as Link);
--                    the audience families are replaced as a whole. One row: Result.
--     3 delete       as 915.
--     4 get by id    as 915; the document row adds Audience, IsPersonalised, SubmissionCount; two new result sets: the audience families (Id, Code,
--                    Name, by name) and the field maps of the current files (DocumentFileId, FieldName, DataKey).
--     5 list         as 915; each row adds Audience, IsPersonalised, SubmissionCount.
--     6 options      as 915; the access modes add 4 Online Form; two new result sets: the audiences (1, 2) and the form field types (1 to 9).
--     7 remove file  as 915.
--     8 set status   as 915, plus -11 (publishing an online form without an active field); the notification goes to fn_DocumentAudienceRecipient.
--     9 to 13        as 915.
--    14 families     (new) one page of the live, active families of the parish for the audience picker: Id, Code, Name, HeadName ("Last, First" of the
--                    head), MemberCount; @Search: the code or the name contains it (LIKE wildcards escaped); by name, then Id; then the total count.
--    15 field map    (new) replaces the field map of one current PDF file (@FileId) of a personalised document (@Id) of the parish with @FieldMap (an
--                    empty set clears it). One row Result: 1, 0 no such current file of a live document of the parish, -10 not personalised or not a PDF.
--                    The field names are checked against the PDF by the API before the call.
-- Refusals   : as 915 (COMMIT then the negative row, nest-safe for a caller's transaction; an error rolls everything back, XACT_ABORT ON).
-- Indexes     : as 915, plus PK_DocumentAudience (the audience rows of a document), PK_DocumentFieldMap, IX_DocumentFormField_Document (the active
--               field check), IX_DocumentFormSubmission_Document (SubmissionCount), IX_Family_List / PK_Family (the picker: one parish's families).
-- Plan check  : not run at 100,000 rows (written, NOT applied: DC3 waits for the owner's approval). The picker reads one parish's families (thousands at
--               most) paged in SQL; every other read stays on one parish's documents. See
--               Source/Tests/Database/Parish/phase-dc3-documents/db-test-918-documents-dc3.sql.
-- Depends on  : 909, 911, 914, 915, 918 (the columns, tables, types and Parish.fn_DocumentAudienceRecipient), 064_Parish_People.sql,
--               081_Parish_NotificationRequest.sql.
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
    @Audience           tinyint       = 1,
    @AudienceFamilyIds  Parish.IdType READONLY,
    @IsPersonalised     bit           = 0,
    @FieldMap           Parish.DocumentFieldMapType READONLY,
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
    DECLARE @DownloadMode tinyint = 2, @FormMode tinyint = 4, @AllParishioners tinyint = 1, @SelectedFamilies tinyint = 2, @PdfExtension varchar(10) = '.pdf';
    DECLARE @AudienceCount int = (SELECT COUNT(1) FROM @AudienceFamilyIds);

    SET @Audience = ISNULL(@Audience, @AllParishioners);
    SET @IsPersonalised = CASE WHEN @AccessMode IN (@ViewOnlyMode, @DownloadMode) THEN ISNULL(@IsPersonalised, 0) ELSE 0 END;

    SET @Title = NULLIF(LTRIM(RTRIM(@Title)), N'');
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @LinkUrl = CASE WHEN @AccessMode = 3 THEN NULLIF(LTRIM(RTRIM(@LinkUrl)), N'') END;
    SET @Keywords = NULLIF(LTRIM(RTRIM(@Keywords)), N'');
    SET @TagText = NULLIF(LTRIM(RTRIM(@TagText)), N'');
    SET @TagDate = CASE WHEN @TagText IS NULL THEN NULL ELSE @TagDate END;
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @NotifyTitle = NULLIF(LTRIM(RTRIM(@NotifyTitle)), N'');
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN @Search IS NULL THEN NULL
                                                ELSE N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
           OR (@AccessMode IN (@ViewOnlyMode, @DownloadMode) AND @StoredFileName IS NULL)
           OR (@AccessMode = @FormMode AND @StoredFileName IS NOT NULL)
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

        -- DC3: a Selected Families document names at least one live family of the parish.
        IF @Audience = @SelectedFamilies
           AND (@AudienceCount = 0
                OR EXISTS (SELECT 1 FROM @AudienceFamilyIds AS a
                           WHERE NOT EXISTS (SELECT 1 FROM Parish.Family AS f WHERE f.Id = a.Id AND f.ParishId = @ParishId AND f.IsDeleted = 0)))
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -9 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        -- DC3: a personalised document is a View Only or View And Download document of PDF files.
        IF @IsPersonalised = 1 AND @FileExtension <> @PdfExtension
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -10 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        -- DC3: an online form is published only with at least one active field (a new document has none yet).
        IF @AccessMode = @FormMode AND @Status = @Published
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -11 AS Result, 0 AS NotifiedCount;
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
                                     ExpireOn, ShowDescription, ShowFileType, ShowFileSize, ShowUpdatedDate, ShowLanguage, ShowUploadedBy, ShowTag, RemindDue, Audience,
                                     IsPersonalised, CreatedBy)
        VALUES (@ParishId, @CategoryId, @Title, @Description, @AccessMode, @LinkUrl, @Keywords, @TagText, @TagDate, ISNULL(@IsFeatured, 0), ISNULL(@Status, 1),
                @PublishFrom, @ExpireOn, ISNULL(@ShowDescription, 1), ISNULL(@ShowFileType, 1), ISNULL(@ShowFileSize, 1), ISNULL(@ShowUpdatedDate, 1),
                ISNULL(@ShowLanguage, 1), ISNULL(@ShowUploadedBy, 0), ISNULL(@ShowTag, 1), ISNULL(@RemindDue, 0), @Audience, @IsPersonalised, @UserId);

        DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);

        IF @StoredFileName IS NOT NULL
            INSERT INTO Parish.DocumentFile (DocumentId, LanguageId, OriginalFileName, StoredFileName, FileExtension, ContentType, SizeBytes, CreatedBy)
            VALUES (@NewId, @LanguageId, @OriginalFileName, @StoredFileName, @FileExtension, @ContentType, @SizeBytes, @UserId);

        IF @Audience = @SelectedFamilies
            INSERT INTO Parish.DocumentAudience (DocumentId, FamilyId, CreatedBy)
            SELECT @NewId, a.Id, @UserId FROM @AudienceFamilyIds AS a;

        -- Section 9: the optional notification of a document published and live today, once, in the same transaction.
        IF ISNULL(@NotifyParishioners, 0) = 1 AND @Status = @Published AND @NotifyTitle IS NOT NULL
           AND (@PublishFrom IS NULL OR @PublishFrom <= @Today) AND (@ExpireOn IS NULL OR @ExpireOn >= @Today)
        BEGIN
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT @ParishId, r.UserId, @UserId, @NotifyTitle, @Title, @CenterLink
            FROM Parish.fn_DocumentAudienceRecipient(@ParishId, @NewId) AS r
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
           OR (@AccessMode IN (@ViewOnlyMode, @DownloadMode) AND @KeptFiles + CASE WHEN @StoredFileName IS NULL THEN 0 ELSE 1 END = 0)
           OR (@AccessMode = @FormMode AND @StoredFileName IS NOT NULL)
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

        -- DC3: a Selected Families document names at least one live family of the parish.
        IF @Audience = @SelectedFamilies
           AND (@AudienceCount = 0
                OR EXISTS (SELECT 1 FROM @AudienceFamilyIds AS a
                           WHERE NOT EXISTS (SELECT 1 FROM Parish.Family AS f WHERE f.Id = a.Id AND f.ParishId = @ParishId AND f.IsDeleted = 0)))
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -9 AS Result;
            RETURN;
        END

        -- DC3: a personalised document keeps only PDF files (the new one and the current ones that stay).
        IF @IsPersonalised = 1
           AND ((@StoredFileName IS NOT NULL AND @FileExtension <> @PdfExtension)
                OR EXISTS (SELECT 1 FROM Parish.DocumentFile
                           WHERE DocumentId = @Id AND IsCurrent = 1 AND (@StoredFileName IS NULL OR LanguageId <> @LanguageId) AND FileExtension <> @PdfExtension))
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -10 AS Result;
            RETURN;
        END

        -- DC3: a published online form keeps at least one active field.
        IF @AccessMode = @FormMode AND @OldStatus = @Published
           AND NOT EXISTS (SELECT 1 FROM Parish.DocumentFormField WHERE DocumentId = @Id AND IsActive = 1)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -11 AS Result;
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
            ShowTag = ISNULL(@ShowTag, 1), RemindDue = ISNULL(@RemindDue, 0), Audience = @Audience, IsPersonalised = @IsPersonalised,
            UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id;

        -- A Link document and an Online Form have no file; a new file retires the current file of its language.
        UPDATE Parish.DocumentFile
        SET IsCurrent = 0, RemovedBy = @UserId, RemovedAt = SYSUTCDATETIME()
        WHERE DocumentId = @Id AND IsCurrent = 1
          AND (@AccessMode IN (@LinkMode, @FormMode) OR (@StoredFileName IS NOT NULL AND LanguageId = @LanguageId));

        -- DC3: the families of the audience are replaced as a whole (none for All Parishioners).
        DELETE FROM Parish.DocumentAudience
        WHERE DocumentId = @Id AND (@Audience = @AllParishioners OR FamilyId NOT IN (SELECT a.Id FROM @AudienceFamilyIds AS a));

        IF @Audience = @SelectedFamilies
            INSERT INTO Parish.DocumentAudience (DocumentId, FamilyId, CreatedBy)
            SELECT @Id, a.Id, @UserId
            FROM @AudienceFamilyIds AS a
            WHERE NOT EXISTS (SELECT 1 FROM Parish.DocumentAudience AS x WHERE x.DocumentId = @Id AND x.FamilyId = a.Id);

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
               NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N'') AS CreatedByName, d.Audience, d.IsPersonalised,
               (SELECT COUNT(1) FROM Parish.DocumentFormSubmission AS s WHERE s.DocumentId = d.Id) AS SubmissionCount
        FROM Parish.Document AS d
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = d.CreatedBy
        WHERE d.Id = @Id;

        SELECT f.Id, f.LanguageId, l.Name AS LanguageName, f.OriginalFileName, f.FileExtension, f.SizeBytes, f.CreatedAt
        FROM Parish.DocumentFile AS f
             INNER JOIN dbo.Language AS l ON l.Id = f.LanguageId
        WHERE f.DocumentId = @Id AND f.IsCurrent = 1
        ORDER BY f.LanguageId;

        SELECT fa.Id, fa.Code, fa.Name
        FROM Parish.DocumentAudience AS da
             INNER JOIN Parish.Family AS fa ON fa.Id = da.FamilyId
        WHERE da.DocumentId = @Id
        ORDER BY fa.Name, fa.Id;

        SELECT m.DocumentFileId, m.FieldName, m.DataKey
        FROM Parish.DocumentFieldMap AS m
             INNER JOIN Parish.DocumentFile AS f ON f.Id = m.DocumentFileId
        WHERE f.DocumentId = @Id AND f.IsCurrent = 1
        ORDER BY m.DocumentFileId, m.FieldName;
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
               (SELECT COUNT(1) FROM Parish.DocumentFile AS f WHERE f.DocumentId = d.Id AND f.IsCurrent = 1) AS FileCount,
               d.Audience, d.IsPersonalised,
               (SELECT COUNT(1) FROM Parish.DocumentFormSubmission AS s WHERE s.DocumentId = d.Id) AS SubmissionCount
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

        SELECT v.Id, v.Name FROM (VALUES (1, N'View Only'), (2, N'View And Download'), (3, N'Link'), (4, N'Online Form')) AS v (Id, Name) ORDER BY v.Id;

        SELECT v.Id, v.Name FROM (VALUES (1, N'Draft'), (2, N'Published')) AS v (Id, Name) ORDER BY v.Id;

        SELECT v.Id, v.Name FROM (VALUES (1, N'All Parishioners'), (2, N'Selected Families')) AS v (Id, Name) ORDER BY v.Id;

        SELECT v.Id, v.Name
        FROM (VALUES (1, N'Text'), (2, N'Long Text'), (3, N'Number'), (4, N'Date'), (5, N'Email'), (6, N'Phone'), (7, N'Single Choice'),
                     (8, N'Multiple Choice'), (9, N'Yes/No')) AS v (Id, Name)
        ORDER BY v.Id;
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
        DECLARE @Featured bit, @CurrentStatus tinyint, @DocTitle nvarchar(150), @DocPublishFrom date, @DocExpireOn date, @CategoryLive bit, @DocMode tinyint;

        BEGIN TRANSACTION;

        SELECT @Featured = d.IsFeatured, @CurrentStatus = d.Status, @DocTitle = d.Title, @DocPublishFrom = d.PublishFrom, @DocExpireOn = d.ExpireOn, @DocMode = d.AccessMode,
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

        -- DC3: an online form is published only with at least one active field.
        IF @Status = @Published AND @DocMode = @FormMode AND NOT EXISTS (SELECT 1 FROM Parish.DocumentFormField WHERE DocumentId = @Id AND IsActive = 1)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -11 AS Result, 0 AS NotifiedCount;
            RETURN;
        END

        UPDATE Parish.Document SET Status = @Status, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

        -- Section 9: notify once, when a draft becomes published and is live today.
        IF ISNULL(@NotifyParishioners, 0) = 1 AND @Status = @Published AND @CurrentStatus = @Draft AND @NotifyTitle IS NOT NULL AND @CategoryLive = 1
           AND (@DocPublishFrom IS NULL OR @DocPublishFrom <= @Today) AND (@DocExpireOn IS NULL OR @DocExpireOn >= @Today)
        BEGIN
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT @ParishId, r.UserId, @UserId, @NotifyTitle, @DocTitle, @CenterLink
            FROM Parish.fn_DocumentAudienceRecipient(@ParishId, @Id) AS r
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
    END

    IF @ActionId = 14       -- DC3: the families of the parish for the audience picker
    BEGIN
        SELECT f.Id, f.Code, f.Name,
               CASE WHEN fh.Id IS NOT NULL AND fh.IsDeleted = 0 AND fh.FamilyId = f.Id THEN LTRIM(RTRIM(fh.LastName + N', ' + fh.FirstName)) END AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS fh ON fh.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND f.IsActive = 1
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
        ORDER BY f.Name, f.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND f.IsActive = 1
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 15       -- DC3: save the field map of one current PDF file of a personalised document
    BEGIN
        DECLARE @MapPersonalised bit, @MapExtension varchar(10);

        BEGIN TRANSACTION;

        SELECT @MapPersonalised = d.IsPersonalised, @MapExtension = f.FileExtension
        FROM Parish.Document AS d WITH (UPDLOCK, HOLDLOCK)
             INNER JOIN Parish.DocumentFile AS f ON f.DocumentId = d.Id
        WHERE d.Id = @Id AND d.ParishId = @ParishId AND d.IsDeleted = 0 AND f.Id = @FileId AND f.IsCurrent = 1;

        IF @MapPersonalised IS NULL
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MapPersonalised = 0 OR @MapExtension <> @PdfExtension
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -10 AS Result;
            RETURN;
        END

        DELETE FROM Parish.DocumentFieldMap WHERE DocumentFileId = @FileId;

        INSERT INTO Parish.DocumentFieldMap (DocumentFileId, FieldName, DataKey, CreatedBy)
        SELECT @FileId, m.FieldName, m.DataKey, @UserId FROM @FieldMap AS m;

        UPDATE Parish.Document SET UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_Document_Manage: unknown ActionId.', 1;
END
GO
