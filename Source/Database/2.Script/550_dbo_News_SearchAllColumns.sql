-- dbo.usp_News_Manage version 2: the News grid (Diocese and Parish portals) is searched on every column it shows, not only the start of the title.
-- ActionId 5 (list): @Search now matches, anywhere in the text and in any case, the title, category name, type (Vatican / Diocese / Parish), news date and publish date as the grid
-- shows them (MM/DD/YYYY, the publish date as its UTC day), status (Draft / Published / Archived) and featured (Yes / No). The wildcards of the typed text are escaped, so a typed %
-- or _ or [ is an ordinary character. The page and the count use the same predicate, so the total always matches the rows. The visible-set CTE (scope, role and publication rules)
-- is unchanged and still bounds the scan first; the count branches now also carry NewsDate and PublishAt. Nothing else changes: the same parameters, result sets, sorting, paging and every
-- other ActionId as in script 158.
-- Cost: a contains-match cannot use an index seek (the earlier prefix match on the title could). The list is limited to the caller's visible items (one diocese or one parish plus the
-- diocese items sent to it); check the plan on realistic volume (backend-api-standards 0.28).
-- Depends on: 158_dbo_News.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_News_Manage
    @ActionId         int,
    @DioceseId        int,
    @ParishId         int                    = NULL,
    @CallerId         int,
    @CanManage        bit                    = 0,
    @Id               int                    = NULL,
    @CategoryId       int                    = NULL,
    @NewsType         tinyint                = NULL,
    @Title            nvarchar(200)          = NULL,
    @NewsDate         date                   = NULL,
    @NewsTime         time(0)                = NULL,
    @Author           nvarchar(150)          = NULL,
    @ShortDescription nvarchar(500)          = NULL,
    @Description      nvarchar(max)          = NULL,
    @VideoUrl         nvarchar(500)          = NULL,
    @SourceUrl        nvarchar(500)          = NULL,
    @Status           tinyint                = NULL,
    @PublishAt        datetime2(0)           = NULL,
    @ExpiresAt        datetime2(0)           = NULL,
    @IsFeatured       bit                    = NULL,
    @AllParishes      bit                    = NULL,
    @ParishIds        dbo.NewsIdListType     READONLY,
    @RoleIds          dbo.NewsIdListType     READONLY,
    @Tags             dbo.NewsTagType        READONLY,
    @NewsId           int                    = NULL,
    @FileId           int                    = NULL,
    @Kind             tinyint                = NULL,
    @OriginalName     nvarchar(255)          = NULL,
    @StoredName       nvarchar(100)          = NULL,
    @ContentType      nvarchar(100)          = NULL,
    @SizeBytes        int                    = NULL,
    @Source           tinyint                = NULL,
    @PageNumber       int                    = 1,
    @PageSize         int                    = 10,
    @Search           nvarchar(100)          = NULL,
    @SortBy           nvarchar(50)           = NULL,
    @SortDescending   bit                    = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 10
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Published tinyint = 2, @GlobalRoleType tinyint = 0, @ParishRoleType tinyint = 2, @ImageKind tinyint = 1, @AttachmentKind tinyint = 2;
    DECLARE @MaxImages int = 20, @MaxAttachments int = 10;
    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @IsDiocesePortal bit = CASE WHEN @ParishId IS NULL THEN 1 ELSE 0 END;

    -- The roles the portal offers (actions 1, 2 and 6).
    DECLARE @OfferedRoles TABLE (Id int NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL);
    IF @ActionId IN (1, 2, 6)
        INSERT INTO @OfferedRoles (Id, Name)
        SELECT r.Id, r.Name
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0
          AND ((r.RoleType = @GlobalRoleType AND r.DioceseId IS NULL AND r.ParishId IS NULL)
               OR (@IsDiocesePortal = 0 AND r.RoleType = @ParishRoleType AND r.ParishId = @ParishId));

    -- Options (6).
    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Name, c.IsSystem
        FROM dbo.NewsCategory AS c
        WHERE c.IsDeleted = 0 AND (c.DioceseId IS NULL OR c.DioceseId = @DioceseId)
        ORDER BY c.Name, c.Id;

        SELECT o.Id, o.Name FROM @OfferedRoles AS o ORDER BY o.Name, o.Id;

        SELECT p.Id, p.Name
        FROM dbo.Parish AS p
        WHERE @IsDiocesePortal = 1 AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
        RETURN;
    END

    -- The roles the caller holds (the role match of actions 4, 5 and 9).
    DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
    IF @ActionId IN (4, 5, 9)
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IS NOT NULL
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0;

    -- Get by id (4) and file info (9): the one item, when the caller may see it.
    IF @ActionId IN (4, 9)
    BEGIN
        DECLARE @VisibleId int = NULL, @Editable bit = 0;
        DECLARE @Target int = CASE WHEN @ActionId = 4 THEN @Id ELSE @NewsId END;

        SELECT @VisibleId = n.Id,
               @Editable = CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId) THEN 1 ELSE 0 END
        FROM dbo.News AS n
        WHERE n.Id = @Target AND n.DioceseId = @DioceseId AND n.IsDeleted = 0
          AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL
                AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now))))
               OR (@IsDiocesePortal = 0 AND n.ParishId = @ParishId
                   AND (@CanManage = 1
                        OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                            AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                                 OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id)))))
               OR (@IsDiocesePortal = 0 AND n.ParishId IS NULL
                   AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                   AND (n.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.NewsParish AS np WHERE np.NewsId = n.Id AND np.ParishId = @ParishId))
                   AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                        OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))));

        IF @ActionId = 9
        BEGIN
            IF @FileId IS NULL
                SELECT n.BannerStoredName AS StoredName, n.BannerOriginalName AS OriginalName,
                       CASE WHEN n.BannerStoredName LIKE N'%.png' THEN N'image/png' ELSE N'image/jpeg' END AS ContentType
                FROM dbo.News AS n
                WHERE n.Id = @VisibleId AND n.BannerStoredName IS NOT NULL;
            ELSE
                SELECT f.StoredName, f.OriginalName, f.ContentType
                FROM dbo.NewsFile AS f
                WHERE f.Id = @FileId AND f.NewsId = @VisibleId;
            RETURN;
        END

        SELECT n.Id, n.ParishId, n.CategoryId, c.Name AS CategoryName, n.NewsType, n.Title, CONVERT(char(10), n.NewsDate, 23) AS NewsDate,
               CONVERT(char(5), n.NewsTime, 108) AS NewsTime, n.Author, n.ShortDescription, n.Description, n.VideoUrl, n.SourceUrl, n.BannerOriginalName,
               n.Status, CONVERT(nvarchar(19), n.PublishAt, 126) + N'Z' AS PublishAt, CONVERT(nvarchar(19), n.ExpiresAt, 126) + N'Z' AS ExpiresAt, n.IsFeatured, n.AllParishes,
               CAST(CASE WHEN n.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese, @Editable AS IsEditable,
               CAST(CASE WHEN n.BannerStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBanner
        FROM dbo.News AS n
        INNER JOIN dbo.NewsCategory AS c ON c.Id = n.CategoryId
        WHERE n.Id = @VisibleId;

        SELECT p.Id, p.Name
        FROM dbo.NewsParish AS np
        INNER JOIN dbo.Parish AS p ON p.Id = np.ParishId
        WHERE np.NewsId = @VisibleId AND @IsDiocesePortal = 1
        ORDER BY p.Name, p.Id;

        SELECT r.Id, r.Name
        FROM dbo.NewsRole AS nr
        INNER JOIN dbo.Role AS r ON r.Id = nr.RoleId
        WHERE nr.NewsId = @VisibleId
        ORDER BY r.Name, r.Id;

        SELECT t.Tag FROM dbo.NewsTag AS t WHERE t.NewsId = @VisibleId ORDER BY t.Tag;

        SELECT f.Id, f.Kind, f.OriginalName, f.ContentType, f.SizeBytes, f.SortOrder
        FROM dbo.NewsFile AS f
        WHERE f.NewsId = @VisibleId
        ORDER BY f.Kind, f.SortOrder, f.Id;
        RETURN;
    END

    -- List (5): the visible set as four branches (each a seek on its own index; the branches the caller's portal and @Source do not need are pruned by RECOMPILE), the page
    -- of ids first, then the columns of the ten rows, then the count.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @Pattern nvarchar(302) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        WITH Visible AS
        (
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 1 AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
              AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)))
            UNION ALL
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND n.DioceseId = @DioceseId AND n.ParishId = @ParishId AND n.IsDeleted = 0
              AND (@CanManage = 1
                   OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                            OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))))
            UNION ALL
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 1 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))
            UNION ALL
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.NewsParish AS np
            INNER JOIN dbo.News AS n ON n.Id = np.NewsId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND np.ParishId = @ParishId
              AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 0 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))
        )
        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM Visible AS v
        WHERE (@Pattern IS NULL
               OR v.Title LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.NewsCategory AS sc WHERE sc.Id = v.CategoryId AND sc.Name LIKE @Pattern)
               OR CASE v.NewsType WHEN 1 THEN N'Vatican' WHEN 2 THEN N'Diocese' WHEN 3 THEN N'Parish' END LIKE @Pattern
               OR CONVERT(varchar(10), v.NewsDate, 101) LIKE @Pattern
               OR CASE v.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Archived' END LIKE @Pattern
               OR CONVERT(varchar(10), v.PublishAt, 101) LIKE @Pattern
               OR CASE WHEN v.IsFeatured = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@NewsType IS NULL OR v.NewsType = @NewsType)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN v.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN v.Title END DESC,
                 CASE WHEN @SortBy = N'publishAt' AND @SortDescending = 0 THEN v.PublishAt END ASC,
                 CASE WHEN @SortBy = N'publishAt' AND @SortDescending = 1 THEN v.PublishAt END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN v.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN v.Status END DESC,
                 CASE WHEN @SortBy = N'newsDate' AND @SortDescending = 0 THEN v.NewsDate END ASC,
                 CASE WHEN (@SortBy = N'newsDate' AND @SortDescending = 1) OR @SortBy IS NULL OR @SortBy NOT IN (N'title', N'publishAt', N'status', N'newsDate') THEN v.NewsDate END DESC,
                 CASE WHEN @SortDescending = 0 AND @SortBy IN (N'title', N'publishAt', N'status', N'newsDate') THEN v.Id END ASC,
                 v.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT n.Id, n.Title, c.Name AS CategoryName, n.NewsType, CONVERT(char(10), n.NewsDate, 23) AS NewsDate, CONVERT(char(5), n.NewsTime, 108) AS NewsTime, n.Status,
               CONVERT(nvarchar(19), n.PublishAt, 126) + N'Z' AS PublishAt, CONVERT(nvarchar(19), n.ExpiresAt, 126) + N'Z' AS ExpiresAt, n.IsFeatured,
               CAST(CASE WHEN n.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsEditable,
               CAST(CASE WHEN n.BannerStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBanner
        FROM @Page AS pg
        INNER JOIN dbo.News AS n ON n.Id = pg.Id
        INNER JOIN dbo.NewsCategory AS c ON c.Id = n.CategoryId
        ORDER BY pg.RowNo;

        WITH Visible AS
        (
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 1 AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
              AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)))
            UNION ALL
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND n.DioceseId = @DioceseId AND n.ParishId = @ParishId AND n.IsDeleted = 0
              AND (@CanManage = 1
                   OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                            OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))))
            UNION ALL
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 1 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))
            UNION ALL
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.NewsParish AS np
            INNER JOIN dbo.News AS n ON n.Id = np.NewsId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND np.ParishId = @ParishId
              AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 0 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))
        )
        SELECT COUNT(1) AS TotalCount
        FROM Visible AS v
        WHERE (@Pattern IS NULL
               OR v.Title LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.NewsCategory AS sc WHERE sc.Id = v.CategoryId AND sc.Name LIKE @Pattern)
               OR CASE v.NewsType WHEN 1 THEN N'Vatican' WHEN 2 THEN N'Diocese' WHEN 3 THEN N'Parish' END LIKE @Pattern
               OR CONVERT(varchar(10), v.NewsDate, 101) LIKE @Pattern
               OR CASE v.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Archived' END LIKE @Pattern
               OR CONVERT(varchar(10), v.PublishAt, 101) LIKE @Pattern
               OR CASE WHEN v.IsFeatured = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@NewsType IS NULL OR v.NewsType = @NewsType)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The actions that change an existing item (2, 3, 7, 8, 10): the item must be a live item of the caller's scope, and the caller must manage the feature.
    DECLARE @Item int = CASE WHEN @ActionId IN (2, 3) THEN @Id ELSE @NewsId END;
    IF @ActionId IN (2, 3, 7, 8, 10)
       AND (@CanManage = 0
            OR NOT EXISTS (SELECT 1 FROM dbo.News AS n
                           WHERE n.Id = @Item AND n.DioceseId = @DioceseId AND n.IsDeleted = 0
                             AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId)))
    BEGIN
        IF @ActionId = 8
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
        ELSE IF @ActionId = 10
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
        ELSE
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE dbo.News SET IsDeleted = 1, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @NewFileId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The item row is locked so two uploads at once cannot both pass the count.
            UPDATE dbo.News SET UpdatedAt = UpdatedAt WHERE Id = @NewsId;

            IF (SELECT COUNT(1) FROM dbo.NewsFile WHERE NewsId = @NewsId AND Kind = @Kind) >= CASE WHEN @Kind = @ImageKind THEN @MaxImages ELSE @MaxAttachments END
            BEGIN
                COMMIT TRANSACTION;   -- nothing was changed; a COMMIT (not a ROLLBACK) keeps the procedure usable inside a caller's transaction
                SELECT -8 AS Result;
                RETURN;
            END

            INSERT INTO dbo.NewsFile (NewsId, Kind, OriginalName, StoredName, ContentType, SizeBytes, SortOrder, CreatedBy)
            SELECT @NewsId, @Kind, @OriginalName, @StoredName, @ContentType, @SizeBytes, ISNULL(MAX(f.SortOrder), 0) + 1, @CallerId
            FROM dbo.NewsFile AS f
            WHERE f.NewsId = @NewsId AND f.Kind = @Kind;
            SET @NewFileId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewFileId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Removed TABLE (StoredName nvarchar(100) NOT NULL);
        DELETE FROM dbo.NewsFile OUTPUT deleted.StoredName INTO @Removed (StoredName) WHERE Id = @FileId AND NewsId = @NewsId;
        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredName FROM @Removed) AS StoredName;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        DECLARE @Previous TABLE (PreviousStoredName nvarchar(100) NULL);
        IF @StoredName IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.News WHERE Id = @NewsId AND BannerStoredName IS NOT NULL)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
            RETURN;
        END

        UPDATE dbo.News
        SET BannerOriginalName = CASE WHEN @StoredName IS NULL THEN NULL ELSE @OriginalName END, BannerStoredName = @StoredName, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.BannerStoredName INTO @Previous (PreviousStoredName)
        WHERE Id = @NewsId;

        SELECT 1 AS Result, (SELECT TOP (1) PreviousStoredName FROM @Previous) AS PreviousStoredName;
        RETURN;
    END

    -- Insert (1) and update (2): an insert needs the right too.
    IF @ActionId = 1 AND @CanManage = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.NewsCategory AS c WHERE c.Id = @CategoryId AND c.IsDeleted = 0 AND (c.DioceseId IS NULL OR c.DioceseId = @DioceseId))
    BEGIN
        SELECT -5 AS Result;
        RETURN;
    END

    IF NOT ((@IsDiocesePortal = 1 AND @NewsType IN (1, 2)) OR (@IsDiocesePortal = 0 AND @NewsType IN (1, 3)))
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM @RoleIds AS x WHERE NOT EXISTS (SELECT 1 FROM @OfferedRoles AS o WHERE o.Id = x.Id))
    BEGIN
        SELECT -6 AS Result;
        RETURN;
    END

    DECLARE @StoreAllParishes bit = CASE WHEN @IsDiocesePortal = 1 THEN ISNULL(@AllParishes, 0) ELSE 0 END;
    IF @IsDiocesePortal = 1
       AND ((@StoreAllParishes = 0 AND NOT EXISTS (SELECT 1 FROM @ParishIds))
            OR EXISTS (SELECT 1 FROM @ParishIds AS x
                       WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = x.Id AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0)))
    BEGIN
        SELECT -7 AS Result;
        RETURN;
    END

    SET @Title = LTRIM(RTRIM(@Title));

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO dbo.News (DioceseId, ParishId, CategoryId, NewsType, Title, NewsDate, NewsTime, Author, ShortDescription, Description, VideoUrl, SourceUrl, Status, PublishAt,
                                  ExpiresAt, IsFeatured, AllParishes, CreatedBy)
            VALUES (@DioceseId, @ParishId, @CategoryId, @NewsType, @Title, @NewsDate, @NewsTime, @Author, @ShortDescription, @Description, @VideoUrl, @SourceUrl, @Status, @PublishAt,
                    @ExpiresAt, ISNULL(@IsFeatured, 0), @StoreAllParishes, @CallerId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE dbo.News
            SET CategoryId = @CategoryId, NewsType = @NewsType, Title = @Title, NewsDate = @NewsDate, NewsTime = @NewsTime, Author = @Author, ShortDescription = @ShortDescription,
                Description = @Description, VideoUrl = @VideoUrl, SourceUrl = @SourceUrl, Status = @Status, PublishAt = @PublishAt, ExpiresAt = @ExpiresAt,
                IsFeatured = ISNULL(@IsFeatured, 0), AllParishes = @StoreAllParishes, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE FROM dbo.NewsParish WHERE NewsId = @Id;
            DELETE FROM dbo.NewsRole WHERE NewsId = @Id;
            DELETE FROM dbo.NewsTag WHERE NewsId = @Id;
        END

        IF @IsDiocesePortal = 1 AND @StoreAllParishes = 0
            INSERT INTO dbo.NewsParish (NewsId, ParishId) SELECT @Id, x.Id FROM @ParishIds AS x;

        INSERT INTO dbo.NewsRole (NewsId, RoleId) SELECT @Id, x.Id FROM @RoleIds AS x;

        INSERT INTO dbo.NewsTag (NewsId, Tag)
        SELECT DISTINCT @Id, LTRIM(RTRIM(x.Tag)) FROM @Tags AS x WHERE LTRIM(RTRIM(x.Tag)) <> N'';

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
