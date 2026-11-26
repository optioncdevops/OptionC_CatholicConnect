-- Convert a finished event into a news item (owner request 2026-11-26, Diocese and Parish portals). Shared by both portals through the DPCommon library, so the objects are
-- in dbo, like News (script 158) and Events (script 161).
-- dbo.News.SourceEventId  int NULL, the event a news item was converted from (NULL for a news item written on the form). FK_News_SourceEvent to dbo.ChurchEvent (Id).
--                         UX_News_SourceEventId: unique among the live news items (WHERE SourceEventId IS NOT NULL AND IsDeleted = 0), so an event has at most one live news
--                         item made from it; once that news item is deleted the event can be converted again. The index also serves the "already converted" probe.
-- dbo.usp_NewsConversion_Manage (dbo.usp_News_Manage of script 158 is not changed): @DioceseId, @ParishId (NULL = Diocese portal, else the Parish portal user's parish),
-- @CallerId (the signed-in user: the creator) and @CanManage (1 when the caller holds Read/Write on the News feature of the portal; computed by the service from the menu
-- right, never from the request) come from the token. @ActionId in ascending order with no gaps (DefaultNumber), an unknown value THROWs 50001:
--   1 = convert (One)       @EventId, @CategoryId (a news category). The event must be an event of the caller's own scope (Diocese portal: a diocese event, ParishId NULL, of the
--                           diocese; Parish portal: an event of @ParishId, never a diocese event), not deleted, Published (Status 2) and finished (LastDate before today, UTC: the
--                           "past" rule of the event list, script 161 action 5 @When 2). The news item is created in one transaction as a Draft (Status 1, PublishAt now, no
--                           expiry, not featured) of the caller's scope: NewsType 2 Diocese (Diocese portal) or 3 Parish (Parish portal); Title, ShortDescription and Description
--                           (already sanitized) of the event; NewsDate the event's StartDate, NewsTime its TimeFrom (NULL for an all-day event); no author, links or tags;
--                           AllParishes of the event (a diocese item); the event's target parishes that are still live main parishes of the diocese (dbo.ChurchEventParish ->
--                           dbo.NewsParish); the event's audience roles (dbo.ChurchEventRole -> dbo.NewsRole); SourceEventId = @EventId. The event itself is not changed.
--                           One row Result, NewsId: 1 converted (NewsId the new item); -9 already converted (NewsId the live news item made from the event earlier; nothing is
--                           written); 0 no such event in the caller's scope, deleted, or @CanManage 0; -10 the event is not Published; -11 the event has not finished; -5 the
--                           category is not a live system news category or one of the diocese. NewsId is NULL unless the Result is 1 or -9. The already-converted probe and the
--                           insert run under UPDLOCK, HOLDLOCK on the key range of UX_News_SourceEventId, so two conversions at once cannot both insert; the unique index is the
--                           last guard.
--   2 = source files (Two)  @NewsId. The files of the event a news item of the caller's scope was converted from, for the service to copy into the News folder (new stored
--                           names, then dbo.usp_News_Manage actions 10 and 7): one result set Kind (0 the banner, 1 a gallery image, 2 the flyer), OriginalName, StoredName,
--                           ContentType, SizeBytes (NULL for the banner), by Kind, SortOrder, Id. No row when the news item is not a live, converted item of the scope or the caller
--                           may not manage.
-- Depends on: 158_dbo_News.sql, 161_dbo_ChurchEvent.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Edited on the day it was written, before any other session used it (each edit applied twice): the first version was a procedure without @ActionId,
-- dbo.usp_News_ConvertEvent, returning the outcome and the files as three result sets, which INSERT ... EXEC cannot read; it is dropped here.
-- Checked on the shared development database: Source/Tests/Database/Diocese/phase-11-communication-content/check_489.sql (one transaction, rolled back).

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'dbo.News', N'SourceEventId') IS NULL
    ALTER TABLE dbo.News ADD SourceEventId int NULL;
GO

IF OBJECT_ID(N'dbo.FK_News_SourceEvent', N'F') IS NULL
    ALTER TABLE dbo.News ADD CONSTRAINT FK_News_SourceEvent FOREIGN KEY (SourceEventId) REFERENCES dbo.ChurchEvent (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.News') AND name = N'UX_News_SourceEventId')
    CREATE UNIQUE INDEX UX_News_SourceEventId ON dbo.News (SourceEventId) WHERE SourceEventId IS NOT NULL AND IsDeleted = 0;
GO

DROP PROCEDURE IF EXISTS dbo.usp_News_ConvertEvent;
GO

CREATE OR ALTER PROCEDURE dbo.usp_NewsConversion_Manage
    @ActionId   int,
    @DioceseId  int,
    @ParishId   int = NULL,
    @CallerId   int,
    @CanManage  bit = 0,
    @EventId    int = NULL,
    @CategoryId int = NULL,
    @NewsId     int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 2
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Draft tinyint = 1, @Published tinyint = 2, @DioceseNewsType tinyint = 2, @ParishNewsType tinyint = 3, @BannerKind tinyint = 0;
    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @IsDiocesePortal bit = CASE WHEN @ParishId IS NULL THEN 1 ELSE 0 END;

    -- Source files (2): the event of a live converted news item of the caller's scope.
    IF @ActionId = 2
    BEGIN
        DECLARE @SourceEventId int = NULL;
        SELECT @SourceEventId = n.SourceEventId
        FROM dbo.News AS n
        WHERE @CanManage = 1 AND n.Id = @NewsId AND n.DioceseId = @DioceseId AND n.IsDeleted = 0 AND n.SourceEventId IS NOT NULL
          AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId);

        SELECT x.Kind, x.OriginalName, x.StoredName, x.ContentType, x.SizeBytes
        FROM (SELECT @BannerKind AS Kind, ISNULL(e.BannerOriginalName, e.BannerStoredName) AS OriginalName, e.BannerStoredName AS StoredName,
                     CASE WHEN e.BannerStoredName LIKE N'%.png' THEN N'image/png' ELSE N'image/jpeg' END AS ContentType, CAST(NULL AS int) AS SizeBytes, 0 AS SortOrder, 0 AS Id
              FROM dbo.ChurchEvent AS e
              WHERE e.Id = @SourceEventId AND e.BannerStoredName IS NOT NULL
              UNION ALL
              SELECT f.Kind, f.OriginalName, f.StoredName, f.ContentType, f.SizeBytes, f.SortOrder, f.Id
              FROM dbo.ChurchEventFile AS f
              WHERE f.ChurchEventId = @SourceEventId) AS x
        ORDER BY x.Kind, x.SortOrder, x.Id;
        RETURN;
    END

    -- Convert (1).
    DECLARE @Result int = 0, @EventStatus tinyint = NULL, @EventLastDate date = NULL;
    SET @NewsId = NULL;

    SELECT @EventStatus = e.Status, @EventLastDate = e.LastDate
    FROM dbo.ChurchEvent AS e
    WHERE e.Id = @EventId AND e.DioceseId = @DioceseId AND e.IsDeleted = 0
      AND ((@IsDiocesePortal = 1 AND e.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND e.ParishId = @ParishId));

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @CanManage = 1 AND @EventStatus IS NOT NULL
        BEGIN
            SELECT @NewsId = n.Id
            FROM dbo.News AS n WITH (UPDLOCK, HOLDLOCK)
            WHERE n.SourceEventId = @EventId AND n.IsDeleted = 0;

            SET @Result = CASE
                              WHEN @NewsId IS NOT NULL THEN -9
                              WHEN @EventStatus <> @Published THEN -10
                              WHEN @EventLastDate >= @Today THEN -11
                              WHEN NOT EXISTS (SELECT 1 FROM dbo.NewsCategory AS c
                                               WHERE c.Id = @CategoryId AND c.IsDeleted = 0 AND (c.DioceseId IS NULL OR c.DioceseId = @DioceseId)) THEN -5
                              ELSE 1
                          END;
        END

        IF @Result = 1
        BEGIN
            INSERT INTO dbo.News (DioceseId, ParishId, CategoryId, NewsType, Title, NewsDate, NewsTime, Author, ShortDescription, Description, VideoUrl, SourceUrl, Status,
                                  PublishAt, ExpiresAt, IsFeatured, AllParishes, SourceEventId, CreatedBy)
            SELECT @DioceseId, @ParishId, @CategoryId, CASE WHEN @IsDiocesePortal = 1 THEN @DioceseNewsType ELSE @ParishNewsType END, e.Title, e.StartDate,
                   CASE WHEN e.IsAllDay = 1 THEN NULL ELSE e.TimeFrom END, NULL, e.ShortDescription, e.Description, NULL, NULL, @Draft, @Now, NULL, 0,
                   CASE WHEN @IsDiocesePortal = 1 THEN e.AllParishes ELSE 0 END, e.Id, @CallerId
            FROM dbo.ChurchEvent AS e
            WHERE e.Id = @EventId;
            SET @NewsId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.NewsParish (NewsId, ParishId)
            SELECT @NewsId, ep.ParishId
            FROM dbo.ChurchEventParish AS ep
            INNER JOIN dbo.ChurchEvent AS e ON e.Id = ep.ChurchEventId
            INNER JOIN dbo.Parish AS p ON p.Id = ep.ParishId
            WHERE ep.ChurchEventId = @EventId AND @IsDiocesePortal = 1 AND e.AllParishes = 0
              AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

            INSERT INTO dbo.NewsRole (NewsId, RoleId)
            SELECT @NewsId, er.RoleId
            FROM dbo.ChurchEventRole AS er
            WHERE er.ChurchEventId = @EventId;
        END

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH

    SELECT @Result AS Result, CASE WHEN @Result IN (1, -9) THEN @NewsId END AS NewsId;
END
GO
