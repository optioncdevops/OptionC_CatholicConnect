-- =============================================================================================================
-- Script      : 934_Parish_MassSchedule_Manage_TimeCount.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : The count of the Mass Schedule list equals the rows of the schedule it opens (QA DEF-046: 3 in the list, 4 in the schedule). Parish.usp_MassSchedule_Manage, next version.
--               Copied from 089_Parish_MassSchedule.sql (its header holds the contract). The only change is ScheduleCount of action 5: the times of the church's schedules (one row
--               each in action 6) instead of the schedules, which hold one or more times each.
-- Indexes     : as 089 (Parish.MassScheduleTime is read by its schedule).
-- Depends on  : 089_Parish_MassSchedule.sql
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_MassSchedule_Manage
    @ActionId     int,
    @ParishId     int,
    @ChurchId     int                          = NULL,
    @Id           int                          = NULL,
    @TypeId       tinyint                      = NULL,
    @ScheduleDate date                         = NULL,
    @Description  nvarchar(150)                = NULL,
    @Days         Parish.MassScheduleDayType   READONLY,
    @Times        Parish.MassScheduleTimeType  READONLY,
    @CreatedBy    int                          = NULL,
    @UpdatedBy    int                          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The schedule's church and type for every action on an existing schedule (never the request's).
    IF @ActionId IN (2, 3, 4)
    BEGIN
        SELECT @ChurchId = s.ParishId, @TypeId = s.TypeId
        FROM Parish.MassSchedule AS s
             INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId
        WHERE s.Id = @Id AND s.IsDeleted = 0 AND p.IsDeleted = 0 AND (p.Id = @ParishId OR p.MainParishId = @ParishId);

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId IN (2, 3)
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = @ChurchId AND p.IsDeleted = 0 AND (p.Id = @ParishId OR p.MainParishId = @ParishId))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF (@TypeId IN (2, 3) AND (NOT EXISTS (SELECT 1 FROM @Days)
                                   OR EXISTS (SELECT 1 FROM @Days AS d LEFT JOIN Parish.MassDay AS md ON md.Id = d.DayId
                                              WHERE md.Id IS NULL OR md.IsWeekly <> CASE WHEN @TypeId = 2 THEN 1 ELSE 0 END)))
           OR (@TypeId NOT IN (2, 3) AND EXISTS (SELECT 1 FROM @Days))
           OR NOT EXISTS (SELECT 1 FROM Parish.MassType WHERE Id = @TypeId)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @TypeId IN (4, 5) AND @ScheduleDate IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Times)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Times AS t WHERE NOT EXISTS (SELECT 1 FROM Parish.MassPlace AS mp WHERE mp.Id = t.PlaceId AND mp.ParishId = @ParishId AND mp.IsDeleted = 0))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Times AS t WHERE NOT EXISTS (SELECT 1 FROM dbo.Language AS l WHERE l.Id = t.LanguageId AND l.IsActive = 1))
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1
                   FROM Parish.MassSchedule AS s WITH (UPDLOCK, HOLDLOCK)
                   WHERE s.ParishId = @ChurchId AND s.IsDeleted = 0 AND (@ActionId = 1 OR s.Id <> @Id)
                     AND ((@TypeId = 1 AND s.TypeId = 1)
                          OR (@TypeId IN (2, 3) AND s.TypeId = @TypeId
                              AND EXISTS (SELECT 1 FROM Parish.MassScheduleDay AS sd INNER JOIN @Days AS d ON d.DayId = sd.DayId WHERE sd.ScheduleId = s.Id))
                          OR (@TypeId IN (4, 5) AND s.TypeId IN (4, 5) AND s.ScheduleDate = @ScheduleDate)))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.MassSchedule (ParishId, TypeId, ScheduleDate, Description, CreatedBy)
                VALUES (@ChurchId, @TypeId, CASE WHEN @TypeId IN (4, 5) THEN @ScheduleDate END, @Description, @CreatedBy);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.MassSchedule
                SET ScheduleDate = CASE WHEN @TypeId IN (4, 5) THEN @ScheduleDate END, Description = @Description, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM Parish.MassScheduleDay WHERE ScheduleId = @Id;
                DELETE FROM Parish.MassScheduleTime WHERE ScheduleId = @Id;
            END

            INSERT INTO Parish.MassScheduleDay (ScheduleId, DayId) SELECT @Id, d.DayId FROM @Days AS d;
            INSERT INTO Parish.MassScheduleTime (ScheduleId, RowNo, StartsAt, PlaceId, LanguageId, Note)
            SELECT @Id, t.RowNo, t.StartsAt, t.PlaceId, t.LanguageId, t.Note FROM @Times AS t;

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
        UPDATE Parish.MassSchedule SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT s.Id, s.ParishId AS ChurchId, p.Name AS ChurchName, s.TypeId, t.Name AS TypeName, s.ScheduleDate, s.Description
        FROM Parish.MassSchedule AS s
             INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId
             INNER JOIN Parish.MassType AS t ON t.Id = s.TypeId
        WHERE s.Id = @Id;

        SELECT sd.DayId FROM Parish.MassScheduleDay AS sd WHERE sd.ScheduleId = @Id ORDER BY sd.DayId;

        SELECT mt.RowNo, mt.StartsAt, mt.PlaceId, mp.Name AS PlaceName, mt.LanguageId, l.Name AS LanguageName, mt.Note
        FROM Parish.MassScheduleTime AS mt
             INNER JOIN Parish.MassPlace AS mp ON mp.Id = mt.PlaceId
             INNER JOIN dbo.Language AS l ON l.Id = mt.LanguageId
        WHERE mt.ScheduleId = @Id
        ORDER BY mt.RowNo;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT p.Id, p.Name, p.City, CAST(CASE WHEN p.Id = @ParishId THEN 0 ELSE 1 END AS bit) AS IsMissionParish,
               (SELECT COUNT(1) FROM Parish.MassSchedule AS s INNER JOIN Parish.MassScheduleTime AS mt ON mt.ScheduleId = s.Id WHERE s.ParishId = p.Id AND s.IsDeleted = 0) AS ScheduleCount
        FROM dbo.Parish AS p
        WHERE p.IsDeleted = 0 AND (p.Id = @ParishId OR p.MainParishId = @ParishId)
        ORDER BY CASE WHEN p.Id = @ParishId THEN 0 ELSE 1 END, p.Name;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT s.Id AS ScheduleId, s.TypeId, t.Name AS TypeName,
               (SELECT STRING_AGG(md.Name, N', ') WITHIN GROUP (ORDER BY md.Id) FROM Parish.MassScheduleDay AS sd INNER JOIN Parish.MassDay AS md ON md.Id = sd.DayId
                WHERE sd.ScheduleId = s.Id) AS Days,
               s.ScheduleDate, s.Description, mt.RowNo, mt.StartsAt, mp.Name AS PlaceName, l.Name AS LanguageName, mt.Note
        FROM Parish.MassSchedule AS s
             INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId
             INNER JOIN Parish.MassType AS t ON t.Id = s.TypeId
             INNER JOIN Parish.MassScheduleTime AS mt ON mt.ScheduleId = s.Id
             INNER JOIN Parish.MassPlace AS mp ON mp.Id = mt.PlaceId
             INNER JOIN dbo.Language AS l ON l.Id = mt.LanguageId
        WHERE s.ParishId = @ChurchId AND s.IsDeleted = 0 AND p.IsDeleted = 0 AND (p.Id = @ParishId OR p.MainParishId = @ParishId)
        ORDER BY s.TypeId, (SELECT MIN(sd.DayId) FROM Parish.MassScheduleDay AS sd WHERE sd.ScheduleId = s.Id), s.ScheduleDate, mt.StartsAt, s.Id, mt.RowNo;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT t.Id, t.Name FROM Parish.MassType AS t ORDER BY t.Id;
        SELECT d.Id, d.Name, d.IsWeekly FROM Parish.MassDay AS d ORDER BY d.Id;
        SELECT mp.Id, mp.Name FROM Parish.MassPlace AS mp WHERE mp.ParishId = @ParishId AND mp.IsDeleted = 0 ORDER BY mp.Name;
        SELECT l.Id, l.Name FROM dbo.Language AS l WHERE l.IsActive = 1 ORDER BY l.Name;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_MassSchedule_Manage: unknown @ActionId.', 1;
END
GO
