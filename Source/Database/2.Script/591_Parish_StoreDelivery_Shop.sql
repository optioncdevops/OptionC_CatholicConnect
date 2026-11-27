-- Virtual Store v5, phase E: delivery for the member (Doc/Backend/VirtualStorePhaseE.md). Depends on 583 to 587, 588 (the delivery tables) and 590. Safe to run more than once (CREATE OR ALTER). Run with
-- sqlcmd -I. Parish.usp_StoreShop_Manage is the one of script 587 with these changes only (every other line is copied unchanged):
--   new parameters   @FulfilmentType (1 Pickup, 2 Delivery; NULL = 1), @RecipientName, @Phone, @AddressLine1, @AddressLine2, @City, @State, @Zip, @Instructions (read by action 5 only, saved as a copy).
--   action 1         shop options: the columns DeliveryEnabled (the store is enabled AND ordering is on AND delivery is on), AllowCashOnDelivery and DeliveryNote are added at the end.
--   action 5         place the order: a Delivery order needs delivery enabled (-39), cash on delivery allowed (-45), a complete address (-11) and a zone for the ZIP (-40, the longest ZIP prefix wins);
--                    the fee is the zone fee, 0 when the item subtotal reaches FreeAbove; Total = Subtotal + Tax + DeliveryFee; the address is copied to Parish.StoreDelivery and the order starts
--                    with a StoreDeliveryHistory row. The same key with another fulfilment type is refused (-29). The result columns are unchanged.
--   actions 6 and 7  my orders: the status names 7 to 11; FulfilmentType and DeliveryFee are added at the end of the list; the header of action 7 also answers DeliveryFee and ZoneName, and a FOURTH
--                    result set answers the member's own delivery block (RecipientName, Phone, AddressLine1, AddressLine2, City, State, Zip, Instructions, Carrier, TrackingNumber, ShippedAt,
--                    DeliveredAt; no staff text; no row for a pickup order or an order of another member).
--   action 12 (new)  the fee for a ZIP: @Zip. One row: Result (1, -31, -32, -39, -45, -11 the ZIP is not valid, -40 no zone), ZoneId, ZoneName, ZoneFee, FreeAbove, DeliveryFee (what is charged), IsFree, Subtotal,
--                    TaxAmount, Total (items, tax and fee of the cart), all NULL but Result when Result is not 1.
--   action 13 (new)  the active delivery zones for the member (ZoneId, Name, ZipPrefixes, Fee, FreeAbove; at most 50; no row while delivery is not available). Action 1 answers one result set only, so the
--                    zones are a separate action.
-- New function Parish.fn_StoreDeliveryZoneForZip (the zone of a ZIP: the active, live zone with the longest matching prefix).
-- Check: Source/Tests/Database/Parish/virtual-store/db-test-588-delivery.sql, db-test-583-orders.sql and db-test-586-security.sql.

CREATE OR ALTER FUNCTION Parish.fn_StoreDeliveryZoneForZip (@ParishId int, @Zip nvarchar(10))
RETURNS TABLE
AS
RETURN
    SELECT TOP (1) z.Id AS ZoneId, z.Name, z.Fee, z.FreeAbove
    FROM Parish.StoreDeliveryZone AS z
    CROSS APPLY STRING_SPLIT(z.ZipPrefixes, N',') AS s
    WHERE z.ParishId = @ParishId AND z.IsActive = 1 AND z.IsDeleted = 0
      AND LEN(LTRIM(RTRIM(s.value))) BETWEEN 3 AND 10 AND @Zip LIKE LTRIM(RTRIM(s.value)) + N'%'
    ORDER BY LEN(LTRIM(RTRIM(s.value))) DESC, z.Id;
GO

CREATE OR ALTER PROCEDURE Parish.usp_StoreShop_Manage
    @ActionId        int,
    @ParishId        int,
    @UserId          int           = NULL,
    @ItemId          int           = NULL,
    @Quantity        int           = NULL,
    @Notes           nvarchar(500) = NULL,
    @IdempotencyKey  nvarchar(64)  = NULL,
    @OrderId         bigint        = NULL,
    @SaleId          bigint        = NULL,
    @ReceiptNumber   nvarchar(30)  = NULL,
    @Reason          nvarchar(250) = NULL,
    @OrderStatus     tinyint       = NULL,
    @PageNumber      int           = 1,
    @PageSize        int           = 10,
    @Search          nvarchar(100) = NULL,
    @SortBy          nvarchar(50)  = NULL,
    @SortDescending  bit           = 0,
    @FulfilmentType  tinyint       = NULL,
    @RecipientName   nvarchar(100) = NULL,
    @Phone           nvarchar(30)  = NULL,
    @AddressLine1    nvarchar(120) = NULL,
    @AddressLine2    nvarchar(120) = NULL,
    @City            nvarchar(80)  = NULL,
    @State           nvarchar(50)  = NULL,
    @Zip             nvarchar(10)  = NULL,
    @Instructions    nvarchar(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @SortBy = LOWER(NULLIF(LTRIM(RTRIM(@SortBy)), N''));
    SET @IdempotencyKey = NULLIF(LTRIM(RTRIM(@IdempotencyKey)), N'');

    -- the member of the signed-in user and the settings of the store, read once for every action
    DECLARE @MemberId int, @Enabled bit, @Hours int, @MaxOpen int, @MaxLines int, @Pickup nvarchar(500), @TaxRate decimal(5, 2), @Currency nvarchar(3), @StoreName nvarchar(100), @DeliveryEnabled bit, @CashOnDelivery bit, @DeliveryNote nvarchar(500);

    SELECT TOP (1) @MemberId = m.Id
    FROM Parish.Member AS m
    WHERE m.ParishId = @ParishId AND m.UserId = @UserId AND m.IsDeleted = 0
    ORDER BY m.Id;

    SELECT @Enabled = CASE WHEN ISNULL(ss.IsEnabled, 0) = 1 AND ISNULL(os.OrderingEnabled, 0) = 1 THEN 1 ELSE 0 END,
           @Hours = ISNULL(os.ReservationHours, 48), @MaxOpen = ISNULL(os.MaxOpenOrdersPerMember, 5), @MaxLines = ISNULL(os.MaxLinesPerOrder, 30), @Pickup = os.PickupInstructions,
           @TaxRate = ISNULL(sa.TaxRate, 0), @Currency = ss.Currency, @StoreName = ISNULL(ss.StoreName, N'Parish Store'),
           @DeliveryEnabled = CASE WHEN ISNULL(ss.IsEnabled, 0) = 1 AND ISNULL(os.OrderingEnabled, 0) = 1 AND ISNULL(dl.DeliveryEnabled, 0) = 1 THEN 1 ELSE 0 END,
           @CashOnDelivery = ISNULL(dl.AllowCashOnDelivery, 0), @DeliveryNote = dl.DeliveryNote
    FROM (SELECT 1 AS One) AS o
    LEFT JOIN Parish.StoreSetting AS ss ON ss.ParishId = @ParishId
    LEFT JOIN Parish.StoreOrderSetting AS os ON os.ParishId = @ParishId
    LEFT JOIN Parish.StoreSalesSetting AS sa ON sa.ParishId = @ParishId
    LEFT JOIN Parish.StoreDeliverySetting AS dl ON dl.ParishId = @ParishId;

    IF @ActionId = 1        -- shop options of the caller
    BEGIN
        SELECT @Enabled AS OrderingEnabled, CAST(CASE WHEN @MemberId IS NULL THEN 0 ELSE 1 END AS bit) AS HasMemberProfile, @Hours AS ReservationHours, @Pickup AS PickupInstructions,
               @MaxOpen AS MaxOpenOrders, @MaxLines AS MaxLinesPerOrder, @TaxRate AS TaxRate, @Currency AS Currency, @StoreName AS StoreName,
               (SELECT COUNT(1) FROM Parish.StoreCartLine AS cl WHERE cl.MemberId = @MemberId AND cl.ParishId = @ParishId) AS CartLineCount,
               (SELECT COUNT(1) FROM Parish.StoreOrder AS o WHERE o.MemberId = @MemberId AND o.ParishId = @ParishId AND o.Status IN (1, 2, 3, 4)) AS OpenOrders,
               @DeliveryEnabled AS DeliveryEnabled, @CashOnDelivery AS AllowCashOnDelivery, @DeliveryNote AS DeliveryNote;
    END
    ELSE IF @ActionId = 2   -- get the cart: the lines, then the totals of the orderable lines
    BEGIN
        SELECT cl.Id AS CartLineId, cl.ItemId, i.Name AS ItemName, i.Code AS ItemCode, c.Name AS CategoryName, u.Name AS UnitName, cl.Quantity,
               CAST(ISNULL(i.Price, 0) AS decimal(18, 2)) AS UnitPrice, i.AvailableQuantity AS Available,
               CAST(CASE WHEN i.IsDeleted = 0 AND i.PublishStatus = 2 AND i.Price IS NOT NULL AND c.IsDeleted = 0 AND c.IsInUse = 1 THEN 1 ELSE 0 END AS bit) AS IsOrderable,
               CAST(CASE WHEN NOT (i.IsDeleted = 0 AND i.PublishStatus = 2 AND i.Price IS NOT NULL AND c.IsDeleted = 0 AND c.IsInUse = 1) THEN 1
                         WHEN cl.Quantity > i.AvailableQuantity THEN 2 ELSE 0 END AS tinyint) AS Problem,
               CAST(ISNULL(i.Price, 0) * cl.Quantity AS decimal(18, 2)) AS LineSubtotal
        FROM Parish.StoreCartLine AS cl
        INNER JOIN Parish.StoreItem AS i ON i.Id = cl.ItemId
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        WHERE cl.MemberId = @MemberId AND cl.ParishId = @ParishId
        ORDER BY cl.Id;

        SELECT CAST(ISNULL(SUM(CASE WHEN t.Orderable = 1 THEN t.Sub END), 0) AS decimal(18, 2)) AS Subtotal, @TaxRate AS TaxRate,
               CAST(ISNULL(SUM(CASE WHEN t.Orderable = 1 THEN t.Tax END), 0) AS decimal(18, 2)) AS TaxAmount,
               CAST(ISNULL(SUM(CASE WHEN t.Orderable = 1 THEN t.Sub + t.Tax END), 0) AS decimal(18, 2)) AS Total, COUNT(1) AS LineCount,
               ISNULL(SUM(CASE WHEN t.Problem > 0 THEN 1 ELSE 0 END), 0) AS ProblemCount
        FROM (SELECT CAST(ISNULL(i.Price, 0) * cl.Quantity AS decimal(18, 2)) AS Sub,
                     CAST(ROUND(ISNULL(i.Price, 0) * cl.Quantity * @TaxRate / 100, 2) AS decimal(18, 2)) AS Tax,
                     CASE WHEN NOT (i.IsDeleted = 0 AND i.PublishStatus = 2 AND i.Price IS NOT NULL AND c.IsDeleted = 0 AND c.IsInUse = 1) THEN 1
                          WHEN cl.Quantity > i.AvailableQuantity THEN 2 ELSE 0 END AS Problem,
                     CASE WHEN i.IsDeleted = 0 AND i.PublishStatus = 2 AND i.Price IS NOT NULL AND c.IsDeleted = 0 AND c.IsInUse = 1 THEN 1 ELSE 0 END AS Orderable
              FROM Parish.StoreCartLine AS cl
              INNER JOIN Parish.StoreItem AS i ON i.Id = cl.ItemId
              INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
              WHERE cl.MemberId = @MemberId AND cl.ParishId = @ParishId) AS t;
    END
    ELSE IF @ActionId = 3   -- save one cart line (0 removes it)
    BEGIN
        DECLARE @SaveRes int = 0;

        IF @Enabled = 0
            SET @SaveRes = -31;
        ELSE IF @MemberId IS NULL
            SET @SaveRes = -32;
        ELSE IF @Quantity IS NULL OR @Quantity < 0 OR @Quantity > 99999
            SET @SaveRes = -11;
        ELSE IF @Quantity = 0
        BEGIN
            DELETE FROM Parish.StoreCartLine WHERE MemberId = @MemberId AND ItemId = @ItemId;
            SET @SaveRes = 1;
        END
        ELSE IF NOT EXISTS (SELECT 1
                            FROM Parish.StoreItem AS i
                            INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
                            WHERE i.Id = @ItemId AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND i.Price IS NOT NULL AND c.IsDeleted = 0 AND c.IsInUse = 1)
            SET @SaveRes = -35;
        ELSE IF EXISTS (SELECT 1 FROM Parish.StoreCartLine WHERE MemberId = @MemberId AND ItemId = @ItemId)
        BEGIN
            UPDATE Parish.StoreCartLine SET Quantity = @Quantity, UpdatedAt = @Now WHERE MemberId = @MemberId AND ItemId = @ItemId;
            SET @SaveRes = 1;
        END
        ELSE IF (SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @MemberId) >= @MaxLines
            SET @SaveRes = -33;
        ELSE
        BEGIN
            INSERT INTO Parish.StoreCartLine (ParishId, MemberId, ItemId, Quantity, CreatedAt) VALUES (@ParishId, @MemberId, @ItemId, @Quantity, @Now);
            SET @SaveRes = 1;
        END;

        SELECT @SaveRes AS Result, (SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @MemberId) AS LineCount;
    END
    ELSE IF @ActionId = 4   -- clear the cart
    BEGIN
        DECLARE @ClearRes int = 0;

        IF @Enabled = 0
            SET @ClearRes = -31;
        ELSE IF @MemberId IS NULL
            SET @ClearRes = -32;
        ELSE
        BEGIN
            DELETE FROM Parish.StoreCartLine WHERE MemberId = @MemberId AND ParishId = @ParishId;
            SET @ClearRes = 1;
        END;

        SELECT @ClearRes AS Result;
    END
    ELSE IF @ActionId = 5   -- place the order from the cart
    BEGIN
        DECLARE @Res int = 0, @NewOrderId bigint, @OrderNumber nvarchar(30), @OutTotal decimal(18, 2), @OutExpires datetime2(3), @Replay bit = 0, @FailItem int;
        DECLARE @ExistId bigint, @ExMember int, @ExNotes nvarchar(500), @ExNumber nvarchar(30), @ExTotal decimal(18, 2), @ExExpires datetime2(3), @ExFul tinyint;
        DECLARE @Fulfil tinyint = ISNULL(@FulfilmentType, 1), @DZoneId int, @DZoneFee decimal(10, 2), @DZoneFree decimal(10, 2), @DFee decimal(10, 2) = 0, @AddrOk bit = 0;

        SET @Notes = NULLIF(LTRIM(RTRIM(@Notes)), N'');

        -- the address of a delivery (a copy is saved with the order; a pickup ignores it) and the zone of the ZIP (the longest prefix wins)
        SET @RecipientName = NULLIF(LTRIM(RTRIM(@RecipientName)), N'');
        SET @Phone = NULLIF(LTRIM(RTRIM(@Phone)), N'');
        SET @AddressLine1 = NULLIF(LTRIM(RTRIM(@AddressLine1)), N'');
        SET @AddressLine2 = NULLIF(LTRIM(RTRIM(@AddressLine2)), N'');
        SET @City = NULLIF(LTRIM(RTRIM(@City)), N'');
        SET @State = NULLIF(LTRIM(RTRIM(@State)), N'');
        SET @Zip = UPPER(NULLIF(LTRIM(RTRIM(@Zip)), N''));
        SET @Instructions = NULLIF(LTRIM(RTRIM(@Instructions)), N'');

        IF @Fulfil = 2
        BEGIN
            SET @AddrOk = CASE WHEN @RecipientName IS NOT NULL AND @Phone IS NOT NULL AND LEN(@Phone) >= 5 AND @Phone NOT LIKE N'%[^0-9+()./ -]%' AND @AddressLine1 IS NOT NULL AND @City IS NOT NULL
                                    AND @State IS NOT NULL AND @Zip IS NOT NULL AND LEN(@Zip) BETWEEN 3 AND 10 AND @Zip NOT LIKE N'%[^A-Z0-9 -]%' THEN 1 ELSE 0 END;

            IF @AddrOk = 1
                SELECT @DZoneId = z.ZoneId, @DZoneFee = z.Fee, @DZoneFree = z.FreeAbove FROM Parish.fn_StoreDeliveryZoneForZip(@ParishId, @Zip) AS z;
        END;

        IF @IdempotencyKey IS NOT NULL
            SELECT @ExistId = Id, @ExMember = MemberId, @ExNotes = Notes, @ExNumber = OrderNumber, @ExTotal = Total, @ExExpires = ExpiresAt, @ExFul = FulfilmentType
            FROM Parish.StoreOrder
            WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

        IF @Enabled = 0
            SET @Res = -31;
        ELSE IF @MemberId IS NULL
            SET @Res = -32;
        ELSE IF @ExistId IS NOT NULL
        BEGIN
            -- the same key from the same member with the same note is a repeat of the first submission (the cart was emptied by it); anything else is refused
            IF @ExMember = @MemberId AND ISNULL(@ExNotes, N'') = ISNULL(@Notes, N'') AND @ExFul = @Fulfil
                SELECT @Res = 1, @Replay = 1, @NewOrderId = @ExistId, @OrderNumber = @ExNumber, @OutTotal = @ExTotal, @OutExpires = @ExExpires;
            ELSE
                SET @Res = -29;
        END
        ELSE IF @Fulfil NOT IN (1, 2)
            SET @Res = -11;
        ELSE IF @Fulfil = 2 AND @DeliveryEnabled = 0
            SET @Res = -39;
        ELSE IF @Fulfil = 2 AND @CashOnDelivery = 0
            SET @Res = -45;
        ELSE IF @Fulfil = 2 AND @AddrOk = 0
            SET @Res = -11;
        ELSE IF @Fulfil = 2 AND @DZoneId IS NULL
            SET @Res = -40;
        ELSE IF (SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @MemberId AND ParishId = @ParishId) NOT BETWEEN 1 AND @MaxLines
            SET @Res = -33;
        ELSE IF (SELECT COUNT(1) FROM Parish.StoreOrder WHERE MemberId = @MemberId AND ParishId = @ParishId AND Status IN (1, 2, 3, 4)) >= @MaxOpen
            SET @Res = -37;
        ELSE
            SET @Res = 2;   -- 2 = the checks of the request passed; the rest is decided under the item locks

        IF @Res = 2
        BEGIN
            SET @Res = 0;
            DECLARE @Own bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
            DECLARE @Subtotal decimal(18, 2), @TaxSum decimal(18, 2), @Total decimal(18, 2), @Seq int;

            BEGIN TRY
                IF @Own = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreOrderPlaceSave;

                -- the member row is locked first, so two submissions of the same member (a double click, a retry) run one after the other; what the first one did is read again here:
                -- the key (a replay, never an error), the cart and the open order limit
                SELECT @MemberId = m.Id FROM Parish.Member AS m WITH (UPDLOCK) WHERE m.Id = @MemberId;

                SET @ExistId = NULL;
                IF @IdempotencyKey IS NOT NULL
                    SELECT @ExistId = Id, @ExMember = MemberId, @ExNotes = Notes, @ExNumber = OrderNumber, @ExTotal = Total, @ExExpires = ExpiresAt, @ExFul = FulfilmentType
                    FROM Parish.StoreOrder
                    WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

                IF @ExistId IS NOT NULL
                BEGIN
                    IF @ExMember = @MemberId AND ISNULL(@ExNotes, N'') = ISNULL(@Notes, N'') AND @ExFul = @Fulfil
                        SELECT @Res = 1, @Replay = 1, @NewOrderId = @ExistId, @OrderNumber = @ExNumber, @OutTotal = @ExTotal, @OutExpires = @ExExpires;
                    ELSE
                        SET @Res = -29;
                END
                ELSE IF (SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @MemberId AND ParishId = @ParishId) NOT BETWEEN 1 AND @MaxLines
                    SET @Res = -33;
                ELSE IF (SELECT COUNT(1) FROM Parish.StoreOrder WHERE MemberId = @MemberId AND ParishId = @ParishId AND Status IN (1, 2, 3, 4)) >= @MaxOpen
                    SET @Res = -37;

                DECLARE @Calc TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ItemId int NOT NULL, ItemName nvarchar(150) NOT NULL, ItemCode nvarchar(30) NULL, Qty int NOT NULL, UnitPrice decimal(18, 2) NULL,
                                     Sub decimal(18, 2) NULL, Tax decimal(18, 2) NOT NULL DEFAULT (0), Avail int NOT NULL, Orderable bit NOT NULL);

                -- the item rows are locked in item order, so two orders for the same items can neither over-reserve the last units nor deadlock
                INSERT INTO @Calc (ItemId, ItemName, ItemCode, Qty, UnitPrice, Sub, Avail, Orderable)
                SELECT cl.ItemId, i.Name, i.Code, cl.Quantity, CAST(i.Price AS decimal(18, 2)), CAST(i.Price AS decimal(18, 2)) * cl.Quantity, i.AvailableQuantity,
                       CAST(CASE WHEN i.IsDeleted = 0 AND i.PublishStatus = 2 AND i.Price IS NOT NULL AND c.IsDeleted = 0 AND c.IsInUse = 1 THEN 1 ELSE 0 END AS bit)
                FROM Parish.StoreCartLine AS cl
                INNER JOIN Parish.StoreItem AS i WITH (UPDLOCK, HOLDLOCK) ON i.Id = cl.ItemId AND i.ParishId = @ParishId
                INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
                WHERE cl.MemberId = @MemberId AND cl.ParishId = @ParishId AND @Res = 0
                ORDER BY cl.ItemId;

                SELECT TOP (1) @FailItem = ItemId FROM @Calc WHERE Orderable = 0 ORDER BY RowNo;
                IF @FailItem IS NOT NULL
                    SET @Res = -35;

                IF @Res = 0
                BEGIN
                    SELECT TOP (1) @FailItem = ItemId FROM @Calc WHERE Qty > Avail ORDER BY RowNo;
                    IF @FailItem IS NOT NULL
                        SET @Res = -34;
                END;

                IF @Res = 0
                BEGIN
                    UPDATE @Calc SET Tax = CAST(ROUND(Sub * @TaxRate / 100, 2) AS decimal(18, 2));
                    SELECT @Subtotal = SUM(Sub), @TaxSum = SUM(Tax) FROM @Calc;
                    SET @Total = @Subtotal + @TaxSum;

                    -- the delivery fee of the zone (0 when the item subtotal reaches the free-above amount); the fee is not taxed
                    IF @Fulfil = 2
                    BEGIN
                        SET @DFee = CASE WHEN @DZoneFree IS NOT NULL AND @Subtotal >= @DZoneFree THEN 0 ELSE @DZoneFee END;
                        SET @Total = @Total + @DFee;
                    END;

                    UPDATE Parish.StoreNumberSequence WITH (UPDLOCK, HOLDLOCK) SET @Seq = LastNumber = LastNumber + 1 WHERE ParishId = @ParishId AND SequenceType = 3;
                    IF @@ROWCOUNT = 0
                    BEGIN
                        INSERT INTO Parish.StoreNumberSequence (ParishId, SequenceType, LastNumber) VALUES (@ParishId, 3, 1);
                        SET @Seq = 1;
                    END;

                    SET @OrderNumber = N'O-' + CASE WHEN @Seq > 999999 THEN CAST(@Seq AS nvarchar(10)) ELSE RIGHT(N'000000' + CAST(@Seq AS nvarchar(10)), 6) END;
                    SET @OutExpires = DATEADD(HOUR, @Hours, @Now);

                    INSERT INTO Parish.StoreOrder (ParishId, OrderNumber, MemberId, Status, FulfilmentType, Subtotal, TaxRate, TaxAmount, DeliveryFee, ZoneId, Total, Currency, Notes, ExpiresAt, IdempotencyKey, CreatedAt)
                    VALUES (@ParishId, @OrderNumber, @MemberId, 1, @Fulfil, @Subtotal, @TaxRate, @TaxSum, @DFee, CASE WHEN @Fulfil = 2 THEN @DZoneId END, @Total, @Currency, @Notes, @OutExpires, @IdempotencyKey, @Now);

                    SET @NewOrderId = SCOPE_IDENTITY();

                    INSERT INTO Parish.StoreOrderLine (OrderId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal)
                    SELECT @NewOrderId, @ParishId, c.ItemId, c.ItemName, c.ItemCode, c.Qty, c.UnitPrice, c.Sub, c.Tax, c.Sub + c.Tax
                    FROM @Calc AS c
                    ORDER BY c.RowNo;

                    INSERT INTO Parish.StoreReservation (ParishId, OrderId, OrderLineId, ItemId, Quantity, Status, ExpiresAt, CreatedAt)
                    SELECT @ParishId, @NewOrderId, ol.Id, ol.ItemId, ol.Quantity, 1, @OutExpires, @Now
                    FROM Parish.StoreOrderLine AS ol
                    WHERE ol.OrderId = @NewOrderId;

                    UPDATE i
                    SET ReservedQuantity = i.ReservedQuantity + c.Qty
                    FROM Parish.StoreItem AS i
                    INNER JOIN @Calc AS c ON c.ItemId = i.Id
                    WHERE i.ParishId = @ParishId;

                    INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                    VALUES (@NewOrderId, @ParishId, NULL, 1, N'Order Placed', @UserId, @Now);

                    IF @Fulfil = 2
                    BEGIN
                        INSERT INTO Parish.StoreDelivery (OrderId, ParishId, RecipientName, Phone, AddressLine1, AddressLine2, City, State, Zip, Instructions, CreatedAt)
                        VALUES (@NewOrderId, @ParishId, @RecipientName, @Phone, @AddressLine1, @AddressLine2, @City, @State, @Zip, @Instructions, @Now);

                        INSERT INTO Parish.StoreDeliveryHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@NewOrderId, @ParishId, NULL, 1, N'Order Placed', @UserId, @Now);
                    END;

                    DELETE FROM Parish.StoreCartLine WHERE MemberId = @MemberId AND ParishId = @ParishId;

                    SELECT @Res = 1, @OutTotal = @Total;
                END;

                -- A refusal is decided before the first write, so ending the transaction is a commit in both cases (and releases the item locks); a failure after the first write is an error:
                -- the CATCH below rolls back.
                IF @Own = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @Own = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreOrderPlaceSave;
                THROW;
            END CATCH;
        END;

        SELECT @Res AS Result, CASE WHEN @Res = 1 THEN @NewOrderId END AS OrderId, CASE WHEN @Res = 1 THEN @OrderNumber END AS OrderNumber, CASE WHEN @Res = 1 THEN @OutTotal END AS Total,
               CASE WHEN @Res = 1 THEN @OutExpires END AS ExpiresAt, @Replay AS Replayed, CASE WHEN @Res IN (-34, -35) THEN @FailItem END AS FailedItemId;
    END
    ELSE IF @ActionId = 6   -- my orders: one page, then the total count
    BEGIN
        -- the page of ids first (the covering member index), then the unit count of those rows only
        DECLARE @Page6 TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, OrderId bigint NOT NULL);

        INSERT INTO @Page6 (OrderId)
        SELECT o.Id
        FROM Parish.StoreOrder AS o
        WHERE o.MemberId = @MemberId AND o.ParishId = @ParishId
          AND (@OrderStatus IS NULL OR o.Status = @OrderStatus)
          AND (@Search IS NULL OR o.OrderNumber LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'number' AND @SortDescending = 1 THEN o.OrderNumber END DESC,
                 CASE WHEN @SortBy = N'number' AND @SortDescending = 0 THEN o.OrderNumber END ASC,
                 CASE WHEN @SortBy = N'total' AND @SortDescending = 1 THEN o.Total END DESC,
                 CASE WHEN @SortBy = N'total' AND @SortDescending = 0 THEN o.Total END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN o.Id END ASC,
                 o.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish') AS StatusName,
               o.Total, o.Currency, ISNULL(lc.UnitCount, 0) AS UnitCount, o.ExpiresAt, o.CreatedAt, o.SaleId, o.FulfilmentType, o.DeliveryFee
        FROM @Page6 AS p
        INNER JOIN Parish.StoreOrder AS o ON o.Id = p.OrderId
        OUTER APPLY (SELECT SUM(l.Quantity) AS UnitCount FROM Parish.StoreOrderLine AS l WHERE l.OrderId = o.Id) AS lc
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreOrder AS o
        WHERE o.MemberId = @MemberId AND o.ParishId = @ParishId
          AND (@OrderStatus IS NULL OR o.Status = @OrderStatus)
          AND (@Search IS NULL OR o.OrderNumber LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- my order: the header, the lines, the status history (only the caller's)
    BEGIN
        DECLARE @MyOrder bigint = (SELECT TOP (1) o.Id FROM Parish.StoreOrder AS o WHERE o.Id = @OrderId AND o.ParishId = @ParishId AND o.MemberId = @MemberId);

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish') AS StatusName, o.FulfilmentType,
               o.Subtotal, o.TaxRate, o.TaxAmount, o.Total, o.Currency, o.Notes, o.ExpiresAt, o.CancelReason, o.CancelSource, o.SaleId, sa.ReceiptNumber, o.CreatedAt, o.UpdatedAt,
               @StoreName AS StoreName, @Pickup AS PickupInstructions, CAST(CASE WHEN o.Status IN (1, 2) THEN 1 ELSE 0 END AS bit) AS CanCancel,
               o.DeliveryFee, z.Name AS ZoneName
        FROM Parish.StoreOrder AS o
        LEFT JOIN Parish.StoreSale AS sa ON sa.Id = o.SaleId
        LEFT JOIN Parish.StoreDeliveryZone AS z ON z.Id = o.ZoneId
        WHERE o.Id = @MyOrder;

        SELECT l.Id AS OrderLineId, l.ItemId, l.ItemName, l.ItemCode, l.Quantity, l.UnitPrice, l.LineSubtotal, l.TaxAmount, l.LineTotal
        FROM Parish.StoreOrderLine AS l
        WHERE l.OrderId = @MyOrder
        ORDER BY l.Id;

        SELECT h.Id AS HistoryId, h.FromStatus, h.ToStatus, CHOOSE(h.ToStatus, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish') AS ToStatusName, h.Note, h.ChangedAt
        FROM Parish.StoreOrderStatusHistory AS h
        WHERE h.OrderId = @MyOrder
        ORDER BY h.Id;

        -- the member's own delivery block (the address copy of the order, the carrier and the tracking number; no staff text: the failure reason stays with the office), none for a pickup
        SELECT d.RecipientName, d.Phone, d.AddressLine1, d.AddressLine2, d.City, d.State, d.Zip, d.Instructions, d.Carrier, d.TrackingNumber, d.ShippedAt, d.DeliveredAt
        FROM Parish.StoreDelivery AS d
        WHERE d.OrderId = @MyOrder;
    END
    ELSE IF @ActionId = 8   -- cancel my order (only New or Confirmed)
    BEGIN
        DECLARE @CancelRes int = 0, @CancelNumber nvarchar(30), @CStatus tinyint;

        SET @Reason = NULLIF(LTRIM(RTRIM(@Reason)), N'');

        IF @MemberId IS NULL
            SET @CancelRes = -32;
        ELSE
        BEGIN
            DECLARE @Own8 bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

            BEGIN TRY
                IF @Own8 = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreOrderCancelSave;

                SELECT @CStatus = Status, @CancelNumber = OrderNumber
                FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @OrderId AND ParishId = @ParishId AND MemberId = @MemberId;

                IF @CStatus IS NULL
                    SET @CancelRes = 0;
                ELSE IF @CStatus NOT IN (1, 2)
                    SET @CancelRes = -36;
                ELSE
                BEGIN
                    DECLARE @Orders8 Parish.StoreOrderIdType;
                    INSERT INTO @Orders8 (OrderId) VALUES (@OrderId);
                    EXEC Parish.usp_StoreOrder_Release @Orders = @Orders8, @Source = 1, @Reason = @Reason, @Note = N'Cancelled By The Member', @UserId = @UserId;
                    SET @CancelRes = 1;
                END;

                IF @Own8 = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @Own8 = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreOrderCancelSave;
                THROW;
            END CATCH;
        END;

        SELECT @CancelRes AS Result, CASE WHEN @CancelRes = 1 THEN @OrderId END AS OrderId, CASE WHEN @CancelRes = 1 THEN @CancelNumber END AS OrderNumber;
    END
    ELSE IF @ActionId = 9   -- my receipts: one page, then the total count
    BEGIN
        DECLARE @Page9 TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, SaleId bigint NOT NULL);

        INSERT INTO @Page9 (SaleId)
        SELECT s.Id
        FROM Parish.StoreSale AS s
        WHERE s.MemberId = @MemberId AND s.ParishId = @ParishId
          AND (@Search IS NULL OR s.ReceiptNumber LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'receipt' AND @SortDescending = 1 THEN s.ReceiptNumber END DESC,
                 CASE WHEN @SortBy = N'receipt' AND @SortDescending = 0 THEN s.ReceiptNumber END ASC,
                 CASE WHEN @SortBy = N'total' AND @SortDescending = 1 THEN s.Total END DESC,
                 CASE WHEN @SortBy = N'total' AND @SortDescending = 0 THEN s.Total END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN s.Id END ASC,
                 s.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT s.Id AS SaleId, s.ReceiptNumber, s.SaleDate, s.Total, s.Currency, s.Status, s.OrderId, o.OrderNumber, ISNULL(lc.ItemCount, 0) AS ItemCount, s.CreatedAt
        FROM @Page9 AS p
        INNER JOIN Parish.StoreSale AS s ON s.Id = p.SaleId
        LEFT JOIN Parish.StoreOrder AS o ON o.Id = s.OrderId
        OUTER APPLY (SELECT SUM(l.Quantity) AS ItemCount FROM Parish.StoreSaleLine AS l WHERE l.SaleId = s.Id) AS lc
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreSale AS s
        WHERE s.MemberId = @MemberId AND s.ParishId = @ParishId
          AND (@Search IS NULL OR s.ReceiptNumber LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 10  -- my receipt: the four result sets of the sale detail, only for a sale of the caller (a sale id of 0 answers four empty sets)
    BEGIN
        SET @ReceiptNumber = NULLIF(LTRIM(RTRIM(@ReceiptNumber)), N'');

        DECLARE @MySale bigint = ISNULL((SELECT TOP (1) s.Id FROM Parish.StoreSale AS s
                                         WHERE s.ParishId = @ParishId AND s.MemberId = @MemberId AND ((@SaleId IS NOT NULL AND s.Id = @SaleId) OR (@SaleId IS NULL AND s.ReceiptNumber = @ReceiptNumber))), 0);

        -- the member's own projection of the sale detail: the same four result sets and columns as usp_StoreSale_Manage action 2, but the office's note, the cashier and the payment
        -- references are never answered (NULL), so a member cannot read what the office typed
        DECLARE @MyPeriod int = (SELECT CASE WHEN s.ParishId IS NULL THEN 30 ELSE s.ReturnPeriodDays END FROM (SELECT 1 AS One) AS o LEFT JOIN Parish.StoreSalesSetting AS s ON s.ParishId = @ParishId);

        SELECT sa.Id AS SaleId, sa.ReceiptNumber, sa.SaleDate, sa.MemberId, CASE WHEN m.Id IS NULL THEN NULL ELSE LEFT(m.FirstName + N' ' + m.LastName, 150) END AS MemberName, sa.CustomerName,
               sa.Subtotal, sa.DiscountType, sa.DiscountValue, sa.DiscountAmount, sa.TaxRate, sa.TaxAmount, sa.Total, sa.AmountPaid, sa.ChangeDue, sa.Currency, sa.Status, CAST(NULL AS nvarchar(500)) AS Notes,
               sa.CreatedAt, CAST(NULL AS int) AS CreatedBy, CAST(NULL AS nvarchar(150)) AS CreatedByName,
               ss.StoreName, ss.Location, ss.ContactPhone, sset.ReceiptFooter,
               ISNULL((SELECT SUM(r.RefundAmount) FROM Parish.StoreReturn AS r WHERE r.SaleId = sa.Id), 0) AS RefundedTotal,
               @MyPeriod AS ReturnPeriodDays,
               CAST(CASE WHEN @MyPeriod IS NULL THEN NULL ELSE DATEADD(DAY, @MyPeriod, sa.SaleDate) END AS date) AS ReturnAllowedUntil,
               CAST(0 AS bit) AS CanReturn
        FROM Parish.StoreSale AS sa
        LEFT JOIN Parish.Member AS m ON m.Id = sa.MemberId
        LEFT JOIN Parish.StoreSetting AS ss ON ss.ParishId = sa.ParishId
        LEFT JOIN Parish.StoreSalesSetting AS sset ON sset.ParishId = sa.ParishId
        WHERE sa.Id = @MySale AND sa.ParishId = @ParishId;

        SELECT l.Id AS LineId, l.ItemId, l.ItemName, l.ItemCode, l.Quantity, l.UnitPrice, l.LineSubtotal, l.DiscountAmount, l.TaxAmount, l.LineTotal, l.ReturnedQuantity,
               l.Quantity - l.ReturnedQuantity AS ReturnableQuantity, l.RefundedAmount
        FROM Parish.StoreSaleLine AS l
        WHERE l.SaleId = @MySale AND l.ParishId = @ParishId
        ORDER BY l.Id;

        SELECT p.Id AS PaymentId, p.Method, CHOOSE(p.Method, N'Cash', N'Card', N'Check', N'Other') AS MethodName, p.Amount, CAST(NULL AS nvarchar(100)) AS Reference
        FROM Parish.StoreSalePayment AS p
        WHERE p.SaleId = @MySale AND p.ParishId = @ParishId
        ORDER BY p.Id;

        SELECT r.Id AS ReturnId, r.ReturnNumber, r.ReturnDate, r.RefundAmount, r.RefundMethod
        FROM Parish.StoreReturn AS r
        WHERE r.SaleId = @MySale AND r.ParishId = @ParishId
        ORDER BY r.Id;
    END
    ELSE IF @ActionId = 11  -- my returns: one page, then the total count
    BEGIN
        DECLARE @Page11 TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ReturnId bigint NOT NULL);

        INSERT INTO @Page11 (ReturnId)
        SELECT r.Id
        FROM Parish.StoreReturn AS r
        INNER JOIN Parish.StoreSale AS s ON s.Id = r.SaleId
        WHERE s.MemberId = @MemberId AND s.ParishId = @ParishId AND r.ParishId = @ParishId
        ORDER BY CASE WHEN @SortBy = N'number' AND @SortDescending = 1 THEN r.ReturnNumber END DESC,
                 CASE WHEN @SortBy = N'number' AND @SortDescending = 0 THEN r.ReturnNumber END ASC,
                 CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN r.RefundAmount END DESC,
                 CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN r.RefundAmount END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN r.Id END ASC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id AS ReturnId, r.ReturnNumber, r.ReturnDate, r.SaleId, s.ReceiptNumber, r.RefundMethod, CHOOSE(r.RefundMethod, N'Cash', N'Card', N'Check', N'Other') AS RefundMethodName,
               r.RefundAmount, r.Reason
        FROM @Page11 AS p
        INNER JOIN Parish.StoreReturn AS r ON r.Id = p.ReturnId
        INNER JOIN Parish.StoreSale AS s ON s.Id = r.SaleId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreReturn AS r
        INNER JOIN Parish.StoreSale AS s ON s.Id = r.SaleId
        WHERE s.MemberId = @MemberId AND s.ParishId = @ParishId AND r.ParishId = @ParishId
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 12  -- the delivery fee for a ZIP, with the totals of the cart (so the cart can show it before placing)
    BEGIN
        DECLARE @FeeRes int = 0, @FZone int, @FZoneName nvarchar(80), @FZoneFee decimal(10, 2), @FZoneFree decimal(10, 2), @FApplied decimal(10, 2) = 0, @FSub decimal(18, 2) = 0, @FTax decimal(18, 2) = 0;

        SET @Zip = UPPER(NULLIF(LTRIM(RTRIM(@Zip)), N''));

        IF @Enabled = 0
            SET @FeeRes = -31;
        ELSE IF @MemberId IS NULL
            SET @FeeRes = -32;
        ELSE IF @DeliveryEnabled = 0
            SET @FeeRes = -39;
        ELSE IF @CashOnDelivery = 0
            SET @FeeRes = -45;
        ELSE IF @Zip IS NULL OR LEN(@Zip) NOT BETWEEN 3 AND 10 OR @Zip LIKE N'%[^A-Z0-9 -]%'
            SET @FeeRes = -11;
        ELSE
        BEGIN
            SELECT @FZone = z.ZoneId, @FZoneName = z.Name, @FZoneFee = z.Fee, @FZoneFree = z.FreeAbove FROM Parish.fn_StoreDeliveryZoneForZip(@ParishId, @Zip) AS z;

            IF @FZone IS NULL
                SET @FeeRes = -40;
            ELSE
            BEGIN
                SELECT @FSub = ISNULL(SUM(CAST(i.Price * cl.Quantity AS decimal(18, 2))), 0),
                       @FTax = ISNULL(SUM(CAST(ROUND(i.Price * cl.Quantity * @TaxRate / 100, 2) AS decimal(18, 2))), 0)
                FROM Parish.StoreCartLine AS cl
                INNER JOIN Parish.StoreItem AS i ON i.Id = cl.ItemId
                INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
                WHERE cl.MemberId = @MemberId AND cl.ParishId = @ParishId
                  AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND i.Price IS NOT NULL AND c.IsDeleted = 0 AND c.IsInUse = 1;

                SET @FApplied = CASE WHEN @FZoneFree IS NOT NULL AND @FSub >= @FZoneFree THEN 0 ELSE @FZoneFee END;
                SET @FeeRes = 1;
            END;
        END;

        SELECT @FeeRes AS Result, CASE WHEN @FeeRes = 1 THEN @FZone END AS ZoneId, CASE WHEN @FeeRes = 1 THEN @FZoneName END AS ZoneName, CASE WHEN @FeeRes = 1 THEN @FZoneFee END AS ZoneFee,
               CASE WHEN @FeeRes = 1 THEN @FZoneFree END AS FreeAbove, CASE WHEN @FeeRes = 1 THEN @FApplied END AS DeliveryFee,
               CASE WHEN @FeeRes = 1 THEN CAST(CASE WHEN @FApplied = 0 AND @FZoneFee > 0 THEN 1 ELSE 0 END AS bit) END AS IsFree,
               CASE WHEN @FeeRes = 1 THEN @FSub END AS Subtotal, CASE WHEN @FeeRes = 1 THEN @FTax END AS TaxAmount, CASE WHEN @FeeRes = 1 THEN @FSub + @FTax + @FApplied END AS Total;
    END
    ELSE IF @ActionId = 13  -- the delivery zones of the parish for the member (the active ones, a short list of at most 50; empty while delivery is not available)
    BEGIN
        SELECT TOP (50) z.Id AS ZoneId, z.Name, z.ZipPrefixes, z.Fee, z.FreeAbove
        FROM Parish.StoreDeliveryZone AS z
        WHERE @DeliveryEnabled = 1 AND z.ParishId = @ParishId AND z.IsActive = 1 AND z.IsDeleted = 0
        ORDER BY z.Name, z.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
