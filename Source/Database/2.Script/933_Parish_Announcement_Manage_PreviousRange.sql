-- =============================================================================================================
-- Script      : 933_Parish_Announcement_Manage_PreviousRange.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Previous Announcements no longer lists the announcements that are still current (QA DEF-021). Parish.usp_Announcement_Manage, next version.
--               Copied from 514_Parish_AnnouncementConnectCardPost_SearchAllColumns.sql (its header holds the contract). The only change is the date range of action 5
--               (@FromDate given): a row that is current today (started, and with no end date or one not yet passed) is left out, because the list without a range shows it.
--               A range up to today therefore holds only announcements that have ended; a range into the future still shows those that have not started.
-- Indexes     : as 514 (the extra test is on columns the branches already read).
-- Depends on  : 514_Parish_AnnouncementConnectCardPost_SearchAllColumns.sql
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- =============================================================================================================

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
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate) AND (a.DateFrom > @Today OR a.DateTo < @Today)))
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
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate) AND (a.DateFrom > @Today OR a.DateTo < @Today)))
      AND (@SearchPattern IS NULL OR a.Title LIKE @SearchPattern OR CONVERT(varchar(10), a.DateFrom, 101) LIKE @SearchPattern OR CONVERT(varchar(10), a.DateTo, 101) LIKE @SearchPattern OR (a.ParishId IS NULL AND N'Diocese: ' LIKE @SearchPattern)
           OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS sa LEFT JOIN dbo.Role AS sr ON sr.Id = sa.AudienceId LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Ministries Head')) AS sc (Id, Name) ON sc.Id = sa.AudienceId WHERE sa.AnnouncementId = a.Id AND COALESCE(sr.Name, sc.Name) LIKE @SearchPattern))
    UNION
    SELECT a.Id, a.DateFrom, a.Title
    FROM dbo.Announcement AS a
    WHERE a.DioceseId = @DioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate) AND (a.DateFrom > @Today OR a.DateTo < @Today)))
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
