-- Virtual Store v5, phase D: online card payment, the shop and the office orders (Doc/Backend/VirtualStorePhaseD.md, "As built (database)"). Depends on 583 to 595. Safe to run more than once (CREATE OR ALTER).
-- Run with sqlcmd -I. Three procedures are re-created as the latest definitions (usp_StoreShop_Manage of 593, usp_StoreOrder_Manage of 592, usp_StoreOrder_Release of 585) with these changes only; every
-- other line is copied unchanged. The result sets that existing readers load into fixed tables (shop 1 options, shop 5 place order, order 3 cards, the single-row write answers) keep their columns exactly.
--
--   The order status 12 Awaiting Payment (name in every list, order and history; the delivery history accepts 12). An unpaid online order holds stock for PaymentHoldMinutes (not ReservationHours).
--   Parish.usp_StoreOrder_Release   also closes the status 12 and closes the open attempts of the closed orders (Cancelled for a member or office cancel, Expired for the job: a Processing attempt only
--                                   expires); a PAID order cancelled by the member or the office gets a full refund request (kind 1) in the same transaction (the gateway call is made by the service after the commit).
--   Parish.usp_StoreShop_Manage
--     @PaymentMode (new, optional, NULL = 1 Pay At Handover; 2 Pay Online). 5 place: mode 2 needs a ready account and the setting on (-47), the order is saved with status 12, PaymentStatus 1 and the hold of
--                 PaymentHoldMinutes; a replay needs the same payment mode (else -29); paying at hand-over is -45 when it is not allowed (cash on delivery off for a delivery order, AllowPayAtPickup off for a
--                 pickup order); the open-orders limit counts the status 12 too. 6 my orders: PaymentMode, PaymentStatus, PaidAt at the end; ExpiresAt is NULL for a paid order (no hold). 7 my order: ExpiresAt NULL
--                 for a paid order; the header ends with the payment block PaymentMode, PaymentStatus, PaidAt, HoldEndsAt, CanRetry, AttemptCount, RefundPending; the history shows Paid Online and Paid After
--                 Expiry. 8 cancel my order: also the status 12 (a paid order is refunded). 12 fee for a ZIP: -45 only when paying online is not possible either.
--     14 (new) the payment options of the caller: one row OnlinePaymentAvailable, AllowPayAtPickup, PaymentHoldMinutes (action 1 keeps its columns).
--   Parish.usp_StoreOrder_Manage
--     1 list and 2 get: PaymentMode, PaymentStatus, PaidAt, PaidAmount at the end (2 also RefundedAmount, RefundPending, AttemptCount, PaymentAttemptId); ExpiresAt is NULL for a paid order.
--     4 change status: -48 for an order awaiting payment. 5 complete: an order paid online (PaymentMode 2, PaymentStatus 2 or 3) takes NO payment form (a form is refused -29), builds one Card payment of the
--       attempt (Amount = the order total, AttemptId, Reference = the gateway reference when it is at most 50 characters and passes fn_StoreLooksLikeCardNumber, else the PA- payment number), then creates the
--       sale exactly as before; an order awaiting payment or refunded is -48, an attempt whose amount is not the order total is -50; a repeat of the same key answers the replay. 7 extend: -36 for a paid order
--       and for the status 12. 10 expire: also the status 12, but an order with an attempt Processing (last change within 60 minutes) is skipped.
--   Result codes: -47 online payment is not enabled or the parish cannot take payment, -48 the order is not paid, -50 the attempt amount is not the order total.

-- The delivery history accepts the status 12 (a delivery order is placed awaiting payment, then paid).
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreDeliveryHistory_Status' AND parent_object_id = OBJECT_ID(N'Parish.StoreDeliveryHistory') AND definition NOT LIKE N'%(12)%')
    ALTER TABLE Parish.StoreDeliveryHistory DROP CONSTRAINT CK_StoreDeliveryHistory_Status;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreDeliveryHistory_Status' AND parent_object_id = OBJECT_ID(N'Parish.StoreDeliveryHistory'))
    ALTER TABLE Parish.StoreDeliveryHistory ADD CONSTRAINT CK_StoreDeliveryHistory_Status CHECK (ToStatus BETWEEN 1 AND 12 AND (FromStatus IS NULL OR FromStatus BETWEEN 1 AND 12));
GO

-- Parish.usp_StoreOrder_Release: cancels the open orders of @Orders (New, Confirmed, Packed, Ready For Pickup or Awaiting Payment) and frees their reservations. @Source: 1 Member, 2 Office, 3 Expired.
-- The caller owns the transaction and has locked the order rows (the attempt rows are locked here, after the order rows). One history row per order.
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
    DECLARE @Closed TABLE (OrderId bigint NOT NULL PRIMARY KEY, ParishId int NOT NULL, FromStatus tinyint NOT NULL, PaymentStatus tinyint NOT NULL);

    UPDATE o
    SET Status = 6, CancelSource = @Source, CancelReason = @Reason, UpdatedAt = @Now, UpdatedBy = @UserId
    OUTPUT inserted.Id, inserted.ParishId, deleted.Status, deleted.PaymentStatus INTO @Closed (OrderId, ParishId, FromStatus, PaymentStatus)
    FROM Parish.StoreOrder AS o
    INNER JOIN @Orders AS r ON r.OrderId = o.Id
    WHERE o.Status IN (1, 2, 3, 4, 12);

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

    -- the open payment attempts of the closed orders: a member or office cancel cancels the pages that were never used (a Processing attempt is left: its money may still arrive and is then a late
    -- payment); the expiry job expires them all. No money moves for an unpaid order.
    DECLARE @ClosedAttempts TABLE (AttemptId int NOT NULL PRIMARY KEY, ParishId int NOT NULL, FromStatus tinyint NOT NULL, ToStatus tinyint NOT NULL);

    UPDATE a
    SET Status = CASE WHEN @Source = 3 THEN 7 ELSE 6 END, UpdatedAt = @Now
    OUTPUT inserted.Id, inserted.ParishId, deleted.Status, inserted.Status INTO @ClosedAttempts (AttemptId, ParishId, FromStatus, ToStatus)
    FROM Parish.StorePaymentAttempt AS a
    INNER JOIN @Closed AS c ON c.OrderId = a.OrderId
    WHERE a.Status IN (1, 2) OR (@Source = 3 AND a.Status = 3);

    INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
    SELECT x.ParishId, x.AttemptId, NULL, x.FromStatus, x.ToStatus, CASE WHEN x.ToStatus = 7 THEN N'Order Expired Before Payment' ELSE N'Order Cancelled Before Payment' END, @UserId, @Now
    FROM @ClosedAttempts AS x;

    -- an order that was PAID online and is cancelled by the member or the office: a full refund of what is left to refund (kind 1) is requested at once, in this transaction
    IF @Source IN (1, 2) AND EXISTS (SELECT 1 FROM @Closed WHERE PaymentStatus IN (2, 3))
    BEGIN
        DECLARE @PaidOrders TABLE (OrderId bigint NOT NULL PRIMARY KEY);
        DECLARE @OneOrder bigint, @OneAttempt int, @RefundId bigint, @RefundResult int, @RefundReplay bit, @RefundKey nvarchar(64), @RefundReason nvarchar(250) = ISNULL(@Reason, N'Order Cancelled');

        INSERT INTO @PaidOrders (OrderId) SELECT OrderId FROM @Closed WHERE PaymentStatus IN (2, 3);

        WHILE EXISTS (SELECT 1 FROM @PaidOrders)
        BEGIN
            SELECT TOP (1) @OneOrder = OrderId FROM @PaidOrders ORDER BY OrderId;
            SET @OneAttempt = NULL;

            SELECT TOP (1) @OneAttempt = a.Id FROM Parish.StorePaymentAttempt AS a WHERE a.OrderId = @OneOrder AND a.IsExtra = 0 AND a.Status IN (4, 9) ORDER BY a.Id;

            IF @OneAttempt IS NOT NULL
            BEGIN
                SET @RefundKey = N'CANCEL-' + CAST(@OneOrder AS nvarchar(20));
                EXEC Parish.usp_StorePayment_RefundCreate @AttemptId = @OneAttempt, @ReturnId = NULL, @Kind = 1, @Amount = NULL, @Reason = @RefundReason, @ApprovedBy = @UserId,
                     @IdempotencyKey = @RefundKey, @ManualOnly = 0, @RefundId = @RefundId OUTPUT, @Result = @RefundResult OUTPUT, @Replayed = @RefundReplay OUTPUT;
            END;

            DELETE FROM @PaidOrders WHERE OrderId = @OneOrder;
        END;
    END;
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
    @Instructions    nvarchar(300) = NULL,
    @PaymentMode     tinyint       = NULL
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

    -- the online payment rules of the parish (an inline function: the account is ready, the setting is on, the store and ordering are on), read once for every action
    DECLARE @CanPay bit, @AllowPickupPay bit, @HoldMinutes int;
    SELECT @CanPay = CanPay, @AllowPickupPay = AllowPayAtPickup, @HoldMinutes = PaymentHoldMinutes FROM Parish.fn_StorePaymentCanPay(@ParishId);

    IF @ActionId = 1        -- shop options of the caller
    BEGIN
        SELECT @Enabled AS OrderingEnabled, CAST(CASE WHEN @MemberId IS NULL THEN 0 ELSE 1 END AS bit) AS HasMemberProfile, @Hours AS ReservationHours, @Pickup AS PickupInstructions,
               @MaxOpen AS MaxOpenOrders, @MaxLines AS MaxLinesPerOrder, @TaxRate AS TaxRate, @Currency AS Currency, @StoreName AS StoreName,
               (SELECT COUNT(1) FROM Parish.StoreCartLine AS cl WHERE cl.MemberId = @MemberId AND cl.ParishId = @ParishId) AS CartLineCount,
               (SELECT COUNT(1) FROM Parish.StoreOrder AS o WHERE o.MemberId = @MemberId AND o.ParishId = @ParishId AND o.Status IN (1, 2, 3, 4, 12)) AS OpenOrders,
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
        DECLARE @ExistId bigint, @ExMember int, @ExNotes nvarchar(500), @ExNumber nvarchar(30), @ExTotal decimal(18, 2), @ExExpires datetime2(3), @ExFul tinyint, @ExRecip nvarchar(100), @ExLine1 nvarchar(120), @ExZip nvarchar(10);
        DECLARE @Fulfil tinyint = ISNULL(@FulfilmentType, 1), @DZoneId int, @DZoneFee decimal(10, 2), @DZoneFree decimal(10, 2), @DFee decimal(10, 2) = 0, @AddrOk bit = 0, @LockedZone int;
        DECLARE @Mode tinyint = ISNULL(@PaymentMode, 1), @ExMode tinyint;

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
            SELECT @ExistId = o.Id, @ExMember = o.MemberId, @ExNotes = o.Notes, @ExNumber = o.OrderNumber, @ExTotal = o.Total, @ExExpires = o.ExpiresAt, @ExFul = o.FulfilmentType,
                   @ExRecip = d.RecipientName, @ExLine1 = d.AddressLine1, @ExZip = d.Zip, @ExMode = o.PaymentMode
            FROM Parish.StoreOrder AS o
            LEFT JOIN Parish.StoreDelivery AS d ON d.OrderId = o.Id
            WHERE o.ParishId = @ParishId AND o.IdempotencyKey = @IdempotencyKey;

        IF @Enabled = 0
            SET @Res = -31;
        ELSE IF @MemberId IS NULL
            SET @Res = -32;
        ELSE IF @ExistId IS NOT NULL
        BEGIN
            -- the same key from the same member with the same note, fulfilment type and (delivery) address is a repeat of the first submission (the cart was emptied by it); anything else is refused
            IF @ExMember = @MemberId AND ISNULL(@ExNotes, N'') = ISNULL(@Notes, N'') AND @ExFul = @Fulfil AND @ExMode = @Mode
               AND (@Fulfil = 1 OR (ISNULL(@ExRecip, N'') = ISNULL(@RecipientName, N'') AND ISNULL(@ExLine1, N'') = ISNULL(@AddressLine1, N'') AND ISNULL(@ExZip, N'') = ISNULL(@Zip, N'')))
                SELECT @Res = 1, @Replay = 1, @NewOrderId = @ExistId, @OrderNumber = @ExNumber, @OutTotal = @ExTotal, @OutExpires = @ExExpires;
            ELSE
                SET @Res = -29;
        END
        ELSE IF @Fulfil NOT IN (1, 2) OR @Mode NOT IN (1, 2)
            SET @Res = -11;
        ELSE IF @Fulfil = 2 AND @DeliveryEnabled = 0
            SET @Res = -39;
        ELSE IF @Mode = 2 AND @CanPay = 0
            SET @Res = -47;   -- online payment is not enabled, or the parish has no ready merchant account
        ELSE IF @Mode = 1 AND ((@Fulfil = 2 AND @CashOnDelivery = 0) OR (@Fulfil = 1 AND @AllowPickupPay = 0))
            SET @Res = -45;   -- paying at hand-over (cash on delivery, pay at pickup) is not allowed: the order must be paid online
        ELSE IF @Fulfil = 2 AND @AddrOk = 0
            SET @Res = -11;
        ELSE IF @Fulfil = 2 AND @DZoneId IS NULL
            SET @Res = -40;
        ELSE IF (SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @MemberId AND ParishId = @ParishId) NOT BETWEEN 1 AND @MaxLines
            SET @Res = -33;
        ELSE IF (SELECT COUNT(1) FROM Parish.StoreOrder WHERE MemberId = @MemberId AND ParishId = @ParishId AND Status IN (1, 2, 3, 4, 12)) >= @MaxOpen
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
                    SELECT @ExistId = o.Id, @ExMember = o.MemberId, @ExNotes = o.Notes, @ExNumber = o.OrderNumber, @ExTotal = o.Total, @ExExpires = o.ExpiresAt, @ExFul = o.FulfilmentType,
                           @ExRecip = d.RecipientName, @ExLine1 = d.AddressLine1, @ExZip = d.Zip, @ExMode = o.PaymentMode
                    FROM Parish.StoreOrder AS o
                    LEFT JOIN Parish.StoreDelivery AS d ON d.OrderId = o.Id
                    WHERE o.ParishId = @ParishId AND o.IdempotencyKey = @IdempotencyKey;

                IF @ExistId IS NOT NULL
                BEGIN
                    IF @ExMember = @MemberId AND ISNULL(@ExNotes, N'') = ISNULL(@Notes, N'') AND @ExFul = @Fulfil AND @ExMode = @Mode
                       AND (@Fulfil = 1 OR (ISNULL(@ExRecip, N'') = ISNULL(@RecipientName, N'') AND ISNULL(@ExLine1, N'') = ISNULL(@AddressLine1, N'') AND ISNULL(@ExZip, N'') = ISNULL(@Zip, N'')))
                        SELECT @Res = 1, @Replay = 1, @NewOrderId = @ExistId, @OrderNumber = @ExNumber, @OutTotal = @ExTotal, @OutExpires = @ExExpires;
                    ELSE
                        SET @Res = -29;
                END
                ELSE IF (SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @MemberId AND ParishId = @ParishId) NOT BETWEEN 1 AND @MaxLines
                    SET @Res = -33;
                ELSE IF (SELECT COUNT(1) FROM Parish.StoreOrder WHERE MemberId = @MemberId AND ParishId = @ParishId AND Status IN (1, 2, 3, 4, 12)) >= @MaxOpen
                    SET @Res = -37;

                -- the zone is read again under its row lock (after the member lock, before the item locks): a zone that was deleted, deactivated or changed so that it no longer covers
                -- the ZIP since the first read refuses the order (-40); the locked fee and free-above amount are the ones charged
                IF @Res = 0 AND @Fulfil = 2
                BEGIN
                    SELECT @LockedZone = z.Id, @DZoneFee = z.Fee, @DZoneFree = z.FreeAbove
                    FROM Parish.StoreDeliveryZone AS z WITH (UPDLOCK, HOLDLOCK)
                    WHERE z.Id = @DZoneId AND z.ParishId = @ParishId AND z.IsActive = 1 AND z.IsDeleted = 0;

                    IF @LockedZone IS NULL OR NOT EXISTS (SELECT 1 FROM Parish.fn_StoreDeliveryZoneForZip(@ParishId, @Zip) AS f WHERE f.ZoneId = @DZoneId)
                        SET @Res = -40;
                END;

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
                    SET @OutExpires = CASE WHEN @Mode = 2 THEN DATEADD(MINUTE, @HoldMinutes, @Now) ELSE DATEADD(HOUR, @Hours, @Now) END;   -- an unpaid online order is held for the payment hold time only

                    INSERT INTO Parish.StoreOrder (ParishId, OrderNumber, MemberId, Status, FulfilmentType, PaymentMode, PaymentStatus, Subtotal, TaxRate, TaxAmount, DeliveryFee, ZoneId, Total, Currency, Notes, ExpiresAt, IdempotencyKey, CreatedAt)
                    VALUES (@ParishId, @OrderNumber, @MemberId, CASE WHEN @Mode = 2 THEN 12 ELSE 1 END, @Fulfil, @Mode, CASE WHEN @Mode = 2 THEN 1 ELSE 0 END, @Subtotal, @TaxRate, @TaxSum, @DFee, CASE WHEN @Fulfil = 2 THEN @DZoneId END, @Total, @Currency, @Notes, @OutExpires, @IdempotencyKey, @Now);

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
                    VALUES (@NewOrderId, @ParishId, NULL, CASE WHEN @Mode = 2 THEN 12 ELSE 1 END, N'Order Placed', @UserId, @Now);

                    IF @Fulfil = 2
                    BEGIN
                        INSERT INTO Parish.StoreDelivery (OrderId, ParishId, RecipientName, Phone, AddressLine1, AddressLine2, City, State, Zip, Instructions, CreatedAt)
                        VALUES (@NewOrderId, @ParishId, @RecipientName, @Phone, @AddressLine1, @AddressLine2, @City, @State, @Zip, @Instructions, @Now);

                        INSERT INTO Parish.StoreDeliveryHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@NewOrderId, @ParishId, NULL, CASE WHEN @Mode = 2 THEN 12 ELSE 1 END, N'Order Placed', @UserId, @Now);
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

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish', N'Awaiting Payment') AS StatusName,
               o.Total, o.Currency, ISNULL(lc.UnitCount, 0) AS UnitCount, CASE WHEN o.PaidAt IS NULL THEN o.ExpiresAt END AS ExpiresAt, o.CreatedAt, o.SaleId, o.FulfilmentType, o.DeliveryFee, o.PaymentMode, o.PaymentStatus, o.PaidAt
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

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish', N'Awaiting Payment') AS StatusName, o.FulfilmentType,
               o.Subtotal, o.TaxRate, o.TaxAmount, o.Total, o.Currency, o.Notes, CASE WHEN o.PaidAt IS NULL THEN o.ExpiresAt END AS ExpiresAt, CASE WHEN o.CancelSource IN (1, 3) THEN o.CancelReason END AS CancelReason, o.CancelSource, o.SaleId, sa.ReceiptNumber, o.CreatedAt, o.UpdatedAt,
               @StoreName AS StoreName, @Pickup AS PickupInstructions, CAST(CASE WHEN o.Status IN (1, 2, 12) THEN 1 ELSE 0 END AS bit) AS CanCancel,
               o.DeliveryFee, z.Name AS ZoneName,
               o.PaymentMode, o.PaymentStatus, o.PaidAt, CASE WHEN o.Status = 12 THEN o.ExpiresAt END AS HoldEndsAt,
               CAST(CASE WHEN o.Status = 12 AND o.ExpiresAt > @Now AND NOT EXISTS (SELECT 1 FROM Parish.StorePaymentAttempt AS pa WHERE pa.OrderId = o.Id AND pa.Status = 3) THEN 1 ELSE 0 END AS bit) AS CanRetry,
               (SELECT COUNT(1) FROM Parish.StorePaymentAttempt AS pa WHERE pa.OrderId = o.Id AND pa.IsExtra = 0) AS AttemptCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.StorePaymentRefund AS pr WHERE pr.OrderId = o.Id AND pr.Status IN (1, 2, 5)) THEN 1 ELSE 0 END AS bit) AS RefundPending
        FROM Parish.StoreOrder AS o
        LEFT JOIN Parish.StoreSale AS sa ON sa.Id = o.SaleId
        LEFT JOIN Parish.StoreDeliveryZone AS z ON z.Id = o.ZoneId
        WHERE o.Id = @MyOrder;

        SELECT l.Id AS OrderLineId, l.ItemId, l.ItemName, l.ItemCode, l.Quantity, l.UnitPrice, l.LineSubtotal, l.TaxAmount, l.LineTotal
        FROM Parish.StoreOrderLine AS l
        WHERE l.OrderId = @MyOrder
        ORDER BY l.Id;

        SELECT h.Id AS HistoryId, h.FromStatus, h.ToStatus, CHOOSE(h.ToStatus, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish', N'Awaiting Payment') AS ToStatusName,
               CASE WHEN h.FromStatus = h.ToStatus THEN N'Hold Extended'
                    WHEN h.FromStatus = 12 AND h.ToStatus = 1 THEN N'Paid Online'
                    WHEN h.FromStatus = 6 AND h.ToStatus = 1 THEN N'Paid After Expiry'
                    WHEN h.ToStatus = 6 THEN CASE o.CancelSource WHEN 1 THEN N'Cancelled By The Member' WHEN 2 THEN N'Cancelled By The Office' ELSE N'Reservation Expired' END
                    ELSE CHOOSE(h.ToStatus, N'Order Placed', N'Confirmed', N'Packed', N'Ready For Pickup', N'Collected And Paid', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered And Paid', N'Delivery Failed', N'Returned To Parish', N'Awaiting Payment') END AS Note,
               h.ChangedAt
        FROM Parish.StoreOrderStatusHistory AS h
        INNER JOIN Parish.StoreOrder AS o ON o.Id = h.OrderId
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
                ELSE IF @CStatus NOT IN (1, 2, 12)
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
        ELSE IF @CashOnDelivery = 0 AND @CanPay = 0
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
    ELSE IF @ActionId = 14  -- the payment options of the caller: online payment available, pay at pickup allowed, the hold time of an unpaid online order (kept apart from action 1 so its columns do not change)
    BEGIN
        SELECT @CanPay AS OnlinePaymentAvailable, CASE WHEN @Enabled = 1 THEN @AllowPickupPay ELSE CAST(0 AS bit) END AS AllowPayAtPickup, @HoldMinutes AS PaymentHoldMinutes;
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

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish', N'Awaiting Payment') AS StatusName, o.MemberId,
               LEFT(m.FirstName + N' ' + m.LastName, 150) AS MemberName, o.Total, o.Currency, ISNULL(lc.UnitCount, 0) AS UnitCount, CASE WHEN o.PaidAt IS NULL THEN o.ExpiresAt END AS ExpiresAt, o.CreatedAt, o.UpdatedAt,
               o.FulfilmentType, o.DeliveryFee, d.City, d.Zip, o.PaymentMode, o.PaymentStatus, o.PaidAt, o.PaidAmount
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

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status, CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish', N'Awaiting Payment') AS StatusName, o.FulfilmentType,
               o.MemberId, LEFT(m.FirstName + N' ' + m.LastName, 150) AS MemberName, m.Mobile AS MemberPhone, m.Email AS MemberEmail,
               o.Subtotal, o.TaxRate, o.TaxAmount, o.Total, o.Currency, o.Notes, CASE WHEN o.PaidAt IS NULL THEN o.ExpiresAt END AS ExpiresAt, o.CancelReason, o.CancelSource, o.SaleId, sa.ReceiptNumber, o.CreatedAt, o.UpdatedAt,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS UpdatedByName,
               o.DeliveryFee, d.City, d.Zip, o.PaymentMode, o.PaymentStatus, o.PaidAt, o.PaidAmount,
               ISNULL((SELECT SUM(pr.Amount) FROM Parish.StorePaymentRefund AS pr WHERE pr.OrderId = o.Id AND pr.Status = 3), 0) AS RefundedAmount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.StorePaymentRefund AS pr WHERE pr.OrderId = o.Id AND pr.Status IN (1, 2, 5)) THEN 1 ELSE 0 END AS bit) AS RefundPending,
               (SELECT COUNT(1) FROM Parish.StorePaymentAttempt AS pa WHERE pa.OrderId = o.Id AND pa.IsExtra = 0) AS AttemptCount,
               (SELECT TOP (1) pa.Id FROM Parish.StorePaymentAttempt AS pa WHERE pa.OrderId = o.Id AND pa.IsExtra = 0 ORDER BY pa.Id DESC) AS PaymentAttemptId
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

        SELECT h.Id AS HistoryId, h.FromStatus, h.ToStatus, CHOOSE(h.ToStatus, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish', N'Awaiting Payment') AS ToStatusName, h.Note, h.ChangedBy,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS ChangedByName, h.ChangedAt
        FROM Parish.StoreOrderStatusHistory AS h
        LEFT JOIN dbo.UserDetails AS u ON u.Id = h.ChangedBy
        WHERE h.OrderId = @GetId
        ORDER BY h.Id;

        SELECT rv.Id AS ReservationId, rv.OrderLineId, rv.ItemId, rv.Quantity, rv.Status, CHOOSE(rv.Status, N'Active', N'Released', N'Fulfilled') AS StatusName, CASE WHEN rv.ExpiresAt >= '2999-01-01' THEN NULL ELSE rv.ExpiresAt END AS ExpiresAt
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
                ELSE IF @StStatus = 12
                    SET @StRes = -48;   -- an order that is awaiting payment moves when the payment is confirmed, never by hand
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
        DECLARE @OPayMode tinyint, @OPayStatus tinyint, @IsPaid bit = 0, @PaidAttempt int, @PaidAmount decimal(18, 2), @PaidRef nvarchar(100), @PaidNumber nvarchar(30);
        DECLARE @ExSaleId bigint, @ExOrder bigint, @ExReceipt nvarchar(30), @ExTotal decimal(18, 2), @ExChange decimal(18, 2);

        SELECT @OStatus = Status, @OFul = FulfilmentType, @OMember = MemberId, @ONumber = OrderNumber, @OSub = Subtotal, @ORate = TaxRate, @OTax = TaxAmount, @OTotal = Total, @OCurrency = Currency, @OExpires = ExpiresAt, @OPayMode = PaymentMode, @OPayStatus = PaymentStatus
        FROM Parish.StoreOrder
        WHERE Id = @OrderId AND ParishId = @ParishId;

        -- an order that was paid online (Paid or Partially Refunded) completes with the Card payment of its attempt: no payment form, no second charge
        SET @IsPaid = CASE WHEN @OPayMode = 2 AND @OPayStatus IN (2, 3) THEN 1 ELSE 0 END;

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
            -- the same key for the same order with the same payments is a repeat of the first submission; anything else is refused. A paid order has no payments in either call.
            IF ISNULL(@ExOrder, 0) = @OrderId
               AND ((@IsPaid = 1 AND NOT EXISTS (SELECT 1 FROM @Payments))
                    OR (@IsPaid = 0
                        AND NOT EXISTS (SELECT Method, Amount FROM @Payments EXCEPT SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExSaleId)
                        AND NOT EXISTS (SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExSaleId EXCEPT SELECT Method, Amount FROM @Payments)))
                SELECT @Res = 1, @Replay = 1, @OutSaleId = @ExSaleId, @Receipt = @ExReceipt, @OutTotal = @ExTotal, @OutChange = @ExChange;
            ELSE
                SET @Res = -29;
        END
        ELSE IF @OStatus = 6 OR (@OStatus IN (1, 2, 3, 4) AND @OExpires <= @Now)
            SET @Res = -38;
        ELSE IF @OStatus = 12 OR (@OPayMode = 2 AND @OPayStatus = 4)
            SET @Res = -48;   -- awaiting payment, or the payment was refunded: the order is not paid
        ELSE IF @OStatus IN (1, 5)
            SET @Res = -36;
        ELSE IF @IsPaid = 1 AND EXISTS (SELECT 1 FROM @Payments)
            SET @Res = -29;   -- a paid order is never paid again: a payment form is refused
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
                SELECT @OStatus = Status, @OExpires = ExpiresAt, @OPayStatus = PaymentStatus FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK) WHERE Id = @OrderId AND ParishId = @ParishId;
                SET @IsPaid = CASE WHEN @OPayMode = 2 AND @OPayStatus IN (2, 3) THEN 1 ELSE 0 END;

                IF @OStatus = 6 OR @OExpires <= @Now
                    SET @Res = -38;
                ELSE IF @OStatus = 12 OR (@OPayMode = 2 AND @OPayStatus = 4)
                    SET @Res = -48;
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

                IF @Res = 0 AND @IsPaid = 1
                BEGIN
                    -- the paid attempt (Paid or Disputed) of the order: its amount must be the order total exactly; nothing is charged again
                    SELECT TOP (1) @PaidAttempt = a.Id, @PaidAmount = a.Amount, @PaidRef = a.GatewayReference, @PaidNumber = a.PaymentNumber
                    FROM Parish.StorePaymentAttempt AS a
                    WHERE a.OrderId = @OrderId AND a.IsExtra = 0 AND a.Status IN (4, 9)
                    ORDER BY a.Id;

                    IF @PaidAttempt IS NULL
                        SET @Res = -48;
                    ELSE IF @PaidAmount <> @OTotal
                        SET @Res = -50;
                    ELSE
                        SELECT @Paid = @OTotal, @Cash = 0;
                END
                ELSE IF @Res = 0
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

                    -- the Card payment of a paid order: the gateway reference is the receipt reference only when it is at most 50 characters and does not look like a card number (the same function as -30),
                    -- else the payment number PA-nnnnnn; the full gateway reference stays on the attempt (office only)
                    IF @IsPaid = 1
                        INSERT INTO Parish.StoreSalePayment (SaleId, ParishId, Method, Amount, Reference, AttemptId)
                        VALUES (@OutSaleId, @ParishId, 2, @OTotal,
                                CASE WHEN @PaidRef IS NOT NULL AND LEN(@PaidRef) <= 50 AND Parish.fn_StoreLooksLikeCardNumber(@PaidRef) = 0 THEN @PaidRef ELSE @PaidNumber END, @PaidAttempt);
                    ELSE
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
                ELSE IF @ExStatus IN (5, 7, 8, 9, 10, 11, 12) OR @ExOldExpires >= '2999-01-01'
                    SET @ExRes = -36;   -- an order awaiting payment has its own hold time, and a paid order has no hold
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
            WHERE o.Status IN (1, 2, 3, 4, 12) AND o.ExpiresAt <= @Now AND (@ParishId IS NULL OR o.ParishId = @ParishId)
              -- an order whose payment is still Processing is kept until 60 minutes after the attempt last changed (a late callback should still land)
              AND NOT EXISTS (SELECT 1 FROM Parish.StorePaymentAttempt AS pa WHERE pa.OrderId = o.Id AND pa.Status = 3 AND pa.UpdatedAt > DATEADD(MINUTE, -60, @Now))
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
