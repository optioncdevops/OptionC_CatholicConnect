-- The connect cards of a parish (Doc/Migration/ParishPortal/MAPPING.md row 9.10, phase 9 step C, decision P58). Replaces [Parish].[GetConnectCardDetails],
-- [FilterConnectCardDetails], [SaveConnectCardDetails], [SaveGalleryCardImage], [DeleteConnectCardDetails] (any parish), [DeleteGalleryImageById] (the file path
-- taken from the query string) and [GetConnectCardSupportData] (the roles of parish 2 hard-coded); the legacy stored the audience and the dates and never applied
-- them, kept the dates as text and the audience as a CSV split in a WHILE loop, and wrote the images to the public wwwroot/Attachments.
--
-- Tables
--   Parish.ConnectCardType      the four active legacy types with their ids: 1 Page Card, 2 Link Card, 6 Quote Card, 8 Gallery Card (3, 4, 5, 7 were deleted).
--   Parish.ConnectCard          a card of the parish: the type, the name (unique per parish among the live rows), DateFrom and DateTo (both required, the end not
--                               before the start), the link (a Link Card), the content (a Page or Quote Card), the footer (a Quote Card), the background image (every
--                               type but the Quote Card: the client's file name and the server's file name under the service file folder); soft delete, audit.
--   Parish.ConnectCardAudience  the roles a card is shown to ("Show To").
--   Parish.ConnectCardImage     the images of a Gallery Card (at most 10): the client's file name, the server's file name (unique), the size.
--   Parish.ConnectCardAudienceType  the table type of the roles.
--
-- Parish.usp_ConnectCard_Manage, @ActionId in ascending order with no gaps; @UserId and @RoleId are the token's:
--   1 = insert (DefaultNumber.One)   one row (Result, PreviousFileName always NULL, the shape of action 2): the new Id, or 0 the parish is gone, -5 a role a parish may not address, -6 the columns do not fit the type (a link for a
--                                    Link Card only and required there; content required for a Page or Quote Card; a footer for a Quote Card only; a background for
--                                    every type but the Quote Card), -99 the name exists in the parish
--   2 = update (Two)                 one row: Result 1 and PreviousFileName (the replaced background the service deletes; NULL when kept), or 0 / -7 (not the author,
--                                    the legacy rule) / -5 / -6 / -99; the
--                                    type is the row's; @BackgroundStoredName replaces the background, @RemoveBackground clears it (a Quote Card); the audience is
--                                    replaced in the transaction
--   3 = delete (Three)               soft delete (the files stay with the row); Result: 1, 0, -7 not the author
--   4 = get by id (Four)             three result sets: the card (with CanEdit), its audience (Id, Name), its gallery images (Id, OriginalFileName, SizeBytes); no row
--                                    when the caller may not see it
--   5 = list (Five)                  one page of the cards the caller may see: the Admin and the Pastor every live card, the author his own, the others the cards
--                                    addressed to their role inside DateFrom..DateTo (the legacy stored both and applied neither); @TypeId filters; search: the name contains @Search (the legacy filter);
--                                    sort name (default) / dateFrom / type; then the count
--   6 = options (Six)                two result sets: the card types, the roles a parish may address (not Admin, Pastor, Associate and Assistant Pastor)
--   7 = add image (Seven)            Result: the new image Id, or 0 (not a live Gallery Card of the parish by the caller), -3 the card has 10 images
--   8 = remove image (Eight)         one row: Result 1 with the StoredFileName the service deletes, or 0 (also when the caller is not the author)
--   9 = image file (Nine)            the StoredFileName and OriginalFileName of one image of a card the caller may see, or no row
--   10 = background file (Ten)       the StoredFileName and OriginalFileName of the background of a card the caller may see, or no row
-- Depends on: 004_dbo_Role.sql, 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_ConnectCard_Name, IX_ConnectCard_List, IX_ConnectCardAudience_RoleId, IX_ConnectCardImage_CardId, UX_ConnectCardImage_StoredFileName.
-- Plan check (2026-11-13, one parish with 100,000 current cards, half addressed to Member and half to Staff, inserted and rolled back, check_094): a member's
-- page 1 (50,000 visible) 1,703 + 90 audience reads (1.6 s), the Pastor's page 1 (100,000 visible) 1,047 reads (0.6 s), a member's contains-search (the legacy
-- filter) 1,760 + 256. The cost is the visible set needed for the count; a parish holds a few dozen cards.

IF OBJECT_ID(N'Parish.ConnectCardType', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ConnectCardType
    (
        Id   tinyint      NOT NULL,
        Name nvarchar(50) NOT NULL,
        CONSTRAINT PK_ConnectCardType PRIMARY KEY CLUSTERED (Id)
    );
END
GO

INSERT INTO Parish.ConnectCardType (Id, Name)
SELECT v.Id, v.Name
FROM (VALUES (1, N'Page Card'), (2, N'Link Card'), (6, N'Quote Card'), (8, N'Gallery Card')) AS v (Id, Name)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ConnectCardType AS t WHERE t.Id = v.Id);
GO

IF OBJECT_ID(N'Parish.ConnectCard', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ConnectCard
    (
        Id                     int            IDENTITY (1, 1) NOT NULL,
        ParishId               int            NOT NULL,
        TypeId                 tinyint        NOT NULL,
        Name                   nvarchar(150)  NOT NULL,
        DateFrom               date           NOT NULL,
        DateTo                 date           NOT NULL,
        Link                   nvarchar(250)  NULL,
        Content                nvarchar(max)  NULL,
        Footer                 nvarchar(50)   NULL,
        BackgroundOriginalName nvarchar(255)  NULL,
        BackgroundStoredName   nvarchar(100)  NULL,
        IsDeleted              bit            NOT NULL CONSTRAINT DF_ConnectCard_IsDeleted DEFAULT (0),
        CreatedBy              int            NULL,
        CreatedAt              datetime2(3)   NOT NULL CONSTRAINT DF_ConnectCard_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy              int            NULL,
        UpdatedAt              datetime2(3)   NULL,
        CONSTRAINT PK_ConnectCard PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ConnectCard_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_ConnectCard_ConnectCardType FOREIGN KEY (TypeId) REFERENCES Parish.ConnectCardType (Id),
        CONSTRAINT CK_ConnectCard_Dates CHECK (DateTo >= DateFrom)
    );
    CREATE UNIQUE INDEX UX_ConnectCard_Name ON Parish.ConnectCard (ParishId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_ConnectCard_List ON Parish.ConnectCard (ParishId, Name, Id) INCLUDE (TypeId, DateFrom, DateTo, Link, CreatedBy, BackgroundStoredName)
        WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.ConnectCardAudience', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ConnectCardAudience
    (
        CardId int NOT NULL,
        RoleId int NOT NULL,
        CONSTRAINT PK_ConnectCardAudience PRIMARY KEY CLUSTERED (CardId, RoleId),
        CONSTRAINT FK_ConnectCardAudience_ConnectCard FOREIGN KEY (CardId) REFERENCES Parish.ConnectCard (Id),
        CONSTRAINT FK_ConnectCardAudience_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id)
    );
    CREATE INDEX IX_ConnectCardAudience_RoleId ON Parish.ConnectCardAudience (RoleId);
END
GO

IF OBJECT_ID(N'Parish.ConnectCardImage', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ConnectCardImage
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        CardId           int           NOT NULL,
        OriginalFileName nvarchar(255) NOT NULL,
        StoredFileName   nvarchar(100) NOT NULL,
        SizeBytes        int           NOT NULL,
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_ConnectCardImage_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ConnectCardImage PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ConnectCardImage_ConnectCard FOREIGN KEY (CardId) REFERENCES Parish.ConnectCard (Id)
    );
    CREATE UNIQUE INDEX UX_ConnectCardImage_StoredFileName ON Parish.ConnectCardImage (StoredFileName);
    CREATE INDEX IX_ConnectCardImage_CardId ON Parish.ConnectCardImage (CardId) INCLUDE (OriginalFileName, SizeBytes);
END
GO

IF TYPE_ID(N'Parish.ConnectCardAudienceType') IS NULL
BEGIN
    CREATE TYPE Parish.ConnectCardAudienceType AS TABLE (RoleId int NOT NULL PRIMARY KEY);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ConnectCard_Manage
    @ActionId               int,
    @ParishId               int,
    @UserId                 int                             = NULL,
    @RoleId                 int                             = NULL,
    @Id                     int                             = NULL,
    @TypeId                 tinyint                         = NULL,
    @Name                   nvarchar(150)                   = NULL,
    @DateFrom               date                            = NULL,
    @DateTo                 date                            = NULL,
    @Link                   nvarchar(250)                   = NULL,
    @Content                nvarchar(max)                   = NULL,
    @Footer                 nvarchar(50)                    = NULL,
    @BackgroundOriginalName nvarchar(255)                   = NULL,
    @BackgroundStoredName   nvarchar(100)                   = NULL,
    @RemoveBackground       bit                             = 0,
    @Audiences              Parish.ConnectCardAudienceType  READONLY,
    @ImageId                int                             = NULL,
    @OriginalFileName       nvarchar(255)                   = NULL,
    @StoredFileName         nvarchar(100)                   = NULL,
    @SizeBytes              int                             = NULL,
    @PageNumber             int                             = 1,
    @PageSize               int                             = 10,
    @Search                 nvarchar(100)                   = NULL,
    @SortBy                 nvarchar(50)                    = NULL,
    @SortDescending         bit                             = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MaxImages int = 10;
    DECLARE @Today date = CAST(SYSDATETIME() AS date);
    -- The Admin and the Pastor see every card.
    DECLARE @SeesAll bit = CASE WHEN @RoleId IN (1, 6) THEN 1 ELSE 0 END;

    DECLARE @Offered TABLE (RoleId int NOT NULL PRIMARY KEY, Name nvarchar(50) NOT NULL);
    IF @ActionId IN (1, 2, 6)
        INSERT INTO @Offered (RoleId, Name)
        SELECT r.Id, r.Name
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0 AND r.RoleType IN (0, 2) AND (r.ParishId IS NULL OR r.ParishId = @ParishId) AND r.Id NOT IN (1, 6, 11, 12);

    IF @ActionId IN (1, 2)
    BEGIN
        DECLARE @Previous nvarchar(100), @HasBackground bit;

        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            RETURN;
        END

        IF @ActionId = 2
        BEGIN
            SELECT @TypeId = c.TypeId, @Previous = c.BackgroundStoredName
            FROM Parish.ConnectCard AS c WITH (UPDLOCK)
            WHERE c.Id = @Id AND c.ParishId = @ParishId AND c.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Parish.ConnectCard WHERE Id = @Id AND CreatedBy = @UserId)
            BEGIN
                SELECT -7 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
                RETURN;
            END
        END

        SET @HasBackground = CASE WHEN @BackgroundStoredName IS NOT NULL OR (@ActionId = 2 AND @Previous IS NOT NULL AND @RemoveBackground = 0) THEN 1 ELSE 0 END;

        IF NOT EXISTS (SELECT 1 FROM @Audiences) OR EXISTS (SELECT 1 FROM @Audiences AS a WHERE NOT EXISTS (SELECT 1 FROM @Offered AS o WHERE o.RoleId = a.RoleId))
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Parish.ConnectCardType WHERE Id = @TypeId)
           OR (@TypeId = 2 AND @Link IS NULL) OR (@TypeId <> 2 AND @Link IS NOT NULL)
           OR (@TypeId IN (1, 6) AND @Content IS NULL) OR (@TypeId IN (2, 8) AND @Content IS NOT NULL)
           OR (@TypeId <> 6 AND @Footer IS NOT NULL)
           OR (@TypeId <> 6 AND @HasBackground = 0)
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.ConnectCard WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.ConnectCard (ParishId, TypeId, Name, DateFrom, DateTo, Link, Content, Footer, BackgroundOriginalName, BackgroundStoredName, CreatedBy)
                VALUES (@ParishId, @TypeId, @Name, @DateFrom, @DateTo, @Link, @Content, @Footer, @BackgroundOriginalName, @BackgroundStoredName, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.ConnectCard
                SET Name = @Name, DateFrom = @DateFrom, DateTo = @DateTo, Link = @Link, Content = @Content, Footer = @Footer,
                    BackgroundOriginalName = CASE WHEN @BackgroundStoredName IS NOT NULL THEN @BackgroundOriginalName WHEN @RemoveBackground = 1 THEN NULL ELSE BackgroundOriginalName END,
                    BackgroundStoredName = CASE WHEN @BackgroundStoredName IS NOT NULL THEN @BackgroundStoredName WHEN @RemoveBackground = 1 THEN NULL ELSE BackgroundStoredName END,
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM Parish.ConnectCardAudience WHERE CardId = @Id;
            END

            INSERT INTO Parish.ConnectCardAudience (CardId, RoleId) SELECT @Id, a.RoleId FROM @Audiences AS a;

            COMMIT TRANSACTION;
            IF @ActionId = 1
                SELECT @Id AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            ELSE
                SELECT 1 AS Result, CASE WHEN @BackgroundStoredName IS NOT NULL OR @RemoveBackground = 1 THEN @Previous END AS PreviousFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.ConnectCard WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Parish.ConnectCard WHERE Id = @Id AND CreatedBy = @UserId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE Parish.ConnectCard SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT t.Id, t.Name FROM Parish.ConnectCardType AS t ORDER BY t.Id;
        SELECT o.RoleId AS Id, o.Name FROM @Offered AS o ORDER BY o.Name;
        RETURN;
    END

    IF @ActionId IN (7, 8)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.ConnectCard WITH (UPDLOCK) WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0 AND TypeId = 8 AND CreatedBy = @UserId)
        BEGIN
            IF @ActionId = 7
                SELECT 0 AS Result;
            ELSE
                SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS StoredFileName;
            RETURN;
        END

        IF @ActionId = 7
        BEGIN
            IF (SELECT COUNT(1) FROM Parish.ConnectCardImage WITH (UPDLOCK, HOLDLOCK) WHERE CardId = @Id) >= @MaxImages
            BEGIN
                SELECT -3 AS Result;
                RETURN;
            END

            INSERT INTO Parish.ConnectCardImage (CardId, OriginalFileName, StoredFileName, SizeBytes, CreatedBy) VALUES (@Id, @OriginalFileName, @StoredFileName, @SizeBytes, @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        DECLARE @Removed TABLE (StoredFileName nvarchar(100) NOT NULL);
        DELETE FROM Parish.ConnectCardImage OUTPUT deleted.StoredFileName INTO @Removed WHERE Id = @ImageId AND CardId = @Id;
        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredFileName FROM @Removed) AS StoredFileName;
        RETURN;
    END

    -- Reads (4, 5, 9, 10): the cards the caller may see.
    IF @ActionId IN (4, 9, 10)
    BEGIN
        IF NOT EXISTS (SELECT 1
                       FROM Parish.ConnectCard AS c
                       WHERE c.Id = @Id AND c.ParishId = @ParishId AND c.IsDeleted = 0
                         AND (@SeesAll = 1 OR c.CreatedBy = @UserId
                              OR (c.DateFrom <= @Today AND c.DateTo >= @Today
                                  AND EXISTS (SELECT 1 FROM Parish.ConnectCardAudience AS a WHERE a.CardId = c.Id AND a.RoleId = @RoleId))))
            RETURN;

        IF @ActionId = 4
        BEGIN
            SELECT c.Id, c.TypeId, t.Name AS TypeName, c.Name, c.DateFrom, c.DateTo, c.Link, c.Content, c.Footer, c.BackgroundOriginalName,
                   CAST(CASE WHEN c.BackgroundStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground,
                   CAST(CASE WHEN c.CreatedBy = @UserId THEN 1 ELSE 0 END AS bit) AS CanEdit
            FROM Parish.ConnectCard AS c
                 INNER JOIN Parish.ConnectCardType AS t ON t.Id = c.TypeId
            WHERE c.Id = @Id;

            SELECT a.RoleId AS Id, r.Name FROM Parish.ConnectCardAudience AS a INNER JOIN dbo.Role AS r ON r.Id = a.RoleId WHERE a.CardId = @Id ORDER BY r.Name;

            SELECT i.Id, i.OriginalFileName, i.SizeBytes FROM Parish.ConnectCardImage AS i WHERE i.CardId = @Id ORDER BY i.Id;
            RETURN;
        END

        IF @ActionId = 9
        BEGIN
            SELECT i.StoredFileName, i.OriginalFileName FROM Parish.ConnectCardImage AS i WHERE i.Id = @ImageId AND i.CardId = @Id;
            RETURN;
        END

        SELECT c.BackgroundStoredName AS StoredFileName, c.BackgroundOriginalName AS OriginalFileName
        FROM Parish.ConnectCard AS c
        WHERE c.Id = @Id AND c.BackgroundStoredName IS NOT NULL;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Visible TABLE (Id int NOT NULL PRIMARY KEY, Name nvarchar(150) NOT NULL, DateFrom date NOT NULL, TypeId tinyint NOT NULL);

        INSERT INTO @Visible (Id, Name, DateFrom, TypeId)
        SELECT c.Id, c.Name, c.DateFrom, c.TypeId
        FROM Parish.ConnectCard AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0
          AND (@TypeId IS NULL OR c.TypeId = @TypeId)
          AND (@Search IS NULL OR c.Name LIKE N'%' + @Search + N'%')
          AND (@SeesAll = 1 OR c.CreatedBy = @UserId)
        UNION
        SELECT c.Id, c.Name, c.DateFrom, c.TypeId
        FROM Parish.ConnectCardAudience AS a
             INNER JOIN Parish.ConnectCard AS c ON c.Id = a.CardId
        WHERE @SeesAll = 0 AND a.RoleId = @RoleId AND c.ParishId = @ParishId AND c.IsDeleted = 0 AND c.DateFrom <= @Today AND c.DateTo >= @Today
          AND (@TypeId IS NULL OR c.TypeId = @TypeId)
          AND (@Search IS NULL OR c.Name LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM @Visible AS v
        ORDER BY CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN v.DateFrom END ASC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 1 THEN v.DateFrom END DESC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN v.TypeId END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN v.TypeId END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN v.Name END DESC,
                 v.Name ASC, v.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT c.Id, c.TypeId, t.Name AS TypeName, c.Name, c.DateFrom, c.DateTo, c.Link,
               CAST(CASE WHEN c.BackgroundStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground,
               CAST(CASE WHEN c.CreatedBy = @UserId THEN 1 ELSE 0 END AS bit) AS CanEdit,
               (SELECT STRING_AGG(r.Name, N', ') WITHIN GROUP (ORDER BY r.Name) FROM Parish.ConnectCardAudience AS a INNER JOIN dbo.Role AS r ON r.Id = a.RoleId
                WHERE a.CardId = c.Id) AS ShowTo
        FROM @Page AS pg
             INNER JOIN Parish.ConnectCard AS c ON c.Id = pg.Id
             INNER JOIN Parish.ConnectCardType AS t ON t.Id = c.TypeId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Visible;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_ConnectCard_Manage: unknown @ActionId.', 1;
END
GO
