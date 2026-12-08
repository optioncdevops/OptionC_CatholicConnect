-- =============================================================================================================
-- Script      : 826_Institution_InstitutionDocument_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN3 (Doc/Migration/Institution/README.md sections 5.2 and 9, decision IN22, item IN3-3): Institution.usp_InstitutionDocument_Manage,
--               the Documents page of the Institution portal on dbo.InstitutionDocument (script 622: every column the page needs exists, so no table change).
--               The institution and the user come from the token (the API passes UserContextData.InstitutionId / UserId), never from the request; a document of
--               another institution answers "not found". The file is stored by the API under a server-chosen name below the service's own
--               ApplicationFilePath:Doc_BasePath (PDF, JPEG or PNG up to 5 MB, checked by the API and by CK_InstitutionDocument_SizeBytes); the row keeps the stored
--               name, the client's name (shown only), the checked content type and the size. Delete is soft (IsDeleted = 1) and answers the stored name, which the API
--               then removes from the folder (backend 0.18: the service that owns the folder removes the file in the same operation).
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = insert (One)        DocumentTypeId, Title, DocumentDate (Issued On), ValidTo (Expires On), Notes, FileName, OriginalFileName, ContentType, SizeBytes; CreatedBy =
--                           @UserId. Result: the new Id, 0 institution not found, -6 type unknown or inactive, -7 ValidTo before DocumentDate.
--   2 = update (Two)        the described fields of @Id (DocumentTypeId, Title, DocumentDate, ValidTo, Notes; the file is not replaced); UpdatedBy = @UserId.
--                           Result: 1 done, 0 not found, -6 type, -7 dates.
--   3 = delete (Three)      soft delete of @Id; UpdatedBy = @UserId. One row: Result (1 done, 0 not found) and FileName (the stored name, for the API to remove).
--   4 = get by id (Four)    one row: the list columns plus Notes; none when not found.
--   5 = list (Five)         one page, then TotalCount: Id, DocumentTypeId, DocumentTypeName, Title, DocumentDate, ValidTo, OriginalFileName, ContentType, SizeBytes,
--                           UploadedByName, UploadedAt. Filter @DocumentTypeId (NULL all); search: prefix of the title; sort whitelist type, title, documentDate,
--                           validTo, uploadedAt; default newest upload first; tie-breaker Id.
--   6 = file (Six)          one row: FileName, OriginalFileName, ContentType of @Id; none when not found.
--   7 = types (Seven)       the active document types (Id, Name), SortOrder: the Type select and filter. Six fixed rows.
--   Any other @ActionId: THROW 50001.
-- Indexes     : IX_InstitutionDocument_List (InstitutionId, DocumentDate) INCLUDE (DocumentTypeId, Title, ValidTo) WHERE IsDeleted = 0 (action 5: a seek on the
--               institution; an institution keeps tens of documents, so the key lookups for the file columns stay small), PK_InstitutionDocument (2, 3, 4, 6),
--               PK_UserDetails (the uploader's name), PK_InstitutionDocumentType.
-- Depends on  : 619 (dbo.InstitutionDocumentType), 620 (dbo.Institution), 622 (dbo.InstitutionDocument), 621 (schema Institution).
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_InstitutionDocument_Manage
    @ActionId         int,
    @InstitutionId    int,
    @UserId           int           = NULL,
    @Id               int           = NULL,
    @DocumentTypeId   int           = NULL,
    @Title            nvarchar(200) = NULL,
    @DocumentDate     date          = NULL,
    @ValidTo          date          = NULL,
    @Notes            nvarchar(500) = NULL,
    @FileName         nvarchar(255) = NULL,
    @OriginalFileName nvarchar(255) = NULL,
    @ContentType      nvarchar(100) = NULL,
    @SizeBytes        int           = NULL,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @CleanSearch nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId IN (1, 2)  -- the shared checks of a write
    BEGIN
        IF (@ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Institution WHERE Id = @InstitutionId AND IsDeleted = 0))
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionDocument WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionDocumentType WHERE Id = @DocumentTypeId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @ValidTo IS NOT NULL AND @DocumentDate IS NOT NULL AND @ValidTo < @DocumentDate
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        INSERT INTO dbo.InstitutionDocument (InstitutionId, DocumentTypeId, Title, DocumentDate, ValidTo, FileName, OriginalFileName, ContentType, SizeBytes, Notes, CreatedBy)
        VALUES (@InstitutionId, @DocumentTypeId, LTRIM(RTRIM(@Title)), @DocumentDate, @ValidTo, @FileName, @OriginalFileName, @ContentType, @SizeBytes,
                NULLIF(LTRIM(RTRIM(@Notes)), N''), @UserId);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
    END
    ELSE IF @ActionId = 2   -- update the described fields
    BEGIN
        UPDATE dbo.InstitutionDocument
        SET DocumentTypeId = @DocumentTypeId, Title = LTRIM(RTRIM(@Title)), DocumentDate = @DocumentDate, ValidTo = @ValidTo, Notes = NULLIF(LTRIM(RTRIM(@Notes)), N''),
            UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 3   -- delete (soft); the stored name is answered for the API to remove the file
    BEGIN
        DECLARE @Deleted TABLE (FileName nvarchar(255) NOT NULL);

        UPDATE dbo.InstitutionDocument
        SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT inserted.FileName INTO @Deleted (FileName)
        WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Deleted)
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        ELSE
            SELECT 1 AS Result, FileName FROM @Deleted;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT d.Id, d.DocumentTypeId, t.Name AS DocumentTypeName, d.Title, d.DocumentDate, d.ValidTo, d.OriginalFileName, d.ContentType, d.SizeBytes,
               LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) AS UploadedByName, d.CreatedAt AS UploadedAt, d.Notes
        FROM dbo.InstitutionDocument AS d
        INNER JOIN dbo.InstitutionDocumentType AS t ON t.Id = d.DocumentTypeId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = d.CreatedBy
        WHERE d.Id = @Id AND d.InstitutionId = @InstitutionId AND d.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        SELECT d.Id, d.DocumentTypeId, t.Name AS DocumentTypeName, d.Title, d.DocumentDate, d.ValidTo, d.OriginalFileName, d.ContentType, d.SizeBytes,
               LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) AS UploadedByName, d.CreatedAt AS UploadedAt
        FROM dbo.InstitutionDocument AS d
        INNER JOIN dbo.InstitutionDocumentType AS t ON t.Id = d.DocumentTypeId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = d.CreatedBy
        WHERE d.InstitutionId = @InstitutionId AND d.IsDeleted = 0
          AND (@DocumentTypeId IS NULL OR d.DocumentTypeId = @DocumentTypeId)
          AND (@CleanSearch IS NULL OR d.Title LIKE @CleanSearch + N'%')
        ORDER BY CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.SortOrder END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.SortOrder END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN d.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN d.Title END DESC,
                 CASE WHEN @SortBy = N'documentDate' AND @SortDescending = 0 THEN d.DocumentDate END ASC,
                 CASE WHEN @SortBy = N'documentDate' AND @SortDescending = 1 THEN d.DocumentDate END DESC,
                 CASE WHEN @SortBy = N'validTo' AND @SortDescending = 0 THEN d.ValidTo END ASC,
                 CASE WHEN @SortBy = N'validTo' AND @SortDescending = 1 THEN d.ValidTo END DESC,
                 CASE WHEN @SortBy = N'uploadedAt' AND @SortDescending = 0 THEN d.CreatedAt END ASC,
                 d.CreatedAt DESC, d.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.InstitutionDocument AS d
        WHERE d.InstitutionId = @InstitutionId AND d.IsDeleted = 0
          AND (@DocumentTypeId IS NULL OR d.DocumentTypeId = @DocumentTypeId)
          AND (@CleanSearch IS NULL OR d.Title LIKE @CleanSearch + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- the stored file of one document
    BEGIN
        SELECT FileName, OriginalFileName, ContentType
        FROM dbo.InstitutionDocument
        WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;
    END
    ELSE IF @ActionId = 7   -- the active document types
    BEGIN
        SELECT Id, Name
        FROM dbo.InstitutionDocumentType
        WHERE IsActive = 1
        ORDER BY SortOrder, Id;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
