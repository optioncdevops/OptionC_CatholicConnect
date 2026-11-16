-- Event phase 5 (Participant Portal and Orders), part 2: the bookings of the participants (tickets, attendees and their answers), the shared pricing of an order
-- and the staff orders list. Tables Event.Booking, Event.BookingItem, Event.BookingDiscount, Event.Attendee, Event.AttendeeAnswer; function
-- Event.fn_TicketOrderDiscount; procedure Event.usp_Booking_Manage. Replaces the legacy procedures [EMS].[SaveCustomParticipantRegistration],
-- [EMS].[GetMyEvents], [EMS].[GetRegistrationToUpdate], [EMS].[GetOrder] and the price part of [EMS].[ApplyTicketDiscountDetails], whose bodies are not available:
-- the rules are re-specified from the callers (participantregistration.js, registrationquestions.js, ViewMyEvents, ViewOrders) and recorded as decisions of
-- .claude/phases/Event/phase-5-participant-portal-and-orders/PHASE.md (P5-6 to P5-13, P5-16).
-- The browser sends only the ticket lines ({ticketId, quantity}) and the attendees with their answers; the server checks the sale rules, prices every line, numbers
-- the tickets and stores the totals (legacy defect C3 fixed). A booking with a total of 0 is Confirmed (2); otherwise it is Pending Payment (1) until a payment
-- provider confirms it (EV6; never before, legacy C2). Status 3 (Cancelled) is reserved: no action of this phase cancels.
-- Tickets sold = the attendees of the ticket in bookings that are not Cancelled. The number of a ticket is its place in the sale of its ticket (1 = first sold, P4-8):
-- an order continues after the highest number the ticket has given out.
-- Event.fn_TicketOrderDiscount(@TicketId, @Price, @FirstNumber, @Quantity, @Today, @DiscountsOn): one row per discount that applies to an order of @Quantity tickets
-- numbered @FirstNumber to @FirstNumber + @Quantity - 1 (DiscountId, Code, TicketCount, Amount). The phase 4 rules (089): live discounts of the ticket valid on @Today,
-- the Discounts module on, a paid ticket; a reduction is at most the price, a percentage is rounded to cents per ticket, offer 1 gives GetQuantity free of every
-- BuyQuantity + GetQuantity tickets; the usage limit counts the tickets each discount was already used for in bookings that are not Cancelled (P5-9).
-- Event.usp_Booking_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository):
--   1 = create (One)            participant @ParticipantId, event @EventId, @Items JSON [{"TicketId":7,"Quantity":2}], @Attendees JSON
--                               [{"TicketId":7,"FirstName":"..","LastName":"..","Email":"..","Answers":[{"QuestionId":31,"Answer":".."}]}]; Result = the new booking id, or
--                               0 the event is not found, -6 Completed, -15 registration is closed (off, or today outside its dates), -16 a ticket is not on sale (not a
--                               live ticket of the event, or now outside its sales period), -14 a quantity is outside the tickets per order, -17 sold out (the ticket
--                               quantity, the event's number of participants or the max registrations), -20 the attendees do not match the quantities, -18 a required
--                               answer is missing, -19 an answer is not valid (a question of another event, a value that is not one of the question's values, a date
--                               that is not yyyy-MM-dd)
--   2 = my bookings (Two)       two result sets: one page of the participant's bookings (newest first), the total count
--   3 = my booking (Three)      five result sets of the participant's booking @BookingId: header, items, attendees, answers, the questions of the event; no header row
--                               when it is not the participant's
--   4 = update attendees (Four) @Attendees JSON [{"AttendeeId":1,"FirstName":"..","LastName":"..","Email":"..","Answers":[...]}] for every attendee of the booking;
--                               Result 1, or 0 not the participant's booking, -6 Completed, -20 the attendees are not exactly those of the booking, -18, -19
--   5 = orders (Five)           staff @ParishId: three result sets: the event header (EventName, IsCompleted; no row when the event is not of the parish), one page
--                               (sort createdAt (default newest first), buyer, amount; prefix search on the booking code or the buyer's e-mail), the total count
-- Indexes: UX_Booking_BookingCode, IX_Booking_EventId_Id (EventId, Id DESC) INCLUDE (Status, TotalAmount): the orders of an event; IX_Booking_ParticipantId_Id
-- (ParticipantId, Id DESC): my bookings; IX_BookingItem_BookingId; IX_BookingDiscount_DiscountId (DiscountId) INCLUDE (TicketCount): the usage of a discount;
-- UX_Attendee_TicketId_TicketNumber (one holder per number; also the highest number and the sold count of a ticket); IX_Attendee_EventId (EventId) INCLUDE
-- (BookingId): the participants of an event; IX_Attendee_BookingId; UX_Attendee_AttendeeCode; PK_AttendeeAnswer (AttendeeId, QuestionId).
-- Writes: SET XACT_ABORT ON, one transaction; the event row is locked (UPDLOCK, HOLDLOCK) before the capacity checks so two bookings cannot sell the same seat;
-- a refusal ends the transaction with COMMIT (nothing is written before the last check), so the procedure also works inside INSERT ... EXEC.
-- Depends on: 082, 083, 088, 089, 090 and 092. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database CcEventScratch, 99,990 participants with one booking, one item and one attendee each on one event and 100,000
-- notifications of one participant, inserted inside a transaction that was rolled back; SET STATISTICS IO ON):
--   ActionId 5, page 1 (newest first):   Booking 32 reads (IX_Booking_EventId_Id ORDERED), the 10 rows' columns ~360 reads, count 300 reads.
--   ActionId 5, search by e-mail prefix: ~1,700 reads in all. First run: an OR of the booking code and the buyer's e-mail over the join computed the ticket names
--                                         of every booking before paging (BookingItem 123,606, Participant 75,579, SupportData 74,028 reads); fixed by collecting the
--                                         matching ids with two seeks (UX_Booking_BookingCode, UX_Participant_Email) and paging the ids before the display columns.
--   ActionId 5, sort by amount:           Booking 330 reads (sort of the event's bookings), count 300.
--   ActionId 2 (my bookings):             Booking 7 reads, BookingItem 5.
--   ActionId 1 over 99,990 sold:          Attendee 225 reads (IX_Attendee_EventId), Booking 300 (the status of the sold seats), the other reads 2 to 4 each.

IF OBJECT_ID(N'Event.Booking', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Booking
    (
        Id             int            IDENTITY (1, 1) NOT NULL,
        EventId        int            NOT NULL,
        ParticipantId  int            NOT NULL,
        BookingCode    varchar(12)    NOT NULL,
        Status         tinyint        NOT NULL,
        TicketAmount   decimal(18, 2) NOT NULL,
        DiscountAmount decimal(18, 2) NOT NULL,
        TotalAmount    decimal(18, 2) NOT NULL,
        CreatedAt      datetime2(3)   NOT NULL CONSTRAINT DF_Booking_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      datetime2(3)   NULL,
        CONSTRAINT PK_Booking PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Booking_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_Booking_Participant FOREIGN KEY (ParticipantId) REFERENCES Event.Participant (Id),
        CONSTRAINT CK_Booking_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_Booking_Amounts CHECK (TicketAmount >= 0 AND DiscountAmount >= 0 AND TotalAmount = TicketAmount - DiscountAmount AND TotalAmount >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Booking') AND name = N'UX_Booking_BookingCode')
    CREATE UNIQUE INDEX UX_Booking_BookingCode ON Event.Booking (BookingCode);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Booking') AND name = N'IX_Booking_EventId_Id')
    CREATE INDEX IX_Booking_EventId_Id ON Event.Booking (EventId, Id DESC) INCLUDE (Status, TotalAmount);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Booking') AND name = N'IX_Booking_ParticipantId_Id')
    CREATE INDEX IX_Booking_ParticipantId_Id ON Event.Booking (ParticipantId, Id DESC);
GO

IF OBJECT_ID(N'Event.BookingItem', N'U') IS NULL
BEGIN
    CREATE TABLE Event.BookingItem
    (
        Id             int            IDENTITY (1, 1) NOT NULL,
        BookingId      int            NOT NULL,
        TicketId       int            NOT NULL,
        Quantity       smallint       NOT NULL,
        UnitPrice      decimal(18, 2) NOT NULL,
        TicketAmount   decimal(18, 2) NOT NULL,
        DiscountAmount decimal(18, 2) NOT NULL,
        TotalAmount    decimal(18, 2) NOT NULL,
        CONSTRAINT PK_BookingItem PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_BookingItem_Booking FOREIGN KEY (BookingId) REFERENCES Event.Booking (Id),
        CONSTRAINT FK_BookingItem_Ticket FOREIGN KEY (TicketId) REFERENCES Event.Ticket (Id),
        CONSTRAINT CK_BookingItem_Quantity CHECK (Quantity BETWEEN 1 AND 100)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.BookingItem') AND name = N'IX_BookingItem_BookingId')
    CREATE INDEX IX_BookingItem_BookingId ON Event.BookingItem (BookingId);
GO

IF OBJECT_ID(N'Event.BookingDiscount', N'U') IS NULL
BEGIN
    CREATE TABLE Event.BookingDiscount
    (
        BookingItemId int            NOT NULL,
        DiscountId    int            NOT NULL,
        TicketCount   int            NOT NULL,
        Amount        decimal(18, 2) NOT NULL,
        CONSTRAINT PK_BookingDiscount PRIMARY KEY CLUSTERED (BookingItemId, DiscountId),
        CONSTRAINT FK_BookingDiscount_BookingItem FOREIGN KEY (BookingItemId) REFERENCES Event.BookingItem (Id),
        CONSTRAINT FK_BookingDiscount_Discount FOREIGN KEY (DiscountId) REFERENCES Event.Discount (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.BookingDiscount') AND name = N'IX_BookingDiscount_DiscountId')
    CREATE INDEX IX_BookingDiscount_DiscountId ON Event.BookingDiscount (DiscountId) INCLUDE (TicketCount);
GO

IF OBJECT_ID(N'Event.Attendee', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Attendee
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        BookingId     int           NOT NULL,
        BookingItemId int           NOT NULL,
        EventId       int           NOT NULL,
        TicketId      int           NOT NULL,
        TicketNumber  int           NOT NULL,
        AttendeeCode  varchar(12)   NOT NULL,
        FirstName     nvarchar(50)  NOT NULL,
        LastName      nvarchar(50)  NOT NULL,
        Email         nvarchar(255) NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_Attendee_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_Attendee PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Attendee_Booking FOREIGN KEY (BookingId) REFERENCES Event.Booking (Id),
        CONSTRAINT FK_Attendee_BookingItem FOREIGN KEY (BookingItemId) REFERENCES Event.BookingItem (Id),
        CONSTRAINT FK_Attendee_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_Attendee_Ticket FOREIGN KEY (TicketId) REFERENCES Event.Ticket (Id),
        CONSTRAINT CK_Attendee_TicketNumber CHECK (TicketNumber >= 1)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'UX_Attendee_TicketId_TicketNumber')
    CREATE UNIQUE INDEX UX_Attendee_TicketId_TicketNumber ON Event.Attendee (TicketId, TicketNumber) INCLUDE (BookingId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'UX_Attendee_AttendeeCode')
    CREATE UNIQUE INDEX UX_Attendee_AttendeeCode ON Event.Attendee (AttendeeCode);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'IX_Attendee_EventId')
    CREATE INDEX IX_Attendee_EventId ON Event.Attendee (EventId) INCLUDE (BookingId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'IX_Attendee_BookingId')
    CREATE INDEX IX_Attendee_BookingId ON Event.Attendee (BookingId);
GO

IF OBJECT_ID(N'Event.AttendeeAnswer', N'U') IS NULL
BEGIN
    CREATE TABLE Event.AttendeeAnswer
    (
        AttendeeId int            NOT NULL,
        QuestionId int            NOT NULL,
        Answer     nvarchar(1000) NOT NULL,
        CONSTRAINT PK_AttendeeAnswer PRIMARY KEY CLUSTERED (AttendeeId, QuestionId),
        CONSTRAINT FK_AttendeeAnswer_Attendee FOREIGN KEY (AttendeeId) REFERENCES Event.Attendee (Id),
        CONSTRAINT FK_AttendeeAnswer_Question FOREIGN KEY (QuestionId) REFERENCES Event.RegistrationQuestion (Id)
    );
END
GO

-- The discounts that apply to one order of a ticket (see the header). Inline, so the callers' plans see through it.
CREATE OR ALTER FUNCTION Event.fn_TicketOrderDiscount
(
    @TicketId    int,
    @Price       decimal(18, 2),
    @FirstNumber int,
    @Quantity    int,
    @Today       date,
    @DiscountsOn bit
)
RETURNS TABLE
AS
RETURN
    WITH Numbers AS
    (
        -- the ticket numbers of the order (at most 100, the largest tickets per order): constant rows, no table read
        SELECT TOP (@Quantity) @FirstNumber - 1 + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS int) AS Number
        FROM (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS a (Digit) CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS b (Digit)
    ),
    Live AS
    (
        SELECT d.Id, d.Code, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value,
               CASE WHEN d.UsageLimit IS NULL THEN NULL
                    ELSE d.UsageLimit - ISNULL((SELECT SUM(bd.TicketCount)
                                                FROM Event.BookingDiscount AS bd
                                                INNER JOIN Event.BookingItem AS bi ON bi.Id = bd.BookingItemId
                                                INNER JOIN Event.Booking AS b ON b.Id = bi.BookingId
                                                WHERE bd.DiscountId = d.Id AND b.Status <> 3), 0) END AS Remaining
        FROM Event.Discount AS d
        WHERE d.TicketId = @TicketId AND d.IsDeleted = 0 AND @DiscountsOn = 1 AND @Price > 0
          AND (d.ValidFrom IS NULL OR d.ValidFrom <= @Today) AND (d.ValidTo IS NULL OR d.ValidTo >= @Today)
    ),
    PerTicket AS    -- offers 2 and 3: the discount of each ticket number of the order, numbered per discount for the usage limit
    (
        SELECT l.Id, l.Code, l.Remaining,
               CASE WHEN l.OfferType = 2 THEN CASE WHEN l.Value < @Price THEN l.Value ELSE @Price END ELSE ROUND(@Price * l.Value / 100, 2) END AS Amount,
               ROW_NUMBER() OVER (PARTITION BY l.Id ORDER BY n.Number) AS Used
        FROM Numbers AS n
        INNER JOIN Event.DiscountRange AS r ON n.Number BETWEEN r.FromNumber AND r.ToNumber
        INNER JOIN Live AS l ON l.Id = r.DiscountId
        WHERE l.OfferType IN (2, 3)
    ),
    Applied AS
    (
        SELECT p.Id AS DiscountId, p.Code, COUNT_BIG(*) AS TicketCount, SUM(p.Amount) AS Amount
        FROM PerTicket AS p
        WHERE p.Remaining IS NULL OR p.Used <= p.Remaining
        GROUP BY p.Id, p.Code
        UNION ALL
        -- offer 1: of every BuyQuantity + GetQuantity tickets of the order, GetQuantity are free (at most the remaining usage)
        SELECT f.Id, f.Code, f.Free, @Price * f.Free
        FROM Live AS l
        CROSS APPLY (SELECT l.Id, l.Code,
                            CAST(CASE WHEN l.Remaining IS NOT NULL AND l.Remaining < (@Quantity / (l.BuyQuantity + l.GetQuantity)) * l.GetQuantity
                                      THEN CASE WHEN l.Remaining > 0 THEN l.Remaining ELSE 0 END
                                      ELSE (@Quantity / (l.BuyQuantity + l.GetQuantity)) * l.GetQuantity END AS bigint) AS Free) AS f
        WHERE l.OfferType = 1
    )
    SELECT a.DiscountId, a.Code, CAST(a.TicketCount AS int) AS TicketCount, CAST(a.Amount AS decimal(18, 2)) AS Amount
    FROM Applied AS a
    WHERE a.TicketCount > 0 AND a.Amount > 0;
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
    SET XACT_ABORT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(), @TimeZoneId nvarchar(50), @Today date,
            @Participants int, @MaxRegistrations int, @RegistrationOn bit, @RegistrationStart date, @RegistrationEnd date, @DiscountsOn bit, @Sold int,
            @Ordered int, @NewId int, @Code varchar(12), @Random varbinary(10) = CRYPT_GEN_RANDOM(10), @Total decimal(18, 2), @EventName nvarchar(50);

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

        SELECT @TimeZoneId = e.TimeZoneId, @Participants = d.NumberOfParticipants, @EventName = e.Name, @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit),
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

        IF Event.fn_EventIsCompleted(@EventId) = 1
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
        SELECT @Allowed = 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        SELECT e.Name AS EventName, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        WHERE e.Id = @EventId AND @Allowed = 1;

        -- the bookings that match the search: two seeks (the booking code, the buyer's e-mail), never an OR over the join
        DECLARE @Hits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @Search IS NOT NULL AND @Allowed = 1
            INSERT INTO @Hits (Id)
            SELECT b.Id FROM Event.Booking AS b WHERE b.BookingCode LIKE @Search + '%' AND b.EventId = @EventId
            UNION
            SELECT b.Id FROM Event.Participant AS p INNER JOIN Event.Booking AS b ON b.ParticipantId = p.Id WHERE p.Email LIKE @Search + N'%' AND b.EventId = @EventId;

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
            WHERE b.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR b.Id IN (SELECT h.Id FROM @Hits AS h))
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
        WHERE b.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR b.Id IN (SELECT h.Id FROM @Hits AS h))
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
