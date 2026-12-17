-- =============================================================================================================
-- Script      : 935_Parish_Livestream_Get_HomilyOrder.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Recorded Homilies follow the Sort Order of the video (QA DEF-093: the field was saved but not used). Parish.usp_Livestream_Get, next version.
--               Copied from 858_Parish_Prayer_Combined.sql. The only change is the order of the five homilies: SortOrder, then the newest first (the videos of the other kinds
--               were already sorted by it). Every homily with the same Sort Order (0 by default) keeps the order it had.
-- Indexes     : as 858.
-- Depends on  : 858_Parish_Prayer_Combined.sql
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Livestream_Get
    @ParishId int,
    @UserId   int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Now datetime2(0) = SYSUTCDATETIME(), @FeaturedId int;

    -- The featured event: the latest one that started within the last 24 hours, else the next one.
    SELECT TOP (1) @FeaturedId = Id FROM Parish.LivestreamEvent
    WHERE ParishId = @ParishId AND IsDeleted = 0 AND StartsAt <= @Now AND StartsAt >= DATEADD(HOUR, -24, @Now)
    ORDER BY StartsAt DESC, Id DESC;

    IF @FeaturedId IS NULL
        SELECT TOP (1) @FeaturedId = Id FROM Parish.LivestreamEvent
        WHERE ParishId = @ParishId AND IsDeleted = 0 AND StartsAt > @Now
        ORDER BY StartsAt, Id;

    SELECT e.Id, e.Title, e.Presider, e.StartsAt, e.EndsAt, e.WhenText, e.StreamUrl, e.ReplayUrl,
           CAST(CASE WHEN e.StartsAt > @Now THEN 1 WHEN e.EndsAt >= @Now THEN 2 ELSE 3 END AS int) AS Status
    FROM Parish.LivestreamEvent AS e WHERE e.Id = @FeaturedId;

    SELECT TOP (10) e.Id, e.Title, e.WhenText, e.Tag FROM Parish.LivestreamEvent AS e
    WHERE e.ParishId = @ParishId AND e.IsDeleted = 0 AND e.StartsAt > @Now AND e.Id <> ISNULL(@FeaturedId, 0)
    ORDER BY e.StartsAt, e.Id;

    SELECT TOP (5) v.Id, v.Title, v.Subtitle, v.DurationSeconds, v.VideoUrl FROM Parish.ParishVideo AS v
    WHERE v.ParishId = @ParishId AND v.IsDeleted = 0 AND v.Kind = 1
    ORDER BY v.SortOrder, v.PublishedOn DESC, v.Id DESC;

    SELECT v.Id, v.Title, v.Category, v.DurationSeconds, v.VideoUrl, CAST(ISNULL(p.Status, 0) AS int) AS Progress
    FROM Parish.ParishVideo AS v LEFT JOIN Parish.VideoProgress AS p ON p.VideoId = v.Id AND p.UserId = @UserId
    WHERE v.ParishId = @ParishId AND v.IsDeleted = 0 AND v.Kind = 2
    ORDER BY v.SortOrder, v.PublishedOn DESC, v.Id;
END
GO
