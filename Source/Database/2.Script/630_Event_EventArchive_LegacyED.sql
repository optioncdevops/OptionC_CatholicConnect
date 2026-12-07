-- Archive of an event (Event: the Archive icon of the Events grid and the Archived tab). ONLY FOR optionccom_ed (the legacy Event/Donor database); run with
-- sqlcmd -C -I -b -d optionccom_ed. Depends on 107 (dbo.Event) and the scripts that last re-created the four procedures below (this script
-- re-creates each of them as it stands, with the archive rule added). Safe to run more than once.
--
-- dbo.Event.IsArchived bit NOT NULL DEFAULT 0 (guarded; every existing event stays unarchived; the column is added without a rewrite of the rows).
-- Event.usp_Event_Manage keeps its ActionIds 1 to 9 and adds, in order with no gap:
--   10 = archive an event of the parish   one row: Result 1 (done, also when it was archived already) or 0 (no such event in the parish).
--   11 = restore an archived event         one row: Result 1 or 0.
--   5 (list): @Tab 4 is the Archived tab (the archived events, newest first); tabs 0 to 3 list only events that are not archived.
--   4 (get by id): one more column, IsArchived.
--   2 (update), 6 (set status) and 7 (greetings) answer -13 (EventSaveStatus.Archived) for an archived event: it is read only until it is restored. Delete (3)
--       is unchanged.
-- An archived event is also left out of Event.usp_Dashboard_Get (every figure, list and card), Event.usp_Calendar_Get and Event.usp_PublicEvent_Manage
-- (the public event page), so it cannot be booked. The child pages (tickets, speakers, orders and the others) are not changed: they are reached from an
-- event, and an archived event is not listed to reach them from. Event.usp_Event_Copy needs no change (a copy is never archived: the column default).
-- Plan: the Archived tab and the other tabs read the same index of dbo.Event (IX_Event_OrgId_StartsAtUtc) with the archived flag as a residual predicate.
-- No new index: an organisation has at most a few hundred events.

IF COL_LENGTH(N'dbo.Event', N'IsArchived') IS NULL
    ALTER TABLE dbo.Event ADD IsArchived bit NOT NULL CONSTRAINT DF_Event_IsArchived DEFAULT (0);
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
    @CurrencyCode        char(3)        = NULL,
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
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @CurrentArchived bit;
    DECLARE @StartsUtc datetime2(0), @EndsUtc datetime2(0), @NewId int, @CurrentStartsUtc datetime2(0), @CurrentCompleted bit, @NewIsCompleted bit;

    SET @Name = LTRIM(RTRIM(@Name));
    SET @Description = LTRIM(RTRIM(@Description));
    SET @Tags = NULLIF(LTRIM(RTRIM(@Tags)), N'');
    SET @Greeting1 = NULLIF(LTRIM(RTRIM(@Greeting1)), N'');
    SET @Greeting2 = NULLIF(LTRIM(RTRIM(@Greeting2)), N'');
    SET @CurrencyCode = NULLIF(UPPER(LTRIM(RTRIM(@CurrencyCode))), N'');

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Name = @Name AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @LocationId AND OrgId = @ParishId AND NodeId = 1)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND OrgId = @ParishId AND NodeId = 4)
               OR (@EventTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @EventTypeId AND OrgId = @ParishId AND NodeId = 3))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @CoordinatorUserId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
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

            IF @CurrencyCode IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.Currency WHERE Code = @CurrencyCode AND IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result;
                RETURN;
            END

            INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, IsFundRaising, TargetAmount, CurrencyCode, IsGlobalShare, CreatedBy)
            VALUES (@ParishId, @Name, @Description, @ModeOfEvent, @StartsUtc, @EndsUtc, @TimeZoneId, @LocationId, @CategoryId, @EventTypeId, @StatusId, @CoordinatorUserId, @IsFundRaising, CASE WHEN @IsFundRaising = 1 THEN @TargetAmount END, ISNULL(@CurrencyCode, Event.fn_OrganizationCurrency(@ParishId)), @IsGlobalShare, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, CreatedBy)
            VALUES (@NewId, @NumberOfParticipants, @Tags, @UserId);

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

            SELECT @CurrentArchived = e.IsArchived, @CurrentStartsUtc = e.StartsAtUtc, @CurrentCompleted = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentArchived = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            IF @CurrentCompleted = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Name = @Name AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @LocationId AND OrgId = @ParishId AND NodeId = 1)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND OrgId = @ParishId AND NodeId = 4)
               OR (@EventTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @EventTypeId AND OrgId = @ParishId AND NodeId = 3))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @CoordinatorUserId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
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

            IF @CurrencyCode IS NOT NULL
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Event.Currency WHERE Code = @CurrencyCode AND IsActive = 1)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -10 AS Result;
                    RETURN;
                END

                -- The currency of an event cannot change once it has donations, pledges or bookings: the amounts already taken would change meaning.
                IF @CurrencyCode <> (SELECT CurrencyCode FROM dbo.Event WHERE Id = @Id)
                   AND (EXISTS (SELECT 1 FROM Event.Donation WHERE EventId = @Id)
                        OR EXISTS (SELECT 1 FROM Event.DonationPledge WHERE EventId = @Id)
                        OR EXISTS (SELECT 1 FROM Event.Booking WHERE EventId = @Id))
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -11 AS Result;
                    RETURN;
                END
            END

            UPDATE dbo.Event
            SET Name = @Name, Description = @Description, ModeOfEvent = @ModeOfEvent, StartsAtUtc = @StartsUtc, EndsAtUtc = @EndsUtc, TimeZoneId = @TimeZoneId,
                LocationId = @LocationId, CategoryId = @CategoryId, EventTypeId = @EventTypeId, StatusId = @StatusId, CoordinatorUserId = @CoordinatorUserId,
                IsFundRaising = @IsFundRaising, TargetAmount = CASE WHEN @IsFundRaising = 1 THEN @TargetAmount END, CurrencyCode = ISNULL(@CurrencyCode, CurrencyCode), IsGlobalShare = @IsGlobalShare,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND OrgId = @ParishId;

            UPDATE Event.EventDetail
            SET NumberOfParticipants = @NumberOfParticipants, Tags = @Tags,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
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
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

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
            UPDATE dbo.Event SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId;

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
               e.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, Event.fn_EffectiveStatusName(e.StatusId, e.StartsAtUtc, e.EndsAtUtc) AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN e.EndsAtUtc < @Now THEN N'Past' WHEN e.StartsAtUtc > @Now THEN N'Upcoming' ELSE N'Ongoing' END AS Phase,
               e.Description, CAST(e.ModeOfEvent AS int) AS ModeOfEvent, d.NumberOfParticipants, d.Tags, e.IsFundRaising, e.TargetAmount, e.CurrencyCode,
               e.IsGlobalShare, e.CoordinatorUserId,
               LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS CoordinatorName,
               e.LocationId, e.CategoryId, e.EventTypeId, t.Name AS EventTypeName, e.StatusId, d.Greeting1, d.Greeting2,
               d.OrganizerLogoFileName, e.IsArchived
        FROM dbo.Event AS e
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = e.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
        LEFT JOIN Event.SupportData AS t ON t.Id = e.EventTypeId
        INNER JOIN dbo.UserDetails AS u ON u.UserId = e.CoordinatorUserId
        WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT i.Id, i.FileName, i.SortOrder
        FROM Event.EventImage AS i
        WHERE i.EventId = @Id AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0)
        ORDER BY i.SortOrder;
    END
    ELSE IF @ActionId = 5   -- list: one page of a tab, then the total count (two result sets, one round trip)
    BEGIN
        -- The statement text is chosen from fixed fragments (the tab and the sort whitelist); every value is a parameter. Each distinct text has its own plan, so a
        -- default sort reads one index in its order (no sort operator) and a search matches anywhere in the text, so it scans the events of the organisation (the Where is the same for the page and the count).
        DECLARE @Where nvarchar(max) = N'e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = ' + CASE WHEN @Tab = 4 THEN N'1' ELSE N'0' END;
        DECLARE @Order nvarchar(200), @Direction nvarchar(5), @SortKey nvarchar(20), @Sql nvarchar(max), @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

        IF @Tab = 1 SET @Where = @Where + N' AND e.StartsAtUtc <= @Now AND e.EndsAtUtc >= @Now';
        ELSE IF @Tab = 2 SET @Where = @Where + N' AND e.StartsAtUtc > @Now';
        ELSE IF @Tab = 3 SET @Where = @Where + N' AND e.EndsAtUtc < @Now';

        IF @SearchPattern IS NOT NULL SET @Where = @Where + N' AND (e.Name LIKE @SearchPattern
              OR EXISTS (SELECT 1 FROM Event.SupportData AS x WHERE x.Id IN (e.LocationId, e.CategoryId, e.StatusId) AND x.Name LIKE @SearchPattern)
              OR Event.fn_SearchDateText(CAST(e.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(e.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern
              OR CAST((SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = e.Id AND b.Status <> 3) AS nvarchar(20)) LIKE @SearchPattern
              OR EXISTS (SELECT 1 FROM (SELECT COUNT_BIG(*) AS Total, SUM(CASE WHEN k.IsCompleted = 1 THEN 1 ELSE 0 END) AS Done FROM Event.ChecklistTask AS k WHERE k.EventId = e.Id) AS ck
                         WHERE CASE WHEN ck.Total > 0 THEN CONCAT(CAST(ISNULL(ck.Done, 0) AS nvarchar(20)), N'' / '', CAST(ck.Total AS nvarchar(20))) ELSE N''-'' END LIKE @SearchPattern))';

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
               e.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, Event.fn_EffectiveStatusName(e.StatusId, e.StartsAtUtc, e.EndsAtUtc) AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN e.EndsAtUtc < @Now THEN N''Past'' WHEN e.StartsAtUtc > @Now THEN N''Upcoming'' ELSE N''Ongoing'' END AS Phase,
               ci.Id AS CoverImageId, CAST(ISNULL(ck.Total, 0) AS int) AS ChecklistTotal, CAST(ISNULL(ck.Done, 0) AS int) AS ChecklistDone, CAST(ISNULL(pc.Cnt, 0) AS int) AS ParticipantCount
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = e.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
        OUTER APPLY (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = e.Id ORDER BY i.SortOrder) AS ci
        OUTER APPLY (SELECT COUNT_BIG(*) AS Total, SUM(CASE WHEN k.IsCompleted = 1 THEN 1 ELSE 0 END) AS Done FROM Event.ChecklistTask AS k WHERE k.EventId = e.Id) AS ck
        OUTER APPLY (SELECT COUNT_BIG(*) AS Cnt FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = e.Id AND b.Status <> 3) AS pc
        WHERE ' + @Where + N'
        ORDER BY ' + @Order + N'
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY OPTION (FORCE ORDER);';
        ELSE
            SET @Sql = N'SELECT p.Id, p.Name,
               CONVERT(char(10), CAST(p.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 23) AS StartDate, CONVERT(char(5), CAST(p.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(p.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 23) AS EndDate, CONVERT(char(5), CAST(p.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 108) AS EndTime,
               p.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, Event.fn_EffectiveStatusName(p.StatusId, p.StartsAtUtc, p.EndsAtUtc) AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN p.EndsAtUtc < @Now THEN N''Past'' WHEN p.StartsAtUtc > @Now THEN N''Upcoming'' ELSE N''Ongoing'' END AS Phase,
               ci.Id AS CoverImageId, CAST(ISNULL(ck.Total, 0) AS int) AS ChecklistTotal, CAST(ISNULL(ck.Done, 0) AS int) AS ChecklistDone, CAST(ISNULL(pc.Cnt, 0) AS int) AS ParticipantCount
        FROM (SELECT e.Id, e.Name, e.StartsAtUtc, e.EndsAtUtc, e.TimeZoneId, e.LocationId, e.CategoryId, e.StatusId
              FROM dbo.Event AS e
              WHERE ' + @Where + N'
              ORDER BY ' + @Order + N'
              OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
        INNER JOIN Event.SupportData AS l ON l.Id = p.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = p.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = p.StatusId
        OUTER APPLY (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = p.Id ORDER BY i.SortOrder) AS ci
        OUTER APPLY (SELECT COUNT_BIG(*) AS Total, SUM(CASE WHEN k.IsCompleted = 1 THEN 1 ELSE 0 END) AS Done FROM Event.ChecklistTask AS k WHERE k.EventId = p.Id) AS ck
        OUTER APPLY (SELECT COUNT_BIG(*) AS Cnt FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = p.Id AND b.Status <> 3) AS pc
        ORDER BY ' + REPLACE(@Order, N'e.', N'p.') + N'
        OPTION (FORCE ORDER);';

        SET @Sql = @Sql + N'
        SELECT COUNT(1) AS TotalCount FROM dbo.Event AS e WHERE ' + @Where + N';';
        EXEC sys.sp_executesql @Sql, N'@ParishId int, @Now datetime2(0), @SearchPattern nvarchar(202), @Offset bigint, @PageSize int', @ParishId = @ParishId, @Now = @Now, @SearchPattern = @SearchPattern, @Offset = @Offset, @PageSize = @PageSize;
    END
    ELSE IF @ActionId = 6   -- set status: the one write a Completed event accepts (reopen)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentArchived = e.IsArchived, @CurrentStartsUtc = e.StartsAtUtc
            FROM dbo.Event AS e WITH (UPDLOCK)
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentArchived = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND OrgId = @ParishId AND NodeId = 4)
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

            UPDATE dbo.Event SET StatusId = @StatusId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId;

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

            SELECT @CurrentArchived = e.IsArchived, @CurrentCompleted = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentArchived = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result;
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
        -- IX_UserDetails_OrgId_LastName (OrgId, LastName, FirstName, UserId), created by this script, gives the order; an organisation has a bounded number of users.
        IF @SortDescending = 0
            SELECT u.UserId AS Id, LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) AS Name, u.Email
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
            ORDER BY u.LastName ASC, u.FirstName ASC, u.UserId ASC
            OFFSET (CAST(@PageNumber AS bigint) - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT u.UserId AS Id, LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) AS Name, u.Email
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
            ORDER BY u.LastName DESC, u.FirstName DESC, u.UserId DESC
            OFFSET (CAST(@PageNumber AS bigint) - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 9   -- form options: seed nodes 1 to 4 once, ensure the Completed status, then the five lists
    BEGIN
        IF EXISTS (SELECT 1 FROM (VALUES (1), (2), (3), (4)) AS n (NodeId) WHERE NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed AS m WHERE m.OrgId = @ParishId AND m.NodeId = n.NodeId))
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                DECLARE @Marked TABLE (NodeId tinyint NOT NULL);

                INSERT INTO Event.SupportDataSeed (OrgId, NodeId)
                OUTPUT inserted.NodeId INTO @Marked (NodeId)
                SELECT @ParishId, n.NodeId
                FROM (VALUES (1), (2), (3), (4)) AS n (NodeId)
                WHERE NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed AS m WITH (UPDLOCK, HOLDLOCK) WHERE m.OrgId = @ParishId AND m.NodeId = n.NodeId);

                INSERT INTO Event.SupportData (OrgId, NodeId, Name, SystemKey)
                SELECT @ParishId, d.NodeId, d.Name, CASE WHEN d.NodeId = 4 THEN CASE d.Name WHEN N'Completed' THEN CAST(1 AS tinyint) WHEN N'Planned' THEN CAST(2 AS tinyint) WHEN N'Ongoing' THEN CAST(3 AS tinyint) WHEN N'Cancelled' THEN CAST(4 AS tinyint) END END
                FROM (VALUES
                    (1, N'Church'), (1, N'Parish Hall'), (1, N'Online'),
                    (2, N'Fundraiser'), (2, N'Retreat'), (2, N'Festival'), (2, N'Conference'),
                    (3, N'Mass'), (3, N'Retreat'), (3, N'Fundraiser'), (3, N'Conference'), (3, N'Social Gathering'),
                    (4, N'Planned'), (4, N'Ongoing'), (4, N'Completed'), (4, N'Cancelled')
                ) AS d (NodeId, Name)
                WHERE d.NodeId IN (SELECT NodeId FROM @Marked)
                  AND NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = d.NodeId AND s.Name = d.Name);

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
        IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE OrgId = @ParishId AND NodeId = 4 AND SystemKey = 1)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                UPDATE Event.SupportData SET SystemKey = 1 WHERE OrgId = @ParishId AND NodeId = 4 AND Name = N'Completed' AND SystemKey IS NULL;
                IF @@ROWCOUNT = 0 AND NOT EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 4 AND SystemKey = 1)
                    INSERT INTO Event.SupportData (OrgId, NodeId, Name, SystemKey) VALUES (@ParishId, 4, N'Completed', 1);

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 1 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 2 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 3 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted, s.SystemKey FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 4 ORDER BY s.Name, s.Id;
        SELECT z.name AS TimeZoneId FROM sys.time_zone_info AS z ORDER BY z.name;

        SELECT cu.Code, cu.Name FROM Event.Currency AS cu WHERE cu.IsActive = 1 ORDER BY cu.SortOrder, cu.Code;

        SELECT Event.fn_OrganizationCurrency(@ParishId) AS DefaultCurrencyCode;
    END
    ELSE IF @ActionId = 10  -- archive: the event leaves the tabs, the dashboard, the calendar and the public page, and is locked until it is restored
    BEGIN
        UPDATE dbo.Event SET IsArchived = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 11  -- restore: the event comes back to its tab and can be edited again
    BEGIN
        UPDATE dbo.Event SET IsArchived = 0, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Dashboard_Get
    @ParishId int,
    @Year     int = NULL,
    @Month    int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @Today date = CAST(@Now AS date);
    -- The optional month filter: both @Year and @Month given = the events that START in that month (UTC); otherwise every event (the window is then open on both sides, so every predicate stays SARGable).
    DECLARE @From datetime2(0) = CASE WHEN @Year IS NOT NULL AND @Month IS NOT NULL THEN CAST(DATEFROMPARTS(@Year, @Month, 1) AS datetime2(0)) ELSE CAST(N'0001-01-01' AS datetime2(0)) END;
    DECLARE @To datetime2(0) = CASE WHEN @Year IS NOT NULL AND @Month IS NOT NULL THEN DATEADD(MONTH, 1, @From) ELSE CAST(N'9999-12-31' AS datetime2(0)) END;

    -- 1. the summary row
    SELECT
        TotalEvents     = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To),
        OngoingEvents   = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc <= @Now AND e.EndsAtUtc > @Now),
        UpcomingEvents  = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc > @Now),
        PastEvents      = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.EndsAtUtc <= @Now),
        TotalAttendees  = (SELECT COUNT(1) FROM Event.Attendee AS a INNER JOIN dbo.Event AS e ON e.Id = a.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To),
        ConfirmedBookings = (SELECT COUNT(1) FROM Event.Booking AS b INNER JOIN dbo.Event AS e ON e.Id = b.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND b.Status = 2),
        PendingBookings = (SELECT COUNT(1) FROM Event.Booking AS b INNER JOIN dbo.Event AS e ON e.Id = b.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND b.Status = 1),
        PendingTasks    = (SELECT COUNT(1) FROM Event.ChecklistTask AS t INNER JOIN dbo.Event AS e ON e.Id = t.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND t.IsCompleted = 0),
        OverdueTasks    = (SELECT COUNT(1) FROM Event.ChecklistTask AS t INNER JOIN dbo.Event AS e ON e.Id = t.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND t.IsCompleted = 0 AND t.DueDate < @Today),
        TotalSpeakers   = (SELECT COUNT(1) FROM Event.Speaker AS s INNER JOIN dbo.Event AS e ON e.Id = s.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND s.IsDeleted = 0),
        TotalSponsors   = (SELECT COUNT(1) FROM Event.Sponsor AS s INNER JOIN dbo.Event AS e ON e.Id = s.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND s.IsDeleted = 0);

    -- 2. the revenue per currency (Confirmed bookings only)
    SELECT e.CurrencyCode AS CurrencyCode, SUM(b.TotalAmount) AS Amount
    FROM Event.Booking AS b
    INNER JOIN dbo.Event AS e ON e.Id = b.EventId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND b.Status = 2
    GROUP BY e.CurrencyCode
    ORDER BY e.CurrencyCode;

    -- 3. the next events (not ended), by start date
    SELECT TOP (5)
        e.Id AS Id,
        e.Name AS Name,
        CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
        CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt,
        l.Name AS LocationName,
        (SELECT COUNT(1) FROM Event.Attendee AS a WHERE a.EventId = e.Id) AS AttendeeCount
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.EndsAtUtc > @Now
    ORDER BY e.StartsAtUtc, e.Id;

    -- 4. the income per currency: donations of the events and the cash sponsorships
    SELECT x.CurrencyCode AS CurrencyCode, SUM(x.DonationAmount) AS DonationAmount, SUM(x.SponsorAmount) AS SponsorAmount
    FROM (
        SELECT e.CurrencyCode AS CurrencyCode, d.Amount AS DonationAmount, CAST(0 AS decimal(18, 2)) AS SponsorAmount
        FROM Event.Donation AS d
        INNER JOIN dbo.Event AS e ON e.Id = d.EventId
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To
        UNION ALL
        SELECT e.CurrencyCode, CAST(0 AS decimal(18, 2)), s.Amount
        FROM Event.Sponsor AS s
        INNER JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND s.IsDeleted = 0 AND s.DonationType = 1
    ) AS x
    GROUP BY x.CurrencyCode
    ORDER BY x.CurrencyCode;

    -- 5. the task widget: the ten most urgent pending tasks
    SELECT TOP (10)
        t.Id AS Id,
        t.EventId AS EventId,
        e.Name AS EventName,
        t.Title AS Title,
        t.DueDate AS DueDate,
        t.IsImportant AS IsImportant,
        CAST(CASE WHEN t.DueDate < @Today THEN 1 ELSE 0 END AS bit) AS IsOverdue
    FROM Event.ChecklistTask AS t
    INNER JOIN dbo.Event AS e ON e.Id = t.EventId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND t.IsCompleted = 0
    ORDER BY CASE WHEN t.DueDate < @Today THEN 0 ELSE 1 END,
             CASE WHEN t.DueDate IS NULL THEN 1 ELSE 0 END,
             t.DueDate,
             t.IsImportant DESC,
             t.Id;

    -- the events the cards show: at most 5 ongoing and 5 upcoming
    DECLARE @Shown TABLE (EventId int NOT NULL PRIMARY KEY, Phase tinyint NOT NULL);

    INSERT INTO @Shown (EventId, Phase)
    SELECT TOP (5) e.Id, 1
    FROM dbo.Event AS e
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc <= @Now AND e.EndsAtUtc > @Now
    ORDER BY e.StartsAtUtc, e.Id;

    INSERT INTO @Shown (EventId, Phase)
    SELECT TOP (5) e.Id, 2
    FROM dbo.Event AS e
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc > @Now
    ORDER BY e.StartsAtUtc, e.Id;

    -- 6. the cards
    SELECT
        e.Id AS Id,
        e.Name AS Name,
        CASE h.Phase WHEN 1 THEN N'Ongoing' ELSE N'Upcoming' END AS Phase,
        CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
        CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt,
        l.Name AS LocationName,
        ISNULL(ty.Name, N'') AS EventTypeName,
        e.IsFundRaising AS IsFundRaising,
        e.TargetAmount AS TargetAmount,
        CAST(ISNULL(dn.Total, 0) + ISNULL(sp.Total, 0) AS decimal(18, 2)) AS CollectedAmount,
        e.CurrencyCode AS CurrencyCode,
        ci.Id AS CoverImageId,
        CAST(ISNULL(ck.Total, 0) AS int) AS ChecklistTotal,
        CAST(ISNULL(ck.Done, 0) AS int) AS ChecklistDone
    FROM @Shown AS h
    INNER JOIN dbo.Event AS e ON e.Id = h.EventId
    INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
    LEFT JOIN Event.SupportData AS ty ON ty.Id = e.EventTypeId
    OUTER APPLY (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = e.Id ORDER BY i.SortOrder) AS ci
    OUTER APPLY (SELECT COUNT_BIG(*) AS Total, SUM(CASE WHEN k.IsCompleted = 1 THEN 1 ELSE 0 END) AS Done FROM Event.ChecklistTask AS k WHERE k.EventId = e.Id) AS ck
    OUTER APPLY (SELECT SUM(d.Amount) AS Total FROM Event.Donation AS d WHERE d.EventId = e.Id) AS dn
    OUTER APPLY (SELECT SUM(s.Amount) AS Total FROM Event.Sponsor AS s WHERE s.EventId = e.Id AND s.IsDeleted = 0 AND s.DonationType = 1) AS sp
    ORDER BY h.Phase, e.StartsAtUtc, e.Id;

    -- 7. the sponsors of the shown events (title sponsors first)
    SELECT r.EventId AS EventId, r.Id AS Id, r.Name AS Name, r.SponsorshipType AS SponsorshipType, r.LogoFileName AS LogoFileName
    FROM (
        SELECT s.EventId, s.Id, s.Name, s.SponsorshipType, s.LogoFileName,
               ROW_NUMBER() OVER (PARTITION BY s.EventId ORDER BY s.SponsorshipType, s.Name, s.Id) AS Position
        FROM Event.Sponsor AS s
        INNER JOIN @Shown AS h ON h.EventId = s.EventId
        WHERE s.IsDeleted = 0
    ) AS r
    WHERE r.Position <= 10
    ORDER BY r.EventId, r.SponsorshipType, r.Name, r.Id;

    -- 8. the speakers of the shown events
    SELECT r.EventId AS EventId, r.Id AS Id, r.Name AS Name, r.Email AS Email, r.LogoFileName AS LogoFileName
    FROM (
        SELECT s.EventId, s.Id, LTRIM(RTRIM(s.FirstName + N' ' + s.LastName)) AS Name, s.Email, s.LogoFileName,
               ROW_NUMBER() OVER (PARTITION BY s.EventId ORDER BY s.LastName, s.FirstName, s.Id) AS Position
        FROM Event.Speaker AS s
        INNER JOIN @Shown AS h ON h.EventId = s.EventId
        WHERE s.IsDeleted = 0
    ) AS r
    WHERE r.Position <= 10
    ORDER BY r.EventId, r.Name, r.Id;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Calendar_Get
    @ParishId    int,
    @StartDate   date,
    @EndDate     date,
    @EventTypeId int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromUtc datetime2(0) = CAST(@StartDate AS datetime2(0));
    DECLARE @ToUtc   datetime2(0) = DATEADD(DAY, 1, CAST(@EndDate AS datetime2(0)));

    SELECT TOP (500)
        e.Id AS Id,
        e.Name AS Name,
        CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
        CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt,
        l.Name AS LocationName,
        t.Name AS EventTypeName,
        Event.fn_EffectiveStatusName(e.StatusId, e.StartsAtUtc, e.EndsAtUtc) AS StatusName,
        c.Name AS CategoryName
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
    INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
    INNER JOIN Event.SupportData AS c ON c.Id = e.CategoryId
    LEFT JOIN Event.SupportData AS t ON t.Id = e.EventTypeId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.IsArchived = 0
      AND e.StartsAtUtc < @ToUtc AND e.EndsAtUtc >= @FromUtc
      AND (@EventTypeId IS NULL OR e.EventTypeId = @EventTypeId)
    ORDER BY e.StartsAtUtc, e.Id
    OPTION (RECOMPILE);
END
GO

CREATE OR ALTER PROCEDURE Event.usp_PublicEvent_Manage
    @ActionId   int,
    @EventId    int           = NULL,
    @TicketId   int           = NULL,
    @Quantity   int           = NULL,
    @Kind       tinyint       = NULL,
    @FileId     int           = NULL,
    @PageNumber int           = 1,
    @PageSize   int           = 10,
    @Search     nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(), @Public bit = 0, @TimeZoneId nvarchar(50),
            @Today date, @DiscountsOn bit, @SpeakersOn bit, @SponsorsOn bit, @PhotosOn bit, @DonationOn bit, @TicketName nvarchar(50), @TicketPrice decimal(18, 2),
            @MinPerOrder smallint, @MaxPerOrder smallint, @FirstNumber int;

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId <> 1
        SELECT @Public = 1, @TimeZoneId = e.TimeZoneId, @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit), @SpeakersOn = CAST(ISNULL(st.SpeakersEnabled, 1) AS bit),
               @SponsorsOn = CAST(ISNULL(st.SponsorsEnabled, 1) AS bit), @PhotosOn = CAST(ISNULL(st.PhotoGalleryEnabled, 1) AS bit), @DonationOn = CAST(ISNULL(st.DonationEnabled, 1) AS bit)
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS ps ON ps.Id = e.StatusId
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.EndsAtUtc > @Now AND ISNULL(ps.SystemKey, 0) <> 1;

    IF @TimeZoneId IS NOT NULL
        SET @Today = CAST(@Now AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);

    IF @ActionId = 1   -- find events
    BEGIN
        SELECT e.Id, e.Name, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate, e.TimeZoneId,
               l.Name AS LocationName, p.OrganizationName AS ParishName,
               (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = e.Id ORDER BY i.SortOrder, i.Id) AS CoverImageId
        FROM Event.RegistrationSetting AS rs
        INNER JOIN dbo.Event AS e ON e.Id = rs.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE rs.IsRegistrationEnabled = 1 AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.EndsAtUtc > @Now AND ISNULL(s.SystemKey, 0) <> 1
          AND (@Search IS NULL OR e.Name LIKE @Search + N'%')
        ORDER BY e.StartsAtUtc, e.Id
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT_BIG(*) AS TotalCount
        FROM Event.RegistrationSetting AS rs
        INNER JOIN dbo.Event AS e ON e.Id = rs.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE rs.IsRegistrationEnabled = 1 AND e.IsDeleted = 0 AND e.IsArchived = 0 AND e.EndsAtUtc > @Now AND ISNULL(s.SystemKey, 0) <> 1
          AND (@Search IS NULL OR e.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- the event page
    BEGIN
        SELECT e.Id, e.Name, e.Description, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate,
               CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EndTime, e.TimeZoneId,
               l.Name AS LocationName, p.OrganizationName AS ParishName, d.Greeting1, d.Greeting2, e.CurrencyCode,
               CAST(CASE WHEN d.OrganizerLogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasOrganizerLogo,
               CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CAST(CASE WHEN ISNULL(s.SystemKey, 0) <> 1 AND ISNULL(rs.IsRegistrationEnabled, 0) = 1 AND @Today BETWEEN rs.StartDate AND rs.EndDate THEN 1 ELSE 0 END AS bit) AS RegistrationOpen,
               rs.StartDate AS RegistrationStartDate, rs.EndDate AS RegistrationEndDate, e.IsFundRaising AS IsFundRaising, @DonationOn AS DonationEnabled
        FROM dbo.Event AS e
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT i.Id, i.SortOrder FROM Event.EventImage AS i WHERE i.EventId = @EventId AND @Public = 1 ORDER BY i.SortOrder, i.Id;

        SELECT sp.Id, sp.FirstName, sp.LastName, sp.JobTitle, sp.Organization, sp.Profile, CAST(CASE WHEN sp.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM Event.Speaker AS sp
        WHERE sp.EventId = @EventId AND sp.IsDeleted = 0 AND @Public = 1 AND @SpeakersOn = 1
        ORDER BY sp.LastName, sp.FirstName, sp.Id;

        SELECT so.Id, so.Name, so.SponsorshipType, CAST(CASE WHEN so.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM Event.Sponsor AS so
        WHERE so.EventId = @EventId AND so.IsDeleted = 0 AND @Public = 1 AND @SponsorsOn = 1
        ORDER BY so.SponsorshipType, so.Name, so.Id;

        SELECT TOP (50) ph.Id FROM Event.EventPhoto AS ph WHERE ph.EventId = @EventId AND @Public = 1 AND @PhotosOn = 1 ORDER BY ph.Id DESC;
    END
    ELSE IF @ActionId = 3   -- tickets on sale and their offers of today
    BEGIN
        SELECT e.Name AS EventName, e.CurrencyCode,
               CAST(CASE WHEN ISNULL(s.SystemKey, 0) <> 1 AND ISNULL(rs.IsRegistrationEnabled, 0) = 1 AND @Today BETWEEN rs.StartDate AND rs.EndDate THEN 1 ELSE 0 END AS bit) AS RegistrationOpen
        FROM dbo.Event AS e
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT t.Id, sd.Name, t.Description, t.IsPaid, t.Price, t.Quantity,
               CASE WHEN t.Quantity = 0 THEN NULL
                    ELSE t.Quantity - (SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                                       WHERE a.TicketId = t.Id AND b.Status <> 3) END AS Remaining,
               t.MinPerOrder, t.MaxPerOrder,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(CASE WHEN t.SalesStartUtc <= @Now AND t.SalesEndUtc > @Now THEN 1 ELSE 0 END AS bit) AS IsOnSale
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Public = 1
        ORDER BY sd.Name, t.Id;

        SELECT d.TicketId, d.Code, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidTo
        FROM Event.Discount AS d
        INNER JOIN Event.Ticket AS t ON t.Id = d.TicketId AND t.IsDeleted = 0 AND t.IsPaid = 1
        WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Public = 1 AND @DiscountsOn = 1
          AND (d.ValidFrom IS NULL OR d.ValidFrom <= @Today) AND (d.ValidTo IS NULL OR d.ValidTo >= @Today)
        ORDER BY d.TicketId, d.Code;
    END
    ELSE IF @ActionId = 4   -- public price preview of one order of a ticket
    BEGIN
        SELECT @TicketName = sd.Name, @TicketPrice = t.Price, @MinPerOrder = t.MinPerOrder, @MaxPerOrder = t.MaxPerOrder
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.Id = @TicketId AND t.EventId = @EventId AND t.IsDeleted = 0 AND @Public = 1;

        IF @TicketName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @Quantity < @MinPerOrder OR @Quantity > @MaxPerOrder
        BEGIN
            SELECT -14 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity;
            RETURN;
        END

        SET @FirstNumber = ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = @TicketId), 0) + 1;

        SELECT 1 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity, @TicketPrice * @Quantity AS TicketAmount,
               CAST(ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS DiscountAmount, CAST(@TicketPrice * @Quantity - ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS TotalAmount,
               STRING_AGG(f.Code, N', ') WITHIN GROUP (ORDER BY f.Code) AS DiscountCodes
        FROM Event.fn_TicketOrderDiscount(@TicketId, @TicketPrice, @FirstNumber, @Quantity, @Today, @DiscountsOn) AS f;
    END
    ELSE IF @ActionId = 5   -- registration form
    BEGIN
        SELECT e.Name AS EventName, f.Title, f.Description
        FROM dbo.Event AS e
        LEFT JOIN Event.RegistrationForm AS f ON f.EventId = e.Id
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND @Public = 1
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE IF @ActionId = 6   -- the file name of a public image
    BEGIN
        IF @Kind = 1
            SELECT i.FileName FROM Event.EventImage AS i WHERE i.Id = @FileId AND i.EventId = @EventId AND @Public = 1;
        ELSE IF @Kind = 2
            SELECT d.OrganizerLogoFileName AS FileName FROM Event.EventDetail AS d WHERE d.EventId = @EventId AND d.OrganizerLogoFileName IS NOT NULL AND @Public = 1;
        ELSE IF @Kind = 3
            SELECT sp.LogoFileName AS FileName FROM Event.Speaker AS sp
            WHERE sp.Id = @FileId AND sp.EventId = @EventId AND sp.IsDeleted = 0 AND sp.LogoFileName IS NOT NULL AND @Public = 1 AND @SpeakersOn = 1;
        ELSE IF @Kind = 4
            SELECT so.LogoFileName AS FileName FROM Event.Sponsor AS so
            WHERE so.Id = @FileId AND so.EventId = @EventId AND so.IsDeleted = 0 AND so.LogoFileName IS NOT NULL AND @Public = 1 AND @SponsorsOn = 1;
        ELSE IF @Kind = 5
            SELECT ph.FileName FROM Event.EventPhoto AS ph WHERE ph.Id = @FileId AND ph.EventId = @EventId AND @Public = 1 AND @PhotosOn = 1;
        ELSE
            SELECT CAST(NULL AS nvarchar(255)) AS FileName WHERE 1 = 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
