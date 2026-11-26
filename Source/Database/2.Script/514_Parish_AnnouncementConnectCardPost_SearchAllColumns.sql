-- Parish communication lists: the search box matches every column the grid shows, not only the start of the title or the name.
-- Procedures (ActionId 5, list): usp_Announcement_Manage, usp_ConnectCard_Manage, usp_Post_Manage (posts, blogs and the other post kinds).
-- @Search now matches, anywhere in the text and in any case (same method as script 168, wildcards of the typed text escaped):
--   Announcement: title, date from and date to (MM/DD/YYYY), post to (every audience name the grid prints; "Diocese" also matches the announcements of the diocese, which the grid prefixes with "Diocese:").
--   Connect card: card name, card type name, show to (every role name), date from and date to.
--   Post: title, date, category name, posted by ("First Last"), status text (Active / Inactive), likes / dislikes as the grid prints them ("3 / 1"), comment count.
-- The page and the count use the same predicate (the announcement and connect card lists read one visible set, filtered in the same statement). Nothing else changes: the same parameters, result sets, sorting,
-- paging and every other ActionId as in scripts 100 (announcement), 097 (connect card) and 095 (post).
-- The parish scope, the audience / author visibility rules, the type, category, tag and date filters and the IsDeleted filters stay first, so the scan stays bounded to one parish.
-- Cost: a contains-match cannot use an index seek (the announcement and post prefix match could on title); a parish has some hundreds to a few thousand posts, so check the plan on realistic volume.
-- Parish.usp_Newsletter_Manage (script 093) is not changed: no backend code calls it any more, the newsletter grid reads dbo.usp_Newsletter_Manage (script 552).
-- Depends on: 100_Parish_MinistryTables.sql, 097_Parish_PastorEditsAnnouncementConnectCard.sql, 095_Parish_Post.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Announcement_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int                          = NULL,
    @RoleId         int                          = NULL,
    @Id             int                          = NULL,
    @Title          nvarchar(200)                = NULL,
    @Content        nvarchar(max)                = NULL,
    @DateFrom       date                         = NULL,
    @DateTo         date                         = NULL,
    @Audiences      dbo.AnnouncementAudienceType READONLY,
    @FromDate       date                         = NULL,
    @ToDate         date                         = NULL,
    @PageNumber     int                          = 1,
    @PageSize       int                          = 10,
    @Search         nvarchar(100)                = NULL,
    @SortBy         nvarchar(50)                 = NULL,
    @SortDescending bit                          = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT p.DioceseId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0);
    -- The author, and the Pastor (role 6) for every announcement of the parish (owner decision P66), may change or delete an announcement.
    DECLARE @CanChangeAny bit = CASE WHEN @RoleId = 6 THEN 1 ELSE 0 END;

    -- The roles a parish may address (the Admin and the pastors see every parish announcement anyway), with the three legacy codes.
    DECLARE @Offered TABLE (AudienceId int NOT NULL PRIMARY KEY, Name nvarchar(50) NOT NULL, SortOrder int NOT NULL);
    IF @ActionId IN (1, 2, 6)
    BEGIN
        INSERT INTO @Offered (AudienceId, Name, SortOrder) VALUES (-1, N'All', 1), (-4, N'Family Head', 2), (-6, N'Ministries Head', 3);
        INSERT INTO @Offered (AudienceId, Name, SortOrder)
        SELECT r.Id, r.Name, 4
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0 AND r.RoleType IN (0, 2) AND (r.ParishId IS NULL OR r.ParishId = @ParishId) AND r.Id NOT IN (1, 6, 11, 12);
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND @CanChangeAny = 0 AND NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND CreatedBy = @UserId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Audiences) OR EXISTS (SELECT 1 FROM @Audiences AS a WHERE NOT EXISTS (SELECT 1 FROM @Offered AS o WHERE o.AudienceId = a.AudienceId))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Announcement WITH (UPDLOCK, HOLDLOCK)
                   WHERE DioceseId = @DioceseId AND ParishId = @ParishId AND Title = @Title AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, DateTo, CreatedBy)
                VALUES (@DioceseId, @ParishId, @Title, @Content, @DateFrom, @DateTo, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE dbo.Announcement
                SET Title = @Title, Content = @Content, DateFrom = @DateFrom, DateTo = @DateTo, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM dbo.AnnouncementAudience WHERE AnnouncementId = @Id;
            END

            INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId) SELECT @Id, a.AudienceId FROM @Audiences AS a;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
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
        IF NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @CanChangeAny = 0 AND NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND CreatedBy = @UserId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE dbo.Announcement SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT o.AudienceId AS Id, o.Name FROM @Offered AS o ORDER BY o.SortOrder, o.Name;
        RETURN;
    END

    -- The audiences the caller matches (actions 4 and 5).
    DECLARE @SeesAll bit = CASE WHEN @RoleId IN (1, 6) THEN 1 ELSE 0 END;
    DECLARE @MemberId int = (SELECT m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0);
    DECLARE @Mine TABLE (AudienceId int NOT NULL PRIMARY KEY);
    INSERT INTO @Mine (AudienceId) VALUES (-1);
    IF @RoleId > 0
        INSERT INTO @Mine (AudienceId) VALUES (@RoleId);
    IF EXISTS (SELECT 1 FROM Parish.Family AS f WHERE f.HeadMemberId = @MemberId AND f.ParishId = @ParishId AND f.IsDeleted = 0)
        INSERT INTO @Mine (AudienceId) VALUES (-4);
    IF EXISTS (SELECT 1
               FROM Parish.vw_MinistryMember AS mm
                    INNER JOIN Parish.vw_Ministry AS mi ON mi.Id = mm.MinistryId
               WHERE mi.ParishId = @ParishId AND mi.IsDeleted = 0 AND mm.IsDeleted = 0 AND mm.Status = 1 AND mm.ManagementRoleId IN (1, 2)
                 AND ((mm.PersonType = 10 AND mm.MemberId = @MemberId) OR (mm.PersonType = 6 AND mm.UserId = @UserId)))
        INSERT INTO @Mine (AudienceId) VALUES (-6);
    DECLARE @MineDiocese TABLE (AudienceId int NOT NULL PRIMARY KEY);
    INSERT INTO @MineDiocese (AudienceId) VALUES (-1), (-3);
    IF @RoleId > 0
        INSERT INTO @MineDiocese (AudienceId) VALUES (@RoleId);

    DECLARE @Today date = CAST(SYSDATETIME() AS date);
    DECLARE @Visible TABLE (Id int NOT NULL PRIMARY KEY, DateFrom date NOT NULL, Title nvarchar(200) NOT NULL);

    -- Three set-based branches (a UNION removes the overlaps): the parish rows the caller sees by role or authorship; the parish rows whose audience the caller
    -- matches, driven from IX_AnnouncementAudience_AudienceId; the diocese rows addressed to the parish level.
    INSERT INTO @Visible (Id, DateFrom, Title)
    SELECT a.Id, a.DateFrom, a.Title
    FROM dbo.Announcement AS a
    WHERE a.ParishId = @ParishId AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate)))
      AND (@SearchPattern IS NULL OR a.Title LIKE @SearchPattern OR CONVERT(varchar(10), a.DateFrom, 101) LIKE @SearchPattern OR CONVERT(varchar(10), a.DateTo, 101) LIKE @SearchPattern OR (a.ParishId IS NULL AND N'Diocese: ' LIKE @SearchPattern)
           OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS sa LEFT JOIN dbo.Role AS sr ON sr.Id = sa.AudienceId LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Ministries Head')) AS sc (Id, Name) ON sc.Id = sa.AudienceId WHERE sa.AnnouncementId = a.Id AND COALESCE(sr.Name, sc.Name) LIKE @SearchPattern))
      AND (@SeesAll = 1 OR a.CreatedBy = @UserId)
    UNION
    SELECT a.Id, a.DateFrom, a.Title
    FROM (SELECT DISTINCT aa.AnnouncementId FROM dbo.AnnouncementAudience AS aa INNER JOIN @Mine AS m ON m.AudienceId = aa.AudienceId) AS x
         INNER JOIN dbo.Announcement AS a ON a.Id = x.AnnouncementId
    WHERE @SeesAll = 0 AND a.ParishId = @ParishId AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate)))
      AND (@SearchPattern IS NULL OR a.Title LIKE @SearchPattern OR CONVERT(varchar(10), a.DateFrom, 101) LIKE @SearchPattern OR CONVERT(varchar(10), a.DateTo, 101) LIKE @SearchPattern OR (a.ParishId IS NULL AND N'Diocese: ' LIKE @SearchPattern)
           OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS sa LEFT JOIN dbo.Role AS sr ON sr.Id = sa.AudienceId LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Ministries Head')) AS sc (Id, Name) ON sc.Id = sa.AudienceId WHERE sa.AnnouncementId = a.Id AND COALESCE(sr.Name, sc.Name) LIKE @SearchPattern))
    UNION
    SELECT a.Id, a.DateFrom, a.Title
    FROM dbo.Announcement AS a
    WHERE a.DioceseId = @DioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate)))
      AND (@SearchPattern IS NULL OR a.Title LIKE @SearchPattern OR CONVERT(varchar(10), a.DateFrom, 101) LIKE @SearchPattern OR CONVERT(varchar(10), a.DateTo, 101) LIKE @SearchPattern OR (a.ParishId IS NULL AND N'Diocese: ' LIKE @SearchPattern)
           OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS sa LEFT JOIN dbo.Role AS sr ON sr.Id = sa.AudienceId LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Ministries Head')) AS sc (Id, Name) ON sc.Id = sa.AudienceId WHERE sa.AnnouncementId = a.Id AND COALESCE(sr.Name, sc.Name) LIKE @SearchPattern))
      AND ((@SeesAll = 1 AND EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa WHERE aa.AnnouncementId = a.Id AND aa.AudienceId <> -5))
           OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa INNER JOIN @MineDiocese AS m ON m.AudienceId = aa.AudienceId WHERE aa.AnnouncementId = a.Id))
    OPTION (RECOMPILE);
    IF @ActionId = 4
    BEGIN
        SELECT a.Id, a.Title, a.Content, a.DateFrom, a.DateTo, CAST(CASE WHEN a.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN a.ParishId = @ParishId AND (a.CreatedBy = @UserId OR @CanChangeAny = 1) THEN 1 ELSE 0 END AS bit) AS CanEdit,
               CONCAT_WS(N' ', u.FirstName, u.LastName) AS AuthorName
        FROM @Visible AS v
             INNER JOIN dbo.Announcement AS a ON a.Id = v.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = a.CreatedBy;

        SELECT aa.AudienceId AS Id, COALESCE(r.Name, codes.Name) AS Name
        FROM @Visible AS v
             INNER JOIN dbo.AnnouncementAudience AS aa ON aa.AnnouncementId = v.Id
             LEFT JOIN dbo.Role AS r ON r.Id = aa.AudienceId
             LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Ministries Head'))
                       AS codes (Id, Name) ON codes.Id = aa.AudienceId
        ORDER BY CASE aa.AudienceId WHEN -1 THEN 1 WHEN -4 THEN 2 WHEN -6 THEN 3 WHEN -3 THEN 4 WHEN -2 THEN 5 WHEN -5 THEN 6 ELSE 7 END, COALESCE(r.Name, codes.Name);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM @Visible AS v
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN v.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN v.Title END DESC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN v.DateFrom END ASC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN v.Id END ASC,
                 v.DateFrom DESC, v.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id, a.Title, a.DateFrom, a.DateTo, CAST(CASE WHEN a.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN a.ParishId = @ParishId AND (a.CreatedBy = @UserId OR @CanChangeAny = 1) THEN 1 ELSE 0 END AS bit) AS CanEdit,
               (SELECT STRING_AGG(COALESCE(r.Name, codes.Name), N', ') WITHIN GROUP (ORDER BY CASE aa.AudienceId WHEN -1 THEN 1 WHEN -4 THEN 2 WHEN -6 THEN 3 WHEN -3 THEN 4 WHEN -2 THEN 5 WHEN -5 THEN 6 ELSE 7 END, COALESCE(r.Name, codes.Name))
                FROM dbo.AnnouncementAudience AS aa
                     LEFT JOIN dbo.Role AS r ON r.Id = aa.AudienceId
                     LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Ministries Head'))
                               AS codes (Id, Name) ON codes.Id = aa.AudienceId
                WHERE aa.AnnouncementId = a.Id) AS PostTo
        FROM @Page AS pg
             INNER JOIN dbo.Announcement AS a ON a.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Visible;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Announcement_Manage: unknown @ActionId.', 1;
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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @MaxImages int = 10;
    DECLARE @Today date = CAST(SYSDATETIME() AS date);
    -- The Admin and the Pastor see every card.
    DECLARE @SeesAll bit = CASE WHEN @RoleId IN (1, 6) THEN 1 ELSE 0 END;
    -- The author, and the Pastor (role 6) for every card of the parish (owner decision P68), may change or delete a card and its gallery.
    DECLARE @CanChangeAny bit = CASE WHEN @RoleId = 6 THEN 1 ELSE 0 END;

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

            IF @CanChangeAny = 0 AND NOT EXISTS (SELECT 1 FROM Parish.ConnectCard WHERE Id = @Id AND CreatedBy = @UserId)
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

        IF @CanChangeAny = 0 AND NOT EXISTS (SELECT 1 FROM Parish.ConnectCard WHERE Id = @Id AND CreatedBy = @UserId)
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
        IF NOT EXISTS (SELECT 1 FROM Parish.ConnectCard WITH (UPDLOCK) WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0 AND TypeId = 8 AND (CreatedBy = @UserId OR @CanChangeAny = 1))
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
                   CAST(CASE WHEN c.CreatedBy = @UserId OR @CanChangeAny = 1 THEN 1 ELSE 0 END AS bit) AS CanEdit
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
          AND (@SearchPattern IS NULL OR c.Name LIKE @SearchPattern OR CONVERT(varchar(10), c.DateFrom, 101) LIKE @SearchPattern OR CONVERT(varchar(10), c.DateTo, 101) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.ConnectCardType AS st WHERE st.Id = c.TypeId AND st.Name LIKE @SearchPattern)
               OR EXISTS (SELECT 1 FROM Parish.ConnectCardAudience AS sa INNER JOIN dbo.Role AS sr ON sr.Id = sa.RoleId WHERE sa.CardId = c.Id AND sr.Name LIKE @SearchPattern))
          AND (@SeesAll = 1 OR c.CreatedBy = @UserId)
        UNION
        SELECT c.Id, c.Name, c.DateFrom, c.TypeId
        FROM Parish.ConnectCardAudience AS a
             INNER JOIN Parish.ConnectCard AS c ON c.Id = a.CardId
        WHERE @SeesAll = 0 AND a.RoleId = @RoleId AND c.ParishId = @ParishId AND c.IsDeleted = 0 AND c.DateFrom <= @Today AND c.DateTo >= @Today
          AND (@TypeId IS NULL OR c.TypeId = @TypeId)
          AND (@SearchPattern IS NULL OR c.Name LIKE @SearchPattern OR CONVERT(varchar(10), c.DateFrom, 101) LIKE @SearchPattern OR CONVERT(varchar(10), c.DateTo, 101) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.ConnectCardType AS st WHERE st.Id = c.TypeId AND st.Name LIKE @SearchPattern)
               OR EXISTS (SELECT 1 FROM Parish.ConnectCardAudience AS sa INNER JOIN dbo.Role AS sr ON sr.Id = sa.RoleId WHERE sa.CardId = c.Id AND sr.Name LIKE @SearchPattern))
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
               CAST(CASE WHEN c.CreatedBy = @UserId OR @CanChangeAny = 1 THEN 1 ELSE 0 END AS bit) AS CanEdit,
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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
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
          AND (@SearchPattern IS NULL OR p.Title LIKE @SearchPattern OR CONVERT(varchar(10), p.PostDate, 101) LIKE @SearchPattern OR CASE WHEN p.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.PostCategory AS sc WHERE sc.Id = p.CategoryId AND sc.Name LIKE @SearchPattern)
               OR EXISTS (SELECT 1 FROM dbo.UserDetails AS su WHERE su.Id = p.CreatedBy AND CONCAT_WS(N' ', su.FirstName, su.LastName) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.PostReaction AS sr WHERE sr.PostId = p.Id AND sr.IsLike = 1) AS nvarchar(20)) + N' / ' + CAST((SELECT COUNT(1) FROM Parish.PostReaction AS sr WHERE sr.PostId = p.Id AND sr.IsLike = 0) AS nvarchar(20)) LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.PostComment AS spc WHERE spc.PostId = p.Id AND spc.IsDeleted = 0) AS nvarchar(20)) LIKE @SearchPattern)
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
          AND (@SearchPattern IS NULL OR p.Title LIKE @SearchPattern OR CONVERT(varchar(10), p.PostDate, 101) LIKE @SearchPattern OR CASE WHEN p.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.PostCategory AS sc WHERE sc.Id = p.CategoryId AND sc.Name LIKE @SearchPattern)
               OR EXISTS (SELECT 1 FROM dbo.UserDetails AS su WHERE su.Id = p.CreatedBy AND CONCAT_WS(N' ', su.FirstName, su.LastName) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.PostReaction AS sr WHERE sr.PostId = p.Id AND sr.IsLike = 1) AS nvarchar(20)) + N' / ' + CAST((SELECT COUNT(1) FROM Parish.PostReaction AS sr WHERE sr.PostId = p.Id AND sr.IsLike = 0) AS nvarchar(20)) LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.PostComment AS spc WHERE spc.PostId = p.Id AND spc.IsDeleted = 0) AS nvarchar(20)) LIKE @SearchPattern)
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

