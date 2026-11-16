-- Event phase 5 (Participant Portal and Orders), part 3: Event.usp_Discount_Manage re-created so that its price preview (ActionId 7) uses the shared pricing of
-- Event.fn_TicketOrderDiscount (script 093), the same function the booking (Event.usp_Booking_Manage ActionId 1) and the public preview
-- (Event.usp_PublicEvent_Manage ActionId 4) use. The preview now numbers the tickets of the order after the highest number the ticket has given out (phase 4 used
-- 1 to @Quantity until tickets were sold, P4-12) and a discount's usage limit counts the tickets it was already used for (P5-9). ActionIds 1 to 6 and every result
-- code are unchanged from 089_Event_Discount.sql (whose header documents them); script 089 is not edited (an applied script is never changed).
-- ActionId 7 = price preview (Seven): one row: Result (1, 0 ticket or event not found, -14 quantity outside the tickets per order), TicketName, UnitPrice, Quantity,
-- TicketAmount, DiscountAmount, TotalAmount, DiscountCodes.
-- Depends on: 089_Event_Discount.sql, 093_Event_Booking.sql. Safe to run more than once. Run with sqlcmd -I.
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
        DECLARE @FirstNumber int = ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = @TicketId), 0) + 1;

        SELECT 1 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity, @TicketPrice * @Quantity AS TicketAmount,
               CAST(ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS DiscountAmount, CAST(@TicketPrice * @Quantity - ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS TotalAmount,
               STRING_AGG(f.Code, N', ') WITHIN GROUP (ORDER BY f.Code) AS DiscountCodes
        FROM Event.fn_TicketOrderDiscount(@TicketId, @TicketPrice, @FirstNumber, @Quantity, @Today, @DiscountsOn) AS f;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
