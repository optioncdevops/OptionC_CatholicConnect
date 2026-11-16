-- The daily readings and the song library of a parish (Doc/Migration/ParishPortal/MAPPING.md rows 8.11 and 8.9, phase 8 step A). Replaces
-- [Parish].[ManageDailyReadingDetails] (the title unique across every parish, DR-1; reads and deletes by bare id on an anonymous controller, DR-2) and
-- [Parish].[GetSongLibraryDetails], [SaveSongLibraryDetails], [DeleteSongLibraryDetails], [SaveSongCategoryDetails] (heaps without keys; the usage flag computed
-- with SplitString over every schedule item's comma list).
--
-- Tables
--   Parish.DailyReading  one reading of the parish: the title (unique per parish among the live rows), the date, the book, the Bible verse, the reference, the
--                        content; soft delete, audit.
--   Parish.Song          one song of the parish: the category (Parish.SongCategory of the Data Acquisition page, script 058), the title (unique per parish among
--                        the live rows), the link (http or https), the lyrics; soft delete, audit. There is no song file (as in the legacy).
--
-- Parish.usp_DailyReading_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)   Result: the new Id, or 0 the parish is gone, -99 the title exists in the parish
--   2 = update (Two)                 Result: 1, 0 (not a live reading of the parish), -99 (the row itself excluded)
--   3 = delete (Three)               soft delete; Result: 1, 0
--   4 = get by id (Four)             the reading, or no row
--   5 = list (Five)                  one page (search: prefix of the title or the book; sort readingDate (default, latest first) / title / bookName), then the count
-- Parish.usp_Song_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (One)                 Result: the new Id, or 0 the parish is gone, -5 the category is not of the parish, -99 the title exists in the parish
--   2 = update (Two)                 Result: 1, 0 (not a live song of the parish), -5, -99 (the row itself excluded)
--   3 = delete (Three)               soft delete; Result: 1, 0 (the worship planner of step D adds -4 when a schedule item uses the song)
--   4 = get by id (Four)             the song with its category name, or no row
--   5 = list (Five)                  one page (search: prefix of the title; @CategoryId filters; sort title (default; unique among the live songs of the
--                                    parish, so it orders a page alone) / category), then the count
--   6 = options (Six)                the song categories of the parish (Id, Name)
--   7 = add category (Seven)         Result: the new category Id, or -99 the name exists in the parish (the inline "add category" of the song form)
-- Depends on: 058_Parish_SupportData.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_DailyReading_Title, IX_DailyReading_List, UX_Song_Title (also the title sort and search), IX_Song_CategoryId, UX_SongCategory_ParishId_Name.
-- Plan check (2026-11-13, one parish with 100,000 readings and 100,000 songs in two categories, inserted and rolled back): readings page 1 (latest first) 3
-- reads plus 30 for the page rows and 577 for the total (370 ms with the first compile), a prefix search 285 + 907 (the title-or-book search scans the list
-- index), page 5,000 by title 1,395 + 577; songs page 1 by title 3 + 30 + 551 (the first version kept the link in both indexes and read 1,202 pages), one
-- category with a prefix search 3 + 4 (31 ms), page 5,000 by category 556 + 551.

IF OBJECT_ID(N'Parish.DailyReading', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DailyReading
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        ParishId    int           NOT NULL,
        Title       nvarchar(50)  NOT NULL,
        ReadingDate date          NOT NULL,
        BookName    nvarchar(50)  NOT NULL,
        BibleVerse  nvarchar(15)  NOT NULL,
        Reference   nvarchar(50)  NULL,
        Content     nvarchar(max) NOT NULL,
        IsDeleted   bit           NOT NULL CONSTRAINT DF_DailyReading_IsDeleted DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_DailyReading_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_DailyReading PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_DailyReading_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_DailyReading_Title ON Parish.DailyReading (ParishId, Title) WHERE IsDeleted = 0;
    CREATE INDEX IX_DailyReading_List ON Parish.DailyReading (ParishId, ReadingDate DESC, Id DESC) INCLUDE (Title, BookName, BibleVerse) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.Song', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Song
    (
        Id         int            IDENTITY (1, 1) NOT NULL,
        ParishId   int            NOT NULL,
        CategoryId int            NOT NULL,
        Title      nvarchar(50)   NOT NULL,
        Link       nvarchar(1000) NOT NULL,
        Lyrics     nvarchar(max)  NULL,
        IsDeleted  bit            NOT NULL CONSTRAINT DF_Song_IsDeleted DEFAULT (0),
        CreatedBy  int            NULL,
        CreatedAt  datetime2(3)   NOT NULL CONSTRAINT DF_Song_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy  int            NULL,
        UpdatedAt  datetime2(3)   NULL,
        CONSTRAINT PK_Song PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Song_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Song_SongCategory FOREIGN KEY (CategoryId) REFERENCES Parish.SongCategory (Id)
    );
END
GO

-- Narrow keys: the link (1,000 characters) is read only for the rows of a page. The first version of this script on the development database had the link in
-- both indexes and a page-1 scan of 1,202 pages; it is replaced here.
IF EXISTS (SELECT 1 FROM sys.index_columns AS ic INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
           WHERE ic.object_id = OBJECT_ID(N'Parish.Song') AND c.name = N'Link')
BEGIN
    DROP INDEX IF EXISTS UX_Song_Title ON Parish.Song;
    DROP INDEX IF EXISTS IX_Song_CategoryId ON Parish.Song;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Song_Title' AND object_id = OBJECT_ID(N'Parish.Song'))
BEGIN
    CREATE UNIQUE INDEX UX_Song_Title ON Parish.Song (ParishId, Title) INCLUDE (CategoryId) WHERE IsDeleted = 0;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Song_CategoryId' AND object_id = OBJECT_ID(N'Parish.Song'))
BEGIN
    CREATE INDEX IX_Song_CategoryId ON Parish.Song (CategoryId, Title) INCLUDE (ParishId) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_DailyReading_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int           = NULL,
    @Title          nvarchar(50)  = NULL,
    @ReadingDate    date          = NULL,
    @BookName       nvarchar(50)  = NULL,
    @BibleVerse     nvarchar(15)  = NULL,
    @Reference      nvarchar(50)  = NULL,
    @Content        nvarchar(max) = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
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

        IF EXISTS (SELECT 1 FROM Parish.DailyReading WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.DailyReading (ParishId, Title, ReadingDate, BookName, BibleVerse, Reference, Content, CreatedBy)
        VALUES (@ParishId, @Title, @ReadingDate, @BookName, @BibleVerse, @Reference, @Content, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.DailyReading WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.DailyReading WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        UPDATE Parish.DailyReading
        SET Title = @Title, ReadingDate = @ReadingDate, BookName = @BookName, BibleVerse = @BibleVerse, Reference = @Reference, Content = @Content,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.DailyReading SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT r.Id, r.Title, r.ReadingDate, r.BookName, r.BibleVerse, r.Reference, r.Content
        FROM Parish.DailyReading AS r
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.DailyReading AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Search IS NULL OR r.Title LIKE @Search + N'%' OR r.BookName LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN r.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN r.Title END DESC,
                 CASE WHEN @SortBy = N'bookName' AND @SortDescending = 0 THEN r.BookName END ASC,
                 CASE WHEN @SortBy = N'bookName' AND @SortDescending = 1 THEN r.BookName END DESC,
                 CASE WHEN @SortBy = N'readingDate' AND @SortDescending = 0 THEN r.ReadingDate END ASC,
                 r.ReadingDate DESC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.Title, r.ReadingDate, r.BookName, r.BibleVerse, r.Reference
        FROM @Page AS pg
             INNER JOIN Parish.DailyReading AS r ON r.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.DailyReading AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Search IS NULL OR r.Title LIKE @Search + N'%' OR r.BookName LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_DailyReading_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Song_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int            = NULL,
    @CategoryId     int            = NULL,
    @Title          nvarchar(50)   = NULL,
    @Link           nvarchar(1000) = NULL,
    @Lyrics         nvarchar(max)  = NULL,
    @Name           nvarchar(100)  = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId IN (1, 2)
    BEGIN
        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Song WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Parish.SongCategory WHERE Id = @CategoryId AND ParishId = @ParishId)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Song WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @ActionId = 1
        BEGIN
            INSERT INTO Parish.Song (ParishId, CategoryId, Title, Link, Lyrics, CreatedBy)
            VALUES (@ParishId, @CategoryId, @Title, @Link, @Lyrics, @CreatedBy);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END
        ELSE
        BEGIN
            UPDATE Parish.Song
            SET CategoryId = @CategoryId, Title = @Title, Link = @Link, Lyrics = @Lyrics, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            SELECT 1 AS Result;
        END
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Song SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT s.Id, s.CategoryId, c.Name AS CategoryName, s.Title, s.Link, s.Lyrics
        FROM Parish.Song AS s
             INNER JOIN Parish.SongCategory AS c ON c.Id = s.CategoryId
        WHERE s.Id = @Id AND s.ParishId = @ParishId AND s.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT s.Id
        FROM Parish.Song AS s
             INNER JOIN Parish.SongCategory AS c ON c.Id = s.CategoryId
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0
          AND (@CategoryId IS NULL OR s.CategoryId = @CategoryId)
          AND (@Search IS NULL OR s.Title LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'category' AND @SortDescending = 0 THEN c.Name END ASC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 1 THEN c.Name END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN s.Title END DESC,
                 s.Title ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT s.Id, s.CategoryId, c.Name AS CategoryName, s.Title, s.Link
        FROM @Page AS pg
             INNER JOIN Parish.Song AS s ON s.Id = pg.Id
             INNER JOIN Parish.SongCategory AS c ON c.Id = s.CategoryId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Song AS s
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0
          AND (@CategoryId IS NULL OR s.CategoryId = @CategoryId)
          AND (@Search IS NULL OR s.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Name FROM Parish.SongCategory AS c WHERE c.ParishId = @ParishId ORDER BY c.Name;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        IF EXISTS (SELECT 1 FROM Parish.SongCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.SongCategory (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Song_Manage: unknown @ActionId.', 1;
END
GO
