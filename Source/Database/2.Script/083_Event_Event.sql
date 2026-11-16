-- Event phase 2 (Event Core), part 3: the event-only tables (Event.EventDetail, Event.EventSetting, Event.EventImage), Event.fn_EventIsCompleted and the procedures
-- Event.usp_Event_Manage, Event.usp_EventImage_Manage and Event.usp_EventSetting_Manage. The shared core table dbo.Event is script 082; the organisation
-- profile is script 084. Replaces the legacy event procedures, whose bodies are not available and whose ActionIds were reused for read, delete and volunteers.
-- Tables (decision P2-1): EventDetail 1:1 (participants, tags, volunteers, greetings, organiser logo), EventSetting 1:1 (nine module switches, all on),
-- EventImage (cover images; the lowest SortOrder is the cover, copied to dbo.Event.CoverFileName so lists and Donor need no join).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (a Result column; the service maps each to a message and a status): 1 done / new id (> 0), 0 not found in the parish, -1 the name exists among the
-- parish's live events, -2 a lookup row (location, category, event type, status) is not of the parish or of its node, -3 the coordinator is not an active user of the
-- parish, -4 in use (a foreign key of a later phase, error 547), -5 date rule (unknown time zone, end before start, start in the past on create or when it changes),
-- -6 the event is Completed (locked), -7 cannot be completed before it has started, -8 the event already has 10 images.
-- Event.usp_Event_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)          Result = the new id or a code; creates EventDetail and EventSetting in the same transaction
--   2 = update (Two)                        Result 1 or a code; a Completed event answers -6
--   3 = delete (Three)                      soft delete; Result 1 or 0 / -4 / -6
--   4 = get by id (Four)                    the event row (local start and end as StartDate yyyy-MM-dd, StartTime HH:mm, EndDate, EndTime), then its images (Id, FileName, SortOrder); no row when it is not of the parish
--   5 = list (Five)                         one page (tab, prefix search on the name, sort whitelist) then the total count
--   6 = set status (Six)                    Result 1 or 0 / -2 / -7; the one write a Completed event accepts (reopen)
--   7 = update greetings (Seven)            Result 1 or 0 / -6
--   8 = coordinators page (Eight)           active users of the parish: Id, Name, Email; prefix search on the first or last name; then the total count
--   9 = form options (Nine)                 seeds nodes 1 to 4 once (as script 080), ensures the Completed status row, then five result sets: locations, categories,
--                                           event types, statuses (each at most 500 rows by name) and the time zone names
-- Event.usp_EventImage_Manage: 1 = add an image (Result = the new id, 0, -6, -8), 2 = delete an image (Result 1, 0, -6; FileName = the file to remove), 3 = get the
--   FileName of an image (Result 1 with FileName, or 0), 4 = set the organiser logo (Result 1, 0, -6; FileName = the previous logo file), 5 = get the logo FileName.
-- Event.usp_EventSetting_Manage: 1 = get (nine switches, EventName, IsCompleted, IsFundRaising, ModeOfEvent; no row when not of the parish), 2 = update (Result 1,
--   0, -6 only when DiscountsEnabled changes on a Completed event: the legacy rule).
-- Local date and time (the parameters @StartsAtLocal / @EndsAtLocal, the wall clock of @TimeZoneId, a name of sys.time_zone_info) are converted to UTC here with
-- AT TIME ZONE and back for the form, so the client clock and the browser zone decide nothing. The server clock is SYSUTCDATETIME() read once per call.
-- Insert and update: SET XACT_ABORT ON, a transaction, UPDLOCK + HOLDLOCK on the duplicate check, and the unique-index errors 2601 / 2627 answered -1.
-- Event.fn_EventIsCompleted(@EventId): 1 when the status of the event has SystemKey = 1. Single-event use only, never over a set (a scalar function runs per row).
-- Depends on: 080_Event_SupportData.sql, 081_Event_SupportData_SystemKey.sql, 082_dbo_Event.sql, dbo.UserDetails. Safe to run more than once. Run with sqlcmd -I.
-- Duplicated on purpose: the default sets of nodes 1 to 4 appear in ActionId 9 as in script 080 (a procedure that returns two result sets cannot be called to seed).
-- Plan check (2026-11-13, scratch database CcEventScratch, all rows rolled back; SET STATISTICS IO ON and PROFILE ON):
--   Data: 100,000 events of one parish (49,998 past, 50,000 upcoming, 2 ongoing, spread over 3.6 years) plus 3 of another; page size 10; logical reads of dbo.Event
--   (Event.SupportData reads are 3 primary-key seeks per page row: 90 for 10 rows, no scan of Event.SupportData for any sort except location / status).
--   ActionId 5, tab All, default sort (startsAt desc):  page 3 reads, Index Seek IX_Event_ParishId_StartsAtUtc + Top, no Sort, no key lookup; total count 864 reads
--                                                       (Stream Aggregate over a seek of the narrowest covering index, UX_Event_ParishId_Name).
--   Tab Upcoming (startsAt asc):                        page 3 reads (seek on the start index), count 433 reads (seek IX_..._StartsAtUtc).
--   Tab Past (startsAt desc):                           page 434 reads, count 433 (seek IX_..._EndsAtUtc). The page reads the start index backward with the end test
--                                                       as a residual, so it passes the upcoming rows first: bounded by the future events of the parish.
--   Tab Ongoing (startsAt asc):                         page 433 reads (the start index read forward with the end test as a residual: bounded by the past events),
--                                                       count 433 (seek IX_..._EndsAtUtc). A parish with many more past than future events should expect this tab to
--                                                       read the whole past; recorded as a known limit, no key lookup and no sort.
--   Search "N0001" (100 matches):                       page 6 reads and count 6, range seek on UX_Event_ParishId_Name.
--   Sort name asc / desc:                               Index Seek UX_Event_ParishId_Name + Top, then a Sort of the 10 page rows only (the page is put in order after the
--                                                       lookups), count 864. Sort startsAt / endsAt asc / desc: Index Seek + Top, no Sort, 3 reads per page.
--   Sort location / status (either direction):          not an index order: joins and sorts the 100,000 matching rows (Sort + Merge Join, 864 reads of dbo.Event, 9 of
--                                                       Event.SupportData); the one slow path, one page of it is still correct, bounded by the parish's events.
--   Deep page 9999 (rows 99,991 to 100,000): default sort 862 reads, name sort 864 reads (the index is read to the offset); upcoming page 400: 40 reads;
--                                                       past page 400: 468 reads.
--   Another parish with 3 events:                       page 3 reads, count 4 reads.
--   ActionId 4 (get by id): 3 reads of dbo.Event (Clustered Index Seek) and a seek on EventDetail, UserDetails, SupportData and EventImage.
--   Duplicate-name check of ActionId 1 and 2: a seek of UX_Event_ParishId_Name. Figures are also in .claude/phases/Event/phase-2-event-core/TEST.md.

IF OBJECT_ID(N'Event.EventDetail', N'U') IS NULL
BEGIN
    CREATE TABLE Event.EventDetail
    (
        EventId              int           NOT NULL,
        NumberOfParticipants int           NOT NULL,
        Tags                 nvarchar(200) NULL,
        IsVolunteerRequired  bit           NOT NULL CONSTRAINT DF_EventDetail_IsVolunteerRequired DEFAULT (0),
        MaxVolunteers        smallint      NOT NULL CONSTRAINT DF_EventDetail_MaxVolunteers DEFAULT (0),
        Greeting1            nvarchar(200) NULL,
        Greeting2            nvarchar(200) NULL,
        OrganizerLogoFileName nvarchar(255) NULL,
        CreatedBy            int           NULL,
        CreatedAt            datetime2(3)  NOT NULL CONSTRAINT DF_EventDetail_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy            int           NULL,
        UpdatedAt            datetime2(3)  NULL,
        CONSTRAINT PK_EventDetail PRIMARY KEY CLUSTERED (EventId),
        CONSTRAINT FK_EventDetail_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_EventDetail_NumberOfParticipants CHECK (NumberOfParticipants BETWEEN 1 AND 99999),
        CONSTRAINT CK_EventDetail_MaxVolunteers CHECK (MaxVolunteers BETWEEN 0 AND 999)
    );
END
GO

IF OBJECT_ID(N'Event.EventSetting', N'U') IS NULL
BEGIN
    CREATE TABLE Event.EventSetting
    (
        EventId                 int          NOT NULL,
        ChecklistEnabled        bit          NOT NULL CONSTRAINT DF_EventSetting_ChecklistEnabled DEFAULT (1),
        BudgetEnabled           bit          NOT NULL CONSTRAINT DF_EventSetting_BudgetEnabled DEFAULT (1),
        DonationEnabled         bit          NOT NULL CONSTRAINT DF_EventSetting_DonationEnabled DEFAULT (1),
        InKindGiftsEnabled      bit          NOT NULL CONSTRAINT DF_EventSetting_InKindGiftsEnabled DEFAULT (1),
        RegistrationFormEnabled bit          NOT NULL CONSTRAINT DF_EventSetting_RegistrationFormEnabled DEFAULT (1),
        DiscountsEnabled        bit          NOT NULL CONSTRAINT DF_EventSetting_DiscountsEnabled DEFAULT (1),
        SponsorsEnabled         bit          NOT NULL CONSTRAINT DF_EventSetting_SponsorsEnabled DEFAULT (1),
        SpeakersEnabled         bit          NOT NULL CONSTRAINT DF_EventSetting_SpeakersEnabled DEFAULT (1),
        PhotoGalleryEnabled     bit          NOT NULL CONSTRAINT DF_EventSetting_PhotoGalleryEnabled DEFAULT (1),
        UpdatedBy               int          NULL,
        UpdatedAt               datetime2(3) NULL,
        CONSTRAINT PK_EventSetting PRIMARY KEY CLUSTERED (EventId),
        CONSTRAINT FK_EventSetting_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id)
    );
END
GO

IF OBJECT_ID(N'Event.EventImage', N'U') IS NULL
BEGIN
    CREATE TABLE Event.EventImage
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        EventId   int           NOT NULL,
        FileName  nvarchar(255) NOT NULL,
        SortOrder smallint      NOT NULL,
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_EventImage_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_EventImage PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EventImage_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id)
    );
    CREATE UNIQUE INDEX UX_EventImage_EventId_SortOrder ON Event.EventImage (EventId, SortOrder) INCLUDE (FileName);
END
GO

CREATE OR ALTER FUNCTION Event.fn_EventIsCompleted (@EventId int)
RETURNS bit
AS
BEGIN
    RETURN ISNULL((SELECT CAST(1 AS bit) FROM dbo.Event AS e INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId WHERE e.Id = @EventId AND s.SystemKey = 1), CAST(0 AS bit));
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Event_Manage
    @ActionId            int,
    @ParishId            int            = NULL,
    @UserId              int            = NULL,
    @Id                  int            = NULL,
    @Name                nvarchar(50)   = NULL,
    @Description         nvarchar(500)  = NULL,
    @ModeOfEvent         tinyint        = NULL,
    @NumberOfParticipants int           = NULL,
    @StartsAtLocal       datetime2(0)   = NULL,
    @EndsAtLocal         datetime2(0)   = NULL,
    @TimeZoneId          nvarchar(50)   = NULL,
    @LocationId          int            = NULL,
    @CategoryId          int            = NULL,
    @EventTypeId         int            = NULL,
    @StatusId            int            = NULL,
    @CoordinatorUserId   int            = NULL,
    @Tags                nvarchar(200)  = NULL,
    @IsFundRaising       bit            = NULL,
    @TargetAmount        decimal(18, 2) = NULL,
    @IsVolunteerRequired bit            = NULL,
    @MaxVolunteers       smallint       = NULL,
    @IsGlobalShare       bit            = NULL,
    @Greeting1           nvarchar(200)  = NULL,
    @Greeting2           nvarchar(200)  = NULL,
    @Tab                 tinyint        = 0,
    @PageNumber          int            = 1,
    @PageSize            int            = 10,
    @Search              nvarchar(100)  = NULL,
    @SortBy              nvarchar(50)   = NULL,
    @SortDescending      bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @StartsUtc datetime2(0), @EndsUtc datetime2(0), @NewId int, @CurrentStartsUtc datetime2(0), @CurrentCompleted bit, @NewIsCompleted bit;

    SET @Name = LTRIM(RTRIM(@Name));
    SET @Description = LTRIM(RTRIM(@Description));
    SET @Tags = NULLIF(LTRIM(RTRIM(@Tags)), N'');
    SET @Greeting1 = NULLIF(LTRIM(RTRIM(@Greeting1)), N'');
    SET @Greeting2 = NULLIF(LTRIM(RTRIM(@Greeting2)), N'');

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @LocationId AND ParishId = @ParishId AND NodeId = 1)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND ParishId = @ParishId AND NodeId = 2)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND ParishId = @ParishId AND NodeId = 4)
               OR (@EventTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @EventTypeId AND ParishId = @ParishId AND NodeId = 3))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @CoordinatorUserId AND ParishId = @ParishId AND IsActive = 1 AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM sys.time_zone_info WHERE name = @TimeZoneId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            SET @StartsUtc = CAST(@StartsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @EndsUtc = CAST(@EndsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            IF @EndsUtc < @StartsUtc OR @StartsUtc < @Now
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            -- A new event starts in the future, so it cannot be created as Completed (it has not started).
            IF EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND SystemKey = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            INSERT INTO dbo.Event (ParishId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, IsFundRaising, TargetAmount, IsGlobalShare, CreatedBy)
            VALUES (@ParishId, @Name, @Description, @ModeOfEvent, @StartsUtc, @EndsUtc, @TimeZoneId, @LocationId, @CategoryId, @EventTypeId, @StatusId, @CoordinatorUserId, @IsFundRaising, CASE WHEN @IsFundRaising = 1 THEN @TargetAmount END, @IsGlobalShare, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, IsVolunteerRequired, MaxVolunteers, CreatedBy)
            VALUES (@NewId, @NumberOfParticipants, @Tags, @IsVolunteerRequired, CASE WHEN @IsVolunteerRequired = 1 THEN @MaxVolunteers ELSE 0 END, @UserId);

            INSERT INTO Event.EventSetting (EventId) VALUES (@NewId);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentStartsUtc = e.StartsAtUtc, @CurrentCompleted = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @Id AND e.ParishId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentCompleted = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @LocationId AND ParishId = @ParishId AND NodeId = 1)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND ParishId = @ParishId AND NodeId = 2)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND ParishId = @ParishId AND NodeId = 4)
               OR (@EventTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @EventTypeId AND ParishId = @ParishId AND NodeId = 3))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @CoordinatorUserId AND ParishId = @ParishId AND IsActive = 1 AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM sys.time_zone_info WHERE name = @TimeZoneId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            SET @StartsUtc = CAST(@StartsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @EndsUtc = CAST(@EndsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            -- The start must not be in the past when it is created or when it changes; an unchanged start of a running event stays valid.
            IF @EndsUtc < @StartsUtc OR (@StartsUtc <> @CurrentStartsUtc AND @StartsUtc < @Now)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF @StartsUtc > @Now AND EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND SystemKey = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            UPDATE dbo.Event
            SET Name = @Name, Description = @Description, ModeOfEvent = @ModeOfEvent, StartsAtUtc = @StartsUtc, EndsAtUtc = @EndsUtc, TimeZoneId = @TimeZoneId,
                LocationId = @LocationId, CategoryId = @CategoryId, EventTypeId = @EventTypeId, StatusId = @StatusId, CoordinatorUserId = @CoordinatorUserId,
                IsFundRaising = @IsFundRaising, TargetAmount = CASE WHEN @IsFundRaising = 1 THEN @TargetAmount END, IsGlobalShare = @IsGlobalShare,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId;

            UPDATE Event.EventDetail
            SET NumberOfParticipants = @NumberOfParticipants, Tags = @Tags, IsVolunteerRequired = @IsVolunteerRequired,
                MaxVolunteers = CASE WHEN @IsVolunteerRequired = 1 THEN @MaxVolunteers ELSE 0 END, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE EventId = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentCompleted = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @Id AND e.ParishId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentCompleted = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            -- Later phases add their own "in use" checks here (tickets sold, bookings, donations): each answers -4 and is added by its own CREATE OR ALTER script.
            UPDATE dbo.Event SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() = 547
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id: the event row, then its images
    BEGIN
        SELECT e.Id, e.Name,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate, CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate, CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EndTime,
               e.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, st.Name AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN e.EndsAtUtc < @Now THEN N'Past' WHEN e.StartsAtUtc > @Now THEN N'Upcoming' ELSE N'Ongoing' END AS Phase,
               e.Description, CAST(e.ModeOfEvent AS int) AS ModeOfEvent, d.NumberOfParticipants, d.Tags, e.IsFundRaising, e.TargetAmount, e.CurrencyCode,
               d.IsVolunteerRequired, CAST(d.MaxVolunteers AS int) AS MaxVolunteers, e.IsGlobalShare, e.CoordinatorUserId,
               LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS CoordinatorName,
               e.LocationId, e.CategoryId, e.EventTypeId, t.Name AS EventTypeName, e.StatusId, d.Greeting1, d.Greeting2,
               d.OrganizerLogoFileName
        FROM dbo.Event AS e
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = e.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
        LEFT JOIN Event.SupportData AS t ON t.Id = e.EventTypeId
        INNER JOIN dbo.UserDetails AS u ON u.Id = e.CoordinatorUserId
        WHERE e.Id = @Id AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        SELECT i.Id, i.FileName, i.SortOrder
        FROM Event.EventImage AS i
        WHERE i.EventId = @Id AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @Id AND e.ParishId = @ParishId AND e.IsDeleted = 0)
        ORDER BY i.SortOrder;
    END
    ELSE IF @ActionId = 5   -- list: one page of a tab, then the total count (two result sets, one round trip)
    BEGIN
        -- The statement text is chosen from fixed fragments (the tab and the sort whitelist); every value is a parameter. Each distinct text has its own plan, so a
        -- default sort reads one index in its order (no sort operator) and a prefix search is a range seek on UX_Event_ParishId_Name.
        DECLARE @Where nvarchar(max) = N'e.ParishId = @ParishId AND e.IsDeleted = 0';
        DECLARE @Order nvarchar(200), @Direction nvarchar(5), @SortKey nvarchar(20), @Sql nvarchar(max), @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

        IF @Tab = 1 SET @Where = @Where + N' AND e.StartsAtUtc <= @Now AND e.EndsAtUtc >= @Now';
        ELSE IF @Tab = 2 SET @Where = @Where + N' AND e.StartsAtUtc > @Now';
        ELSE IF @Tab = 3 SET @Where = @Where + N' AND e.EndsAtUtc < @Now';

        IF @Search IS NOT NULL SET @Where = @Where + N' AND e.Name LIKE @Search + N''%''';

        SET @SortKey = CASE WHEN @SortBy IN (N'name', N'startsAt', N'endsAt', N'location', N'status') THEN @SortBy ELSE N'startsAt' END;
        -- No sort sent: the start date, newest first for All and Past, soonest first for Ongoing and Upcoming; a sort sent uses @SortDescending.
        SET @Direction = CASE WHEN @SortBy IN (N'name', N'startsAt', N'endsAt', N'location', N'status') THEN CASE WHEN @SortDescending = 1 THEN N'DESC' ELSE N'ASC' END
                              WHEN @Tab IN (1, 2) THEN N'ASC' ELSE N'DESC' END;
        SET @Order = CASE @SortKey WHEN N'name' THEN N'e.Name ' + @Direction + N', e.Id ' + @Direction
                                   WHEN N'endsAt' THEN N'e.EndsAtUtc ' + @Direction + N', e.Id ' + @Direction
                                   WHEN N'location' THEN N'l.Name ' + @Direction + N', e.Id ' + @Direction
                                   WHEN N'status' THEN N'st.Name ' + @Direction + N', e.Id ' + @Direction
                                   ELSE N'e.StartsAtUtc ' + @Direction + N', e.Id ' + @Direction END;

        -- The sort by name, start or end reads dbo.Event alone in index order (page first), then looks up the three names of the page rows by primary key and puts
        -- the page rows in order again (a sort of at most one page). The sort by location or status needs the lookup names first, so it joins before the page.
        IF @SortKey IN (N'location', N'status')
            SET @Sql = N'SELECT e.Id, e.Name,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate, CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate, CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EndTime,
               e.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, st.Name AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN e.EndsAtUtc < @Now THEN N''Past'' WHEN e.StartsAtUtc > @Now THEN N''Upcoming'' ELSE N''Ongoing'' END AS Phase
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = e.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
        WHERE ' + @Where + N'
        ORDER BY ' + @Order + N'
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY OPTION (FORCE ORDER);';
        ELSE
            SET @Sql = N'SELECT p.Id, p.Name,
               CONVERT(char(10), CAST(p.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 23) AS StartDate, CONVERT(char(5), CAST(p.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(p.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 23) AS EndDate, CONVERT(char(5), CAST(p.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 108) AS EndTime,
               p.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, st.Name AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN p.EndsAtUtc < @Now THEN N''Past'' WHEN p.StartsAtUtc > @Now THEN N''Upcoming'' ELSE N''Ongoing'' END AS Phase
        FROM (SELECT e.Id, e.Name, e.StartsAtUtc, e.EndsAtUtc, e.TimeZoneId, e.LocationId, e.CategoryId, e.StatusId
              FROM dbo.Event AS e
              WHERE ' + @Where + N'
              ORDER BY ' + @Order + N'
              OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
        INNER JOIN Event.SupportData AS l ON l.Id = p.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = p.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = p.StatusId
        ORDER BY ' + REPLACE(@Order, N'e.', N'p.') + N'
        OPTION (FORCE ORDER);';

        SET @Sql = @Sql + N'
        SELECT COUNT(1) AS TotalCount FROM dbo.Event AS e WHERE ' + @Where + N';';
        EXEC sys.sp_executesql @Sql, N'@ParishId int, @Now datetime2(0), @Search nvarchar(100), @Offset bigint, @PageSize int', @ParishId = @ParishId, @Now = @Now, @Search = @Search, @Offset = @Offset, @PageSize = @PageSize;
    END
    ELSE IF @ActionId = 6   -- set status: the one write a Completed event accepts (reopen)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentStartsUtc = e.StartsAtUtc
            FROM dbo.Event AS e WITH (UPDLOCK)
            WHERE e.Id = @Id AND e.ParishId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND ParishId = @ParishId AND NodeId = 4)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @CurrentStartsUtc > @Now AND EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND SystemKey = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            UPDATE dbo.Event SET StatusId = @StatusId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- update greetings
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentCompleted = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @Id AND e.ParishId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentCompleted = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            UPDATE Event.EventDetail SET Greeting1 = @Greeting1, Greeting2 = @Greeting2, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE EventId = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- coordinators: active users of the parish, one page, then the total count
    BEGIN
        -- IX_UserDetails_ParishUsers (ParishId, LastName, FirstName, Id) gives the order; a parish has a bounded number of users.
        IF @SortDescending = 0
            SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, u.Email
            FROM dbo.UserDetails AS u
            WHERE u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.IsActive = 1
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
            ORDER BY u.LastName ASC, u.FirstName ASC, u.Id ASC
            OFFSET (CAST(@PageNumber AS bigint) - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, u.Email
            FROM dbo.UserDetails AS u
            WHERE u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.IsActive = 1
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
            ORDER BY u.LastName DESC, u.FirstName DESC, u.Id DESC
            OFFSET (CAST(@PageNumber AS bigint) - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 9   -- form options: seed nodes 1 to 4 once, ensure the Completed status, then the five lists
    BEGIN
        IF EXISTS (SELECT 1 FROM (VALUES (1), (2), (3), (4)) AS n (NodeId) WHERE NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed AS m WHERE m.ParishId = @ParishId AND m.NodeId = n.NodeId))
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                DECLARE @Marked TABLE (NodeId tinyint NOT NULL);

                INSERT INTO Event.SupportDataSeed (ParishId, NodeId)
                OUTPUT inserted.NodeId INTO @Marked (NodeId)
                SELECT @ParishId, n.NodeId
                FROM (VALUES (1), (2), (3), (4)) AS n (NodeId)
                WHERE NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed AS m WITH (UPDLOCK, HOLDLOCK) WHERE m.ParishId = @ParishId AND m.NodeId = n.NodeId);

                INSERT INTO Event.SupportData (ParishId, NodeId, Name, SystemKey)
                SELECT @ParishId, d.NodeId, d.Name, CASE WHEN d.NodeId = 4 AND d.Name = N'Completed' THEN CAST(1 AS tinyint) END
                FROM (VALUES
                    (1, N'Church'), (1, N'Parish Hall'), (1, N'Online'),
                    (2, N'Fundraiser'), (2, N'Retreat'), (2, N'Festival'), (2, N'Conference'),
                    (3, N'Mass'), (3, N'Retreat'), (3, N'Fundraiser'), (3, N'Conference'), (3, N'Social Gathering'),
                    (4, N'Planned'), (4, N'Ongoing'), (4, N'Completed'), (4, N'Cancelled')
                ) AS d (NodeId, Name)
                WHERE d.NodeId IN (SELECT NodeId FROM @Marked)
                  AND NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.ParishId = @ParishId AND s.NodeId = d.NodeId AND s.Name = d.Name);

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                -- The unique indexes make a second copy harmless: only another error is real.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        -- A parish that removed "Completed" before script 081 (or never had it) gets the keyed row again: an existing row of that name is keyed, otherwise it is added.
        IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE ParishId = @ParishId AND NodeId = 4 AND SystemKey = 1)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                UPDATE Event.SupportData SET SystemKey = 1 WHERE ParishId = @ParishId AND NodeId = 4 AND Name = N'Completed' AND SystemKey IS NULL;
                IF @@ROWCOUNT = 0 AND NOT EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND NodeId = 4 AND SystemKey = 1)
                    INSERT INTO Event.SupportData (ParishId, NodeId, Name, SystemKey) VALUES (@ParishId, 4, N'Completed', 1);

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.ParishId = @ParishId AND s.NodeId = 1 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.ParishId = @ParishId AND s.NodeId = 2 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.ParishId = @ParishId AND s.NodeId = 3 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted FROM Event.SupportData AS s WHERE s.ParishId = @ParishId AND s.NodeId = 4 ORDER BY s.Name, s.Id;
        SELECT z.name AS TimeZoneId FROM sys.time_zone_info AS z ORDER BY z.name;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_EventImage_Manage
    @ActionId int,
    @ParishId int           = NULL,
    @UserId   int           = NULL,
    @EventId  int           = NULL,
    @ImageId  int           = NULL,
    @FileName nvarchar(255) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Completed bit, @Count int, @NextOrder int, @NewId int, @Previous nvarchar(255);

    IF @ActionId = 1        -- add an image
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Completed = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            IF @Completed = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            SELECT @Count = COUNT(1), @NextOrder = ISNULL(MAX(SortOrder), 0) + 1 FROM Event.EventImage WHERE EventId = @EventId;
            IF @Count >= 10
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            INSERT INTO Event.EventImage (EventId, FileName, SortOrder, CreatedBy) VALUES (@EventId, @FileName, @NextOrder, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            IF @Count = 0
                UPDATE dbo.Event SET CoverFileName = @FileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @EventId;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- delete an image: returns its FileName so the service removes the file
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Completed = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            IF @Completed = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            SELECT @Previous = FileName FROM Event.EventImage WHERE Id = @ImageId AND EventId = @EventId;
            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            DELETE FROM Event.EventImage WHERE Id = @ImageId AND EventId = @EventId;

            -- The cover is the image with the lowest SortOrder: re-point it (NULL when no image is left).
            UPDATE dbo.Event
            SET CoverFileName = (SELECT TOP (1) i.FileName FROM Event.EventImage AS i WHERE i.EventId = @EventId ORDER BY i.SortOrder), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- get the FileName of an image (for serving)
    BEGIN
        -- One result set, one row: the file name, or Result 0.
        SET @Previous = (SELECT i.FileName FROM Event.EventImage AS i INNER JOIN dbo.Event AS e ON e.Id = i.EventId WHERE i.Id = @ImageId AND i.EventId = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0);
        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName;
    END
    ELSE IF @ActionId = 4   -- set the organiser logo: returns the previous FileName
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Completed = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            IF @Completed = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            SELECT @Previous = OrganizerLogoFileName FROM Event.EventDetail WHERE EventId = @EventId;
            UPDATE Event.EventDetail SET OrganizerLogoFileName = @FileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 5   -- get the FileName of the organiser logo (for serving)
    BEGIN
        SET @Previous = (SELECT d.OrganizerLogoFileName FROM Event.EventDetail AS d INNER JOIN dbo.Event AS e ON e.Id = d.EventId WHERE d.EventId = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0);
        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_EventSetting_Manage
    @ActionId                int,
    @ParishId                int = NULL,
    @UserId                  int = NULL,
    @EventId                 int = NULL,
    @ChecklistEnabled        bit = NULL,
    @BudgetEnabled           bit = NULL,
    @DonationEnabled         bit = NULL,
    @InKindGiftsEnabled      bit = NULL,
    @RegistrationFormEnabled bit = NULL,
    @DiscountsEnabled        bit = NULL,
    @SponsorsEnabled         bit = NULL,
    @SpeakersEnabled         bit = NULL,
    @PhotoGalleryEnabled     bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Completed bit, @CurrentDiscounts bit;

    IF @ActionId = 1        -- get
    BEGIN
        SELECT e.Id AS EventId, e.Name AS EventName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted, e.IsFundRaising, CAST(e.ModeOfEvent AS int) AS ModeOfEvent,
               ISNULL(s.ChecklistEnabled, 1) AS ChecklistEnabled, ISNULL(s.BudgetEnabled, 1) AS BudgetEnabled, ISNULL(s.DonationEnabled, 1) AS DonationEnabled,
               ISNULL(s.InKindGiftsEnabled, 1) AS InKindGiftsEnabled, ISNULL(s.RegistrationFormEnabled, 1) AS RegistrationFormEnabled,
               ISNULL(s.DiscountsEnabled, 1) AS DiscountsEnabled, ISNULL(s.SponsorsEnabled, 1) AS SponsorsEnabled, ISNULL(s.SpeakersEnabled, 1) AS SpeakersEnabled,
               ISNULL(s.PhotoGalleryEnabled, 1) AS PhotoGalleryEnabled
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
        LEFT JOIN Event.EventSetting AS s ON s.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Completed = CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
            WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.EventSetting WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId)
                INSERT INTO Event.EventSetting (EventId) VALUES (@EventId);

            -- The legacy locked only the Discounts box of a Completed event; the other switches stay changeable.
            SELECT @CurrentDiscounts = DiscountsEnabled FROM Event.EventSetting WHERE EventId = @EventId;
            IF @Completed = 1 AND @CurrentDiscounts <> @DiscountsEnabled
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            UPDATE Event.EventSetting
            SET ChecklistEnabled = @ChecklistEnabled, BudgetEnabled = @BudgetEnabled, DonationEnabled = @DonationEnabled, InKindGiftsEnabled = @InKindGiftsEnabled,
                RegistrationFormEnabled = @RegistrationFormEnabled, DiscountsEnabled = @DiscountsEnabled, SponsorsEnabled = @SponsorsEnabled,
                SpeakersEnabled = @SpeakersEnabled, PhotoGalleryEnabled = @PhotoGalleryEnabled, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
