-- The Pastor may change and delete every announcement and connect card of the parish (Doc/Migration/ParishPortal/README.md, owner decisions P66 and P68 of
-- 2026-11-14, rework R7 and R8 of .claude/phases/Parish/PHASES.md). Until now only the author could (the legacy rule, P54 and P58).
--
-- Parish.usp_Announcement_Manage (first version in 092_Parish_PastorMessageAnnouncement.sql): actions 2 (update) and 3 (delete) answer -7 only when the caller is
--   neither the author nor the Pastor (@RoleId 6, the token's role); CanEdit of actions 4 and 5 is 1 for the author and for the Pastor on a parish announcement
--   (a diocese announcement stays read-only in the parish). The ActionIds, the parameters and the result shapes are unchanged.
-- Parish.usp_ConnectCard_Manage (first version in 094_Parish_ConnectCard.sql): actions 2 (update), 3 (delete), 7 (add image) and 8 (remove image) accept the author
--   and the Pastor; CanEdit of actions 4 and 5 likewise. The ActionIds, the parameters and the result shapes are unchanged.
-- The Admin (role 1) still sees everything but changes only his own rows: the owner named the Pastor only.
-- Depends on: 092_Parish_PastorMessageAnnouncement.sql, 094_Parish_ConnectCard.sql. Safe to run more than once. Run with sqlcmd -I.
-- Plan check: the list branches (action 5) are unchanged; @CanChangeAny is a variable in the projection of the page rows only, so the plans of 092 and 094 hold.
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
               FROM Parish.MinistryMember AS mm
                    INNER JOIN Parish.Ministry AS mi ON mi.Id = mm.MinistryId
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
      AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
      AND (@SeesAll = 1 OR a.CreatedBy = @UserId)
    UNION
    SELECT a.Id, a.DateFrom, a.Title
    FROM (SELECT DISTINCT aa.AnnouncementId FROM dbo.AnnouncementAudience AS aa INNER JOIN @Mine AS m ON m.AudienceId = aa.AudienceId) AS x
         INNER JOIN dbo.Announcement AS a ON a.Id = x.AnnouncementId
    WHERE @SeesAll = 0 AND a.ParishId = @ParishId AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate)))
      AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
    UNION
    SELECT a.Id, a.DateFrom, a.Title
    FROM dbo.Announcement AS a
    WHERE a.DioceseId = @DioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate)))
      AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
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
