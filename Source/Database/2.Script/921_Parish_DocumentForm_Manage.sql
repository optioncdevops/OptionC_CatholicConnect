-- =============================================================================================================
-- Script      : 921_Parish_DocumentForm_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC3 (C): the online forms of the Document Library (menu Document Library, feature 320; the submissions page
--               /document-form-submissions is under the same feature, no new menu row). Only the Parish Admin and the Pastor reach it (the API checks the
--               role, decision D1); the parish and the user are the token's. The parishioners fill the forms in through usp_DocumentCenter_Manage
--               (actions 8 to 10, script 920).
-- Objects     :
--   Parish.usp_DocumentForm_Manage   @ActionId in ascending order with no gaps (DefaultNumber One to Six; any other value: THROW 50001). A feature procedure
--   whose ActionIds do not follow the insert/update/delete/get/list meaning of the Manage default (a known deviation, as usp_DocumentCenter_Manage).
--   Results (one row Result) use DocumentFormStatus: 1 done, 0 not found, -2 a field that is not a field of the form, -3 the type of a field that has
--   answers cannot change, -4 more than 40 active fields, -11 a published form left without an active field.
--     1 save fields  the whole form of an Online Form document (@Id, AccessMode 4, of the parish, not deleted) from @Fields: a row with Id updates that
--                    field (the type only while it has no answer), a row without Id adds a field; a field of the form missing from @Fields is deleted
--                    when it has no answer, else deactivated (its answers stay). One row Result.
--     2 review       marks one submission (@Id) of the parish Reviewed (Status 2, ReviewedBy, ReviewedAt); reviewing a reviewed one changes nothing.
--                    One row Result: 1, or 0 no such submission of the parish.
--     3 form         an Online Form document of the parish: one row (Id, Title, Status), then every field (Id, Label, FieldType, IsRequired, OptionsJson,
--                    HelpText, SortOrder, IsActive, HasAnswers) by SortOrder, Id. No result set: not an online form of the parish.
--     4 submission   one submission (@Id) of the parish: one row (Id, DocumentId, DocumentTitle, UserId, UserName, FamilyName, FamilyCode, SubmittedAt,
--                    Status, ReviewedByName, ReviewedAt), then the answers (FieldId, Label, FieldType, Value: NULL when not answered) of every field that
--                    is active or was answered, by SortOrder, Id. No result set: not a submission of the parish.
--     5 submissions  one page of the submissions of one online form (@Id) of the parish. Filter @Status; @Search: the user's first or last name, the
--                    family name or code contains it (LIKE wildcards escaped). Sort whitelist: submittedAt (the default and any other value: newest
--                    first unless @SortDescending = 0 and the key is given), userName, familyName, status; tie-breaker Id descending. One page (Id,
--                    UserId, UserName, FamilyName, FamilyCode, SubmittedAt, Status), then the total count. No result set: not a form of the parish.
--     6 export       the rows of the export of action 5 (same filters and sort; the API asks one page of at most the export limit): the form row (Id,
--                    Title); the columns (Id, Label, FieldType: every active field and every field with an answer, by SortOrder, Id); the submissions
--                    (Id, UserName, FamilyName, FamilyCode, SubmittedAt, Status); the total count; the answers of those submissions (SubmissionId,
--                    FieldId, Value). No result set: not a form of the parish.
-- Refusals   : checked before anything is written; a refusal ends its transaction with COMMIT (nest-safe for a caller's transaction); an error rolls
--               everything back (XACT_ABORT ON).
-- Indexes     : PK_Document (the form check), IX_DocumentFormField_Document, IX_DocumentFormAnswer_FieldId (HasAnswers, the type lock),
--               IX_DocumentFormSubmission_Document (the list and the export: a seek on one form), PK_DocumentFormAnswer (the answers of a submission).
-- Plan check  : not run at 100,000 rows (written, NOT applied: DC3 waits for the owner's approval). Every read is one form's rows through
--               IX_DocumentFormSubmission_Document; the export is capped by the API (ReportLimits.ExportRowsMax). See
--               Source/Tests/Database/Parish/phase-dc3-documents/db-test-918-documents-dc3.sql.
-- Depends on  : 909, 918 (the form tables and Parish.DocumentFormFieldType), 005_dbo_UserDetails.sql, 064_Parish_People.sql.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_DocumentForm_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @Status         tinyint       = NULL,
    @Fields         Parish.DocumentFormFieldType READONLY,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @FormMode tinyint = 4, @Published tinyint = 2, @New tinyint = 1, @Reviewed tinyint = 2, @MaxFields int = 40;

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN @Search IS NULL THEN NULL
                                                ELSE N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    IF @ActionId = 1        -- save the fields of a form
    BEGIN
        DECLARE @DocStatus tinyint;

        BEGIN TRANSACTION;

        SELECT @DocStatus = d.Status
        FROM Parish.Document AS d WITH (UPDLOCK, HOLDLOCK)
        WHERE d.Id = @Id AND d.ParishId = @ParishId AND d.IsDeleted = 0 AND d.AccessMode = @FormMode;

        IF @DocStatus IS NULL
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Fields AS x
                   WHERE x.Id IS NOT NULL
                     AND NOT EXISTS (SELECT 1 FROM Parish.DocumentFormField AS f WITH (UPDLOCK, HOLDLOCK) WHERE f.Id = x.Id AND f.DocumentId = @Id))
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1
                   FROM @Fields AS x
                        INNER JOIN Parish.DocumentFormField AS f ON f.Id = x.Id
                   WHERE f.FieldType <> x.FieldType AND EXISTS (SELECT 1 FROM Parish.DocumentFormAnswer AS a WHERE a.FieldId = f.Id))
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -3 AS Result;
            RETURN;
        END

        IF (SELECT COUNT(1) FROM @Fields WHERE IsActive = 1) > @MaxFields
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -4 AS Result;
            RETURN;
        END

        IF @DocStatus = @Published AND NOT EXISTS (SELECT 1 FROM @Fields WHERE IsActive = 1)
        BEGIN
            COMMIT TRANSACTION;     -- a refusal: nothing was written; ends the locks (nest-safe for a caller's transaction)
            SELECT -11 AS Result;
            RETURN;
        END

        UPDATE f
        SET Label = x.Label, FieldType = x.FieldType, IsRequired = x.IsRequired, Options = x.Options, HelpText = x.HelpText, SortOrder = x.SortOrder,
            IsActive = x.IsActive, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        FROM Parish.DocumentFormField AS f
             INNER JOIN @Fields AS x ON x.Id = f.Id;

        -- A field left out of the form: deleted while it has no answer, else deactivated (its answers stay).
        DELETE f
        FROM Parish.DocumentFormField AS f
        WHERE f.DocumentId = @Id
          AND NOT EXISTS (SELECT 1 FROM @Fields AS x WHERE x.Id = f.Id)
          AND NOT EXISTS (SELECT 1 FROM Parish.DocumentFormAnswer AS a WHERE a.FieldId = f.Id);

        UPDATE f
        SET IsActive = 0, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        FROM Parish.DocumentFormField AS f
        WHERE f.DocumentId = @Id AND f.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM @Fields AS x WHERE x.Id = f.Id);

        INSERT INTO Parish.DocumentFormField (DocumentId, Label, FieldType, IsRequired, Options, HelpText, SortOrder, IsActive, CreatedBy)
        SELECT @Id, x.Label, x.FieldType, x.IsRequired, x.Options, x.HelpText, x.SortOrder, x.IsActive, @UserId
        FROM @Fields AS x
        WHERE x.Id IS NULL
        ORDER BY x.RowNo;

        UPDATE Parish.Document SET UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 2        -- mark a submission reviewed
    BEGIN
        UPDATE Parish.DocumentFormSubmission
        SET Status = @Reviewed, ReviewedBy = @UserId, ReviewedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND Status = @New;

        SELECT CASE WHEN EXISTS (SELECT 1 FROM Parish.DocumentFormSubmission WHERE Id = @Id AND ParishId = @ParishId) THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 3        -- the fields of a form
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Document WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0 AND AccessMode = @FormMode)
            RETURN;

        SELECT d.Id, d.Title, d.Status FROM Parish.Document AS d WHERE d.Id = @Id;

        SELECT f.Id, f.Label, f.FieldType, f.IsRequired, f.Options AS OptionsJson, f.HelpText, f.SortOrder, f.IsActive,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.DocumentFormAnswer AS a WHERE a.FieldId = f.Id) THEN 1 ELSE 0 END AS bit) AS HasAnswers
        FROM Parish.DocumentFormField AS f
        WHERE f.DocumentId = @Id
        ORDER BY f.SortOrder, f.Id;
        RETURN;
    END

    IF @ActionId = 4        -- one submission
    BEGIN
        DECLARE @SubDocumentId int = (SELECT DocumentId FROM Parish.DocumentFormSubmission WHERE Id = @Id AND ParishId = @ParishId);

        IF @SubDocumentId IS NULL
            RETURN;

        SELECT s.Id, s.DocumentId, d.Title AS DocumentTitle, s.UserId,
               ISNULL(NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N''), N'') AS UserName,
               fa.Name AS FamilyName, fa.Code AS FamilyCode, s.SubmittedAt, s.Status,
               NULLIF(LTRIM(RTRIM(CONCAT(r.FirstName, N' ', r.LastName))), N'') AS ReviewedByName, s.ReviewedAt
        FROM Parish.DocumentFormSubmission AS s
             INNER JOIN Parish.Document AS d ON d.Id = s.DocumentId
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
             LEFT JOIN Parish.Family AS fa ON fa.Id = s.FamilyId
             LEFT JOIN dbo.UserDetails AS r ON r.Id = s.ReviewedBy
        WHERE s.Id = @Id;

        SELECT f.Id AS FieldId, f.Label, f.FieldType, a.Value
        FROM Parish.DocumentFormField AS f
             LEFT JOIN Parish.DocumentFormAnswer AS a ON a.SubmissionId = @Id AND a.FieldId = f.Id
        WHERE f.DocumentId = @SubDocumentId AND (f.IsActive = 1 OR a.FieldId IS NOT NULL)
        ORDER BY f.SortOrder, f.Id;
        RETURN;
    END

    IF @ActionId IN (5, 6)  -- the submissions of a form (5 a page; 6 the export rows)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Document WHERE Id = @Id AND ParishId = @ParishId AND AccessMode = @FormMode)
            RETURN;

        DECLARE @Subs TABLE (Id int NOT NULL PRIMARY KEY, UserName nvarchar(250) NOT NULL, FamilyName nvarchar(100) NULL, FamilyCode nvarchar(20) NULL,
                             SubmittedAt datetime2(3) NOT NULL, Status tinyint NOT NULL);

        INSERT INTO @Subs (Id, UserName, FamilyName, FamilyCode, SubmittedAt, Status)
        SELECT s.Id, ISNULL(NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N''), N''), fa.Name, fa.Code, s.SubmittedAt, s.Status
        FROM Parish.DocumentFormSubmission AS s
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
             LEFT JOIN Parish.Family AS fa ON fa.Id = s.FamilyId
        WHERE s.DocumentId = @Id AND s.ParishId = @ParishId
          AND (@Status IS NULL OR s.Status = @Status)
          AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern
               OR fa.Name LIKE @SearchPattern OR fa.Code LIKE @SearchPattern)
        OPTION (RECOMPILE);

        DECLARE @SubPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        INSERT INTO @SubPage (Id)
        SELECT x.Id
        FROM @Subs AS x
        ORDER BY CASE WHEN @SortBy = N'userName' AND @SortDescending = 0 THEN x.UserName END ASC,
                 CASE WHEN @SortBy = N'userName' AND @SortDescending = 1 THEN x.UserName END DESC,
                 CASE WHEN @SortBy = N'familyName' AND @SortDescending = 0 THEN x.FamilyName END ASC,
                 CASE WHEN @SortBy = N'familyName' AND @SortDescending = 1 THEN x.FamilyName END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN x.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN x.Status END DESC,
                 CASE WHEN @SortBy = N'submittedAt' AND @SortDescending = 0 THEN x.SubmittedAt END ASC,
                 x.SubmittedAt DESC, x.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        IF @ActionId = 5
        BEGIN
            SELECT s.Id, s.UserId, x.UserName, x.FamilyName, x.FamilyCode, x.SubmittedAt, x.Status
            FROM @SubPage AS pg
                 INNER JOIN @Subs AS x ON x.Id = pg.Id
                 INNER JOIN Parish.DocumentFormSubmission AS s ON s.Id = pg.Id
            ORDER BY pg.RowNo;

            SELECT COUNT(1) AS TotalCount FROM @Subs;
            RETURN;
        END

        SELECT d.Id, d.Title FROM Parish.Document AS d WHERE d.Id = @Id;

        SELECT f.Id, f.Label, f.FieldType
        FROM Parish.DocumentFormField AS f
        WHERE f.DocumentId = @Id AND (f.IsActive = 1 OR EXISTS (SELECT 1 FROM Parish.DocumentFormAnswer AS a WHERE a.FieldId = f.Id))
        ORDER BY f.SortOrder, f.Id;

        SELECT x.Id, x.UserName, x.FamilyName, x.FamilyCode, x.SubmittedAt, x.Status
        FROM @SubPage AS pg
             INNER JOIN @Subs AS x ON x.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Subs;

        SELECT a.SubmissionId, a.FieldId, a.Value
        FROM @SubPage AS pg
             INNER JOIN Parish.DocumentFormAnswer AS a ON a.SubmissionId = pg.Id
        ORDER BY a.SubmissionId, a.FieldId;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_DocumentForm_Manage: unknown ActionId.', 1;
END
GO
