-- Virtual Store v5, phase C: the orders of the Virtual Store (Doc/Backend/VirtualStorePhaseC.md): Parish.usp_StoreShop_Manage (the member: cart, placing an order, My Orders, My Receipts, My Returns) and
-- Parish.usp_StoreOrder_Manage (the parish office: the order queue, the status steps, the completion that creates the receipt, the cancellation, the order settings and the expiry job), with the
-- helper Parish.usp_StoreOrder_Release (cancels orders and frees their reservations). Depends on 485, 578, 580, 581, 583 (the order tables) and 584 (the Available quantity). Safe to run more than once.
-- Run with sqlcmd -I.
--
-- Every action takes @ParishId (the token's; NULL only for the expiry job, action 10 of the office procedure) and answers only rows of that parish. @UserId is the signed-in user, never a value of
-- the request. The member of the shop procedure is Parish.Member with UserId = @UserId in the parish (a user with no member row gets -32 on a write and empty answers on a read).
-- Stock: Available = Quantity - ReservedQuantity (Parish.StoreItem.AvailableQuantity). Placing an order reserves (ReservedQuantity up); completing it deducts the physical Quantity (a Sale movement of
-- the ledger, type 6) and frees the reservation; cancelling or expiring frees the reservation only.
--
-- Parish.usp_StoreShop_Manage, @ActionId, in ascending order with no gaps:
--    1 shop options of the caller (DefaultNumber.One)   one row: OrderingEnabled (the store is enabled AND ordering is on), HasMemberProfile, ReservationHours, PickupInstructions, MaxOpenOrders,
--                                                       MaxLinesPerOrder, TaxRate, Currency, StoreName, CartLineCount, OpenOrders.
--    2 get the cart (Two)                               two result sets: the lines (CartLineId, ItemId, ItemName, ItemCode, CategoryName, UnitName, Quantity, UnitPrice, Available, IsOrderable,
--                                                       Problem 0 ok / 1 not orderable / 2 not enough available, LineSubtotal), then one totals row (Subtotal, TaxRate, TaxAmount, Total, LineCount, ProblemCount;
--                                                       the totals count the orderable lines).
--    3 save one cart line (Three)                       @ItemId, @Quantity (0 removes the line). One row: Result, LineCount.
--    4 clear the cart (Four)                            one row: Result.
--    5 place the order from the cart (Five)             @Notes, @IdempotencyKey. One transaction. One row: Result, OrderId, OrderNumber, Total, ExpiresAt, Replayed, FailedItemId.
--    6 my orders (Six)                                  page, then TotalCount. Filter @OrderStatus; search order number (prefix); @SortBy (lower case): date (default newest first), number, total.
--    7 my order (Seven)                                 @OrderId (only the caller's). Three result sets: the header (one row or none), the lines, the status history.
--    8 cancel my order (Eight)                          @OrderId, @Reason (optional): only New or Confirmed. One row: Result, OrderId, OrderNumber.
--    9 my receipts (Nine)                               page, then TotalCount (the sales of the caller as member). Search receipt number (prefix); sort date (default newest first), receipt, total.
--   10 my receipt (Ten)                                 @SaleId (only a sale of the caller): the four result sets of Parish.usp_StoreSale_Manage action 2 (empty when it is not the caller's).
--   11 my returns (Eleven)                              page, then TotalCount (the returns of the caller's sales). Sort date (default newest first), number, amount.
-- Result of the writes: 1 done, 0 not found, -11 quantity out of range, -29 the idempotency key was used with other values, -31 ordering is not enabled, -32 no member profile for the user, -33 the cart is
-- empty or has more lines than allowed, -34 not enough available stock (FailedItemId), -35 an item cannot be ordered (FailedItemId), -36 the order cannot move to that status, -37 too many open orders.
--
-- Parish.usp_StoreOrder_Manage, @ActionId, in ascending order with no gaps:
--    1 orders list (One)                                page, then TotalCount. Filters @OrderStatus, @DateFrom, @DateTo (UTC days of CreatedAt), @MemberId, @ExpiringHours (open orders that expire within
--                                                       that many hours); search: an order number (a text that starts with O-) or the first or last name of the member (prefix); @SortBy: date (default newest first), number, total, expires.
--    2 get one order (Two)                              @OrderId. Four result sets: the header, the lines, the status history, the reservations.
--    3 cards (Three)                                    one row: NewCount, ConfirmedCount, PackedCount, ReadyCount, CompletedCount, CancelledCount, OpenCount, ExpiringSoonCount (open, within 24 hours).
--    4 change the status (Four)                         @OrderId, @ToStatus (2 Confirmed, 3 Packed, 4 Ready For Pickup, forward only), @Note. One row: Result, OrderId, OrderNumber, MemberId, MemberUserId, Status.
--    5 complete the order (Five)                        @OrderId, @Payments, @IdempotencyKey, @Note: creates the receipt with the order's saved prices. One row: Result, OrderId, SaleId, ReceiptNumber,
--                                                       Total, ChangeDue, Replayed, FailedItemId, MemberId, MemberUserId, OrderNumber.
--    6 cancel an order (Six)                            @OrderId, @Reason (required). One row: Result, OrderId, OrderNumber, MemberId, MemberUserId.
--    7 extend the hold (Seven)                          @OrderId, @Hours (1 to 720). One row: Result, ExpiresAt, OrderId, OrderNumber, MemberId, MemberUserId.
--    8 get the order settings (Eight)                   one row: OrderingEnabled, ReservationHours, MaxOpenOrdersPerMember, MaxLinesPerOrder, PickupInstructions, UpdatedAt (the defaults when no row).
--    9 save the order settings (Nine)                   one row: Result (1 done, -11 a value out of range).
--   10 expire the orders (Ten)                          the job: @ParishId NULL = every parish, @Batch (default 200, at most 1000). Two result sets: one row Expired (the count), then the list
--                                                       OrderId, ParishId, MemberId, MemberUserId, OrderNumber of the orders just expired.
-- Result of the writes: 1 done, 0 not found, -11 a value out of range, -13 a reason is required, -22 the payment does not cover the total or the change is not covered by cash, -27 payment method not
-- valid, -29 the idempotency key was used with other values, -30 the reference looks like a card number, -34 not enough physical stock (FailedItemId), -36 the order cannot move to that status (it is
-- New, already completed or not further than its status), -38 the order is cancelled or its hold has expired.
-- Indexes they rely on: UX_StoreCartLine_Member, IX_StoreOrder_Queue, IX_StoreOrder_Member, IX_StoreOrder_Expiry, UX_StoreOrder_Number, UX_StoreOrder_Idempotency, IX_StoreOrderLine_Order,
-- IX_StoreReservation_Order, IX_StoreOrderStatusHistory_Order, IX_StoreSale_Member, IX_StoreSale_Order, IX_StoreReturn_Sale, IX_StoreSaleLine_Sale.
-- Plan check: Source/Tests/Database/Parish/virtual-store/db-plan-583-orders.sql (100,000 orders, rolled back); the rules: db-test-583-orders.sql (rolled back).

IF TYPE_ID(N'Parish.StoreOrderIdType') IS NULL
    CREATE TYPE Parish.StoreOrderIdType AS TABLE
    (
        OrderId bigint NOT NULL PRIMARY KEY
    );
GO

-- Parish.usp_StoreOrder_Release: cancels the open orders of @Orders (New, Confirmed, Packed or Ready For Pickup) and frees their reservations. @Source: 1 Member, 2 Office, 3 Expired.
-- The caller owns the transaction and has locked the order rows. One history row per order.
CREATE OR ALTER PROCEDURE Parish.usp_StoreOrder_Release
    @Orders  Parish.StoreOrderIdType READONLY,
    @Source  tinyint,
    @Reason  nvarchar(250) = NULL,
    @Note    nvarchar(250) = NULL,
    @UserId  int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Closed TABLE (OrderId bigint NOT NULL PRIMARY KEY, ParishId int NOT NULL, FromStatus tinyint NOT NULL);

    UPDATE o
    SET Status = 6, CancelSource = @Source, CancelReason = @Reason, UpdatedAt = @Now, UpdatedBy = @UserId
    OUTPUT inserted.Id, inserted.ParishId, deleted.Status INTO @Closed (OrderId, ParishId, FromStatus)
    FROM Parish.StoreOrder AS o
    INNER JOIN @Orders AS r ON r.OrderId = o.Id
    WHERE o.Status IN (1, 2, 3, 4);

    UPDATE i
    SET ReservedQuantity = CASE WHEN i.ReservedQuantity > x.Qty THEN i.ReservedQuantity - x.Qty ELSE 0 END
    FROM Parish.StoreItem AS i
    INNER JOIN (SELECT rv.ItemId, SUM(rv.Quantity) AS Qty
                FROM Parish.StoreReservation AS rv
                INNER JOIN @Closed AS c ON c.OrderId = rv.OrderId
                WHERE rv.Status = 1
                GROUP BY rv.ItemId) AS x ON x.ItemId = i.Id;

    UPDATE rv
    SET Status = 2, ReleasedReason = CASE WHEN @Source = 3 THEN 2 ELSE 1 END, ClosedAt = @Now
    FROM Parish.StoreReservation AS rv
    INNER JOIN @Closed AS c ON c.OrderId = rv.OrderId
    WHERE rv.Status = 1;

    INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
    SELECT c.OrderId, c.ParishId, c.FromStatus, 6, @Note, @UserId, @Now
    FROM @Closed AS c;
END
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
    @Reason          nvarchar(250) = NULL,
    @OrderStatus     tinyint       = NULL,
    @PageNumber      int           = 1,
    @PageSize        int           = 10,
    @Search          nvarchar(100) = NULL,
    @SortBy          nvarchar(50)  = NULL,
    @SortDescending  bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @SortBy = LOWER(NULLIF(LTRIM(RTRIM(@SortBy)), N''));
    SET @IdempotencyKey = NULLIF(LTRIM(RTRIM(@IdempotencyKey)), N'');

    -- the member of the signed-in user and the settings of the store, read once for every action
    DECLARE @MemberId int, @Enabled bit, @Hours int, @MaxOpen int, @MaxLines int, @Pickup nvarchar(500), @TaxRate decimal(5, 2), @Currency nvarchar(3), @StoreName nvarchar(100);

    SELECT TOP (1) @MemberId = m.Id
    FROM Parish.Member AS m
    WHERE m.ParishId = @ParishId AND m.UserId = @UserId AND m.IsDeleted = 0
    ORDER BY m.Id;

    SELECT @Enabled = CASE WHEN ISNULL(ss.IsEnabled, 0) = 1 AND ISNULL(os.OrderingEnabled, 0) = 1 THEN 1 ELSE 0 END,
           @Hours = ISNULL(os.ReservationHours, 48), @MaxOpen = ISNULL(os.MaxOpenOrdersPerMember, 5), @MaxLines = ISNULL(os.MaxLinesPerOrder, 30), @Pickup = os.PickupInstructions,
           @TaxRate = ISNULL(sa.TaxRate, 0), @Currency = ss.Currency, @StoreName = ISNULL(ss.StoreName, N'Parish Store')
    FROM (SELECT 1 AS One) AS o
    LEFT JOIN Parish.StoreSetting AS ss ON ss.ParishId = @ParishId
    LEFT JOIN Parish.StoreOrderSetting AS os ON os.ParishId = @ParishId
    LEFT JOIN Parish.StoreSalesSetting AS sa ON sa.ParishId = @ParishId;

    IF @ActionId = 1        -- shop options of the caller
    BEGIN
        SELECT @Enabled AS OrderingEnabled, CAST(CASE WHEN @MemberId IS NULL THEN 0 ELSE 1 END AS bit) AS HasMemberProfile, @Hours AS ReservationHours, @Pickup AS PickupInstructions,
               @MaxOpen AS MaxOpenOrders, @MaxLines AS MaxLinesPerOrder, @TaxRate AS TaxRate, @Currency AS Currency, @StoreName AS StoreName,
               (SELECT COUNT(1) FROM Parish.StoreCartLine AS cl WHERE cl.MemberId = @MemberId AND cl.ParishId = @ParishId) AS CartLineCount,
               (SELECT COUNT(1) FROM Parish.StoreOrder AS o WHERE o.MemberId = @MemberId AND o.ParishId = @ParishId AND o.Status IN (1, 2, 3, 4)) AS OpenOrders;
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
        DECLARE @ExistId bigint, @ExMember int, @ExNotes nvarchar(500), @ExNumber nvarchar(30), @ExTotal decimal(18, 2), @ExExpires datetime2(3);

        SET @Notes = NULLIF(LTRIM(RTRIM(@Notes)), N'');

        IF @IdempotencyKey IS NOT NULL
            SELECT @ExistId = Id, @ExMember = MemberId, @ExNotes = Notes, @ExNumber = OrderNumber, @ExTotal = Total, @ExExpires = ExpiresAt
            FROM Parish.StoreOrder
            WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

        IF @Enabled = 0
            SET @Res = -31;
        ELSE IF @MemberId IS NULL
            SET @Res = -32;
        ELSE IF @ExistId IS NOT NULL
        BEGIN
            -- the same key from the same member with the same note is a repeat of the first submission (the cart was emptied by it); anything else is refused
            IF @ExMember = @MemberId AND ISNULL(@ExNotes, N'') = ISNULL(@Notes, N'')
                SELECT @Res = 1, @Replay = 1, @NewOrderId = @ExistId, @OrderNumber = @ExNumber, @OutTotal = @ExTotal, @OutExpires = @ExExpires;
            ELSE
                SET @Res = -29;
        END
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

                DECLARE @Calc TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ItemId int NOT NULL, ItemName nvarchar(150) NOT NULL, ItemCode nvarchar(30) NULL, Qty int NOT NULL, UnitPrice decimal(18, 2) NULL,
                                     Sub decimal(18, 2) NULL, Tax decimal(18, 2) NOT NULL DEFAULT (0), Avail int NOT NULL, Orderable bit NOT NULL);

                -- the item rows are locked in item order, so two orders for the same items can neither over-reserve the last units nor deadlock
                INSERT INTO @Calc (ItemId, ItemName, ItemCode, Qty, UnitPrice, Sub, Avail, Orderable)
                SELECT cl.ItemId, i.Name, i.Code, cl.Quantity, CAST(i.Price AS decimal(18, 2)), CAST(i.Price AS decimal(18, 2)) * cl.Quantity, i.AvailableQuantity,
                       CAST(CASE WHEN i.IsDeleted = 0 AND i.PublishStatus = 2 AND i.Price IS NOT NULL AND c.IsDeleted = 0 AND c.IsInUse = 1 THEN 1 ELSE 0 END AS bit)
                FROM Parish.StoreCartLine AS cl
                INNER JOIN Parish.StoreItem AS i WITH (UPDLOCK, HOLDLOCK) ON i.Id = cl.ItemId AND i.ParishId = @ParishId
                INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
                WHERE cl.MemberId = @MemberId AND cl.ParishId = @ParishId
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

                    UPDATE Parish.StoreNumberSequence WITH (UPDLOCK, HOLDLOCK) SET @Seq = LastNumber = LastNumber + 1 WHERE ParishId = @ParishId AND SequenceType = 3;
                    IF @@ROWCOUNT = 0
                    BEGIN
                        INSERT INTO Parish.StoreNumberSequence (ParishId, SequenceType, LastNumber) VALUES (@ParishId, 3, 1);
                        SET @Seq = 1;
                    END;

                    SET @OrderNumber = N'O-' + CASE WHEN @Seq > 999999 THEN CAST(@Seq AS nvarchar(10)) ELSE RIGHT(N'000000' + CAST(@Seq AS nvarchar(10)), 6) END;
                    SET @OutExpires = DATEADD(HOUR, @Hours, @Now);

                    INSERT INTO Parish.StoreOrder (ParishId, OrderNumber, MemberId, Status, FulfilmentType, Subtotal, TaxRate, TaxAmount, Total, Currency, Notes, ExpiresAt, IdempotencyKey, CreatedAt)
                    VALUES (@ParishId, @OrderNumber, @MemberId, 1, 1, @Subtotal, @TaxRate, @TaxSum, @Total, @Currency, @Notes, @OutExpires, @IdempotencyKey, @Now);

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

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled') AS StatusName,
               o.Total, o.Currency, ISNULL(lc.UnitCount, 0) AS UnitCount, o.ExpiresAt, o.CreatedAt, o.SaleId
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

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled') AS StatusName, o.FulfilmentType,
               o.Subtotal, o.TaxRate, o.TaxAmount, o.Total, o.Currency, o.Notes, o.ExpiresAt, o.CancelReason, o.CancelSource, o.SaleId, sa.ReceiptNumber, o.CreatedAt, o.UpdatedAt,
               @StoreName AS StoreName, @Pickup AS PickupInstructions, CAST(CASE WHEN o.Status IN (1, 2) THEN 1 ELSE 0 END AS bit) AS CanCancel
        FROM Parish.StoreOrder AS o
        LEFT JOIN Parish.StoreSale AS sa ON sa.Id = o.SaleId
        WHERE o.Id = @MyOrder;

        SELECT l.Id AS OrderLineId, l.ItemId, l.ItemName, l.ItemCode, l.Quantity, l.UnitPrice, l.LineSubtotal, l.TaxAmount, l.LineTotal
        FROM Parish.StoreOrderLine AS l
        WHERE l.OrderId = @MyOrder
        ORDER BY l.Id;

        SELECT h.Id AS HistoryId, h.FromStatus, h.ToStatus, CHOOSE(h.ToStatus, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled') AS ToStatusName, h.Note, h.ChangedAt
        FROM Parish.StoreOrderStatusHistory AS h
        WHERE h.OrderId = @MyOrder
        ORDER BY h.Id;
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
        DECLARE @MySale bigint = ISNULL((SELECT TOP (1) s.Id FROM Parish.StoreSale AS s WHERE s.Id = @SaleId AND s.ParishId = @ParishId AND s.MemberId = @MemberId), 0);

        EXEC Parish.usp_StoreSale_Manage @ActionId = 2, @ParishId = @ParishId, @UserId = @UserId, @SaleId = @MySale;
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
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_StoreOrder_Manage
    @ActionId               int,
    @ParishId               int           = NULL,
    @UserId                 int           = NULL,
    @OrderId                bigint        = NULL,
    @ToStatus               tinyint       = NULL,
    @Note                   nvarchar(250) = NULL,
    @Reason                 nvarchar(250) = NULL,
    @Hours                  int           = NULL,
    @Payments               Parish.StoreSalePaymentType READONLY,
    @IdempotencyKey         nvarchar(64)  = NULL,
    @OrderStatus            tinyint       = NULL,
    @MemberId               int           = NULL,
    @DateFrom               date          = NULL,
    @DateTo                 date          = NULL,
    @ExpiringHours          int           = NULL,
    @Batch                  int           = NULL,
    @OrderingEnabled        bit           = NULL,
    @ReservationHours       int           = NULL,
    @MaxOpenOrdersPerMember int           = NULL,
    @MaxLinesPerOrder       int           = NULL,
    @PickupInstructions     nvarchar(500) = NULL,
    @PageNumber             int           = 1,
    @PageSize               int           = 10,
    @Search                 nvarchar(100) = NULL,
    @SortBy                 nvarchar(50)  = NULL,
    @SortDescending         bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = (SELECT Today FROM Parish.fn_StoreToday(@ParishId));

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @SortBy = LOWER(NULLIF(LTRIM(RTRIM(@SortBy)), N''));
    SET @IdempotencyKey = NULLIF(LTRIM(RTRIM(@IdempotencyKey)), N'');
    SET @Note = NULLIF(LTRIM(RTRIM(@Note)), N'');
    SET @Reason = NULLIF(LTRIM(RTRIM(@Reason)), N'');

    IF @ActionId = 1        -- orders list: one page, then the total count
    BEGIN
        DECLARE @ExpiringBefore datetime2(3) = CASE WHEN @ExpiringHours IS NULL THEN NULL ELSE DATEADD(HOUR, @ExpiringHours, @Now) END;
        DECLARE @ToExclusive datetime2(3) = CASE WHEN @DateTo IS NULL THEN NULL ELSE CAST(DATEADD(DAY, 1, @DateTo) AS datetime2(3)) END;
        DECLARE @ByNumber bit = CASE WHEN @Search LIKE N'[Oo]-%' THEN 1 ELSE 0 END;   -- "O-..." searches the order number, anything else the first or last name of the member (two seekable searches, never an OR across both)
        DECLARE @Page1 TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, OrderId bigint NOT NULL);

        INSERT INTO @Page1 (OrderId)
        SELECT o.Id
        FROM Parish.StoreOrder AS o
        INNER JOIN Parish.Member AS m ON m.Id = o.MemberId
        WHERE o.ParishId = @ParishId
          AND (@OrderStatus IS NULL OR o.Status = @OrderStatus)
          AND (@MemberId IS NULL OR o.MemberId = @MemberId)
          AND (@DateFrom IS NULL OR o.CreatedAt >= CAST(@DateFrom AS datetime2(3)))
          AND (@ToExclusive IS NULL OR o.CreatedAt < @ToExclusive)
          AND (@ExpiringBefore IS NULL OR (o.Status IN (1, 2, 3, 4) AND o.ExpiresAt <= @ExpiringBefore))
          AND (@Search IS NULL OR (@ByNumber = 1 AND o.OrderNumber LIKE @Search + N'%') OR (@ByNumber = 0 AND (m.FirstName LIKE @Search + N'%' OR m.LastName LIKE @Search + N'%')))
        ORDER BY CASE WHEN @SortBy = N'number' AND @SortDescending = 1 THEN o.OrderNumber END DESC,
                 CASE WHEN @SortBy = N'number' AND @SortDescending = 0 THEN o.OrderNumber END ASC,
                 CASE WHEN @SortBy = N'total' AND @SortDescending = 1 THEN o.Total END DESC,
                 CASE WHEN @SortBy = N'total' AND @SortDescending = 0 THEN o.Total END ASC,
                 CASE WHEN @SortBy = N'expires' AND @SortDescending = 1 THEN o.ExpiresAt END DESC,
                 CASE WHEN @SortBy = N'expires' AND @SortDescending = 0 THEN o.ExpiresAt END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN o.Id END ASC,
                 o.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled') AS StatusName, o.MemberId,
               LEFT(m.FirstName + N' ' + m.LastName, 150) AS MemberName, o.Total, o.Currency, ISNULL(lc.UnitCount, 0) AS UnitCount, o.ExpiresAt, o.CreatedAt, o.UpdatedAt
        FROM @Page1 AS p
        INNER JOIN Parish.StoreOrder AS o ON o.Id = p.OrderId
        INNER JOIN Parish.Member AS m ON m.Id = o.MemberId
        OUTER APPLY (SELECT SUM(l.Quantity) AS UnitCount FROM Parish.StoreOrderLine AS l WHERE l.OrderId = o.Id) AS lc
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreOrder AS o
        INNER JOIN Parish.Member AS m ON m.Id = o.MemberId
        WHERE o.ParishId = @ParishId
          AND (@OrderStatus IS NULL OR o.Status = @OrderStatus)
          AND (@MemberId IS NULL OR o.MemberId = @MemberId)
          AND (@DateFrom IS NULL OR o.CreatedAt >= CAST(@DateFrom AS datetime2(3)))
          AND (@ToExclusive IS NULL OR o.CreatedAt < @ToExclusive)
          AND (@ExpiringBefore IS NULL OR (o.Status IN (1, 2, 3, 4) AND o.ExpiresAt <= @ExpiringBefore))
          AND (@Search IS NULL OR (@ByNumber = 1 AND o.OrderNumber LIKE @Search + N'%') OR (@ByNumber = 0 AND (m.FirstName LIKE @Search + N'%' OR m.LastName LIKE @Search + N'%')))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- get one order: header, lines, history, reservations
    BEGIN
        DECLARE @GetId bigint = (SELECT TOP (1) o.Id FROM Parish.StoreOrder AS o WHERE o.Id = @OrderId AND o.ParishId = @ParishId);

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled') AS StatusName, o.FulfilmentType,
               o.MemberId, LEFT(m.FirstName + N' ' + m.LastName, 150) AS MemberName, m.Mobile AS MemberPhone, m.Email AS MemberEmail,
               o.Subtotal, o.TaxRate, o.TaxAmount, o.Total, o.Currency, o.Notes, o.ExpiresAt, o.CancelReason, o.CancelSource, o.SaleId, sa.ReceiptNumber, o.CreatedAt, o.UpdatedAt,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS UpdatedByName
        FROM Parish.StoreOrder AS o
        INNER JOIN Parish.Member AS m ON m.Id = o.MemberId
        LEFT JOIN Parish.StoreSale AS sa ON sa.Id = o.SaleId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = o.UpdatedBy
        WHERE o.Id = @GetId;

        SELECT l.Id AS OrderLineId, l.ItemId, l.ItemName, l.ItemCode, l.Quantity, l.UnitPrice, l.LineSubtotal, l.TaxAmount, l.LineTotal
        FROM Parish.StoreOrderLine AS l
        WHERE l.OrderId = @GetId
        ORDER BY l.Id;

        SELECT h.Id AS HistoryId, h.FromStatus, h.ToStatus, CHOOSE(h.ToStatus, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled') AS ToStatusName, h.Note, h.ChangedBy,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS ChangedByName, h.ChangedAt
        FROM Parish.StoreOrderStatusHistory AS h
        LEFT JOIN dbo.UserDetails AS u ON u.Id = h.ChangedBy
        WHERE h.OrderId = @GetId
        ORDER BY h.Id;

        SELECT rv.Id AS ReservationId, rv.OrderLineId, rv.ItemId, rv.Quantity, rv.Status, CHOOSE(rv.Status, N'Active', N'Released', N'Fulfilled') AS StatusName, rv.ExpiresAt
        FROM Parish.StoreReservation AS rv
        WHERE rv.OrderId = @GetId
        ORDER BY rv.Id;
    END
    ELSE IF @ActionId = 3   -- cards: the count of every status from the narrow status index, the orders that expire soon from the expiry index
    BEGIN
        SELECT ISNULL(MAX(CASE WHEN g.Status = 1 THEN g.Cnt END), 0) AS NewCount, ISNULL(MAX(CASE WHEN g.Status = 2 THEN g.Cnt END), 0) AS ConfirmedCount,
               ISNULL(MAX(CASE WHEN g.Status = 3 THEN g.Cnt END), 0) AS PackedCount, ISNULL(MAX(CASE WHEN g.Status = 4 THEN g.Cnt END), 0) AS ReadyCount,
               ISNULL(MAX(CASE WHEN g.Status = 5 THEN g.Cnt END), 0) AS CompletedCount, ISNULL(MAX(CASE WHEN g.Status = 6 THEN g.Cnt END), 0) AS CancelledCount,
               ISNULL(SUM(CASE WHEN g.Status IN (1, 2, 3, 4) THEN g.Cnt END), 0) AS OpenCount,
               (SELECT COUNT(1) FROM Parish.StoreOrder AS x WHERE x.ParishId = @ParishId AND x.Status IN (1, 2, 3, 4) AND x.ExpiresAt <= DATEADD(HOUR, 24, @Now)) AS ExpiringSoonCount
        FROM (SELECT o.Status, COUNT(1) AS Cnt FROM Parish.StoreOrder AS o WHERE o.ParishId = @ParishId GROUP BY o.Status) AS g;
    END
    ELSE IF @ActionId = 4   -- change the status (forward only)
    BEGIN
        DECLARE @StRes int = 0, @StNumber nvarchar(30), @StMember int, @StStatus tinyint, @StExpires datetime2(3), @StOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        IF @ToStatus IS NULL OR @ToStatus NOT IN (2, 3, 4)
            SET @StRes = -11;
        ELSE
        BEGIN
            BEGIN TRY
                IF @StOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreOrderStatusSave;

                SELECT @StStatus = Status, @StNumber = OrderNumber, @StMember = MemberId, @StExpires = ExpiresAt
                FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @OrderId AND ParishId = @ParishId;

                IF @StStatus IS NULL
                    SET @StRes = 0;
                ELSE IF @StStatus = 6 OR (@StStatus IN (1, 2, 3, 4) AND @StExpires <= @Now)
                    SET @StRes = -38;
                ELSE IF @StStatus = 5 OR @ToStatus <= @StStatus
                    SET @StRes = -36;
                ELSE
                BEGIN
                    UPDATE Parish.StoreOrder SET Status = @ToStatus, UpdatedAt = @Now, UpdatedBy = @UserId WHERE Id = @OrderId;

                    INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                    VALUES (@OrderId, @ParishId, @StStatus, @ToStatus, @Note, @UserId, @Now);

                    SET @StRes = 1;
                END;

                IF @StOwn = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @StOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreOrderStatusSave;
                THROW;
            END CATCH;
        END;

        SELECT @StRes AS Result, CASE WHEN @StRes = 1 THEN @OrderId END AS OrderId, CASE WHEN @StRes = 1 THEN @StNumber END AS OrderNumber, CASE WHEN @StRes = 1 THEN @StMember END AS MemberId,
               CASE WHEN @StRes = 1 THEN (SELECT UserId FROM Parish.Member WHERE Id = @StMember) END AS MemberUserId, CASE WHEN @StRes = 1 THEN @ToStatus END AS Status;
    END
    ELSE IF @ActionId = 5   -- complete the order: the receipt with the order's saved prices, the stock deducted, the reservations fulfilled
    BEGIN
        DECLARE @Res int = 0, @OutSaleId bigint, @Receipt nvarchar(30), @OutTotal decimal(18, 2) = 0, @OutChange decimal(18, 2) = 0, @Replay bit = 0, @FailItem int;
        DECLARE @OStatus tinyint, @OMember int, @ONumber nvarchar(30), @OSub decimal(18, 2), @ORate decimal(5, 2), @OTax decimal(18, 2), @OTotal decimal(18, 2), @OCurrency nvarchar(3), @OExpires datetime2(3);
        DECLARE @ExSaleId bigint, @ExOrder bigint, @ExReceipt nvarchar(30), @ExTotal decimal(18, 2), @ExChange decimal(18, 2);

        SELECT @OStatus = Status, @OMember = MemberId, @ONumber = OrderNumber, @OSub = Subtotal, @ORate = TaxRate, @OTax = TaxAmount, @OTotal = Total, @OCurrency = Currency, @OExpires = ExpiresAt
        FROM Parish.StoreOrder
        WHERE Id = @OrderId AND ParishId = @ParishId;

        IF @IdempotencyKey IS NOT NULL
            SELECT @ExSaleId = Id, @ExOrder = OrderId, @ExReceipt = ReceiptNumber, @ExTotal = Total, @ExChange = ChangeDue
            FROM Parish.StoreSale
            WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

        IF @OStatus IS NULL
            SET @Res = 0;
        ELSE IF @ExSaleId IS NOT NULL
        BEGIN
            -- the same key for the same order with the same payments is a repeat of the first submission; anything else is refused
            IF ISNULL(@ExOrder, 0) = @OrderId
               AND NOT EXISTS (SELECT Method, Amount FROM @Payments EXCEPT SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExSaleId)
               AND NOT EXISTS (SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExSaleId EXCEPT SELECT Method, Amount FROM @Payments)
                SELECT @Res = 1, @Replay = 1, @OutSaleId = @ExSaleId, @Receipt = @ExReceipt, @OutTotal = @ExTotal, @OutChange = @ExChange;
            ELSE
                SET @Res = -29;
        END
        ELSE IF @OStatus = 6 OR (@OStatus IN (1, 2, 3, 4) AND @OExpires <= @Now)
            SET @Res = -38;
        ELSE IF @OStatus IN (1, 5)
            SET @Res = -36;
        ELSE IF EXISTS (SELECT 1 FROM @Payments WHERE Method NOT BETWEEN 1 AND 4)
            SET @Res = -27;
        ELSE IF EXISTS (SELECT 1 FROM @Payments WHERE Amount <= 0 OR Amount > 99999999.99)
            SET @Res = -11;
        ELSE IF EXISTS (SELECT 1 FROM @Payments WHERE NULLIF(LTRIM(RTRIM(Reference)), N'') IS NOT NULL
                                                   AND LEN(REPLACE(REPLACE(LTRIM(RTRIM(Reference)), N' ', N''), N'-', N'')) >= 13
                                                   AND REPLACE(REPLACE(LTRIM(RTRIM(Reference)), N' ', N''), N'-', N'') NOT LIKE N'%[^0-9]%')
            SET @Res = -30;
        ELSE
            SET @Res = 2;   -- 2 = the checks of the request passed; the rest is decided under the locks

        IF @Res = 2
        BEGIN
            SET @Res = 0;
            DECLARE @Own bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
            DECLARE @Prefix nvarchar(10), @Paid decimal(18, 2), @Cash decimal(18, 2), @Seq int, @CustomerName nvarchar(150);

            BEGIN TRY
                IF @Own = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreOrderCompleteSave;

                -- the order row is locked again and re-read: another user may have completed or cancelled it since the first read
                SELECT @OStatus = Status, @OExpires = ExpiresAt FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK) WHERE Id = @OrderId AND ParishId = @ParishId;

                IF @OStatus = 6 OR @OExpires <= @Now
                    SET @Res = -38;
                ELSE IF @OStatus IN (1, 5)
                    SET @Res = -36;

                DECLARE @Calc TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ItemId int NOT NULL, Qty int NOT NULL, Stock int NULL);

                IF @Res = 0
                BEGIN
                    -- the item rows are locked in item order; the physical stock must cover the order (the reservation of this order is part of the stock that is deducted now)
                    INSERT INTO @Calc (ItemId, Qty, Stock)
                    SELECT ol.ItemId, ol.Quantity, i.Quantity
                    FROM Parish.StoreOrderLine AS ol
                    LEFT JOIN Parish.StoreItem AS i WITH (UPDLOCK, HOLDLOCK) ON i.Id = ol.ItemId AND i.ParishId = @ParishId
                    WHERE ol.OrderId = @OrderId
                    ORDER BY ol.ItemId;

                    SELECT TOP (1) @FailItem = ItemId FROM @Calc WHERE Stock IS NULL OR Qty > Stock ORDER BY RowNo;
                    IF @FailItem IS NOT NULL
                        SET @Res = -34;
                END;

                IF @Res = 0
                BEGIN
                    SELECT @Paid = ISNULL(SUM(Amount), 0), @Cash = ISNULL(SUM(CASE WHEN Method = 1 THEN Amount ELSE 0 END), 0) FROM @Payments;

                    IF @Paid < @OTotal OR @Paid - @OTotal > @Cash
                        SET @Res = -22;
                END;

                IF @Res = 0
                BEGIN
                    SELECT @Prefix = ISNULL(s.ReceiptPrefix, N'R')
                    FROM (SELECT 1 AS One) AS o
                    LEFT JOIN Parish.StoreSalesSetting AS s ON s.ParishId = @ParishId;

                    UPDATE Parish.StoreNumberSequence WITH (UPDLOCK, HOLDLOCK) SET @Seq = LastNumber = LastNumber + 1 WHERE ParishId = @ParishId AND SequenceType = 1;
                    IF @@ROWCOUNT = 0
                    BEGIN
                        INSERT INTO Parish.StoreNumberSequence (ParishId, SequenceType, LastNumber) VALUES (@ParishId, 1, 1);
                        SET @Seq = 1;
                    END;

                    SET @Receipt = @Prefix + N'-' + CASE WHEN @Seq > 999999 THEN CAST(@Seq AS nvarchar(10)) ELSE RIGHT(N'000000' + CAST(@Seq AS nvarchar(10)), 6) END;

                    SELECT @CustomerName = LEFT(FirstName + N' ' + LastName, 150) FROM Parish.Member WHERE Id = @OMember;

                    INSERT INTO Parish.StoreSale (ParishId, ReceiptNumber, SaleDate, MemberId, CustomerName, Subtotal, DiscountType, DiscountValue, DiscountAmount, TaxRate, TaxAmount, Total,
                                                  AmountPaid, ChangeDue, Currency, Status, Notes, IdempotencyKey, CreatedBy, CreatedAt, OrderId)
                    VALUES (@ParishId, @Receipt, @Today, @OMember, @CustomerName, @OSub, NULL, 0, 0, @ORate, @OTax, @OTotal,
                            @Paid, @Paid - @OTotal, @OCurrency, 1, @Note, @IdempotencyKey, @UserId, @Now, @OrderId);

                    SET @OutSaleId = SCOPE_IDENTITY();

                    INSERT INTO Parish.StoreSaleLine (SaleId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, DiscountAmount, TaxAmount, LineTotal)
                    SELECT @OutSaleId, @ParishId, ol.ItemId, ol.ItemName, ol.ItemCode, ol.Quantity, ol.UnitPrice, ol.LineSubtotal, 0, ol.TaxAmount, ol.LineTotal
                    FROM Parish.StoreOrderLine AS ol
                    WHERE ol.OrderId = @OrderId
                    ORDER BY ol.Id;

                    INSERT INTO Parish.StoreSalePayment (SaleId, ParishId, Method, Amount, Reference)
                    SELECT @OutSaleId, @ParishId, p.Method, p.Amount, NULLIF(LTRIM(RTRIM(p.Reference)), N'')
                    FROM @Payments AS p;

                    -- the Sale movements, set-based: the physical quantity of every item goes down and its reservation is released, one movement and one history row per item
                    DECLARE @Moved TABLE (ItemId int NOT NULL PRIMARY KEY, QuantityBefore int NOT NULL, QuantityAfter int NOT NULL);

                    UPDATE i
                    SET Quantity = i.Quantity - c.Qty,
                        ReservedQuantity = CASE WHEN i.ReservedQuantity > ISNULL(r.Qty, 0) THEN i.ReservedQuantity - ISNULL(r.Qty, 0) ELSE 0 END,
                        QuantityUpdatedAt = @Now, UpdatedBy = @UserId, UpdatedAt = @Now
                    OUTPUT inserted.Id, deleted.Quantity, inserted.Quantity INTO @Moved (ItemId, QuantityBefore, QuantityAfter)
                    FROM Parish.StoreItem AS i
                    INNER JOIN @Calc AS c ON c.ItemId = i.Id
                    LEFT JOIN (SELECT rv.ItemId, SUM(rv.Quantity) AS Qty FROM Parish.StoreReservation AS rv WHERE rv.OrderId = @OrderId AND rv.Status = 1 GROUP BY rv.ItemId) AS r ON r.ItemId = i.Id
                    WHERE i.ParishId = @ParishId;

                    INSERT INTO Parish.StoreStockMovement (ParishId, ItemId, MovementType, QuantityChange, QuantityBefore, QuantityAfter, Reference, MovementDate, CreatedBy, CreatedAt)
                    SELECT @ParishId, m.ItemId, 6, m.QuantityAfter - m.QuantityBefore, m.QuantityBefore, m.QuantityAfter, @Receipt, @Today, @UserId, @Now
                    FROM @Moved AS m;

                    INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
                    SELECT @ParishId, m.ItemId, N'Quantity', CAST(m.QuantityBefore AS nvarchar(20)), CAST(m.QuantityAfter AS nvarchar(20)), LEFT(N'Sale: ' + @Receipt, 100), @UserId, @Now
                    FROM @Moved AS m;

                    UPDATE Parish.StoreReservation SET Status = 3, ClosedAt = @Now WHERE OrderId = @OrderId AND Status = 1;

                    UPDATE Parish.StoreOrder SET Status = 5, SaleId = @OutSaleId, UpdatedAt = @Now, UpdatedBy = @UserId WHERE Id = @OrderId;

                    INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                    VALUES (@OrderId, @ParishId, @OStatus, 5, ISNULL(@Note, N'Collected And Paid'), @UserId, @Now);

                    SELECT @Res = 1, @OutTotal = @OTotal, @OutChange = @Paid - @OTotal;
                END;

                -- A refusal is decided before the first write, so ending the transaction is a commit in both cases (and releases the locks); a failure after the first write is an error: the CATCH
                -- below rolls back.
                IF @Own = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @Own = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreOrderCompleteSave;
                THROW;
            END CATCH;
        END;

        SELECT @Res AS Result, CASE WHEN @Res = 1 THEN @OrderId END AS OrderId, CASE WHEN @Res = 1 THEN @OutSaleId END AS SaleId, CASE WHEN @Res = 1 THEN @Receipt END AS ReceiptNumber,
               CASE WHEN @Res = 1 THEN @OutTotal END AS Total, CASE WHEN @Res = 1 THEN @OutChange END AS ChangeDue, @Replay AS Replayed, CASE WHEN @Res = -34 THEN @FailItem END AS FailedItemId,
               CASE WHEN @Res = 1 THEN @OMember END AS MemberId, CASE WHEN @Res = 1 THEN (SELECT UserId FROM Parish.Member WHERE Id = @OMember) END AS MemberUserId,
               CASE WHEN @Res = 1 THEN @ONumber END AS OrderNumber;
    END
    ELSE IF @ActionId = 6   -- cancel an order (any open status; the reason is required)
    BEGIN
        DECLARE @CnRes int = 0, @CnNumber nvarchar(30), @CnMember int, @CnStatus tinyint, @CnOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        IF @Reason IS NULL
            SET @CnRes = -13;
        ELSE
        BEGIN
            BEGIN TRY
                IF @CnOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreOrderOfficeCancelSave;

                SELECT @CnStatus = Status, @CnNumber = OrderNumber, @CnMember = MemberId
                FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @OrderId AND ParishId = @ParishId;

                IF @CnStatus IS NULL
                    SET @CnRes = 0;
                ELSE IF @CnStatus = 6
                    SET @CnRes = -38;
                ELSE IF @CnStatus = 5
                    SET @CnRes = -36;
                ELSE
                BEGIN
                    DECLARE @Orders6 Parish.StoreOrderIdType;
                    INSERT INTO @Orders6 (OrderId) VALUES (@OrderId);
                    EXEC Parish.usp_StoreOrder_Release @Orders = @Orders6, @Source = 2, @Reason = @Reason, @Note = N'Cancelled By The Office', @UserId = @UserId;
                    SET @CnRes = 1;
                END;

                IF @CnOwn = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @CnOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreOrderOfficeCancelSave;
                THROW;
            END CATCH;
        END;

        SELECT @CnRes AS Result, CASE WHEN @CnRes = 1 THEN @OrderId END AS OrderId, CASE WHEN @CnRes = 1 THEN @CnNumber END AS OrderNumber, CASE WHEN @CnRes = 1 THEN @CnMember END AS MemberId,
               CASE WHEN @CnRes = 1 THEN (SELECT UserId FROM Parish.Member WHERE Id = @CnMember) END AS MemberUserId;
    END
    ELSE IF @ActionId = 7   -- extend the hold of an open order
    BEGIN
        DECLARE @ExRes int = 0, @ExNumber7 nvarchar(30), @ExMember7 int, @ExStatus tinyint, @ExOldExpires datetime2(3), @ExNewExpires datetime2(3), @ExOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        IF @Hours IS NULL OR @Hours < 1 OR @Hours > 720
            SET @ExRes = -11;
        ELSE
        BEGIN
            BEGIN TRY
                IF @ExOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreOrderExtendSave;

                SELECT @ExStatus = Status, @ExNumber7 = OrderNumber, @ExMember7 = MemberId, @ExOldExpires = ExpiresAt
                FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @OrderId AND ParishId = @ParishId;

                IF @ExStatus IS NULL
                    SET @ExRes = 0;
                ELSE IF @ExStatus = 6
                    SET @ExRes = -38;
                ELSE IF @ExStatus = 5
                    SET @ExRes = -36;
                ELSE
                BEGIN
                    SET @ExNewExpires = DATEADD(HOUR, @Hours, CASE WHEN @ExOldExpires > @Now THEN @ExOldExpires ELSE @Now END);

                    UPDATE Parish.StoreOrder SET ExpiresAt = @ExNewExpires, UpdatedAt = @Now, UpdatedBy = @UserId WHERE Id = @OrderId;
                    UPDATE Parish.StoreReservation SET ExpiresAt = @ExNewExpires WHERE OrderId = @OrderId AND Status = 1;

                    INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                    VALUES (@OrderId, @ParishId, @ExStatus, @ExStatus, ISNULL(@Note, N'Hold Extended By ' + CAST(@Hours AS nvarchar(10)) + N' Hours'), @UserId, @Now);

                    SET @ExRes = 1;
                END;

                IF @ExOwn = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @ExOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreOrderExtendSave;
                THROW;
            END CATCH;
        END;

        SELECT @ExRes AS Result, CASE WHEN @ExRes = 1 THEN @ExNewExpires END AS ExpiresAt, CASE WHEN @ExRes = 1 THEN @OrderId END AS OrderId, CASE WHEN @ExRes = 1 THEN @ExNumber7 END AS OrderNumber,
               CASE WHEN @ExRes = 1 THEN @ExMember7 END AS MemberId, CASE WHEN @ExRes = 1 THEN (SELECT UserId FROM Parish.Member WHERE Id = @ExMember7) END AS MemberUserId;
    END
    ELSE IF @ActionId = 8   -- get the order settings (the defaults when the parish has none)
    BEGIN
        SELECT CAST(ISNULL(os.OrderingEnabled, 0) AS bit) AS OrderingEnabled, ISNULL(os.ReservationHours, 48) AS ReservationHours, ISNULL(os.MaxOpenOrdersPerMember, 5) AS MaxOpenOrdersPerMember,
               ISNULL(os.MaxLinesPerOrder, 30) AS MaxLinesPerOrder, os.PickupInstructions, os.UpdatedAt
        FROM (SELECT 1 AS One) AS o
        LEFT JOIN Parish.StoreOrderSetting AS os ON os.ParishId = @ParishId;
    END
    ELSE IF @ActionId = 9   -- save the order settings
    BEGIN
        DECLARE @SetRes int = 0;

        SET @PickupInstructions = NULLIF(LTRIM(RTRIM(@PickupInstructions)), N'');

        IF @OrderingEnabled IS NULL OR @ReservationHours IS NULL OR @ReservationHours NOT BETWEEN 1 AND 720 OR @MaxOpenOrdersPerMember IS NULL OR @MaxOpenOrdersPerMember NOT BETWEEN 1 AND 50
           OR @MaxLinesPerOrder IS NULL OR @MaxLinesPerOrder NOT BETWEEN 1 AND 100 OR LEN(@PickupInstructions) > 500
            SET @SetRes = -11;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
            SET @SetRes = 0;
        ELSE
        BEGIN
            UPDATE Parish.StoreOrderSetting
            SET OrderingEnabled = @OrderingEnabled, ReservationHours = @ReservationHours, MaxOpenOrdersPerMember = @MaxOpenOrdersPerMember, MaxLinesPerOrder = @MaxLinesPerOrder,
                PickupInstructions = @PickupInstructions, UpdatedBy = @UserId, UpdatedAt = @Now
            WHERE ParishId = @ParishId;

            IF @@ROWCOUNT = 0
                INSERT INTO Parish.StoreOrderSetting (ParishId, OrderingEnabled, ReservationHours, MaxOpenOrdersPerMember, MaxLinesPerOrder, PickupInstructions, UpdatedBy, UpdatedAt)
                VALUES (@ParishId, @OrderingEnabled, @ReservationHours, @MaxOpenOrdersPerMember, @MaxLinesPerOrder, @PickupInstructions, @UserId, @Now);

            SET @SetRes = 1;
        END;

        SELECT @SetRes AS Result;
    END
    ELSE IF @ActionId = 10  -- expire the orders (the job): every parish when @ParishId is NULL
    BEGIN
        DECLARE @Limit int = CASE WHEN @Batch IS NULL OR @Batch < 1 THEN 200 WHEN @Batch > 1000 THEN 1000 ELSE @Batch END;
        DECLARE @JobOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
        DECLARE @Out TABLE (OrderId bigint NOT NULL PRIMARY KEY, ParishId int NOT NULL, MemberId int NOT NULL, MemberUserId int NULL, OrderNumber nvarchar(30) NOT NULL);

        BEGIN TRY
            IF @JobOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreOrderExpireSave;

            DECLARE @Due Parish.StoreOrderIdType;

            -- READPAST skips the orders another instance of the job holds, so two instances never expire the same order
            INSERT INTO @Due (OrderId)
            SELECT TOP (@Limit) o.Id
            FROM Parish.StoreOrder AS o WITH (UPDLOCK, READPAST)
            WHERE o.Status IN (1, 2, 3, 4) AND o.ExpiresAt <= @Now AND (@ParishId IS NULL OR o.ParishId = @ParishId)
            ORDER BY o.ExpiresAt, o.Id;

            INSERT INTO @Out (OrderId, ParishId, MemberId, MemberUserId, OrderNumber)
            SELECT o.Id, o.ParishId, o.MemberId, m.UserId, o.OrderNumber
            FROM @Due AS d
            INNER JOIN Parish.StoreOrder AS o ON o.Id = d.OrderId
            INNER JOIN Parish.Member AS m ON m.Id = o.MemberId;

            IF EXISTS (SELECT 1 FROM @Due)
                EXEC Parish.usp_StoreOrder_Release @Orders = @Due, @Source = 3, @Reason = N'The Reservation Expired', @Note = N'Reservation Expired', @UserId = NULL;

            IF @JobOwn = 1 COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @JobOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreOrderExpireSave;
            THROW;
        END CATCH;

        SELECT COUNT(1) AS Expired FROM @Out;

        SELECT OrderId, ParishId, MemberId, MemberUserId, OrderNumber FROM @Out ORDER BY OrderId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
