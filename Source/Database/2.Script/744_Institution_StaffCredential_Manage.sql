-- =============================================================================================================
-- Script      : 744_Institution_StaffCredential_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN5 items IN5-3 / IN5-4 (Doc/Migration/Institution/README.md decisions IN29, IN30, section 5.5; phase decisions T2, T4, T6):
--               Institution.usp_StaffCredential_Manage, the Licences And Certifications and Catechist Certification tabs of Staff Details (feature 12) on
--               Institution.StaffCredential (741). CredentialKind 1 Licence, 2 Certification, 3 Catechist / Religion Teacher Certification; a type must be active and of the
--               record's kind or Other (Institution.CredentialType.CredentialKind NULL). The kind is fixed at insert (an update keeps it).
--               The institution (@InstitutionId) and the caller (@UserId) come from the token, never from the request; a staff row or record of another institution answers
--               0 (not found). @StaffId is any live staff row of the person here; the records belong to the person (PersonKey, T2).
--               Copies as 743: stored by the API under a server-chosen name; a replaced or removed copy and the copy of a deleted record are answered for the API to delete.
--               ExpiryStatus (computed, UTC date): 1 Valid (no expiry, or more than 90 days left), 2 Due Soon (today to today + 90 days), 3 Expired (before today).
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = insert (One)       @StaffId, @CredentialKind, @CredentialTypeId, Number, IssuedBy, Level, Hours, IssuedOn, ExpiresOn, Notes and the copy (or none). CreatedBy = @UserId.
--                          Result: the new Id; 0 the staff row is not found here; -6 the type is not active or not of the kind; -7 ExpiresOn before IssuedOn.
--   2 = update (Two)       @Id and the fields except the kind; a new copy (@FileName) replaces the old one, @RemoveFile = 1 clears it. UpdatedBy = @UserId.
--                          One row: Result (1 done, 0 not found, -6, -7) and FileName (the replaced or removed copy, or NULL).
--   3 = delete (Three)     @Id: soft delete. One row: Result (1, 0) and FileName.
--   4 = get by id (Four)   @Id: one row, the list columns plus Notes; none when not found.
--   5 = get list (Five)    @StaffId (the person), @CredentialKind (NULL every kind) and the paging parameters: one page (Id, CredentialKind, CredentialTypeId,
--                          CredentialTypeName, Number, IssuedBy, Level, Hours, IssuedOn, ExpiresOn, ExpiryStatus, OriginalFileName, ContentType, SizeBytes), then TotalCount.
--                          Search: prefix of the type name or the number. Sort whitelist type, number, issuedOn, expiresOn (default: the soonest expiry first, the
--                          non-expiring last); tie-breaker Id. A person keeps a few records, so the page is small; the paging is kept for the rule (0.28).
--   6 = file (Six)         @Id: one row FileName, OriginalFileName, ContentType of the copy; none when not found or without a copy.
--   7 = types (Seven)      the active types (Id, Name, CredentialKind), of @CredentialKind and Other when given, else all; SortOrder. Nine fixed rows (739).
--   Any other @ActionId: THROW 50001.
-- Indexes     : PK_InstitutionStaff, IX_InstitutionStaff_PersonKey (740), IX_StaffCredential_StaffId, PK_StaffCredential, PK_CredentialType.
-- Depends on  : 622, 739, 740, 739.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_StaffCredential_Manage
    @ActionId         int,
    @InstitutionId    int,
    @UserId           int           = NULL,
    @Id               int           = NULL,
    @StaffId          int           = NULL,
    @CredentialKind   tinyint       = NULL,
    @CredentialTypeId int           = NULL,
    @Number           nvarchar(50)  = NULL,
    @IssuedBy         nvarchar(150) = NULL,
    @Level            nvarchar(50)  = NULL,
    @Hours            decimal(6, 1) = NULL,
    @IssuedOn         date          = NULL,
    @ExpiresOn        date          = NULL,
    @Notes            nvarchar(500) = NULL,
    @FileName         nvarchar(255) = NULL,
    @OriginalFileName nvarchar(255) = NULL,
    @ContentType      nvarchar(100) = NULL,
    @SizeBytes        int           = NULL,
    @RemoveFile       bit           = 0,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @Soon date = DATEADD(DAY, 90, @Today);
    DECLARE @Key nvarchar(260);
    DECLARE @Kind tinyint;
    DECLARE @CleanSearch nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @StaffId AND InstitutionId = @InstitutionId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @CredentialKind NOT IN (1, 2, 3)
           OR NOT EXISTS (SELECT 1 FROM Institution.CredentialType WHERE Id = @CredentialTypeId AND IsActive = 1 AND (CredentialKind IS NULL OR CredentialKind = @CredentialKind))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @ExpiresOn IS NOT NULL AND @IssuedOn IS NOT NULL AND @ExpiresOn < @IssuedOn
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        INSERT INTO Institution.StaffCredential (InstitutionId, StaffId, CredentialKind, CredentialTypeId, Number, IssuedBy, Level, Hours, IssuedOn, ExpiresOn, Notes,
                                                 FileName, OriginalFileName, ContentType, SizeBytes, CreatedBy)
        VALUES (@InstitutionId, @StaffId, @CredentialKind, @CredentialTypeId, NULLIF(LTRIM(RTRIM(@Number)), N''), NULLIF(LTRIM(RTRIM(@IssuedBy)), N''),
                NULLIF(LTRIM(RTRIM(@Level)), N''), @Hours, @IssuedOn, @ExpiresOn, NULLIF(LTRIM(RTRIM(@Notes)), N''), @FileName, @OriginalFileName, @ContentType,
                @SizeBytes, @UserId);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
    END
    ELSE IF @ActionId = 2   -- update; the kind is kept, the replaced or removed copy is answered
    BEGIN
        SELECT @Kind = CredentialKind FROM Institution.StaffCredential WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;
        IF @Kind IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Institution.CredentialType WHERE Id = @CredentialTypeId AND IsActive = 1 AND (CredentialKind IS NULL OR CredentialKind = @Kind))
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF @ExpiresOn IS NOT NULL AND @IssuedOn IS NOT NULL AND @ExpiresOn < @IssuedOn
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        DECLARE @Old TABLE (FileName nvarchar(255) NULL);

        UPDATE Institution.StaffCredential
        SET CredentialTypeId = @CredentialTypeId, Number = NULLIF(LTRIM(RTRIM(@Number)), N''), IssuedBy = NULLIF(LTRIM(RTRIM(@IssuedBy)), N''),
            Level = NULLIF(LTRIM(RTRIM(@Level)), N''), Hours = @Hours, IssuedOn = @IssuedOn, ExpiresOn = @ExpiresOn, Notes = NULLIF(LTRIM(RTRIM(@Notes)), N''),
            FileName = CASE WHEN @FileName IS NOT NULL THEN @FileName WHEN @RemoveFile = 1 THEN NULL ELSE FileName END,
            OriginalFileName = CASE WHEN @FileName IS NOT NULL THEN @OriginalFileName WHEN @RemoveFile = 1 THEN NULL ELSE OriginalFileName END,
            ContentType = CASE WHEN @FileName IS NOT NULL THEN @ContentType WHEN @RemoveFile = 1 THEN NULL ELSE ContentType END,
            SizeBytes = CASE WHEN @FileName IS NOT NULL THEN @SizeBytes WHEN @RemoveFile = 1 THEN NULL ELSE SizeBytes END,
            UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT CASE WHEN @FileName IS NOT NULL OR @RemoveFile = 1 THEN deleted.FileName END INTO @Old (FileName)
        WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Old)
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        ELSE
            SELECT 1 AS Result, FileName FROM @Old;
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        DECLARE @Deleted TABLE (FileName nvarchar(255) NULL);

        UPDATE Institution.StaffCredential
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
        SELECT c.Id, c.CredentialKind, c.CredentialTypeId, t.Name AS CredentialTypeName, c.Number, c.IssuedBy, c.Level, c.Hours, c.IssuedOn, c.ExpiresOn,
               CAST(CASE WHEN c.ExpiresOn < @Today THEN 3 WHEN c.ExpiresOn <= @Soon THEN 2 ELSE 1 END AS tinyint) AS ExpiryStatus,
               c.OriginalFileName, c.ContentType, c.SizeBytes, c.Notes
        FROM Institution.StaffCredential AS c
        INNER JOIN Institution.CredentialType AS t ON t.Id = c.CredentialTypeId
        WHERE c.Id = @Id AND c.InstitutionId = @InstitutionId AND c.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- the person's credentials: one page, then the total count
    BEGIN
        SELECT @Key = PersonKey FROM dbo.InstitutionStaff WHERE Id = @StaffId AND InstitutionId = @InstitutionId AND IsDeleted = 0;

        SELECT c.Id, c.CredentialKind, c.CredentialTypeId, t.Name AS CredentialTypeName, c.Number, c.IssuedBy, c.Level, c.Hours, c.IssuedOn, c.ExpiresOn,
               CAST(CASE WHEN c.ExpiresOn < @Today THEN 3 WHEN c.ExpiresOn <= @Soon THEN 2 ELSE 1 END AS tinyint) AS ExpiryStatus,
               c.OriginalFileName, c.ContentType, c.SizeBytes
        FROM dbo.InstitutionStaff AS s
        INNER JOIN Institution.StaffCredential AS c ON c.StaffId = s.Id AND c.IsDeleted = 0
        INNER JOIN Institution.CredentialType AS t ON t.Id = c.CredentialTypeId
        WHERE @Key IS NOT NULL AND s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0
          AND (@CredentialKind IS NULL OR c.CredentialKind = @CredentialKind)
          AND (@CleanSearch IS NULL OR t.Name LIKE @CleanSearch + N'%' OR c.Number LIKE @CleanSearch + N'%')
        ORDER BY CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.Name END DESC,
                 CASE WHEN @SortBy = N'number' AND @SortDescending = 0 THEN c.Number END ASC,
                 CASE WHEN @SortBy = N'number' AND @SortDescending = 1 THEN c.Number END DESC,
                 CASE WHEN @SortBy = N'issuedOn' AND @SortDescending = 0 THEN c.IssuedOn END ASC,
                 CASE WHEN @SortBy = N'issuedOn' AND @SortDescending = 1 THEN c.IssuedOn END DESC,
                 CASE WHEN @SortBy = N'expiresOn' AND @SortDescending = 1 THEN c.ExpiresOn END DESC,
                 CASE WHEN c.ExpiresOn IS NULL THEN 1 ELSE 0 END, c.ExpiresOn ASC, c.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.InstitutionStaff AS s
        INNER JOIN Institution.StaffCredential AS c ON c.StaffId = s.Id AND c.IsDeleted = 0
        INNER JOIN Institution.CredentialType AS t ON t.Id = c.CredentialTypeId
        WHERE @Key IS NOT NULL AND s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0
          AND (@CredentialKind IS NULL OR c.CredentialKind = @CredentialKind)
          AND (@CleanSearch IS NULL OR t.Name LIKE @CleanSearch + N'%' OR c.Number LIKE @CleanSearch + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- the copy of one record
    BEGIN
        SELECT FileName, OriginalFileName, ContentType
        FROM Institution.StaffCredential
        WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0 AND FileName IS NOT NULL;
    END
    ELSE IF @ActionId = 7   -- the active types
    BEGIN
        SELECT Id, Name, CredentialKind
        FROM Institution.CredentialType
        WHERE IsActive = 1 AND (@CredentialKind IS NULL OR CredentialKind IS NULL OR CredentialKind = @CredentialKind)
        ORDER BY SortOrder, Id;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
