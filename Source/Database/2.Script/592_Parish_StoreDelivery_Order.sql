-- Virtual Store v5, phase E: delivery for the office orders (Doc/Backend/VirtualStorePhaseE.md). Depends on 583 to 588. Safe to run more than once (CREATE OR ALTER). Run with sqlcmd -I.
-- Parish.usp_StoreOrder_Manage is the one of script 586 with these changes only (every other line is copied unchanged; Parish.usp_StoreOrder_Release of 585 is unchanged: it closes the statuses 1 to 4 only,
-- and the expiry job (action 10) and the open order counts (statuses 1 to 4) ignore an order from Shipped on):
--   the status names 7 to 11 (Shipped, Out For Delivery, Delivered, Delivery Failed, Returned To Parish) in the list, the order and its history.
--   action 1 list    FulfilmentType, DeliveryFee, City and Zip are added at the end (City and Zip are NULL for a pickup order); the full address is only in usp_StoreDelivery_Manage action 6.
--   action 2 get     the header also answers DeliveryFee, City and Zip at the end (FulfilmentType was already there).
--   action 3 cards   ShippedCount, OutForDeliveryCount, DeliveredCount, DeliveryFailedCount and ReturnedCount are added at the end (both fulfilment types; OpenCount still counts 1 to 4).
--   action 4 and 5   a delivery order is refused with -41 (it is moved by usp_StoreDelivery_Manage); action 6 (cancel) and action 7 (extend) refuse an order from Shipped on with -36.
--   action 8 and 9   the order settings also answer / save the delivery setting: DeliveryEnabled, AllowCashOnDelivery, DeliveryNote (new parameters, all optional: a NULL @DeliveryEnabled leaves the
--                    delivery setting as it is; when it is given, @AllowCashOnDelivery is required (-11) and @DeliveryNote (500) may be NULL to clear it).
-- Result -41: the order is a delivery order and the step is a pickup step.
-- Check: Source/Tests/Database/Parish/virtual-store/db-test-588-delivery.sql, db-test-583-orders.sql and db-test-586-security.sql.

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
    @SortDescending         bit           = 0,
    @DeliveryEnabled        bit           = NULL,
    @AllowCashOnDelivery    bit           = NULL,
    @DeliveryNote           nvarchar(500) = NULL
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

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish') AS StatusName, o.MemberId,
               LEFT(m.FirstName + N' ' + m.LastName, 150) AS MemberName, o.Total, o.Currency, ISNULL(lc.UnitCount, 0) AS UnitCount, o.ExpiresAt, o.CreatedAt, o.UpdatedAt,
               o.FulfilmentType, o.DeliveryFee, d.City, d.Zip
        FROM @Page1 AS p
        INNER JOIN Parish.StoreOrder AS o ON o.Id = p.OrderId
        INNER JOIN Parish.Member AS m ON m.Id = o.MemberId
        LEFT JOIN Parish.StoreDelivery AS d ON d.OrderId = o.Id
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

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish') AS StatusName, o.FulfilmentType,
               o.MemberId, LEFT(m.FirstName + N' ' + m.LastName, 150) AS MemberName, m.Mobile AS MemberPhone, m.Email AS MemberEmail,
               o.Subtotal, o.TaxRate, o.TaxAmount, o.Total, o.Currency, o.Notes, o.ExpiresAt, o.CancelReason, o.CancelSource, o.SaleId, sa.ReceiptNumber, o.CreatedAt, o.UpdatedAt,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS UpdatedByName,
               o.DeliveryFee, d.City, d.Zip
        FROM Parish.StoreOrder AS o
        INNER JOIN Parish.Member AS m ON m.Id = o.MemberId
        LEFT JOIN Parish.StoreSale AS sa ON sa.Id = o.SaleId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = o.UpdatedBy
        LEFT JOIN Parish.StoreDelivery AS d ON d.OrderId = o.Id
        WHERE o.Id = @GetId;

        SELECT l.Id AS OrderLineId, l.ItemId, l.ItemName, l.ItemCode, l.Quantity, l.UnitPrice, l.LineSubtotal, l.TaxAmount, l.LineTotal
        FROM Parish.StoreOrderLine AS l
        WHERE l.OrderId = @GetId
        ORDER BY l.Id;

        SELECT h.Id AS HistoryId, h.FromStatus, h.ToStatus, CHOOSE(h.ToStatus, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish') AS ToStatusName, h.Note, h.ChangedBy,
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
               (SELECT COUNT(1) FROM Parish.StoreOrder AS x WHERE x.ParishId = @ParishId AND x.Status IN (1, 2, 3, 4) AND x.ExpiresAt <= DATEADD(HOUR, 24, @Now)) AS ExpiringSoonCount,
               ISNULL(MAX(CASE WHEN g.Status = 7 THEN g.Cnt END), 0) AS ShippedCount, ISNULL(MAX(CASE WHEN g.Status = 8 THEN g.Cnt END), 0) AS OutForDeliveryCount,
               ISNULL(MAX(CASE WHEN g.Status = 9 THEN g.Cnt END), 0) AS DeliveredCount, ISNULL(MAX(CASE WHEN g.Status = 10 THEN g.Cnt END), 0) AS DeliveryFailedCount,
               ISNULL(MAX(CASE WHEN g.Status = 11 THEN g.Cnt END), 0) AS ReturnedCount
        FROM (SELECT o.Status, COUNT(1) AS Cnt FROM Parish.StoreOrder AS o WHERE o.ParishId = @ParishId GROUP BY o.Status) AS g;
    END
    ELSE IF @ActionId = 4   -- change the status (forward only)
    BEGIN
        DECLARE @StRes int = 0, @StNumber nvarchar(30), @StMember int, @StStatus tinyint, @StFul tinyint, @StExpires datetime2(3), @StOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        IF @ToStatus IS NULL OR @ToStatus NOT IN (2, 3, 4)
            SET @StRes = -11;
        ELSE
        BEGIN
            BEGIN TRY
                IF @StOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreOrderStatusSave;

                SELECT @StStatus = Status, @StFul = FulfilmentType, @StNumber = OrderNumber, @StMember = MemberId, @StExpires = ExpiresAt
                FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @OrderId AND ParishId = @ParishId;

                IF @StStatus IS NULL
                    SET @StRes = 0;
                ELSE IF @StFul = 2
                    SET @StRes = -41;   -- a delivery order moves only through usp_StoreDelivery_Manage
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
        DECLARE @OStatus tinyint, @OFul tinyint, @OMember int, @ONumber nvarchar(30), @OSub decimal(18, 2), @ORate decimal(5, 2), @OTax decimal(18, 2), @OTotal decimal(18, 2), @OCurrency nvarchar(3), @OExpires datetime2(3);
        DECLARE @ExSaleId bigint, @ExOrder bigint, @ExReceipt nvarchar(30), @ExTotal decimal(18, 2), @ExChange decimal(18, 2);

        SELECT @OStatus = Status, @OFul = FulfilmentType, @OMember = MemberId, @ONumber = OrderNumber, @OSub = Subtotal, @ORate = TaxRate, @OTax = TaxAmount, @OTotal = Total, @OCurrency = Currency, @OExpires = ExpiresAt
        FROM Parish.StoreOrder
        WHERE Id = @OrderId AND ParishId = @ParishId;

        IF @IdempotencyKey IS NOT NULL
            SELECT @ExSaleId = Id, @ExOrder = OrderId, @ExReceipt = ReceiptNumber, @ExTotal = Total, @ExChange = ChangeDue
            FROM Parish.StoreSale
            WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

        IF @OStatus IS NULL
            SET @Res = 0;
        ELSE IF @OFul = 2
            SET @Res = -41;   -- a delivery order is completed by the Delivered step of usp_StoreDelivery_Manage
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
        ELSE IF EXISTS (SELECT 1 FROM @Payments WHERE Parish.fn_StoreLooksLikeCardNumber(Reference) = 1)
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
                ELSE IF @CnStatus IN (5, 7, 8, 9, 10, 11)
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
                ELSE IF @ExStatus IN (5, 7, 8, 9, 10, 11)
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
               ISNULL(os.MaxLinesPerOrder, 30) AS MaxLinesPerOrder, os.PickupInstructions, os.UpdatedAt,
               CAST(ISNULL(dl.DeliveryEnabled, 0) AS bit) AS DeliveryEnabled, CAST(ISNULL(dl.AllowCashOnDelivery, 0) AS bit) AS AllowCashOnDelivery, dl.DeliveryNote
        FROM (SELECT 1 AS One) AS o
        LEFT JOIN Parish.StoreOrderSetting AS os ON os.ParishId = @ParishId
        LEFT JOIN Parish.StoreDeliverySetting AS dl ON dl.ParishId = @ParishId;
    END
    ELSE IF @ActionId = 9   -- save the order settings
    BEGIN
        DECLARE @SetRes int = 0;

        SET @PickupInstructions = NULLIF(LTRIM(RTRIM(@PickupInstructions)), N'');
        SET @DeliveryNote = NULLIF(LTRIM(RTRIM(@DeliveryNote)), N'');

        IF @OrderingEnabled IS NULL OR @ReservationHours IS NULL OR @ReservationHours NOT BETWEEN 1 AND 720 OR @MaxOpenOrdersPerMember IS NULL OR @MaxOpenOrdersPerMember NOT BETWEEN 1 AND 50
           OR @MaxLinesPerOrder IS NULL OR @MaxLinesPerOrder NOT BETWEEN 1 AND 100 OR LEN(@PickupInstructions) > 500
           OR (@DeliveryEnabled IS NOT NULL AND @AllowCashOnDelivery IS NULL) OR LEN(@DeliveryNote) > 500
            SET @SetRes = -11;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
            SET @SetRes = 0;
        ELSE
        BEGIN
            DECLARE @SetOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
            IF @SetOwn = 1 BEGIN TRANSACTION;

            UPDATE Parish.StoreOrderSetting
            SET OrderingEnabled = @OrderingEnabled, ReservationHours = @ReservationHours, MaxOpenOrdersPerMember = @MaxOpenOrdersPerMember, MaxLinesPerOrder = @MaxLinesPerOrder,
                PickupInstructions = @PickupInstructions, UpdatedBy = @UserId, UpdatedAt = @Now
            WHERE ParishId = @ParishId;

            IF @@ROWCOUNT = 0
                INSERT INTO Parish.StoreOrderSetting (ParishId, OrderingEnabled, ReservationHours, MaxOpenOrdersPerMember, MaxLinesPerOrder, PickupInstructions, UpdatedBy, UpdatedAt)
                VALUES (@ParishId, @OrderingEnabled, @ReservationHours, @MaxOpenOrdersPerMember, @MaxLinesPerOrder, @PickupInstructions, @UserId, @Now);

            -- the delivery setting is saved with the order settings (right 118); a NULL @DeliveryEnabled leaves it as it is
            IF @DeliveryEnabled IS NOT NULL
            BEGIN
                UPDATE Parish.StoreDeliverySetting
                SET DeliveryEnabled = @DeliveryEnabled, AllowCashOnDelivery = @AllowCashOnDelivery, DeliveryNote = @DeliveryNote, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE ParishId = @ParishId;

                IF @@ROWCOUNT = 0
                    INSERT INTO Parish.StoreDeliverySetting (ParishId, DeliveryEnabled, AllowCashOnDelivery, DeliveryNote, UpdatedBy, UpdatedAt)
                    VALUES (@ParishId, @DeliveryEnabled, @AllowCashOnDelivery, @DeliveryNote, @UserId, @Now);
            END;

            IF @SetOwn = 1 COMMIT TRANSACTION;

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
