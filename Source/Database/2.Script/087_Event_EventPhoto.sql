-- Event phase 3 (Content), part 3: the photo gallery of an event. Table Event.EventPhoto and procedure Event.usp_EventPhoto_Manage. Replaces the legacy procedures
-- [EMS].[Event_PhotoGallery] (the MVC SaveUniqueFile upload) and [EMS].[Event_GetPhotoGallery] (ActionIds 1 list, 2 delete), whose bodies are not available: the
-- rules are re-specified from the callers (PhotoGalleryController, EMS_PhotoGalleryController, photogallery.js) and recorded as decisions of
-- .claude/phases/Event/phase-3-content/PHASE.md (P3-6 to P3-10).
-- A photo is one row per file of an event of the parish: a server-chosen FileName (never the client name: the legacy used it, path traversal and overwrite), the
-- uploader and the time. At most 200 photos per event (-8). A delete removes the row and returns the file name so the service removes the file (decision P3-8;
-- the legacy left the files on disk and passed the photo id in a parameter called EventID).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (a Result column with a FileName column): > 0 the new id, 1 done, 0 the event or the photo is not found in the parish, -6 the event is Completed
-- (Event.fn_EventIsCompleted), -8 the event already has 200 photos, -9 the Photo Gallery module of the event is switched off (EventSetting.PhotoGalleryEnabled = 0).
-- Every write (ActionIds 1 and 2) first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9).
-- Event.usp_EventPhoto_Manage @ActionId, in ascending order with no gaps (the feature has no update, as Event.usp_EventImage_Manage):
--   1 = add a photo (DefaultNumber.One)          Result = the new id, or 0 / -6 / -8 / -9
--   2 = delete a photo (Two)                     Result 1 with FileName = the file to remove, or 0 / -6 / -9
--   3 = get the FileName of a photo (Three)      one row: Result 1 with FileName, or Result 0 (for serving)
--   4 = list (Four)                              three result sets: the event header (EventName, IsCompleted, IsModuleEnabled; no row when the event is not of the
--                                                parish), one page (newest first; sortBy createdAt with sortDescending 0 gives oldest first), the total count
-- Index: IX_EventPhoto_EventId (EventId, Id) INCLUDE (FileName, CreatedAt): the list in both directions, the count and the limit check read it, no key lookup.
-- Writes: SET XACT_ABORT ON, one transaction. Depends on: 082_dbo_Event.sql, 083_Event_Event.sql (Event.EventSetting, Event.fn_EventIsCompleted).
-- Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-13, scratch database CcEventScratch, 100,000 photos of one event plus 3 of another, inserted inside a transaction that was rolled back;
-- SET STATISTICS IO ON, actual plans): see the figures below and .claude/phases/Event/phase-3-content/TEST.md.
--   ActionId 4, default (newest first), page 1:         3 reads, Index Seek IX_EventPhoto_EventId ORDERED BACKWARD + Top, no Sort, no key lookup
--   oldest first, page 1:                                3 reads, the same index ORDERED FORWARD + Top, no Sort
--   last page (10,000):                                  1,212 reads (100,000 photos is 500 times the limit of 200; at 200 photos the whole list is 3 to 4 pages)
--   total count:                                         1,212 reads at 100,000 photos (3 to 4 at the limit of 200), seek of IX_EventPhoto_EventId
--   another event (3 photos):                            page 3 reads, count 3 reads
--   ActionId 1, the limit count:                         9 reads: COUNT over TOP (200) rows of IX_EventPhoto_EventId, whatever the size of the event

IF OBJECT_ID(N'Event.EventPhoto', N'U') IS NULL
BEGIN
    CREATE TABLE Event.EventPhoto
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        EventId   int           NOT NULL,
        FileName  nvarchar(255) NOT NULL,
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_EventPhoto_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_EventPhoto PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EventPhoto_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.EventPhoto') AND name = N'IX_EventPhoto_EventId')
    CREATE INDEX IX_EventPhoto_EventId ON Event.EventPhoto (EventId, Id) INCLUDE (FileName, CreatedAt);
GO

CREATE OR ALTER PROCEDURE Event.usp_EventPhoto_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @EventId        int           = NULL,
    @Id             int           = NULL,
    @FileName       nvarchar(255) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Previous nvarchar(255), @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    -- The write guard of ActionIds 1 and 2: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND PhotoGalleryEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- add a photo
    BEGIN
        BEGIN TRY
            -- The limit check counts at most 200 rows of the index (bounded reads whatever the size of the table).
            IF (SELECT COUNT(1) FROM (SELECT TOP (200) p.Id FROM Event.EventPhoto AS p WHERE p.EventId = @EventId) AS t) >= 200
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            INSERT INTO Event.EventPhoto (EventId, FileName, CreatedBy) VALUES (@EventId, @FileName, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- delete a photo: returns its FileName so the service removes the file
    BEGIN
        BEGIN TRY
            SELECT @Previous = FileName FROM Event.EventPhoto WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
            IF @Previous IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            DELETE FROM Event.EventPhoto WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- get the FileName of a photo (for serving): one result set, one row
    BEGIN
        SET @Previous = (SELECT p.FileName FROM Event.EventPhoto AS p WHERE p.Id = @Id AND p.EventId = @EventId AND @Allowed = 1);
        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName;
    END
    ELSE IF @ActionId = 4   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.PhotoGalleryEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        -- Newest first unless the caller asks for createdAt ascending; the identity follows the upload order, so the index order serves both directions.
        IF @SortBy = N'createdAt' AND @SortDescending = 0
            SELECT p.Id, p.FileName, p.CreatedAt
            FROM Event.EventPhoto AS p
            WHERE p.EventId = @EventId AND @Allowed = 1
            ORDER BY p.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT p.Id, p.FileName, p.CreatedAt
            FROM Event.EventPhoto AS p
            WHERE p.EventId = @EventId AND @Allowed = 1
            ORDER BY p.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Event.EventPhoto AS p WHERE p.EventId = @EventId AND @Allowed = 1 OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
