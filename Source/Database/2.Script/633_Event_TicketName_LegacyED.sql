-- Event: the ticket name is typed on the ticket form (no Ticket Type dropdown). ONLY FOR optionccom_ed; run with sqlcmd -C -I -b -d optionccom_ed. Safe to run more than once.
--   * Event.usp_Ticket_Manage: the same procedure as in 531_Event_SearchAllColumns_EventContent.sql (parameters, result sets, ActionIds, search and sort unchanged) with one new optional
--     parameter @TicketName. When it is sent, the insert (ActionId 1) and the update (ActionId 2) take the ticket type row of the organisation (Event.SupportData node 8) that carries the
--     name, or create it the first time the name is used, and store its Id in Event.Ticket.TicketTypeId. Nothing else reads a ticket name differently: the orders, discounts, check-in,
--     badges and the public page still read the name from that row, so they need no change. One ticket per name in an event stays the rule (the unique index UX_Ticket_EventId_TicketTypeId).
--   * @TicketTypeId stays a parameter: a caller that sends no @TicketName and a type Id gets exactly the behaviour of 531.
-- Plan: one seek of the support data index (OrgId, NodeId, Name) when a name is typed; the rest as in 531.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Ticket_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @TicketTypeId    int            = NULL,
    @TicketName      nvarchar(50)   = NULL,
    @IsPaid          bit            = NULL,
    @Price           decimal(18, 2) = NULL,
    @Quantity        int            = NULL,
    @Description     nvarchar(500)  = NULL,
    @SalesStartLocal datetime2(0)   = NULL,
    @SalesEndLocal   datetime2(0)   = NULL,
    @MinPerOrder     smallint       = NULL,
    @MaxPerOrder     smallint       = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(),
            @TimeZoneId nvarchar(50), @EventEndsUtc datetime2(0), @Participants int, @SalesStartUtc datetime2(0), @SalesEndUtc datetime2(0), @OldEndUtc datetime2(0),
            @Barcode varchar(12), @Random varbinary(10) = CRYPT_GEN_RANDOM(10);

    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    -- A free ticket has no price (the check constraint CK_Ticket_Price holds the same rule).
    SET @Price = CASE WHEN @IsPaid = 1 THEN @Price ELSE 0 END;

    -- The write guard of ActionIds 1, 2 and 3: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = e.TimeZoneId, @EventEndsUtc = e.EndsAtUtc
        FROM dbo.Event AS e WITH (UPDLOCK)
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;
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

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND RegistrationFormEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END

        SELECT @Participants = d.NumberOfParticipants FROM Event.EventDetail AS d WHERE d.EventId = @EventId;
        IF @ActionId IN (1, 2)
        BEGIN
            SET @SalesStartUtc = CAST(@SalesStartLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @SalesEndUtc = CAST(@SalesEndLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            -- The ticket name typed on the form: the ticket type row of the organisation that carries it (node 8) is found, or created the first time the name is used.
            IF @TicketName IS NOT NULL
            BEGIN
                SET @TicketName = LTRIM(RTRIM(@TicketName));
                SET @TicketTypeId = (SELECT TOP (1) s.Id FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 8 AND s.Name = @TicketName);
                IF @TicketTypeId IS NULL AND @TicketName <> N''
                BEGIN
                    INSERT INTO Event.SupportData (OrgId, NodeId, Name) VALUES (@ParishId, 8, @TicketName);
                    SET @TicketTypeId = CAST(SCOPE_IDENTITY() AS int);
                END
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @TicketTypeId AND OrgId = @ParishId AND NodeId = 8)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @SalesEndUtc <= @Now OR @SalesEndUtc > @EventEndsUtc OR @SalesStartUtc >= @SalesEndUtc
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF (SELECT COUNT(1) FROM (SELECT TOP (50) t.Id FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0) AS l) >= 50
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Ticket WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND TicketTypeId = @TicketTypeId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @Quantity > 0 AND @Quantity + (SELECT ISNULL(SUM(CAST(t.Quantity AS bigint)), 0) FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND t.Quantity > 0) > @Participants
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result;
                RETURN;
            END

            -- The ticket code: "TK" and 10 characters of the Crockford base-32 alphabet (no I, L, O, U), one per random byte.
            SELECT @Barcode = 'TK' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(@Random, n.Position, 1) AS int) % 32) + 1, 1), '') WITHIN GROUP (ORDER BY n.Position)
            FROM (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position);

            INSERT INTO Event.Ticket (EventId, TicketTypeId, IsPaid, Price, Quantity, Description, SalesStartUtc, SalesEndUtc, MinPerOrder, MaxPerOrder, Barcode, CreatedBy)
            VALUES (@EventId, @TicketTypeId, @IsPaid, @Price, @Quantity, @Description, @SalesStartUtc, @SalesEndUtc, @MinPerOrder, @MaxPerOrder, @Barcode, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Ticket_EventId_TicketTypeId%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            SELECT @OldEndUtc = t.SalesEndUtc FROM Event.Ticket AS t WITH (UPDLOCK) WHERE t.Id = @Id AND t.EventId = @EventId AND t.IsDeleted = 0;
            IF @OldEndUtc IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            -- The ticket name typed on the form: the ticket type row of the organisation that carries it (node 8) is found, or created the first time the name is used.
            IF @TicketName IS NOT NULL
            BEGIN
                SET @TicketName = LTRIM(RTRIM(@TicketName));
                SET @TicketTypeId = (SELECT TOP (1) s.Id FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 8 AND s.Name = @TicketName);
                IF @TicketTypeId IS NULL AND @TicketName <> N''
                BEGIN
                    INSERT INTO Event.SupportData (OrgId, NodeId, Name) VALUES (@ParishId, 8, @TicketName);
                    SET @TicketTypeId = CAST(SCOPE_IDENTITY() AS int);
                END
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @TicketTypeId AND OrgId = @ParishId AND NodeId = 8)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            -- The end must be in the future only when it changes (an open sale keeps its period; a ticket whose sale has ended can still be corrected).
            IF (@SalesEndUtc <> @OldEndUtc AND @SalesEndUtc <= @Now) OR @SalesEndUtc > @EventEndsUtc OR @SalesStartUtc >= @SalesEndUtc
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Ticket WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND TicketTypeId = @TicketTypeId AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @Quantity > 0 AND @Quantity + (SELECT ISNULL(SUM(CAST(t.Quantity AS bigint)), 0) FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND t.Quantity > 0 AND t.Id <> @Id) > @Participants
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result;
                RETURN;
            END

            UPDATE Event.Ticket
            SET TicketTypeId = @TicketTypeId, IsPaid = @IsPaid, Price = @Price, Quantity = @Quantity, Description = @Description, SalesStartUtc = @SalesStartUtc,
                SalesEndUtc = @SalesEndUtc, MinPerOrder = @MinPerOrder, MaxPerOrder = @MaxPerOrder, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Ticket_EventId_TicketTypeId%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft): the ticket and its live discounts
    BEGIN
        BEGIN TRY
            UPDATE Event.Ticket SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            IF @NewId > 0
                UPDATE Event.Discount SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE TicketId = @Id AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT t.Id, t.TicketTypeId, sd.Name, t.IsPaid, t.Price, t.Quantity, t.Description,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(t.MinPerOrder AS int) AS MinPerOrder, CAST(t.MaxPerOrder AS int) AS MaxPerOrder, t.Barcode
        FROM Event.Ticket AS t
        INNER JOIN dbo.Event AS e ON e.Id = t.EventId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.Id = @Id AND t.EventId = @EventId AND t.IsDeleted = 0 AND e.OrgId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.RegistrationFormEnabled, 1) AS bit) AS IsModuleEnabled,
               d.NumberOfParticipants,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventEndDate,
               CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EventEndTime, e.TimeZoneId
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        LEFT JOIN Event.EventDetail AS d ON d.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT @TimeZoneId = e.TimeZoneId FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        -- An event holds at most 50 live tickets: the page is the matching tickets of one event (the TOP (50) derived table reads them first, by a seek of
        -- UX_Ticket_EventId_TicketTypeId, so the plan never walks the tickets of other events), joined to their type by its primary key and sorted.
        -- The sort column comes from a fixed whitelist (name, price, salesStart); an unknown name falls back to the name; Id is the tie-breaker.
        SELECT t.Id, t.TicketTypeId, sd.Name, t.IsPaid, t.Price, t.Quantity, t.Description,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(t.MinPerOrder AS int) AS MinPerOrder, CAST(t.MaxPerOrder AS int) AS MaxPerOrder, t.Barcode,
               CAST(ISNULL(s.Sold, 0) AS int) AS SoldCount
        FROM (SELECT TOP (50) l.Id, l.TicketTypeId, l.IsPaid, l.Price, l.Quantity, l.Description, l.SalesStartUtc, l.SalesEndUtc, l.MinPerOrder, l.MaxPerOrder, l.Barcode
              FROM Event.Ticket AS l
              WHERE l.EventId = @EventId AND l.IsDeleted = 0 AND @Allowed = 1) AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        -- Tickets sold: the attendees (one per seat) of the bookings that are not Cancelled, counted once per ticket of the event (a seek of IX_Attendee_EventId, then the primary key of Event.Booking);
        -- the same rule as the Remaining count of the booking pages. At most 50 tickets, so the grouped table is one small set joined to the page.
        LEFT JOIN (SELECT a.TicketId, COUNT_BIG(*) AS Sold
                   FROM Event.Attendee AS a
                   INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                   WHERE a.EventId = @EventId AND b.Status <> 3 AND @Allowed = 1
                   GROUP BY a.TicketId) AS s ON s.TicketId = t.Id
        WHERE sd.OrgId = @ParishId AND sd.NodeId = 8 AND (@SearchPattern IS NULL OR sd.Name LIKE @SearchPattern OR CASE WHEN t.Quantity = 0 THEN N'Unlimited' ELSE CAST(t.Quantity AS nvarchar(11)) END LIKE @SearchPattern OR CAST(ISNULL(s.Sold, 0) AS nvarchar(20)) LIKE @SearchPattern
        OR CASE WHEN t.IsPaid = 1 THEN CONCAT(CONVERT(varchar(32), CAST(t.Price AS money), 1), N' ', CAST(CAST(t.Price AS decimal(19, 2)) AS varchar(32))) ELSE N'Free' END LIKE @SearchPattern
        OR Event.fn_SearchDateText(CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern
        OR CONCAT(CAST(t.MinPerOrder AS varchar(5)), N' - ', CAST(t.MaxPerOrder AS varchar(5))) LIKE @SearchPattern OR t.Barcode LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'price' AND @SortDescending = 0 THEN t.Price END ASC,
                 CASE WHEN @SortBy = N'price' AND @SortDescending = 1 THEN t.Price END DESC,
                 CASE WHEN @SortBy = N'salesStart' AND @SortDescending = 0 THEN t.SalesStartUtc END ASC,
                 CASE WHEN @SortBy = N'salesStart' AND @SortDescending = 1 THEN t.SalesStartUtc END DESC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'price', N'salesStart') AND @SortDescending = 0 THEN sd.Name END ASC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'price', N'salesStart') AND @SortDescending = 1 THEN sd.Name END DESC,
                 CASE WHEN @SortDescending = 0 THEN t.Id END ASC,
                 CASE WHEN @SortDescending = 1 THEN t.Id END DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1 AND sd.OrgId = @ParishId AND sd.NodeId = 8 AND (@SearchPattern IS NULL OR sd.Name LIKE @SearchPattern OR CASE WHEN t.Quantity = 0 THEN N'Unlimited' ELSE CAST(t.Quantity AS nvarchar(11)) END LIKE @SearchPattern OR CAST((SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.TicketId = t.Id AND a.EventId = @EventId AND b.Status <> 3) AS nvarchar(20)) LIKE @SearchPattern
        OR CASE WHEN t.IsPaid = 1 THEN CONCAT(CONVERT(varchar(32), CAST(t.Price AS money), 1), N' ', CAST(CAST(t.Price AS decimal(19, 2)) AS varchar(32))) ELSE N'Free' END LIKE @SearchPattern
        OR Event.fn_SearchDateText(CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern
        OR CONCAT(CAST(t.MinPerOrder AS varchar(5)), N' - ', CAST(t.MaxPerOrder AS varchar(5))) LIKE @SearchPattern OR t.Barcode LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- ticket types: seed node 8 once (the default set of script 080), then the ticket types of the parish
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 8)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 8)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 8);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 8, d.Name
                    FROM (VALUES (N'General Admission'), (N'VIP'), (N'Early Bird'), (N'Student')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 8 AND s.Name = d.Name);
                END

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

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 8
        ORDER BY s.Name, s.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
