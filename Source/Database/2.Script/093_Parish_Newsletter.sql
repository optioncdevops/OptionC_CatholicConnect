-- The newsletters of a parish (Doc/Migration/ParishPortal/MAPPING.md row 9.9, phase 9 step B, decision P57). Replaces [Parish].[GetNewsLetterDetails] (a
-- non-SARGable FORMAT over both dates, the by-id parameter ignored), [SaveNewsLetterDetails] (insert only although the dialog said "Edit") and
-- [DeleteNewsLetterDetails] (two result sets); the legacy file sat in the public wwwroot/Attachments/Newsletter under a name built from the client's file name.
--
-- Tables
--   Parish.Newsletter  one newsletter of the parish: the name (unique per parish among the live rows), DateFrom, DateTo (optional, not before DateFrom), the
--                      file: the client's file name (shown only), the server's file name under the service file folder (unique), the content type (PDF, JPEG or
--                      PNG, checked by the API on the bytes) and the size; soft delete, audit.
--
-- Parish.usp_Newsletter_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)   Result: the new Id, or 0 the parish is gone, -99 the name exists in the parish
--   2 = update (Two)                 one row: Result 1 and PreviousFileName (the replaced file the service deletes, NULL when the file is kept), or 0 (not a live
--                                    newsletter of the parish) / -99 (the row itself excluded); the file columns change only when @StoredFileName is given
--   3 = delete (Three)               soft delete (the file is kept with the row); Result: 1, 0
--   4 = get by id (Four)             the newsletter with its file name, type and size, or no row
--   5 = list (Five)                  one page (the newsletters whose DateFrom or DateTo falls in @FromDate..@ToDate when a range is given, else all; search: prefix of
--                                    the name; sort dateFrom (default, latest first) / name), then the count
--   6 = file (Six)                   the StoredFileName, OriginalFileName and ContentType of one live newsletter of the parish, or no row
-- Depends on: 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Newsletter_Name, UX_Newsletter_StoredFileName, IX_Newsletter_List, IX_Newsletter_DateTo.
-- Plan check (2026-11-13, one parish with 100,000 newsletters inserted and rolled back, check_093): page 1 (latest first) 3 reads plus 30 for the page rows and 656 for the total (518 ms with the first compile), a one-month range 91 + 30 + 1,324 (the OR of the two date columns scans for the count), a prefix search 415 + 30 + 5, page 5,000 by name 1,930 + 30 + 656.

IF OBJECT_ID(N'Parish.Newsletter', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Newsletter
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        ParishId         int           NOT NULL,
        Name             nvarchar(200) NOT NULL,
        DateFrom         date          NOT NULL,
        DateTo           date          NULL,
        OriginalFileName nvarchar(255) NOT NULL,
        StoredFileName   nvarchar(100) NOT NULL,
        ContentType      nvarchar(50)  NOT NULL,
        SizeBytes        int           NOT NULL,
        IsDeleted        bit           NOT NULL CONSTRAINT DF_Newsletter_IsDeleted DEFAULT (0),
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_Newsletter_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int           NULL,
        UpdatedAt        datetime2(3)  NULL,
        CONSTRAINT PK_Newsletter PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Newsletter_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_Newsletter_Dates CHECK (DateTo IS NULL OR DateTo >= DateFrom),
        CONSTRAINT CK_Newsletter_ContentType CHECK (ContentType IN (N'application/pdf', N'image/jpeg', N'image/png'))
    );
    CREATE UNIQUE INDEX UX_Newsletter_Name ON Parish.Newsletter (ParishId, Name) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Newsletter_StoredFileName ON Parish.Newsletter (StoredFileName);
    CREATE INDEX IX_Newsletter_List ON Parish.Newsletter (ParishId, DateFrom DESC, Id DESC) INCLUDE (Name, DateTo, OriginalFileName, ContentType, SizeBytes)
        WHERE IsDeleted = 0;
    CREATE INDEX IX_Newsletter_DateTo ON Parish.Newsletter (ParishId, DateTo) WHERE IsDeleted = 0 AND DateTo IS NOT NULL;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Newsletter_Manage
    @ActionId         int,
    @ParishId         int,
    @Id               int           = NULL,
    @Name             nvarchar(200) = NULL,
    @DateFrom         date          = NULL,
    @DateTo           date          = NULL,
    @OriginalFileName nvarchar(255) = NULL,
    @StoredFileName   nvarchar(100) = NULL,
    @ContentType      nvarchar(50)  = NULL,
    @SizeBytes        int           = NULL,
    @FromDate         date          = NULL,
    @ToDate           date          = NULL,
    @CreatedBy        int           = NULL,
    @UpdatedBy        int           = NULL,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Newsletter WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.Newsletter (ParishId, Name, DateFrom, DateTo, OriginalFileName, StoredFileName, ContentType, SizeBytes, CreatedBy)
        VALUES (@ParishId, @Name, @DateFrom, @DateTo, @OriginalFileName, @StoredFileName, @ContentType, @SizeBytes, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Previous nvarchar(100);
        SELECT @Previous = n.StoredFileName FROM Parish.Newsletter AS n WITH (UPDLOCK) WHERE n.Id = @Id AND n.ParishId = @ParishId AND n.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Newsletter WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            RETURN;
        END

        UPDATE Parish.Newsletter
        SET Name = @Name, DateFrom = @DateFrom, DateTo = @DateTo,
            OriginalFileName = COALESCE(@OriginalFileName, OriginalFileName), StoredFileName = COALESCE(@StoredFileName, StoredFileName),
            ContentType = COALESCE(@ContentType, ContentType), SizeBytes = COALESCE(@SizeBytes, SizeBytes),
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id;

        SELECT 1 AS Result, CASE WHEN @StoredFileName IS NULL THEN NULL ELSE @Previous END AS PreviousFileName;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Newsletter SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT n.Id, n.Name, n.DateFrom, n.DateTo, n.OriginalFileName, n.ContentType, n.SizeBytes
        FROM Parish.Newsletter AS n
        WHERE n.Id = @Id AND n.ParishId = @ParishId AND n.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT n.Id
        FROM Parish.Newsletter AS n
        WHERE n.ParishId = @ParishId AND n.IsDeleted = 0
          AND (@FromDate IS NULL OR (n.DateFrom >= @FromDate AND n.DateFrom <= @ToDate) OR (n.DateTo >= @FromDate AND n.DateTo <= @ToDate))
          AND (@Search IS NULL OR n.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN n.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN n.Name END DESC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN n.DateFrom END ASC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN n.Id END ASC,
                 n.DateFrom DESC, n.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT n.Id, n.Name, n.DateFrom, n.DateTo, n.OriginalFileName, n.ContentType, n.SizeBytes
        FROM @Page AS pg
             INNER JOIN Parish.Newsletter AS n ON n.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Newsletter AS n
        WHERE n.ParishId = @ParishId AND n.IsDeleted = 0
          AND (@FromDate IS NULL OR (n.DateFrom >= @FromDate AND n.DateFrom <= @ToDate) OR (n.DateTo >= @FromDate AND n.DateTo <= @ToDate))
          AND (@Search IS NULL OR n.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT n.StoredFileName, n.OriginalFileName, n.ContentType
        FROM Parish.Newsletter AS n
        WHERE n.Id = @Id AND n.ParishId = @ParishId AND n.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Newsletter_Manage: unknown @ActionId.', 1;
END
GO
