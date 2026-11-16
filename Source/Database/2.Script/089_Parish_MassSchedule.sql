-- The mass schedule of a parish and its mission parishes (Doc/Migration/ParishPortal/MAPPING.md row 8.1, phase 8 step B, decision P47). Replaces
-- [Parish].[FetchMassScheduleDetails], [GetMassScheduleDetailsResult], [GetMassScheduleDetails], [GetMassScheduleSupportData], [SaveMassScheduleDetails],
-- [DeleteMassScheduleDetails] and [MassSchedulePlaceSupportData] (an anonymous controller over any parish id, MS-1; days and times deleted and re-inserted from
-- comma lists in WHILE loops; the time stored as browser locale text, MS-3; the weekly and monthly duplicate checks mixed, MS-2; a place deleted while in use,
-- MS-4).
--
-- Tables
--   dbo.Language               the shared language lookup (the 8 legacy ids of optionccom_chms.dbo.Language), for any portal.
--   Parish.MassType            the 5 schedule types with their legacy ids: 1 Daily Services, 2 Weekly Services, 3 Monthly Services, 4 Feast Celebration,
--                              5 Special Services.
--   Parish.MassDay             the 10 days with their legacy ids: 1 to 7 Monday to Sunday (IsWeekly 1), 8 First Tuesday, 9 First Friday, 10 First Saturday.
--   Parish.MassPlace           a place of the parish (its mission parishes' schedules use the same list): the name unique per parish among the live rows.
--   Parish.MassSchedule        one schedule of the parish or of one of its mission parishes (ParishId is that church): the type, the date and the description
--                              of a feast or special service; soft delete, audit.
--   Parish.MassScheduleDay     the days of a weekly or monthly schedule.
--   Parish.MassScheduleTime    the times of a schedule (time(0)), each with a place, a language and a note.
--   Parish.MassScheduleDayType, Parish.MassScheduleTimeType  the table types of the days and times.
--
-- Parish.usp_MassSchedule_Manage, @ActionId in ascending order with no gaps; @ParishId is the signed-in parish, @ChurchId the parish or one of its mission
-- parishes (dbo.Parish.MainParishId = @ParishId):
--   1 = insert (DefaultNumber.One)   Result: the new Id, or 0 the church is not the parish or one of its live mission parishes, -6 a day does not fit the type
--                                    (weekly days for type 2, monthly days for type 3, none for the others; at least one for 2 and 3), -3 a date is missing for
--                                    type 4 or 5, -10 no time, -5 a place is not a live place of the parish, -8 a language is not active, -99 the schedule exists
--                                    (a second daily schedule of the church; a day already used by another schedule of the same type; a feast or special
--                                    schedule on the same date)
--   2 = update (Two)                 Result: 1, 0 (not a live schedule of the parish or its mission parishes), -6, -3, -10, -5, -8, -99 (the row itself
--                                    excluded); the church and the type are the row's; the days and times are replaced in the transaction
--   3 = delete (Three)               soft delete; Result: 1, 0
--   4 = get by id (Four)             three result sets: the schedule (with the church and type names), its day ids, its times with the place and language names
--   5 = churches (Five)              the parish and its live mission parishes with their live schedule counts (the parish first, then by name)
--   6 = schedule of a church (Six)   one row per time of the live schedules of one church (type, days as text, date, description, time, place, language, note),
--                                    by type, the first day, the date and the time; a church holds a few dozen rows, so unpaged
--   7 = options (Seven)              four result sets: the types, the days (with IsWeekly), the live places of the parish, the active languages
-- Parish.usp_MassPlace_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (One)                 Result: the new Id, or 0 the parish is gone, -99 the name exists in the parish
--   2 = update (Two)                 Result: 1, 0, -99 (the row itself excluded)
--   3 = delete (Three)               soft delete; Result: 1, 0, -4 a live schedule uses the place (MS-4)
--   4 = get by id (Four)             the place, or no row
--   5 = list (Five)                  the live places of the parish with InUse, by name (a handful, unpaged)
-- Depends on: 062_Parish_MissionParish.sql (dbo.Parish.MainParishId). Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_MassPlace_Name, IX_MassSchedule_ParishId, IX_MassScheduleTime_ScheduleId, IX_MassScheduleTime_PlaceId, IX_Parish_MainParishId.
-- Plan check (2026-11-13, one parish with 1,000 mission parishes and 100,100 schedules of two times each, inserted and rolled back): the churches with their
-- schedule counts 31 + 398 reads (375 ms with the first compile); the schedule of one church (100 schedules, 200 rows) 3 + 346 + 202 reads (the days and times
-- by seek per schedule); the places with InUse 2 + 6 reads. A church holds a few dozen schedules, so action 6 is not paged.

IF OBJECT_ID(N'dbo.Language', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Language
    (
        Id       int          NOT NULL,
        Name     nvarchar(50) NOT NULL,
        IsActive bit          NOT NULL CONSTRAINT DF_Language_IsActive DEFAULT (1),
        CONSTRAINT PK_Language PRIMARY KEY CLUSTERED (Id)
    );
    CREATE UNIQUE INDEX UX_Language_Name ON dbo.Language (Name);
END
GO

INSERT INTO dbo.Language (Id, Name)
SELECT v.Id, v.Name
FROM (VALUES (1, N'English'), (2, N'Mandarin'), (3, N'Spanish'), (4, N'Arabic'), (5, N'French'), (6, N'Russian'), (7, N'Portuguese'), (8, N'Tamil')) AS v (Id, Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Language AS l WHERE l.Id = v.Id);
GO

IF OBJECT_ID(N'Parish.MassType', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MassType
    (
        Id   tinyint      NOT NULL,
        Name nvarchar(50) NOT NULL,
        CONSTRAINT PK_MassType PRIMARY KEY CLUSTERED (Id)
    );
END
GO

INSERT INTO Parish.MassType (Id, Name)
SELECT v.Id, v.Name
FROM (VALUES (1, N'Daily Services'), (2, N'Weekly Services'), (3, N'Monthly Services'), (4, N'Feast Celebration'), (5, N'Special Services')) AS v (Id, Name)
WHERE NOT EXISTS (SELECT 1 FROM Parish.MassType AS t WHERE t.Id = v.Id);
GO

IF OBJECT_ID(N'Parish.MassDay', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MassDay
    (
        Id       tinyint      NOT NULL,
        Name     nvarchar(50) NOT NULL,
        IsWeekly bit          NOT NULL,
        CONSTRAINT PK_MassDay PRIMARY KEY CLUSTERED (Id)
    );
END
GO

INSERT INTO Parish.MassDay (Id, Name, IsWeekly)
SELECT v.Id, v.Name, v.IsWeekly
FROM (VALUES (1, N'Monday', 1), (2, N'Tuesday', 1), (3, N'Wednesday', 1), (4, N'Thursday', 1), (5, N'Friday', 1), (6, N'Saturday', 1), (7, N'Sunday', 1),
             (8, N'First Tuesday', 0), (9, N'First Friday', 0), (10, N'First Saturday', 0)) AS v (Id, Name, IsWeekly)
WHERE NOT EXISTS (SELECT 1 FROM Parish.MassDay AS d WHERE d.Id = v.Id);
GO

IF OBJECT_ID(N'Parish.MassPlace', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MassPlace
    (
        Id        int          IDENTITY (1, 1) NOT NULL,
        ParishId  int          NOT NULL,
        Name      nvarchar(50) NOT NULL,
        IsDeleted bit          NOT NULL CONSTRAINT DF_MassPlace_IsDeleted DEFAULT (0),
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_MassPlace_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int          NULL,
        UpdatedAt datetime2(3) NULL,
        CONSTRAINT PK_MassPlace PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MassPlace_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_MassPlace_Name ON Parish.MassPlace (ParishId, Name) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.MassSchedule', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MassSchedule
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        ParishId     int           NOT NULL,
        TypeId       tinyint       NOT NULL,
        ScheduleDate date          NULL,
        Description  nvarchar(150) NULL,
        IsDeleted    bit           NOT NULL CONSTRAINT DF_MassSchedule_IsDeleted DEFAULT (0),
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_MassSchedule_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_MassSchedule PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MassSchedule_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_MassSchedule_MassType FOREIGN KEY (TypeId) REFERENCES Parish.MassType (Id),
        CONSTRAINT CK_MassSchedule_Date CHECK ((TypeId IN (4, 5) AND ScheduleDate IS NOT NULL) OR (TypeId NOT IN (4, 5) AND ScheduleDate IS NULL))
    );
    CREATE INDEX IX_MassSchedule_ParishId ON Parish.MassSchedule (ParishId, TypeId) INCLUDE (ScheduleDate, Description) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.MassScheduleDay', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MassScheduleDay
    (
        ScheduleId int     NOT NULL,
        DayId      tinyint NOT NULL,
        CONSTRAINT PK_MassScheduleDay PRIMARY KEY CLUSTERED (ScheduleId, DayId),
        CONSTRAINT FK_MassScheduleDay_MassSchedule FOREIGN KEY (ScheduleId) REFERENCES Parish.MassSchedule (Id),
        CONSTRAINT FK_MassScheduleDay_MassDay FOREIGN KEY (DayId) REFERENCES Parish.MassDay (Id)
    );
END
GO

IF OBJECT_ID(N'Parish.MassScheduleTime', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MassScheduleTime
    (
        Id         int           IDENTITY (1, 1) NOT NULL,
        ScheduleId int           NOT NULL,
        RowNo      int           NOT NULL,
        StartsAt   time(0)       NOT NULL,
        PlaceId    int           NOT NULL,
        LanguageId int           NOT NULL,
        Note       nvarchar(150) NULL,
        CONSTRAINT PK_MassScheduleTime PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MassScheduleTime_MassSchedule FOREIGN KEY (ScheduleId) REFERENCES Parish.MassSchedule (Id),
        CONSTRAINT FK_MassScheduleTime_MassPlace FOREIGN KEY (PlaceId) REFERENCES Parish.MassPlace (Id),
        CONSTRAINT FK_MassScheduleTime_Language FOREIGN KEY (LanguageId) REFERENCES dbo.Language (Id)
    );
    CREATE INDEX IX_MassScheduleTime_ScheduleId ON Parish.MassScheduleTime (ScheduleId, RowNo) INCLUDE (StartsAt, PlaceId, LanguageId, Note);
    CREATE INDEX IX_MassScheduleTime_PlaceId ON Parish.MassScheduleTime (PlaceId);
END
GO

IF TYPE_ID(N'Parish.MassScheduleDayType') IS NULL
BEGIN
    CREATE TYPE Parish.MassScheduleDayType AS TABLE (DayId tinyint NOT NULL PRIMARY KEY);
END
GO

IF TYPE_ID(N'Parish.MassScheduleTimeType') IS NULL
BEGIN
    CREATE TYPE Parish.MassScheduleTimeType AS TABLE
    (
        RowNo      int           NOT NULL PRIMARY KEY,
        StartsAt   time(0)       NOT NULL,
        PlaceId    int           NOT NULL,
        LanguageId int           NOT NULL,
        Note       nvarchar(150) NULL
    );
END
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
               (SELECT COUNT(1) FROM Parish.MassSchedule AS s WHERE s.ParishId = p.Id AND s.IsDeleted = 0) AS ScheduleCount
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

CREATE OR ALTER PROCEDURE Parish.usp_MassPlace_Manage
    @ActionId  int,
    @ParishId  int,
    @Id        int          = NULL,
    @Name      nvarchar(50) = NULL,
    @CreatedBy int          = NULL,
    @UpdatedBy int          = NULL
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

        IF EXISTS (SELECT 1 FROM Parish.MassPlace WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.MassPlace (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.MassPlace WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.MassPlace WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        UPDATE Parish.MassPlace SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.MassPlace WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.MassScheduleTime AS mt INNER JOIN Parish.MassSchedule AS s ON s.Id = mt.ScheduleId WHERE mt.PlaceId = @Id AND s.IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Parish.MassPlace SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT mp.Id, mp.Name FROM Parish.MassPlace AS mp WHERE mp.Id = @Id AND mp.ParishId = @ParishId AND mp.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT mp.Id, mp.Name,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.MassScheduleTime AS mt INNER JOIN Parish.MassSchedule AS s ON s.Id = mt.ScheduleId
                                      WHERE mt.PlaceId = mp.Id AND s.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
        FROM Parish.MassPlace AS mp
        WHERE mp.ParishId = @ParishId AND mp.IsDeleted = 0
        ORDER BY mp.Name;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_MassPlace_Manage: unknown @ActionId.', 1;
END
GO
