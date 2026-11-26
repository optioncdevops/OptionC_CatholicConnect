-- Event.usp_Booking_Manage ActionId 5: the search box of the Orders grid matches every column the grid shows, anywhere in the text and in any case (script 168 is the model): booking code, participant first name, last name,
-- full name and e-mail, ticket names, number of tickets, total amount ("1,250.00" and "1250.00"), discount codes, status (Pending Payment, Confirmed, Cancelled) and booked on (UTC, as stored; the grid shows the
-- browser time zone). The wildcards of the typed text are escaped. The page and the total count still both read the one @Hits list. Nothing else changes: parameters, result sets, sorting, paging and every other ActionId as in script 126_Event_Booking_EndedAndDiscountCap_LegacyED.sql.
-- Cost: contains-match, bounded by the bookings of one event (EventId first); an event holds thousands of bookings at most.
-- Depends on: 126_Event_Booking_EndedAndDiscountCap_LegacyED.sql, 530_Event_SearchAllColumns_SupportDataRoleUser.sql (Event.fn_SearchDateText). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Booking_Manage
    @ActionId       int,
    @ParticipantId  int           = NULL,
    @ParishId       int           = NULL,
    @EventId        int           = NULL,
    @BookingId      int           = NULL,
    @Items          nvarchar(max) = NULL,
    @Attendees      nvarchar(max) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(30)   = NULL,
    @SortDescending bit           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(), @TimeZoneId nvarchar(50), @Today date,
            @Participants int, @MaxRegistrations int, @RegistrationOn bit, @RegistrationStart date, @RegistrationEnd date, @DiscountsOn bit, @Sold int,
            @Ordered int, @NewId int, @Code varchar(12), @Random varbinary(10) = CRYPT_GEN_RANDOM(10), @Total decimal(18, 2), @EventName nvarchar(50), @EndsAtUtc datetime2;

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    -- The parsed request of ActionIds 1 and 4.
    DECLARE @Lines TABLE (TicketId int NOT NULL PRIMARY KEY, Quantity int NOT NULL, Price decimal(18, 2) NULL, FirstNumber int NULL, ItemId int NULL);
    DECLARE @People TABLE (Ordinal int NOT NULL PRIMARY KEY, AttendeeId int NULL, TicketId int NULL, FirstName nvarchar(50) NOT NULL, LastName nvarchar(50) NOT NULL,
                           Email nvarchar(255) NULL, NewId int NULL);
    DECLARE @Answers TABLE (Ordinal int NOT NULL, QuestionId int NOT NULL, Answer nvarchar(1000) NOT NULL, PRIMARY KEY (Ordinal, QuestionId));

    IF @ActionId IN (1, 4)
    BEGIN
        INSERT INTO @People (Ordinal, AttendeeId, TicketId, FirstName, LastName, Email)
        SELECT CAST(p.[key] AS int), j.AttendeeId, j.TicketId, LTRIM(RTRIM(j.FirstName)), LTRIM(RTRIM(j.LastName)), NULLIF(LTRIM(RTRIM(j.Email)), N'')
        FROM OPENJSON(@Attendees) AS p
        CROSS APPLY OPENJSON(p.value) WITH (AttendeeId int '$.AttendeeId', TicketId int '$.TicketId', FirstName nvarchar(50) '$.FirstName',
                                             LastName nvarchar(50) '$.LastName', Email nvarchar(255) '$.Email') AS j;

        -- blank answers are no answer; a question named twice keeps its first answer
        INSERT INTO @Answers (Ordinal, QuestionId, Answer)
        SELECT x.Ordinal, x.QuestionId, x.Answer
        FROM (SELECT CAST(p.[key] AS int) AS Ordinal, a.QuestionId, LTRIM(RTRIM(a.Answer)) AS Answer,
                     ROW_NUMBER() OVER (PARTITION BY CAST(p.[key] AS int), a.QuestionId ORDER BY CAST(q.[key] AS int)) AS Position
              FROM OPENJSON(@Attendees) AS p
              CROSS APPLY OPENJSON(p.value, '$.Answers') AS q
              CROSS APPLY OPENJSON(q.value) WITH (QuestionId int '$.QuestionId', Answer nvarchar(1000) '$.Answer') AS a
              WHERE a.QuestionId IS NOT NULL AND NULLIF(LTRIM(RTRIM(a.Answer)), N'') IS NOT NULL) AS x
        WHERE x.Position = 1;
    END

    IF @ActionId = 1   -- create a booking
    BEGIN
        INSERT INTO @Lines (TicketId, Quantity)
        SELECT j.TicketId, SUM(j.Quantity)
        FROM OPENJSON(@Items) WITH (TicketId int '$.TicketId', Quantity int '$.Quantity') AS j
        WHERE j.TicketId IS NOT NULL AND j.Quantity > 0
        GROUP BY j.TicketId;

        BEGIN TRANSACTION;

        SELECT @TimeZoneId = e.TimeZoneId, @Participants = d.NumberOfParticipants, @EventName = e.Name, @EndsAtUtc = e.EndsAtUtc, @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit),
               @RegistrationOn = ISNULL(rs.IsRegistrationEnabled, 0), @RegistrationStart = rs.StartDate, @RegistrationEnd = rs.EndDate,
               @MaxRegistrations = ISNULL(rs.MaxRegistrations, 0)
        FROM dbo.Event AS e WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        WHERE e.Id = @EventId AND e.IsDeleted = 0;

        IF @TimeZoneId IS NULL
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1 OR @EndsAtUtc <= @Now
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -6 AS Result;
            RETURN;
        END

        SET @Today = CAST(@Now AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
        IF @RegistrationOn = 0 OR @RegistrationStart IS NULL OR @RegistrationEnd IS NULL OR @Today < @RegistrationStart OR @Today > @RegistrationEnd
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -15 AS Result;
            RETURN;
        END

        -- every line a live ticket of the event on sale now
        IF NOT EXISTS (SELECT 1 FROM @Lines)
           OR EXISTS (SELECT 1 FROM @Lines AS l
                      LEFT JOIN Event.Ticket AS t ON t.Id = l.TicketId AND t.EventId = @EventId AND t.IsDeleted = 0 AND t.SalesStartUtc <= @Now AND t.SalesEndUtc > @Now
                      WHERE t.Id IS NULL)
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -16 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Lines AS l INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId WHERE l.Quantity < t.MinPerOrder OR l.Quantity > t.MaxPerOrder)
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -14 AS Result;
            RETURN;
        END

        -- sold out: the ticket quantity (0 = unlimited), the event's participants, the max registrations (0 = no limit)
        SELECT @Ordered = SUM(l.Quantity) FROM @Lines AS l;
        SELECT @Sold = COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = @EventId AND b.Status <> 3;
        IF (@Participants > 0 AND @Sold + @Ordered > @Participants) OR (@MaxRegistrations > 0 AND @Sold + @Ordered > @MaxRegistrations)
           OR EXISTS (SELECT 1
                      FROM @Lines AS l
                      INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId
                      WHERE t.Quantity > 0
                        AND l.Quantity + (SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                                          WHERE a.TicketId = l.TicketId AND b.Status <> 3) > t.Quantity)
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -17 AS Result;
            RETURN;
        END

        -- one attendee per ticket bought
        IF (SELECT COUNT(*) FROM @People) <> @Ordered
           OR EXISTS (SELECT 1 FROM @People AS p LEFT JOIN @Lines AS l ON l.TicketId = p.TicketId WHERE l.TicketId IS NULL)
           OR EXISTS (SELECT 1 FROM @Lines AS l WHERE l.Quantity <> (SELECT COUNT(*) FROM @People AS p WHERE p.TicketId = l.TicketId))
           OR EXISTS (SELECT 1 FROM @People AS p WHERE p.FirstName = N'' OR p.LastName = N'')
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -20 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @People AS p CROSS JOIN Event.RegistrationQuestion AS q
                   WHERE q.EventId = @EventId AND q.IsRequired = 1
                     AND NOT EXISTS (SELECT 1 FROM @Answers AS a WHERE a.Ordinal = p.Ordinal AND a.QuestionId = q.Id))
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -18 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Answers AS a
                   LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                   WHERE q.Id IS NULL
                      OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                      OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -19 AS Result;
            RETURN;
        END

        -- the price and the first ticket number of every line
        UPDATE l
        SET Price = t.Price,
            FirstNumber = ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = l.TicketId), 0) + 1
        FROM @Lines AS l
        INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId;

        DECLARE @Priced TABLE (TicketId int NOT NULL, DiscountId int NOT NULL, TicketCount int NOT NULL, Amount decimal(18, 2) NOT NULL, PRIMARY KEY (TicketId, DiscountId));
        INSERT INTO @Priced (TicketId, DiscountId, TicketCount, Amount)
        SELECT l.TicketId, f.DiscountId, f.TicketCount, f.Amount
        FROM @Lines AS l
        CROSS APPLY Event.fn_TicketOrderDiscount(l.TicketId, l.Price, l.FirstNumber, l.Quantity, @Today, @DiscountsOn) AS f;

        -- security review L6: the discounts of one ticket together never exceed its line amount (price x quantity). Offer 1 (free tickets) can overlap a reduction or a
        -- percentage of the same ticket; the discounts are taken in the order of their id and the one that crosses the line amount is cut to what is left, the ones after it
        -- are dropped, so the booking, item and discount rows always add up and the total is never negative.
        WITH Running AS
        (
            SELECT p.TicketId, p.DiscountId, p.Amount, l.Price * l.Quantity AS LineAmount,
                   ISNULL(SUM(p.Amount) OVER (PARTITION BY p.TicketId ORDER BY p.DiscountId ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING), 0) AS Before
            FROM @Priced AS p
            INNER JOIN @Lines AS l ON l.TicketId = p.TicketId
        )
        UPDATE p
        SET Amount = CASE WHEN r.Before >= r.LineAmount THEN 0 WHEN r.Before + r.Amount > r.LineAmount THEN r.LineAmount - r.Before ELSE r.Amount END
        FROM @Priced AS p
        INNER JOIN Running AS r ON r.TicketId = p.TicketId AND r.DiscountId = p.DiscountId
        WHERE r.Before + r.Amount > r.LineAmount;
        DELETE FROM @Priced WHERE Amount <= 0;

        -- the booking code: "BK" and 10 characters of the Crockford base-32 alphabet (no I, L, O, U), one per random byte
        SELECT @Code = 'BK' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(@Random, n.Position, 1) AS int) % 32) + 1, 1), '') WITHIN GROUP (ORDER BY n.Position)
        FROM (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position);

        SELECT @Total = SUM(l.Price * l.Quantity) - ISNULL((SELECT SUM(p.Amount) FROM @Priced AS p), 0) FROM @Lines AS l;

        INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount)
        SELECT @EventId, @ParticipantId, @Code, CASE WHEN @Total = 0 THEN 2 ELSE 1 END, SUM(l.Price * l.Quantity), ISNULL((SELECT SUM(p.Amount) FROM @Priced AS p), 0), @Total
        FROM @Lines AS l;
        SET @NewId = CAST(SCOPE_IDENTITY() AS int);

        DECLARE @Items_ TABLE (ItemId int NOT NULL, TicketId int NOT NULL);
        INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount)
        OUTPUT inserted.Id, inserted.TicketId INTO @Items_ (ItemId, TicketId)
        SELECT @NewId, l.TicketId, l.Quantity, l.Price, l.Price * l.Quantity, ISNULL(x.Amount, 0), l.Price * l.Quantity - ISNULL(x.Amount, 0)
        FROM @Lines AS l
        OUTER APPLY (SELECT SUM(p.Amount) AS Amount FROM @Priced AS p WHERE p.TicketId = l.TicketId) AS x;

        UPDATE l SET ItemId = i.ItemId FROM @Lines AS l INNER JOIN @Items_ AS i ON i.TicketId = l.TicketId;

        INSERT INTO Event.BookingDiscount (BookingItemId, DiscountId, TicketCount, Amount)
        SELECT l.ItemId, p.DiscountId, p.TicketCount, p.Amount
        FROM @Priced AS p
        INNER JOIN @Lines AS l ON l.TicketId = p.TicketId;

        -- the attendees: the ticket numbers continue after the highest number of the ticket, in the order of the request; one random code per attendee
        DECLARE @NewAttendees TABLE (AttendeeId int NOT NULL, Ordinal int NOT NULL);
        MERGE Event.Attendee AS target
        USING (SELECT p.Ordinal, p.TicketId, l.ItemId, l.FirstNumber - 1 + ROW_NUMBER() OVER (PARTITION BY p.TicketId ORDER BY p.Ordinal) AS TicketNumber,
                      p.FirstName, p.LastName, p.Email, c.AttendeeCode
               FROM @People AS p
               INNER JOIN @Lines AS l ON l.TicketId = p.TicketId
               CROSS APPLY (SELECT 'AT' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(r.Bytes, n.Position, 1) AS int) % 32) + 1, 1), '')
                                          WITHIN GROUP (ORDER BY n.Position) AS AttendeeCode
                            FROM (SELECT CRYPT_GEN_RANDOM(10, CAST(NEWID() AS varbinary(16)) + CAST(p.Ordinal AS varbinary(4))) AS Bytes) AS r
                            CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position)) AS c) AS source
        ON 1 = 0
        WHEN NOT MATCHED THEN
            INSERT (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email)
            VALUES (@NewId, source.ItemId, @EventId, source.TicketId, source.TicketNumber, source.AttendeeCode, source.FirstName, source.LastName, source.Email)
        OUTPUT inserted.Id, source.Ordinal INTO @NewAttendees (AttendeeId, Ordinal);

        INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
        SELECT n.AttendeeId, a.QuestionId, a.Answer
        FROM @Answers AS a
        INNER JOIN @NewAttendees AS n ON n.Ordinal = a.Ordinal;

        INSERT INTO Event.ParticipantNotification (ParticipantId, EventId, Title, Message)
        VALUES (@ParticipantId, @EventId,
                CASE WHEN @Total = 0 THEN N'Booking Confirmed' ELSE N'Booking Pending Payment' END,
                CASE WHEN @Total = 0 THEN CONCAT(N'Your booking ', @Code, N' for ', @EventName, N' is confirmed.')
                     ELSE CONCAT(N'Your booking ', @Code, N' for ', @EventName, N' is saved and waits for payment.') END);

        COMMIT TRANSACTION;
        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2   -- my bookings: newest first
    BEGIN
        SELECT b.Id, b.BookingCode, b.EventId, e.Name AS EventName, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventStartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EventStartTime, e.TimeZoneId,
               b.Status, b.TotalAmount, (SELECT SUM(i.Quantity) FROM Event.BookingItem AS i WHERE i.BookingId = b.Id) AS TicketCount, b.CreatedAt,
               CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        WHERE b.ParticipantId = @ParticipantId
        ORDER BY b.Id DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT_BIG(*) AS TotalCount FROM Event.Booking AS b WHERE b.ParticipantId = @ParticipantId;
    END
    ELSE IF @ActionId = 3   -- my booking: header, items, attendees, answers, the questions of the event
    BEGIN
        SELECT b.Id, b.BookingCode, b.EventId, e.Name AS EventName, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventStartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EventStartTime, e.TimeZoneId,
               b.Status, b.TicketAmount, b.DiscountAmount, b.TotalAmount, b.CreatedAt, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               pa.Email AS ParticipantEmail, pa.FirstName AS ParticipantFirstName
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.Participant AS pa ON pa.Id = b.ParticipantId
        WHERE b.Id = @BookingId AND b.ParticipantId = @ParticipantId;

        SELECT i.Id, i.TicketId, sd.Name AS TicketName, i.Quantity, i.UnitPrice, i.TicketAmount, i.DiscountAmount, i.TotalAmount,
               (SELECT STRING_AGG(d.Code, N', ') WITHIN GROUP (ORDER BY d.Code) FROM Event.BookingDiscount AS bd INNER JOIN Event.Discount AS d ON d.Id = bd.DiscountId
                WHERE bd.BookingItemId = i.Id) AS DiscountCodes
        FROM Event.BookingItem AS i
        INNER JOIN Event.Booking AS b ON b.Id = i.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = i.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE i.BookingId = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY sd.Name, i.Id;

        SELECT a.Id, a.TicketId, sd.Name AS TicketName, a.TicketNumber, a.AttendeeCode, a.FirstName, a.LastName, a.Email
        FROM Event.Attendee AS a
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = a.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE a.BookingId = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY a.Id;

        SELECT aa.AttendeeId, aa.QuestionId, aa.Answer
        FROM Event.AttendeeAnswer AS aa
        INNER JOIN Event.Attendee AS a ON a.Id = aa.AttendeeId
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        WHERE a.BookingId = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY aa.AttendeeId, aa.QuestionId;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        INNER JOIN Event.Booking AS b ON b.EventId = q.EventId
        WHERE b.Id = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE IF @ActionId = 4   -- update the attendees of my booking
    BEGIN
        SELECT @EventId = b.EventId FROM Event.Booking AS b WHERE b.Id = @BookingId AND b.ParticipantId = @ParticipantId;
        IF @EventId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF (SELECT COUNT(*) FROM @People) <> (SELECT COUNT(*) FROM Event.Attendee AS a WHERE a.BookingId = @BookingId)
           OR EXISTS (SELECT 1 FROM @People AS p LEFT JOIN Event.Attendee AS a ON a.Id = p.AttendeeId AND a.BookingId = @BookingId WHERE a.Id IS NULL)
           OR (SELECT COUNT(DISTINCT p.AttendeeId) FROM @People AS p) <> (SELECT COUNT(*) FROM @People)
           OR EXISTS (SELECT 1 FROM @People AS p WHERE p.FirstName = N'' OR p.LastName = N'')
        BEGIN
            SELECT -20 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @People AS p CROSS JOIN Event.RegistrationQuestion AS q
                   WHERE q.EventId = @EventId AND q.IsRequired = 1
                     AND NOT EXISTS (SELECT 1 FROM @Answers AS a WHERE a.Ordinal = p.Ordinal AND a.QuestionId = q.Id))
        BEGIN
            SELECT -18 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Answers AS a
                   LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                   WHERE q.Id IS NULL
                      OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                      OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
        BEGIN
            SELECT -19 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;
        UPDATE a
        SET FirstName = p.FirstName, LastName = p.LastName, Email = p.Email, UpdatedAt = SYSUTCDATETIME()
        FROM Event.Attendee AS a
        INNER JOIN @People AS p ON p.AttendeeId = a.Id;

        DELETE aa FROM Event.AttendeeAnswer AS aa INNER JOIN Event.Attendee AS a ON a.Id = aa.AttendeeId WHERE a.BookingId = @BookingId;

        INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
        SELECT p.AttendeeId, a.QuestionId, a.Answer
        FROM @Answers AS a
        INNER JOIN @People AS p ON p.Ordinal = a.Ordinal;

        UPDATE Event.Booking SET UpdatedAt = SYSUTCDATETIME() WHERE Id = @BookingId;
        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 5   -- the orders of an event (staff)
    BEGIN
        DECLARE @Allowed bit = 0;
        SELECT @Allowed = 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT e.Name AS EventName, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        WHERE e.Id = @EventId AND @Allowed = 1;

        -- the bookings of this event that match the search, on every column the Orders grid shows (booking code, participant name and e-mail, ticket names, ticket count, total amount, discount codes,
        -- status, booked on); the page and the total count both read this one list
        DECLARE @Hits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @SearchPattern IS NOT NULL AND @Allowed = 1
            INSERT INTO @Hits (Id)
            SELECT b.Id
            FROM Event.Booking AS b
            INNER JOIN Event.Participant AS p ON p.Id = b.ParticipantId
            WHERE b.EventId = @EventId
              AND (b.BookingCode LIKE @SearchPattern OR p.FirstName LIKE @SearchPattern OR p.LastName LIKE @SearchPattern OR CONCAT(p.FirstName, N' ', p.LastName) LIKE @SearchPattern OR p.Email LIKE @SearchPattern
                   OR EXISTS (SELECT 1 FROM Event.BookingItem AS i INNER JOIN Event.Ticket AS t ON t.Id = i.TicketId INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId WHERE i.BookingId = b.Id AND sd.Name LIKE @SearchPattern)
                   OR EXISTS (SELECT 1 FROM Event.BookingItem AS i WHERE i.BookingId = b.Id HAVING CAST(SUM(i.Quantity) AS nvarchar(20)) LIKE @SearchPattern)
                   OR CONCAT(CONVERT(varchar(32), CAST(b.TotalAmount AS money), 1), N' ', CAST(CAST(b.TotalAmount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR EXISTS (SELECT 1 FROM Event.BookingItem AS i INNER JOIN Event.BookingDiscount AS bd ON bd.BookingItemId = i.Id INNER JOIN Event.Discount AS d ON d.Id = bd.DiscountId WHERE i.BookingId = b.Id AND d.Code LIKE @SearchPattern)
                   OR CASE b.Status WHEN 1 THEN N'Pending Payment' WHEN 2 THEN N'Confirmed' WHEN 3 THEN N'Cancelled' ELSE N'' END LIKE @SearchPattern
                   OR Event.fn_SearchDateText(CAST(b.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern);

        -- the page of ids first, then the display columns of those rows only
        WITH Page AS
        (
            SELECT b.Id,
                   ROW_NUMBER() OVER (ORDER BY
                       CASE WHEN @SortBy = 'buyer' AND ISNULL(@SortDescending, 0) = 0 THEN p.LastName END ASC,
                       CASE WHEN @SortBy = 'buyer' AND @SortDescending = 1 THEN p.LastName END DESC,
                       CASE WHEN @SortBy = 'amount' AND ISNULL(@SortDescending, 0) = 0 THEN b.TotalAmount END ASC,
                       CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN b.TotalAmount END DESC,
                       CASE WHEN @SortBy = 'createdAt' AND @SortDescending = 0 THEN b.Id END ASC,
                       b.Id DESC) AS Position
            FROM Event.Booking AS b
            INNER JOIN Event.Participant AS p ON p.Id = b.ParticipantId
            WHERE b.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR b.Id IN (SELECT h.Id FROM @Hits AS h))
            ORDER BY Position
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT b.Id, b.BookingCode, CONCAT(p.FirstName, N' ', p.LastName) AS BuyerName, p.Email AS BuyerEmail,
               (SELECT STRING_AGG(sd.Name, N', ') WITHIN GROUP (ORDER BY sd.Name)
                FROM Event.BookingItem AS i INNER JOIN Event.Ticket AS t ON t.Id = i.TicketId INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
                WHERE i.BookingId = b.Id) AS Tickets,
               (SELECT SUM(i.Quantity) FROM Event.BookingItem AS i WHERE i.BookingId = b.Id) AS TicketCount,
               b.CreatedAt AS BookedAt, b.TotalAmount,
               (SELECT STRING_AGG(x.Code, N', ') WITHIN GROUP (ORDER BY x.Code)
                FROM (SELECT DISTINCT d.Code FROM Event.BookingItem AS i INNER JOIN Event.BookingDiscount AS bd ON bd.BookingItemId = i.Id
                      INNER JOIN Event.Discount AS d ON d.Id = bd.DiscountId WHERE i.BookingId = b.Id) AS x) AS DiscountCodes,
               b.Status
        FROM Page AS g
        INNER JOIN Event.Booking AS b ON b.Id = g.Id
        INNER JOIN Event.Participant AS p ON p.Id = b.ParticipantId
        ORDER BY g.Position
        OPTION (RECOMPILE);

        SELECT COUNT_BIG(*) AS TotalCount
        FROM Event.Booking AS b
        WHERE b.EventId = @EventId AND b.Source = 1 AND @Allowed = 1 AND (@SearchPattern IS NULL OR b.Id IN (SELECT h.Id FROM @Hits AS h))
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
