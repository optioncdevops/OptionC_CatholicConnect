-- The blogs and forums of a parish (Doc/Migration/ParishPortal/MAPPING.md row 9.11, phase 9 step D, decision P59). Replaces dbo.ManageBlogDetails,
-- dbo.ManageForumDetails (the action id chosen by the client; the sidebar counts over every parish; the forum tags joined on the wrong column),
-- dbo.ManageBlogsAndForumsCommentDetails and dbo.ManageBlogsAndForumsLikeDetails (an upsert that could update every like of a user) and their tables (heaps without
-- a primary key, tags kept twice, WHILE loops, no transaction, the image in the public wwwroot under the client's file name). The categories and the tags are the
-- Data Acquisition lists Parish.PostCategory and Parish.PostTag (script 058); their delete answers "in use" through the foreign keys added here.
--
-- Tables
--   Parish.Post          a blog (Kind 1) or forum (Kind 2) post of the parish: the title (unique per parish and kind among the live rows), the date, the content,
--                        the media link, the category, the status (IsActive), the image of a blog (the client's file name, the server's file name); soft delete,
--                        audit (CreatedBy is the author).
--   Parish.PostTagLink   the tags of a post.
--   Parish.PostComment   a comment (published at once, P59); the author edits it; the author, the Admin or the Pastor deletes it (soft delete).
--   Parish.PostReaction  one like or dislike per user and post.
--   Parish.PostTagType   the table type of the tags.
--
-- Parish.usp_Post_Manage, @ActionId in ascending order with no gaps; @Kind is the controller's (1 blog, 2 forum), every action is scoped to the parish and kind:
--   1 = insert (DefaultNumber.One)   one row (Result, PreviousFileName NULL): the new Id, or 0 the parish is gone, -5 the category is not of the parish, -6 a tag is
--                                    not of the parish, -8 an image on a forum post, -99 the title exists for the kind in the parish
--   2 = update (Two)                 one row: Result 1 and PreviousFileName (the replaced or removed image the service deletes), or 0 / -5 / -6 / -8 / -99; the tags
--                                    are replaced in the transaction; @ImageStoredName replaces the image, @RemoveImage clears it
--   3 = delete (Three)               soft delete (the image stays with the row); Result: 1, 0
--   4 = get by id (Four)             three result sets: the post (category, author, image, like and dislike counts, the caller's reaction), its tags, its live comments
--                                    newest first (author, CanEdit for the author, CanDelete for the author, the Admin and the Pastor)
--   5 = list (Five)                  one page (@CategoryId and @TagId filter; search: prefix of the title; sort postDate (default, latest first) / title) with the
--                                    category, the author and the like, dislike and comment counts, then the count
--   6 = options (Six)                two result sets: the categories and the tags of the parish, each with its live post count of the kind (the sidebar)
--   7 = image file (Seven)           the StoredFileName and OriginalFileName of the image of a live post, or no row
-- Parish.usp_PostComment_Manage, @ActionId in ascending order with no gaps (the post of 2 and 3 is the comment's):
--   1 = insert (One)                 Result: the new Id, or 0 (not a live post of the parish and kind)
--   2 = update (Two)                 Result: 1, 0, -7 (not the author)
--   3 = delete (Three)               soft delete; Result: 1, 0, -7 (not the author, the Admin or the Pastor)
-- Parish.usp_PostReaction_Manage, @ActionId in ascending order with no gaps:
--   1 = set (One)                    a like (@IsLike 1) or a dislike (0) of the caller, replacing the previous one; Result: 1, or 0 (not a live post of the parish and kind)
--   2 = clear (Two)                  removes the caller's reaction; Result: 1, or 0
-- Depends on: 013_dbo_Parish.sql, 058_Parish_SupportData.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Post_Title, IX_Post_List, IX_Post_CategoryId, IX_PostTagLink_TagId, IX_PostComment_PostId, UX_Post_ImageStoredName.
-- Plan check (2026-11-13, one parish with 100,000 blog posts, every 10th tagged, inserted and rolled back, check_095): page 1 (latest first) 3 reads plus 30 for
-- the page rows, 20 + 40 for the comment and reaction counts and 986 for the total (469 ms with the first compile), the posts of one tag 7 + 450 (135 ms), a prefix
-- search 213 + 4, the options with their post counts 188 + 188 + 20. The category delete of Data Acquisition answers "in use" through FK_Post_PostCategory (error
-- 547, script 058), checked by the e2e script (the procedure rolls back, so it cannot run inside the check's transaction).

IF OBJECT_ID(N'Parish.Post', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Post
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        ParishId          int            NOT NULL,
        Kind              tinyint        NOT NULL,
        Title             nvarchar(100)  NOT NULL,
        PostDate          date           NOT NULL,
        Content           nvarchar(max)  NOT NULL,
        MediaLink         nvarchar(250)  NULL,
        CategoryId        int            NOT NULL,
        IsActive          bit            NOT NULL CONSTRAINT DF_Post_IsActive DEFAULT (1),
        ImageOriginalName nvarchar(255)  NULL,
        ImageStoredName   nvarchar(100)  NULL,
        IsDeleted         bit            NOT NULL CONSTRAINT DF_Post_IsDeleted DEFAULT (0),
        CreatedBy         int            NULL,
        CreatedAt         datetime2(3)   NOT NULL CONSTRAINT DF_Post_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int            NULL,
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_Post PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Post_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Post_PostCategory FOREIGN KEY (CategoryId) REFERENCES Parish.PostCategory (Id),
        CONSTRAINT CK_Post_Kind CHECK (Kind IN (1, 2)),
        CONSTRAINT CK_Post_Image CHECK (Kind = 1 OR ImageStoredName IS NULL)
    );
    CREATE UNIQUE INDEX UX_Post_Title ON Parish.Post (ParishId, Kind, Title) WHERE IsDeleted = 0;
    CREATE INDEX IX_Post_List ON Parish.Post (ParishId, Kind, PostDate DESC, Id DESC) INCLUDE (Title, CategoryId, IsActive, CreatedBy, ImageStoredName)
        WHERE IsDeleted = 0;
    CREATE INDEX IX_Post_CategoryId ON Parish.Post (CategoryId) INCLUDE (Kind) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Post_ImageStoredName ON Parish.Post (ImageStoredName) WHERE ImageStoredName IS NOT NULL;
END
GO

IF OBJECT_ID(N'Parish.PostTagLink', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PostTagLink
    (
        PostId int NOT NULL,
        TagId  int NOT NULL,
        CONSTRAINT PK_PostTagLink PRIMARY KEY CLUSTERED (PostId, TagId),
        CONSTRAINT FK_PostTagLink_Post FOREIGN KEY (PostId) REFERENCES Parish.Post (Id),
        CONSTRAINT FK_PostTagLink_PostTag FOREIGN KEY (TagId) REFERENCES Parish.PostTag (Id)
    );
    CREATE INDEX IX_PostTagLink_TagId ON Parish.PostTagLink (TagId);
END
GO

IF OBJECT_ID(N'Parish.PostComment', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PostComment
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        PostId    int           NOT NULL,
        Comment   nvarchar(500) NOT NULL,
        IsDeleted bit           NOT NULL CONSTRAINT DF_PostComment_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_PostComment_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_PostComment PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PostComment_Post FOREIGN KEY (PostId) REFERENCES Parish.Post (Id)
    );
    CREATE INDEX IX_PostComment_PostId ON Parish.PostComment (PostId, Id DESC) INCLUDE (Comment, CreatedBy, CreatedAt, UpdatedAt) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.PostReaction', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PostReaction
    (
        PostId    int          NOT NULL,
        UserId    int          NOT NULL,
        IsLike    bit          NOT NULL,
        ChangedAt datetime2(3) NOT NULL CONSTRAINT DF_PostReaction_ChangedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_PostReaction PRIMARY KEY CLUSTERED (PostId, UserId),
        CONSTRAINT FK_PostReaction_Post FOREIGN KEY (PostId) REFERENCES Parish.Post (Id),
        CONSTRAINT FK_PostReaction_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO

IF TYPE_ID(N'Parish.PostTagType') IS NULL
BEGIN
    CREATE TYPE Parish.PostTagType AS TABLE (TagId int NOT NULL PRIMARY KEY);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Post_Manage
    @ActionId          int,
    @ParishId          int,
    @Kind              tinyint,
    @UserId            int                = NULL,
    @RoleId            int                = NULL,
    @Id                int                = NULL,
    @Title             nvarchar(100)      = NULL,
    @PostDate          date               = NULL,
    @Content           nvarchar(max)      = NULL,
    @MediaLink         nvarchar(250)      = NULL,
    @CategoryId        int                = NULL,
    @IsActive          bit                = 1,
    @ImageOriginalName nvarchar(255)      = NULL,
    @ImageStoredName   nvarchar(100)      = NULL,
    @RemoveImage       bit                = 0,
    @Tags              Parish.PostTagType READONLY,
    @TagId             int                = NULL,
    @PageNumber        int                = 1,
    @PageSize          int                = 10,
    @Search            nvarchar(100)      = NULL,
    @SortBy            nvarchar(50)       = NULL,
    @SortDescending    bit                = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId IN (1, 2)
    BEGIN
        DECLARE @Previous nvarchar(100);

        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            RETURN;
        END

        IF @ActionId = 2
        BEGIN
            SELECT @Previous = p.ImageStoredName FROM Parish.Post AS p WITH (UPDLOCK) WHERE p.Id = @Id AND p.ParishId = @ParishId AND p.Kind = @Kind AND p.IsDeleted = 0;
            IF @@ROWCOUNT = 0
            BEGIN
                SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
                RETURN;
            END
        END

        IF NOT EXISTS (SELECT 1 FROM Parish.PostCategory WHERE Id = @CategoryId AND ParishId = @ParishId)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Tags AS t WHERE NOT EXISTS (SELECT 1 FROM Parish.PostTag AS pt WHERE pt.Id = t.TagId AND pt.ParishId = @ParishId))
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            RETURN;
        END

        IF @Kind = 2 AND @ImageStoredName IS NOT NULL
        BEGIN
            SELECT -8 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Post WITH (UPDLOCK, HOLDLOCK)
                   WHERE ParishId = @ParishId AND Kind = @Kind AND Title = @Title AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.Post (ParishId, Kind, Title, PostDate, Content, MediaLink, CategoryId, IsActive, ImageOriginalName, ImageStoredName, CreatedBy)
                VALUES (@ParishId, @Kind, @Title, @PostDate, @Content, @MediaLink, @CategoryId, @IsActive, @ImageOriginalName, @ImageStoredName, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.Post
                SET Title = @Title, PostDate = @PostDate, Content = @Content, MediaLink = @MediaLink, CategoryId = @CategoryId, IsActive = @IsActive,
                    ImageOriginalName = CASE WHEN @ImageStoredName IS NOT NULL THEN @ImageOriginalName WHEN @RemoveImage = 1 THEN NULL ELSE ImageOriginalName END,
                    ImageStoredName = CASE WHEN @ImageStoredName IS NOT NULL THEN @ImageStoredName WHEN @RemoveImage = 1 THEN NULL ELSE ImageStoredName END,
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM Parish.PostTagLink WHERE PostId = @Id;
            END

            INSERT INTO Parish.PostTagLink (PostId, TagId) SELECT @Id, t.TagId FROM @Tags AS t;

            COMMIT TRANSACTION;
            IF @ActionId = 1
                SELECT @Id AS Result, CAST(NULL AS nvarchar(100)) AS PreviousFileName;
            ELSE
                SELECT 1 AS Result, CASE WHEN @ImageStoredName IS NOT NULL OR @RemoveImage = 1 THEN @Previous END AS PreviousFileName;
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
        UPDATE Parish.Post SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Post WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0)
            RETURN;

        SELECT p.Id, p.Title, p.PostDate, p.Content, p.MediaLink, p.CategoryId, c.Name AS CategoryName, p.IsActive, p.ImageOriginalName,
               CAST(CASE WHEN p.ImageStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               CONCAT_WS(N' ', u.FirstName, u.LastName) AS AuthorName,
               (SELECT COUNT(1) FROM Parish.PostReaction AS r WHERE r.PostId = p.Id AND r.IsLike = 1) AS LikeCount,
               (SELECT COUNT(1) FROM Parish.PostReaction AS r WHERE r.PostId = p.Id AND r.IsLike = 0) AS DislikeCount,
               (SELECT CAST(r.IsLike AS tinyint) FROM Parish.PostReaction AS r WHERE r.PostId = p.Id AND r.UserId = @UserId) AS MyReaction
        FROM Parish.Post AS p
             INNER JOIN Parish.PostCategory AS c ON c.Id = p.CategoryId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.CreatedBy
        WHERE p.Id = @Id;

        SELECT t.Id, t.Name FROM Parish.PostTagLink AS l INNER JOIN Parish.PostTag AS t ON t.Id = l.TagId WHERE l.PostId = @Id ORDER BY t.Name;

        SELECT pc.Id, pc.Comment, CONCAT_WS(N' ', u.FirstName, u.LastName) AS AuthorName, pc.CreatedAt, pc.UpdatedAt,
               CAST(CASE WHEN pc.CreatedBy = @UserId THEN 1 ELSE 0 END AS bit) AS CanEdit,
               CAST(CASE WHEN pc.CreatedBy = @UserId OR @RoleId IN (1, 6) THEN 1 ELSE 0 END AS bit) AS CanDelete
        FROM Parish.PostComment AS pc
             LEFT JOIN dbo.UserDetails AS u ON u.Id = pc.CreatedBy
        WHERE pc.PostId = @Id AND pc.IsDeleted = 0
        ORDER BY pc.Id DESC;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT p.Id
        FROM Parish.Post AS p
        WHERE p.ParishId = @ParishId AND p.Kind = @Kind AND p.IsDeleted = 0
          AND (@CategoryId IS NULL OR p.CategoryId = @CategoryId)
          AND (@TagId IS NULL OR EXISTS (SELECT 1 FROM Parish.PostTagLink AS l WHERE l.PostId = p.Id AND l.TagId = @TagId))
          AND (@Search IS NULL OR p.Title LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN p.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN p.Title END DESC,
                 CASE WHEN @SortBy = N'postDate' AND @SortDescending = 0 THEN p.PostDate END ASC,
                 CASE WHEN @SortBy = N'postDate' AND @SortDescending = 0 THEN p.Id END ASC,
                 p.PostDate DESC, p.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT p.Id, p.Title, p.PostDate, p.CategoryId, c.Name AS CategoryName, p.IsActive, CONCAT_WS(N' ', u.FirstName, u.LastName) AS AuthorName,
               CAST(CASE WHEN p.ImageStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               (SELECT COUNT(1) FROM Parish.PostReaction AS r WHERE r.PostId = p.Id AND r.IsLike = 1) AS LikeCount,
               (SELECT COUNT(1) FROM Parish.PostReaction AS r WHERE r.PostId = p.Id AND r.IsLike = 0) AS DislikeCount,
               (SELECT COUNT(1) FROM Parish.PostComment AS pc WHERE pc.PostId = p.Id AND pc.IsDeleted = 0) AS CommentCount
        FROM @Page AS pg
             INNER JOIN Parish.Post AS p ON p.Id = pg.Id
             INNER JOIN Parish.PostCategory AS c ON c.Id = p.CategoryId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.CreatedBy
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Post AS p
        WHERE p.ParishId = @ParishId AND p.Kind = @Kind AND p.IsDeleted = 0
          AND (@CategoryId IS NULL OR p.CategoryId = @CategoryId)
          AND (@TagId IS NULL OR EXISTS (SELECT 1 FROM Parish.PostTagLink AS l WHERE l.PostId = p.Id AND l.TagId = @TagId))
          AND (@Search IS NULL OR p.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Name,
               (SELECT COUNT(1) FROM Parish.Post AS p WHERE p.CategoryId = c.Id AND p.Kind = @Kind AND p.IsDeleted = 0) AS PostCount
        FROM Parish.PostCategory AS c
        WHERE c.ParishId = @ParishId
        ORDER BY c.Name;

        SELECT t.Id, t.Name,
               (SELECT COUNT(1) FROM Parish.PostTagLink AS l INNER JOIN Parish.Post AS p ON p.Id = l.PostId
                WHERE l.TagId = t.Id AND p.Kind = @Kind AND p.IsDeleted = 0) AS PostCount
        FROM Parish.PostTag AS t
        WHERE t.ParishId = @ParishId
        ORDER BY t.Name;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT p.ImageStoredName AS StoredFileName, p.ImageOriginalName AS OriginalFileName
        FROM Parish.Post AS p
        WHERE p.Id = @Id AND p.ParishId = @ParishId AND p.Kind = @Kind AND p.IsDeleted = 0 AND p.ImageStoredName IS NOT NULL;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Post_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_PostComment_Manage
    @ActionId int,
    @ParishId int,
    @Kind     tinyint,
    @UserId   int           = NULL,
    @RoleId   int           = NULL,
    @PostId   int           = NULL,
    @Id       int           = NULL,
    @Comment  nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Post WHERE Id = @PostId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        INSERT INTO Parish.PostComment (PostId, Comment, CreatedBy) VALUES (@PostId, @Comment, @UserId);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    DECLARE @Author int;
    SELECT @Author = pc.CreatedBy
    FROM Parish.PostComment AS pc
         INNER JOIN Parish.Post AS p ON p.Id = pc.PostId
    WHERE pc.Id = @Id AND pc.IsDeleted = 0 AND p.ParishId = @ParishId AND p.Kind = @Kind AND p.IsDeleted = 0;

    IF @@ROWCOUNT = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Author, 0) <> @UserId
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE Parish.PostComment SET Comment = @Comment, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF ISNULL(@Author, 0) <> @UserId AND ISNULL(@RoleId, 0) NOT IN (1, 6)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE Parish.PostComment SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_PostComment_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_PostReaction_Manage
    @ActionId int,
    @ParishId int,
    @Kind     tinyint,
    @UserId   int = NULL,
    @PostId   int = NULL,
    @IsLike   bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM Parish.Post WHERE Id = @PostId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0)
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 1
    BEGIN
        UPDATE Parish.PostReaction WITH (UPDLOCK, HOLDLOCK) SET IsLike = @IsLike, ChangedAt = SYSUTCDATETIME() WHERE PostId = @PostId AND UserId = @UserId;
        IF @@ROWCOUNT = 0
            INSERT INTO Parish.PostReaction (PostId, UserId, IsLike) VALUES (@PostId, @UserId, @IsLike);
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DELETE FROM Parish.PostReaction WHERE PostId = @PostId AND UserId = @UserId;
        SELECT 1 AS Result;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_PostReaction_Manage: unknown @ActionId.', 1;
END
GO
