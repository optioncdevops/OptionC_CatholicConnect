-- =============================================================================================================
-- Script      : 920_Parish_DocumentCenter_Manage_DC3.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC3: re-creates Parish.usp_DocumentCenter_Manage (scripts 912 and 916, menu Documents Center, feature 321, every
--               role Read Only, decision D2) with every DC1 and DC2 action unchanged in number and parameters, and adds: the audience rule of a
--               household-private document (A), the personalisation data of a pre-filled PDF (B) and the online forms (C). The parish and the user are
--               the token's. Live = as 916. Visible = live, and All Parishioners (Audience 1) or a Selected Families document (Audience 2) one of whose
--               families is the user's family (Parish.fn_DocumentUserFamily: the user's live, not archived member row of the parish whose family is live).
-- Objects     :
--   Parish.usp_DocumentCenter_Manage   @ActionId in ascending order with no gaps (DefaultNumber One to Eleven; any other value: THROW 50001). A
--   read-mostly feature procedure: its ActionIds do not follow the insert/update/delete/get/list meaning of the Manage default (known deviation, DC1).
--   New parameters: @Answers (Parish.DocumentFormAnswerType), @NotifyTitle (the staff notification title, from the API's catalog).
--     1 summary      as 916, on the visible documents only (counts, featured, languages, SavedCount); each document row adds IsPersonalised.
--     2 list         as 916, on the visible documents only; each document row adds IsPersonalised.
--     3 file         as 916 on a visible document; the row adds IsPersonalised (the last column, also on a refusal row); a new refusal -8 for an
--                    Online Form (no file). Result: 1, -6 Link, -7 View Only download, -8 Online Form; no row: not visible.
--     4 activity     as 916.
--     5 save         as 916, on a visible document only.
--     6 unsave       as 916.
--     7 my downloads as 916; CanDownloadAgain also needs the document to be visible to the user now.
--     8 form         (new) an Online Form (mode 4) visible to the user: one row (Id, Title, Description when shown), then its active fields (Id, Label,
--                    FieldType, IsRequired, OptionsJson (the JSON array), HelpText) by SortOrder, Id. No result set: not a visible online form.
--     9 submit       (new) stores one submission of a visible online form for @UserId with the user's family (NULL when none) and the answers of
--                    @Answers (blank answers are not stored), and notifies, in the same transaction, every active Parish Admin (role 1) and Pastor
--                    (role 6) of the parish and the parish's pastor (dbo.Parish.PastorId), but the submitter: Parish.Notification Title @NotifyTitle,
--                    Content the form title, LinkPath /document-form-submissions. Checks first (nothing written): 0 not a visible online form, -2 an
--                    answer of a field that is not an active field of the form, -5 a required active field without an answer. One row: Result (1 done),
--                    SubmissionId (0 on a refusal), NotifiedCount. Any number of submissions per user is allowed. The field type rules are checked by
--                    the API before the call.
--    10 my form submissions (new) the user's own submissions of forms of the parish: @Search (the form title contains it); sort newest (the default and
--                    any other value), title (honours @SortDescending); tie-breaker Id descending. One page (Id, DocumentId, Title, SubmittedAt, Status),
--                    then the total count.
--    11 personalisation (new) for a visible personalised document (@Id) and one of its current files (@FileId): the field map of the file (FieldName,
--                    DataKey), then at most one row of the user's own data (FirstName, LastName, DateOfBirth, Gender, Email, Mobile, FamilyName,
--                    FamilyCode, AddressLine, City, StateName, ZipCode, ParishName) from the member row of fn_DocumentUserFamily; no row when the user
--                    has no member in the parish (the API then serves the blank form). No result set: not a visible personalised document.
-- Indexes     : as 916, plus IX_DocumentAudience_FamilyId / PK_DocumentAudience (the audience check), UX_Member_UserId (the user's family),
--               IX_DocumentFormField_Document, IX_DocumentFormSubmission_User (action 10), PK_DocumentFieldMap, IX_UserDetails_ParishId (the staff).
-- Plan check  : not run at 100,000 rows (written, NOT applied: DC3 waits for the owner's approval). The audience check is one seek per document on
--               PK_DocumentAudience; the user's family one seek on UX_Member_UserId, once per call. See
--               Source/Tests/Database/Parish/phase-dc3-documents/db-test-918-documents-dc3.sql.
-- Depends on  : 909, 912, 914, 916, 918 (columns, tables, types, Parish.fn_DocumentUserFamily), 002_dbo_Reference.sql (dbo.State), 013_dbo_Parish.sql,
--               064_Parish_People.sql, 081_Parish_NotificationRequest.sql.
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
    @Answers        Parish.DocumentFormAnswerType READONLY,
    @NotifyTitle    nvarchar(200) = NULL,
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
    SET @NotifyTitle = NULLIF(LTRIM(RTRIM(@NotifyTitle)), N'');

    -- DC3: the audience rule. The user's family in the parish (NULL when none) and, for one document, whether it is visible to the user.
    DECLARE @FormMode tinyint = 4, @AllParishioners tinyint = 1, @AdminRoleId int = 1, @PastorRoleId int = 6, @StaffLink nvarchar(200) = N'/document-form-submissions';
    DECLARE @UserFamilyId int = (SELECT uf.FamilyId FROM Parish.fn_DocumentUserFamily(@ParishId, @UserId) AS uf);
    DECLARE @VisibleMode tinyint, @VisiblePersonalised bit, @VisibleTitle nvarchar(150);

    IF @ActionId IN (3, 5, 8, 9, 11)
        SELECT @VisibleMode = d.AccessMode, @VisiblePersonalised = d.IsPersonalised, @VisibleTitle = d.Title
        FROM Parish.Document AS d
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
        WHERE d.Id = @Id AND d.ParishId = @ParishId AND d.Status = @Published AND d.IsDeleted = 0
          AND c.IsActive = 1 AND c.IsDeleted = 0
          AND (d.PublishFrom IS NULL OR d.PublishFrom <= @Today)
          AND (d.ExpireOn IS NULL OR d.ExpireOn >= @Today)
          AND (d.Audience = @AllParishioners OR EXISTS (SELECT 1 FROM Parish.DocumentAudience AS da WHERE da.DocumentId = d.Id AND da.FamilyId = @UserFamilyId));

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
          AND (d.Audience = @AllParishioners OR EXISTS (SELECT 1 FROM Parish.DocumentAudience AS da WHERE da.DocumentId = d.Id AND da.FamilyId = @UserFamilyId))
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
               CAST(CASE WHEN s.DocumentId IS NULL THEN 0 ELSE 1 END AS bit) AS IsSaved, d.IsPersonalised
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
        IF @VisibleMode IS NULL
            RETURN;

        IF @VisibleMode IN (@LinkMode, @FormMode) OR (@VisibleMode = @ViewOnlyMode AND @ActivityType = @Download)
        BEGIN
            SELECT CASE WHEN @VisibleMode = @LinkMode THEN -6 WHEN @VisibleMode = @FormMode THEN -8 ELSE -7 END AS Result, @Id AS DocumentId, 0 AS FileId,
                   CAST(N'' AS nvarchar(100)) AS StoredFileName, CAST(N'' AS nvarchar(260)) AS OriginalFileName, CAST('' AS varchar(100)) AS ContentType,
                   CAST(0 AS bit) AS IsPersonalised;
            RETURN;
        END

        SELECT TOP (1) 1 AS Result, f.DocumentId, f.Id AS FileId, f.StoredFileName, f.OriginalFileName, f.ContentType, @VisiblePersonalised AS IsPersonalised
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
        IF @UserId IS NULL OR @VisibleMode IS NULL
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
                              AND (d.Audience = @AllParishioners
                                   OR EXISTS (SELECT 1 FROM Parish.DocumentAudience AS da WHERE da.DocumentId = d.Id AND da.FamilyId = @UserFamilyId))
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
    END

    IF @ActionId = 8        -- DC3: the online form to fill in
    BEGIN
        IF @VisibleMode IS NULL OR @VisibleMode <> @FormMode
            RETURN;

        SELECT d.Id, d.Title, CASE WHEN d.ShowDescription = 1 THEN d.Description END AS Description
        FROM Parish.Document AS d
        WHERE d.Id = @Id;

        SELECT f.Id, f.Label, f.FieldType, f.IsRequired, f.Options AS OptionsJson, f.HelpText
        FROM Parish.DocumentFormField AS f
        WHERE f.DocumentId = @Id AND f.IsActive = 1
        ORDER BY f.SortOrder, f.Id;
        RETURN;
    END

    IF @ActionId = 9        -- DC3: submit an online form
    BEGIN
        DECLARE @SubmissionId int = 0, @FormNotified int = 0;

        IF @UserId IS NULL OR @VisibleMode IS NULL OR @VisibleMode <> @FormMode
        BEGIN
            SELECT 0 AS Result, 0 AS SubmissionId, 0 AS NotifiedCount;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Answers AS a
                   WHERE NOT EXISTS (SELECT 1 FROM Parish.DocumentFormField AS f WHERE f.Id = a.FieldId AND f.DocumentId = @Id AND f.IsActive = 1))
        BEGIN
            SELECT -2 AS Result, 0 AS SubmissionId, 0 AS NotifiedCount;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.DocumentFormField AS f
                   WHERE f.DocumentId = @Id AND f.IsActive = 1 AND f.IsRequired = 1
                     AND NOT EXISTS (SELECT 1 FROM @Answers AS a WHERE a.FieldId = f.Id AND LTRIM(RTRIM(a.Value)) <> N''))
        BEGIN
            SELECT -5 AS Result, 0 AS SubmissionId, 0 AS NotifiedCount;
            RETURN;
        END

        BEGIN TRANSACTION;

        INSERT INTO Parish.DocumentFormSubmission (DocumentId, ParishId, UserId, FamilyId)
        VALUES (@Id, @ParishId, @UserId, @UserFamilyId);

        SET @SubmissionId = CAST(SCOPE_IDENTITY() AS int);

        INSERT INTO Parish.DocumentFormAnswer (SubmissionId, FieldId, Value)
        SELECT @SubmissionId, a.FieldId, LTRIM(RTRIM(a.Value))
        FROM @Answers AS a
        WHERE LTRIM(RTRIM(a.Value)) <> N'';

        IF @NotifyTitle IS NOT NULL
        BEGIN
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT @ParishId, st.UserId, @UserId, @NotifyTitle, @VisibleTitle, @StaffLink
            FROM (SELECT u.Id AS UserId
                  FROM dbo.UserDetails AS u
                  WHERE u.ParishId = @ParishId AND u.PrimaryRoleId IN (@AdminRoleId, @PastorRoleId) AND u.IsActive = 1 AND u.IsDeleted = 0
                  UNION
                  SELECT p.PastorId
                  FROM dbo.Parish AS p
                       INNER JOIN dbo.UserDetails AS pu ON pu.Id = p.PastorId AND pu.IsActive = 1 AND pu.IsDeleted = 0
                  WHERE p.Id = @ParishId) AS st
            WHERE st.UserId <> @UserId;
            SET @FormNotified = @@ROWCOUNT;
        END

        COMMIT TRANSACTION;
        SELECT 1 AS Result, @SubmissionId AS SubmissionId, @FormNotified AS NotifiedCount;
        RETURN;
    END

    IF @ActionId = 10       -- DC3: my form submissions
    BEGIN
        DECLARE @Subs TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(150) NOT NULL, SubmittedAt datetime2(3) NOT NULL);

        INSERT INTO @Subs (Id, Title, SubmittedAt)
        SELECT s.Id, d.Title, s.SubmittedAt
        FROM Parish.DocumentFormSubmission AS s
             INNER JOIN Parish.Document AS d ON d.Id = s.DocumentId
        WHERE s.UserId = @UserId AND s.ParishId = @ParishId
          AND (@Search IS NULL OR d.Title LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);

        DECLARE @SubPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        INSERT INTO @SubPage (Id)
        SELECT x.Id
        FROM @Subs AS x
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN x.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN x.Title END DESC,
                 x.SubmittedAt DESC, x.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT s.Id, s.DocumentId, x.Title, s.SubmittedAt, s.Status
        FROM @SubPage AS pg
             INNER JOIN @Subs AS x ON x.Id = pg.Id
             INNER JOIN Parish.DocumentFormSubmission AS s ON s.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Subs;
        RETURN;
    END

    IF @ActionId = 11       -- DC3: the personalisation data of one file of a personalised document
    BEGIN
        IF @VisibleMode IS NULL OR @VisiblePersonalised = 0
            RETURN;

        SELECT m.FieldName, m.DataKey
        FROM Parish.DocumentFieldMap AS m
             INNER JOIN Parish.DocumentFile AS f ON f.Id = m.DocumentFileId
        WHERE m.DocumentFileId = @FileId AND f.DocumentId = @Id AND f.IsCurrent = 1
        ORDER BY m.FieldName;

        SELECT mb.FirstName, mb.LastName, mb.DateOfBirth, mb.Gender, mb.Email, mb.Mobile, fa.Name AS FamilyName, fa.Code AS FamilyCode,
               NULLIF(LTRIM(RTRIM(CONCAT(fa.AddressLine1, N' ', fa.AddressLine2))), N'') AS AddressLine, fa.City, st.Name AS StateName, fa.ZipCode,
               p.Name AS ParishName
        FROM Parish.fn_DocumentUserFamily(@ParishId, @UserId) AS uf
             INNER JOIN Parish.Member AS mb ON mb.Id = uf.MemberId
             INNER JOIN Parish.Family AS fa ON fa.Id = uf.FamilyId
             INNER JOIN dbo.Parish AS p ON p.Id = @ParishId
             LEFT JOIN dbo.State AS st ON st.Id = fa.StateId;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_DocumentCenter_Manage: unknown ActionId.', 1;
END
GO
