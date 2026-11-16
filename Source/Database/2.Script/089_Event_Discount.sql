-- Event phase 4 (Ticketing and Registration Setup), part 2: the discounts of the tickets of an event and the price preview. Tables Event.Discount and
-- Event.DiscountRange, procedure Event.usp_Discount_Manage. Replaces the legacy procedures [EMS].[DiscountCodeDetails] (ActionIds 1 list, 2 save, 3 delete, 5 get by
-- id) and [EMS].[ApplyTicketDiscountDetails] (the price preview), whose bodies are not available: the rules are re-specified from the callers
-- (EMS_DiscountsController, EMS_RegistrationController.ApplyDiscountDetail, discount-codes.js, ViewDiscounts.cshtml, participantregistration.js) and recorded as
-- decisions of .claude/phases/Event/phase-4-ticketing-and-registration-setup/PHASE.md (P4-7 to P4-12).
-- A discount belongs to one live ticket of an event of the parish and has a code (unique among the live discounts of the event, any letter case), an offer type
-- (1 Buy X Get Y Free: BuyQuantity and GetQuantity; 2 Reduction: a fixed amount per ticket below the ticket price; 3 Percentage: above 0 and at most 100), for offers
-- 2 and 3 the tickets it applies to (1 all, 2 specific ticket numbers "1,2,5", 3 a range "1-10"; the number of a ticket is its place in the sale of its ticket type,
-- 1 for the first ticket sold), an optional validity (ValidFrom / ValidTo, dates of the event's time zone, inclusive) and an optional usage limit (the most tickets
-- the discount applies to). An offer 1 discount applies to all the tickets of an order. The fields of the other offer types are stored NULL.
-- Event.DiscountRange holds the ticket numbers of each discount as ranges (all = 1 to 2147483647, a list = one row per number, a range = one row) so the rule of the
-- legacy (a ticket number has at most one discount, legacy -9999) is one set-based overlap test.
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (one result set, one row: Result): > 0 the new id, 1 done, 0 the event or the discount is not found in the parish, -1 the code exists among the live
-- discounts of the event, -2 the ticket is not a live ticket of the event, -6 the event is Completed, -9 the Discounts module of the event is switched off
-- (Event.EventSetting.DiscountsEnabled = 0), -11 a ticket number already has another live discount of the ticket, -12 the ticket is free or the reduction is not below
-- its price (legacy "<n>@Price"), -13 a ticket number is above the ticket quantity (legacy "<n>@Count"; a ticket of unlimited quantity has no bound), -14 (preview) the
-- quantity is outside the tickets per order of the ticket.
-- Every write (ActionIds 1, 2, 3) first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9).
-- Event.usp_Discount_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)          Result = the new id, or 0 / -1 / -2 / -6 / -9 / -11 / -12 / -13
--   2 = update (Two)                        Result 1, or 0 / -1 / -2 / -6 / -9 / -11 / -12 / -13 (0 also for a discount that is not of the event or is deleted)
--   3 = delete (Three)                      soft delete; Result 1, or 0 / -6 / -9
--   4 = get by id (Four)                    one discount row; no row when it is not of the event, the event is not of the parish, or it is deleted
--   5 = list (Five)                         three result sets: the event header (EventName, IsCompleted, IsModuleEnabled; no row when the event is not of the parish), one
--                                           page (prefix search on the code; sort code ascending or descending), the total count
--   6 = ticket options (Six)                the live tickets of the event for the discount form (Id, Name, IsPaid, Price, Quantity; at most 50, by name)
--   7 = price preview (Seven)               one row: Result (1, 0 ticket or event not found, -14 quantity outside the tickets per order), TicketName, UnitPrice, Quantity,
--                                           TicketAmount, DiscountAmount, TotalAmount, DiscountCodes. The discounts that apply: live, of the ticket, valid today in the
--                                           event's time zone, the Discounts module on, the ticket paid; the ticket numbers of the order are 1 to @Quantity (no ticket
--                                           is sold before phase 5, which passes the numbers after the tickets already sold); a reduction is at most the price.
-- Indexes: UX_Discount_EventId_Code (EventId, Code) WHERE IsDeleted = 0, narrow on purpose (the default sort, the prefix search, the duplicate rule and the
-- narrowest index for the count; the page rows are fetched by 10 key lookups);
-- IX_Discount_TicketId (TicketId, IsDeleted), the foreign key and the discounts of a ticket (overlap test and preview); PK_DiscountRange (DiscountId, FromNumber).
-- Writes: SET XACT_ABORT ON, one transaction, UPDLOCK + HOLDLOCK on the duplicate check, the unique-index errors 2601 / 2627 of the code answered -1.
-- Depends on: 082_dbo_Event.sql, 083_Event_Event.sql, 088_Event_Ticket.sql. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-13, scratch database CcEventScratch, 100,000 discounts of one event plus 3 of another, inserted inside a transaction that was rolled back;
-- SET STATISTICS IO ON, actual plans):
--   ActionId 5, default sort (code ascending), page 1:   Discount 38 reads (Index Seek UX_Discount_EventId_Code ORDERED, 10 key lookups), Ticket 30 and
--                                                         SupportData 30 (10 primary-key seeks each), no Sort; total count 401 reads (seek of the narrow unique index).
--                                                         First run: the count scanned PK_Discount (1,225 reads) because the unique index carried every list
--                                                         column; fixed by narrowing it to (EventId, Code).
--   code descending, page 1:                              38 reads, the same index ORDERED BACKWARD, no Sort; count 401.
--   search "D0001" (10 matches):                          page 38 reads, count 3 reads (range seek).
--   last page (10,000):                                   1,225 reads (the index read to the offset), count 401.
--   another event (no discount):                          page 3, count 4 reads.
--   ActionId 6 (ticket options, 50 tickets):              Ticket 3 reads, SupportData 150 (50 primary-key seeks).
--   ActionId 7 (preview, 100 tickets, 2,000 discounts on the ticket): Discount 36 reads (Index Seek IX_Discount_TicketId), DiscountRange 4,010 reads (2,000 seeks
--                                                         of PK_DiscountRange), Worktable 4,199 (the sort of the 100 numbers per discount). First run: the
--                                                         numbers came from sys.all_objects (8,000 reads); now from constant rows. Bounded by the discounts of one
--                                                         ticket (a known limit: a ticket has a handful of discounts in practice).

IF OBJECT_ID(N'Event.Discount', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Discount
    (
        Id            int            IDENTITY (1, 1) NOT NULL,
        EventId       int            NOT NULL,
        TicketId      int            NOT NULL,
        Code          nvarchar(30)   NOT NULL,
        OfferType     tinyint        NOT NULL,
        BuyQuantity   smallint       NULL,
        GetQuantity   smallint       NULL,
        Value         decimal(18, 2) NULL,
        AppliesTo     tinyint        NULL,
        TicketNumbers nvarchar(30)   NULL,
        ValidFrom     date           NULL,
        ValidTo       date           NULL,
        UsageLimit    int            NULL,
        IsDeleted     bit            NOT NULL CONSTRAINT DF_Discount_IsDeleted DEFAULT (0),
        CreatedBy     int            NULL,
        CreatedAt     datetime2(3)   NOT NULL CONSTRAINT DF_Discount_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int            NULL,
        UpdatedAt     datetime2(3)   NULL,
        CONSTRAINT PK_Discount PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Discount_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_Discount_Ticket FOREIGN KEY (TicketId) REFERENCES Event.Ticket (Id),
        CONSTRAINT CK_Discount_Offer CHECK ((OfferType = 1 AND BuyQuantity BETWEEN 1 AND 99 AND GetQuantity BETWEEN 1 AND 99 AND Value IS NULL AND AppliesTo IS NULL AND TicketNumbers IS NULL)
                                            OR (OfferType IN (2, 3) AND Value > 0 AND BuyQuantity IS NULL AND GetQuantity IS NULL
                                                AND ((AppliesTo = 1 AND TicketNumbers IS NULL) OR (AppliesTo IN (2, 3) AND TicketNumbers IS NOT NULL)))),
        CONSTRAINT CK_Discount_Percentage CHECK (OfferType <> 3 OR Value <= 100),
        CONSTRAINT CK_Discount_Validity CHECK (ValidFrom IS NULL OR ValidTo IS NULL OR ValidTo >= ValidFrom),
        CONSTRAINT CK_Discount_UsageLimit CHECK (UsageLimit IS NULL OR UsageLimit BETWEEN 1 AND 99999)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Discount') AND name = N'UX_Discount_EventId_Code')
    CREATE UNIQUE INDEX UX_Discount_EventId_Code ON Event.Discount (EventId, Code) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Discount') AND name = N'IX_Discount_TicketId')
    CREATE INDEX IX_Discount_TicketId ON Event.Discount (TicketId, IsDeleted) INCLUDE (Code, OfferType, BuyQuantity, GetQuantity, Value, ValidFrom, ValidTo, UsageLimit);
GO

IF OBJECT_ID(N'Event.DiscountRange', N'U') IS NULL
BEGIN
    CREATE TABLE Event.DiscountRange
    (
        DiscountId int NOT NULL,
        FromNumber int NOT NULL,
        ToNumber   int NOT NULL,
        CONSTRAINT PK_DiscountRange PRIMARY KEY CLUSTERED (DiscountId, FromNumber),
        CONSTRAINT FK_DiscountRange_Discount FOREIGN KEY (DiscountId) REFERENCES Event.Discount (Id),
        CONSTRAINT CK_DiscountRange_Numbers CHECK (FromNumber >= 1 AND ToNumber >= FromNumber)
    );
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Discount_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @TicketId       int            = NULL,
    @Code           nvarchar(30)   = NULL,
    @OfferType      tinyint        = NULL,
    @BuyQuantity    smallint       = NULL,
    @GetQuantity    smallint       = NULL,
    @Value          decimal(18, 2) = NULL,
    @AppliesTo      tinyint        = NULL,
    @TicketNumbers  nvarchar(30)   = NULL,
    @ValidFrom      date           = NULL,
    @ValidTo        date           = NULL,
    @UsageLimit     int            = NULL,
    @Quantity       int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize,
            @TicketPaid bit, @TicketPrice decimal(18, 2), @TicketQuantity int, @TicketName nvarchar(50), @MinPerOrder smallint, @MaxPerOrder smallint,
            @TimeZoneId nvarchar(50), @DiscountsOn bit, @Today date;
    DECLARE @Ranges TABLE (FromNumber int NOT NULL PRIMARY KEY, ToNumber int NOT NULL);

    SET @Code = LTRIM(RTRIM(@Code));
    -- Only the fields of the chosen offer type are kept (the check constraint CK_Discount_Offer holds the same rule).
    SET @BuyQuantity = CASE WHEN @OfferType = 1 THEN @BuyQuantity END;
    SET @GetQuantity = CASE WHEN @OfferType = 1 THEN @GetQuantity END;
    SET @Value = CASE WHEN @OfferType IN (2, 3) THEN @Value END;
    SET @AppliesTo = CASE WHEN @OfferType IN (2, 3) THEN @AppliesTo END;
    SET @TicketNumbers = CASE WHEN @AppliesTo IN (2, 3) THEN REPLACE(@TicketNumbers, N' ', N'') END;

    -- The write guard of ActionIds 1, 2 and 3: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0;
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

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND DiscountsEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId IN (1, 2)  -- insert or update: the same rules, then the row and its ranges
    BEGIN
        BEGIN TRY
            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Event.Discount WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            SELECT @TicketPaid = t.IsPaid, @TicketPrice = t.Price, @TicketQuantity = t.Quantity
            FROM Event.Ticket AS t WITH (UPDLOCK)
            WHERE t.Id = @TicketId AND t.EventId = @EventId AND t.IsDeleted = 0;
            IF @TicketPaid IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Discount WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Code = @Code AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @TicketPaid = 0 OR (@OfferType = 2 AND @Value >= @TicketPrice)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -12 AS Result;
                RETURN;
            END

            -- The ticket numbers as ranges: all (offer 1, or applies to all), a list (one row per distinct number) or one range "a-b".
            IF @OfferType = 1 OR @AppliesTo = 1
                INSERT INTO @Ranges (FromNumber, ToNumber) VALUES (1, 2147483647);
            ELSE IF @AppliesTo = 2
                INSERT INTO @Ranges (FromNumber, ToNumber)
                SELECT DISTINCT TRY_CAST(s.value AS int), TRY_CAST(s.value AS int) FROM STRING_SPLIT(@TicketNumbers, N',') AS s WHERE TRY_CAST(s.value AS int) >= 1;
            ELSE IF @AppliesTo = 3
                INSERT INTO @Ranges (FromNumber, ToNumber)
                SELECT TRY_CAST(LEFT(@TicketNumbers, CHARINDEX(N'-', @TicketNumbers) - 1) AS int), TRY_CAST(SUBSTRING(@TicketNumbers, CHARINDEX(N'-', @TicketNumbers) + 1, 10) AS int)
                WHERE CHARINDEX(N'-', @TicketNumbers) > 1;

            IF @AppliesTo IN (2, 3) AND @TicketQuantity > 0 AND EXISTS (SELECT 1 FROM @Ranges WHERE ToNumber > @TicketQuantity)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            -- A ticket number has at most one live discount of its ticket (whatever the validity): the ranges of the other live discounts must not meet these.
            IF EXISTS (SELECT 1
                       FROM Event.Discount AS d
                       INNER JOIN Event.DiscountRange AS x ON x.DiscountId = d.Id
                       INNER JOIN @Ranges AS r ON x.FromNumber <= r.ToNumber AND r.FromNumber <= x.ToNumber
                       WHERE d.TicketId = @TicketId AND d.IsDeleted = 0 AND d.Id <> ISNULL(@Id, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.Discount (EventId, TicketId, Code, OfferType, BuyQuantity, GetQuantity, Value, AppliesTo, TicketNumbers, ValidFrom, ValidTo, UsageLimit, CreatedBy)
                VALUES (@EventId, @TicketId, @Code, @OfferType, @BuyQuantity, @GetQuantity, @Value, @AppliesTo, @TicketNumbers, @ValidFrom, @ValidTo, @UsageLimit, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.Discount
                SET TicketId = @TicketId, Code = @Code, OfferType = @OfferType, BuyQuantity = @BuyQuantity, GetQuantity = @GetQuantity, Value = @Value, AppliesTo = @AppliesTo,
                    TicketNumbers = @TicketNumbers, ValidFrom = @ValidFrom, ValidTo = @ValidTo, UsageLimit = @UsageLimit, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
                DELETE FROM Event.DiscountRange WHERE DiscountId = @Id;
                SET @NewId = @Id;
            END

            INSERT INTO Event.DiscountRange (DiscountId, FromNumber, ToNumber) SELECT @NewId, r.FromNumber, r.ToNumber FROM @Ranges AS r;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @NewId ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Discount_EventId_Code%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            UPDATE Event.Discount SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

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
        SELECT d.Id, d.Code, d.TicketId, sd.Name AS TicketName, CAST(d.OfferType AS int) AS OfferType, CAST(d.BuyQuantity AS int) AS BuyQuantity,
               CAST(d.GetQuantity AS int) AS GetQuantity, d.Value, CAST(d.AppliesTo AS int) AS AppliesTo, d.TicketNumbers,
               CONVERT(char(10), d.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), d.ValidTo, 23) AS ValidTo, d.UsageLimit
        FROM Event.Discount AS d
        INNER JOIN Event.Ticket AS t ON t.Id = d.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE d.Id = @Id AND d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DiscountsEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        -- One statement per direction, so each reads UX_Discount_EventId_Code in its order (no sort operator); the code is unique among the live discounts of the
        -- event, so it is its own tie-breaker. The page rows are joined to their ticket and its type by primary key for the ticket name.
        IF @SortDescending = 1
            SELECT p.Id, p.Code, p.TicketId, sd.Name AS TicketName, CAST(p.OfferType AS int) AS OfferType, CAST(p.BuyQuantity AS int) AS BuyQuantity,
                   CAST(p.GetQuantity AS int) AS GetQuantity, p.Value, CAST(p.AppliesTo AS int) AS AppliesTo, p.TicketNumbers,
                   CONVERT(char(10), p.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), p.ValidTo, 23) AS ValidTo, p.UsageLimit
            FROM (SELECT d.Id, d.Code, d.TicketId, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidFrom, d.ValidTo, d.UsageLimit
                  FROM Event.Discount AS d
                  WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR d.Code LIKE @Search + N'%')
                  ORDER BY d.Code DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Ticket AS t ON t.Id = p.TicketId
            INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
            ORDER BY p.Code DESC
            OPTION (RECOMPILE);
        ELSE
            SELECT p.Id, p.Code, p.TicketId, sd.Name AS TicketName, CAST(p.OfferType AS int) AS OfferType, CAST(p.BuyQuantity AS int) AS BuyQuantity,
                   CAST(p.GetQuantity AS int) AS GetQuantity, p.Value, CAST(p.AppliesTo AS int) AS AppliesTo, p.TicketNumbers,
                   CONVERT(char(10), p.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), p.ValidTo, 23) AS ValidTo, p.UsageLimit
            FROM (SELECT d.Id, d.Code, d.TicketId, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidFrom, d.ValidTo, d.UsageLimit
                  FROM Event.Discount AS d
                  WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR d.Code LIKE @Search + N'%')
                  ORDER BY d.Code ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Ticket AS t ON t.Id = p.TicketId
            INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
            ORDER BY p.Code ASC
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Discount AS d
        WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR d.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- ticket options of the discount form: the live tickets of the event (at most 50)
    BEGIN
        SELECT t.Id, sd.Name, t.IsPaid, t.Price, t.Quantity
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1
        ORDER BY sd.Name, t.Id;
    END
    ELSE IF @ActionId = 7   -- price preview of one order of a ticket
    BEGIN
        SELECT @TicketName = sd.Name, @TicketPrice = t.Price, @MinPerOrder = t.MinPerOrder, @MaxPerOrder = t.MaxPerOrder, @TimeZoneId = e.TimeZoneId,
               @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit)
        FROM dbo.Event AS e
        INNER JOIN Event.Ticket AS t ON t.EventId = e.Id
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0 AND t.Id = @TicketId AND t.IsDeleted = 0;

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

        SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);

        WITH Numbers AS
        (
            -- 1 to @Quantity (at most 100, the largest tickets per order): ten by ten constant rows, no table read
            SELECT TOP (@Quantity) CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS int) AS Number
            FROM (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS a (Digit) CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS b (Digit)
        ),
        Live AS
        (
            SELECT d.Id, d.Code, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.UsageLimit
            FROM Event.Discount AS d
            WHERE d.TicketId = @TicketId AND d.IsDeleted = 0 AND @DiscountsOn = 1 AND @TicketPrice > 0
              AND (d.ValidFrom IS NULL OR d.ValidFrom <= @Today) AND (d.ValidTo IS NULL OR d.ValidTo >= @Today)
        ),
        PerTicket AS    -- offers 2 and 3: the discount of each ticket number of the order, numbered per discount for the usage limit
        (
            SELECT l.Id, l.Code, l.UsageLimit,
                   CASE WHEN l.OfferType = 2 THEN CASE WHEN l.Value < @TicketPrice THEN l.Value ELSE @TicketPrice END ELSE ROUND(@TicketPrice * l.Value / 100, 2) END AS Amount,
                   ROW_NUMBER() OVER (PARTITION BY l.Id ORDER BY n.Number) AS Used
            FROM Numbers AS n
            INNER JOIN Event.DiscountRange AS r ON n.Number BETWEEN r.FromNumber AND r.ToNumber
            INNER JOIN Live AS l ON l.Id = r.DiscountId
            WHERE l.OfferType IN (2, 3)
        ),
        Applied AS
        (
            SELECT p.Code, SUM(p.Amount) AS Amount FROM PerTicket AS p WHERE p.UsageLimit IS NULL OR p.Used <= p.UsageLimit GROUP BY p.Id, p.Code
            UNION ALL
            -- offer 1: of every BuyQuantity + GetQuantity tickets of the order, GetQuantity are free (at most UsageLimit free tickets)
            SELECT l.Code, @TicketPrice * CASE WHEN l.UsageLimit < (@Quantity / (l.BuyQuantity + l.GetQuantity)) * l.GetQuantity THEN l.UsageLimit
                                               ELSE (@Quantity / (l.BuyQuantity + l.GetQuantity)) * l.GetQuantity END
            FROM Live AS l
            WHERE l.OfferType = 1
        )
        SELECT 1 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity, @TicketPrice * @Quantity AS TicketAmount,
               CAST(ISNULL(SUM(a.Amount), 0) AS decimal(18, 2)) AS DiscountAmount, CAST(@TicketPrice * @Quantity - ISNULL(SUM(a.Amount), 0) AS decimal(18, 2)) AS TotalAmount,
               STRING_AGG(a.Code, N', ') WITHIN GROUP (ORDER BY a.Code) AS DiscountCodes
        FROM Applied AS a
        WHERE a.Amount > 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
