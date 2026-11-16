-- Event phase 7 (Operations), part 4: the live streams of an event (link-only, decision EV7). Table Event.LiveStream, the menu feature 39 Live Streaming with its
-- default rights, procedure Event.usp_LiveStream_Manage. Replaces the legacy procedure [EMS].[ZoomDetails_CRUD] (ActionIds 1 list, 2 save, 3 by id, 4 delete) and the
-- Zoom API calls of EMS_ZoomController, which are not reproduced: no Zoom API, no API key or secret, no SDK signature (legacy defect 3); a row stores the join link,
-- the meeting id, the passcode and the times (decisions P7-10 to P7-12 of .claude/phases/Event/phase-7-operations/PHASE.md).
-- Times are passed and returned local to the event (@StartsAt / @EndsAt, the event's TimeZoneId) and stored UTC (datetime2(0)), as dbo.Event.
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data. ActionId 6 is the participant
-- read: @UserId is the participant of the token and @Id the booking.
-- Result codes (a Result column): > 0 the new id, 1 done, 0 not found (event or live stream), -5 the end is not after the start, or the stream is not within the event's
-- start and end, -6 the event is Completed, -8 the event already has 50 live streams, -27 the event is not online (dbo.Event.ModeOfEvent = 0).
-- Every write (ActionIds 1, 2, 3) first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6).
-- Event.usp_LiveStream_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)       Result = the new id, or 0 / -5 / -6 / -8 / -27
--   2 = update (Two)                     Result 1, or 0 / -5 / -6 / -27
--   3 = delete (Three)                   hard delete; Result 1, or 0 / -6
--   4 = by id (Four)                     one row (local times); none when not of the event
--   5 = list (Five)                      two result sets: the header (EventName, IsCompleted, IsOnline, TimeZoneId, EventStart, EventEnd; no row = event not of the
--                                        parish), every live stream of the event (at most 50, by start)
--   6 = participant streams (Six)        two result sets: the header (EventName, TimeZoneId; no row unless @Id is a Confirmed booking (Status 2) of the participant
--                                        @UserId), the live streams of its event
-- Indexes: IX_LiveStream_EventId_StartsAtUtc (EventId, StartsAtUtc, Id) INCLUDE the row columns (the list reads it in order). The menu rows of Event.ModuleFeature and
-- the default rights of Event.ModuleRight (ParishId NULL; roles 1, 6, 7, 11, 12 Read/Write, as script 078).
-- Depends on: 078_Event_ModuleFeature.sql, 082_dbo_Event.sql, 083_Event_Event.sql (Event.fn_EventIsCompleted), 093_Event_Booking.sql (ActionId 6),
-- 096_Event_Attendee_Staff.sql (the menu order it restates). Safe to run more than once. Run with sqlcmd -I.
-- Plan check: the list is bounded (50 per event) and reads IX_LiveStream_EventId_StartsAtUtc in order; no volume check needed beyond the hand tests.

IF OBJECT_ID(N'Event.LiveStream', N'U') IS NULL
BEGIN
    CREATE TABLE Event.LiveStream
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        EventId     int           NOT NULL,
        Title       nvarchar(100) NOT NULL,
        Description nvarchar(500) NULL,
        JoinUrl     nvarchar(500) NOT NULL,
        MeetingId   nvarchar(50)  NULL,
        Passcode    nvarchar(50)  NULL,
        StartsAtUtc datetime2(0)  NOT NULL,
        EndsAtUtc   datetime2(0)  NOT NULL,
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_LiveStream_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_LiveStream PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_LiveStream_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_LiveStream_Times CHECK (EndsAtUtc > StartsAtUtc)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.LiveStream') AND name = N'IX_LiveStream_EventId_StartsAtUtc')
    CREATE INDEX IX_LiveStream_EventId_StartsAtUtc ON Event.LiveStream (EventId, StartsAtUtc, Id) INCLUDE (Title, Description, JoinUrl, MeetingId, Passcode, EndsAtUtc, CreatedAt);
GO

-- The menu: Live Streaming after Contact Directory in the Event Operations group, and the order of the whole menu (absolute values, so a second run changes nothing).
MERGE Event.ModuleFeature AS target
USING (SELECT 39 AS Id, N'Live Streaming' AS Title, CAST(1 AS tinyint) AS Kind, N'/live-streaming' AS RoutePath, N'Video' AS Icon, 24 AS SortOrder) AS source
ON target.Id = source.Id
WHEN MATCHED THEN
    UPDATE SET Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, 1);

DECLARE @Order TABLE (Id int NOT NULL PRIMARY KEY, SortOrder int NOT NULL);
INSERT INTO @Order (Id, SortOrder) VALUES
    (33, 18), (11, 19), (12, 20), (13, 21), (14, 22), (15, 23), (39, 24), (34, 25), (16, 26), (17, 27), (18, 28), (19, 29), (20, 30), (21, 31), (22, 32), (23, 33),
    (24, 34), (25, 35), (35, 36), (26, 37), (36, 38), (27, 39);
UPDATE f SET SortOrder = o.SortOrder FROM Event.ModuleFeature AS f INNER JOIN @Order AS o ON o.Id = f.Id WHERE f.SortOrder <> o.SortOrder;

INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, r.Id, 39, 1
FROM dbo.Role AS r
WHERE r.Id IN (1, 6, 7, 11, 12)
  AND NOT EXISTS (SELECT 1 FROM Event.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = r.Id AND mr.FeatureId = 39);
GO

CREATE OR ALTER PROCEDURE Event.usp_LiveStream_Manage
    @ActionId    int,
    @ParishId    int           = NULL,
    @UserId      int           = NULL,
    @EventId     int           = NULL,
    @Id          int           = NULL,
    @Title       nvarchar(100) = NULL,
    @Description nvarchar(500) = NULL,
    @JoinUrl     nvarchar(500) = NULL,
    @MeetingId   nvarchar(50)  = NULL,
    @Passcode    nvarchar(50)  = NULL,
    @StartsAt    datetime2(0)  = NULL,
    @EndsAt      datetime2(0)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Count int, @TimeZoneId nvarchar(50), @Mode tinyint, @EventStart datetime2(0), @EventEnd datetime2(0),
            @StartUtc datetime2(0), @EndUtc datetime2(0);

    SET @Title = LTRIM(RTRIM(@Title));
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @JoinUrl = LTRIM(RTRIM(@JoinUrl));
    SET @MeetingId = NULLIF(LTRIM(RTRIM(@MeetingId)), N'');
    SET @Passcode = NULLIF(LTRIM(RTRIM(@Passcode)), N'');

    -- The write guard: lock the event row, then the event of the parish (0) and the Completed lock (-6). The transaction it opens is committed or rolled back by
    -- the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = e.TimeZoneId, @Mode = e.ModeOfEvent, @EventStart = e.StartsAtUtc, @EventEnd = e.EndsAtUtc
        FROM dbo.Event AS e WITH (UPDLOCK)
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result;
            RETURN;
        END
    END
    ELSE IF @ActionId <> 6
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId IN (1, 2)  -- insert or update
    BEGIN
        BEGIN TRY
            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Event.LiveStream WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @Mode <> 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -27 AS Result;
                RETURN;
            END

            IF @ActionId = 1 AND (SELECT COUNT(1) FROM Event.LiveStream WHERE EventId = @EventId) >= 50
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result;
                RETURN;
            END

            -- Local to UTC in the event's time zone; an ambiguous or missing local time is resolved by AT TIME ZONE as SQL Server documents.
            SET @StartUtc = CAST(@StartsAt AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @EndUtc = CAST(@EndsAt AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            IF @StartUtc IS NULL OR @EndUtc IS NULL OR @EndUtc <= @StartUtc OR @StartUtc < @EventStart OR @EndUtc > @EventEnd
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.LiveStream (EventId, Title, Description, JoinUrl, MeetingId, Passcode, StartsAtUtc, EndsAtUtc, CreatedBy)
                VALUES (@EventId, @Title, @Description, @JoinUrl, @MeetingId, @Passcode, @StartUtc, @EndUtc, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.LiveStream
                SET Title = @Title, Description = @Description, JoinUrl = @JoinUrl, MeetingId = @MeetingId, Passcode = @Passcode, StartsAtUtc = @StartUtc,
                    EndsAtUtc = @EndUtc, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND EventId = @EventId;
                SET @NewId = 1;
            END

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (hard)
    BEGIN
        BEGIN TRY
            DELETE FROM Event.LiveStream WHERE Id = @Id AND EventId = @EventId;
            SET @Count = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Count = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- by id (local times)
    BEGIN
        SELECT s.Id, s.Title, s.Description, s.JoinUrl, s.MeetingId, s.Passcode,
               CAST(s.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
               CAST(s.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt, s.CreatedAt
        FROM Event.LiveStream AS s
        INNER JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE s.Id = @Id AND s.EventId = @EventId AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the header, then every live stream of the event (bounded: at most 50)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(CASE WHEN e.ModeOfEvent = 1 THEN 1 ELSE 0 END AS bit) AS IsOnline, e.TimeZoneId,
               CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EventStart,
               CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EventEnd
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        SELECT TOP (50) s.Id, s.Title, s.Description, s.JoinUrl, s.MeetingId, s.Passcode,
               CAST(s.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
               CAST(s.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt, s.CreatedAt
        FROM Event.LiveStream AS s
        INNER JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE s.EventId = @EventId AND @Allowed = 1
        ORDER BY s.StartsAtUtc, s.Id;
    END
    ELSE IF @ActionId = 6   -- the live streams of the event of a participant's Confirmed booking
    BEGIN
        SELECT @EventId = b.EventId
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId AND e.IsDeleted = 0
        WHERE b.Id = @Id AND b.ParticipantId = @UserId AND b.Status = 2;

        SET @Allowed = CASE WHEN @EventId IS NULL THEN 0 ELSE 1 END;

        SELECT e.Name AS EventName, e.TimeZoneId
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT TOP (50) s.Id, s.Title, s.Description, s.JoinUrl, s.MeetingId, s.Passcode,
               CAST(s.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
               CAST(s.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt, s.CreatedAt
        FROM Event.LiveStream AS s
        INNER JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE s.EventId = @EventId AND @Allowed = 1
        ORDER BY s.StartsAtUtc, s.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
