-- Virtual Store v5, phase D: online card payment, hand-over and refunds of the delivery and the sale procedures (Doc/Backend/VirtualStorePhaseD.md, "As built (database)"). Depends on 583 to 596.
-- Safe to run more than once (CREATE OR ALTER). Run with sqlcmd -I. Two procedures are re-created as the latest definitions (usp_StoreDelivery_Manage of 593, usp_StoreSale_Manage of 586) with these changes
-- only; every other line is copied unchanged and every result set keeps its columns.
--   Parish.usp_StoreDelivery_Manage
--     7 pack and 8 ship: an order awaiting payment (status 12) answers -48 (a delivery order is packed and shipped only after the payment is confirmed, or when it is paid at hand-over).
--     10 delivered: an order paid online (PaymentMode 2, PaymentStatus 2 or 3) takes NO payment form (a form is refused -29): the sale is created with ONE Card payment of the attempt (Amount = the order
--        total, AttemptId, Reference = the gateway reference when it is at most 50 characters and passes fn_StoreLooksLikeCardNumber, else the PA- payment number), no second payment is taken; an order
--        awaiting payment or refunded is -48; an attempt whose amount is not the order total is -50; the replay of a delivered paid order (same key, no form) answers the first sale; an unpaid order
--        without a payment form is still -22. The delivery fee line of Phase E stays a sale line.
--     5, 6 the status name 12 Awaiting Payment.
--   Parish.usp_StoreSale_Manage
--     7 create a return: for a sale whose Card payment has an AttemptId (paid online) the refund method must be 2 Card (-52 otherwise); the order row and the attempt row are locked right after the sale
--       row; before the first write the payment must still be Paid or Disputed (else -48) and the refund of the return may not exceed what is left to refund (-51); the return then creates ONE refund
--       through the gateway (usp_StorePayment_RefundCreate, kind 2, key RET-{ReturnId}, UX_StorePaymentRefund_Return = one refund per return) in the same transaction. A return with a refund amount of 0
--       creates no refund. The service reads the new refund with usp_StorePayment_Manage 15 (@ReturnId) and sends it after the commit.
--   Result codes: -48 the order is not paid (or the payment can no longer be refunded), -50 the attempt amount is not the order total, -51 a refund above what is left, -52 the refund method is not allowed.
-- Check: Source/Tests/Database/Parish/virtual-store/db-test-594-payment.sql, db-test-588-delivery.sql, db-test-580-sales.sql.

CREATE OR ALTER PROCEDURE Parish.usp_StoreDelivery_Manage
    @ActionId        int,
    @ParishId        int,
    @UserId          int            = NULL,
    @OrderId         bigint         = NULL,
    @ZoneId          int            = NULL,
    @Name            nvarchar(80)   = NULL,
    @ZipPrefixes     nvarchar(200)  = NULL,
    @Fee             decimal(10, 2) = NULL,
    @FreeAbove       decimal(10, 2) = NULL,
    @IsActive        bit            = NULL,
    @OrderStatus     tinyint        = NULL,
    @DateFrom        date           = NULL,
    @DateTo          date           = NULL,
    @Note            nvarchar(300)  = NULL,
    @Reason          nvarchar(300)  = NULL,
    @Carrier         nvarchar(60)   = NULL,
    @TrackingNumber  nvarchar(80)   = NULL,
    @Payments        Parish.StoreSalePaymentType READONLY,
    @Damaged         Parish.StoreDeliveryDamagedType READONLY,
    @IdempotencyKey  nvarchar(64)   = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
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
    SET @Carrier = NULLIF(LTRIM(RTRIM(@Carrier)), N'');
    SET @TrackingNumber = NULLIF(LTRIM(RTRIM(@TrackingNumber)), N'');

    IF @ActionId = 1        -- zones list: one page, then the total count
    BEGIN
        DECLARE @Page1 TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ZoneId int NOT NULL);

        INSERT INTO @Page1 (ZoneId)
        SELECT z.Id
        FROM Parish.StoreDeliveryZone AS z
        WHERE z.ParishId = @ParishId AND z.IsDeleted = 0
          AND (@IsActive IS NULL OR z.IsActive = @IsActive)
          AND (@Search IS NULL OR z.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'fee' AND @SortDescending = 1 THEN z.Fee END DESC,
                 CASE WHEN @SortBy = N'fee' AND @SortDescending = 0 THEN z.Fee END ASC,
                 CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 1 THEN z.Name END DESC,
                 z.Name ASC,
                 z.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT z.Id AS ZoneId, z.Name, z.ZipPrefixes, z.Fee, z.FreeAbove, z.IsActive,
               (SELECT COUNT(1) FROM Parish.StoreOrder AS o WHERE o.ZoneId = z.Id AND o.Status IN (1, 2, 3, 7, 8, 10)) AS OpenOrders, z.UpdatedAt
        FROM @Page1 AS p
        INNER JOIN Parish.StoreDeliveryZone AS z ON z.Id = p.ZoneId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreDeliveryZone AS z
        WHERE z.ParishId = @ParishId AND z.IsDeleted = 0
          AND (@IsActive IS NULL OR z.IsActive = @IsActive)
          AND (@Search IS NULL OR z.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- get one zone
    BEGIN
        SELECT z.Id AS ZoneId, z.Name, z.ZipPrefixes, z.Fee, z.FreeAbove, z.IsActive, z.CreatedAt, z.UpdatedAt
        FROM Parish.StoreDeliveryZone AS z
        WHERE z.Id = @ZoneId AND z.ParishId = @ParishId AND z.IsDeleted = 0;
    END
    ELSE IF @ActionId = 3   -- save a zone (new or changed)
    BEGIN
        DECLARE @ZRes int = 0, @ZNewId int, @ZConflict int, @ZLock int, @ZNorm nvarchar(max), @ZOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
        DECLARE @Pfx TABLE (Prefix nvarchar(200) NOT NULL PRIMARY KEY);

        SET @Name = NULLIF(LTRIM(RTRIM(@Name)), N'');
        SET @IsActive = ISNULL(@IsActive, 1);

        INSERT INTO @Pfx (Prefix)
        SELECT DISTINCT UPPER(LTRIM(RTRIM(s.value)))
        FROM STRING_SPLIT(ISNULL(@ZipPrefixes, N''), N',') AS s
        WHERE LTRIM(RTRIM(s.value)) <> N'';

        SELECT @ZNorm = STRING_AGG(Prefix, N',') WITHIN GROUP (ORDER BY Prefix) FROM @Pfx;

        IF @Name IS NULL OR @Fee IS NULL OR @Fee < 0 OR (@FreeAbove IS NOT NULL AND @FreeAbove <= 0)
           OR NOT EXISTS (SELECT 1 FROM @Pfx) OR (SELECT COUNT(1) FROM @Pfx) > 40
           OR EXISTS (SELECT 1 FROM @Pfx WHERE LEN(Prefix) NOT BETWEEN 3 AND 10 OR Prefix LIKE N'%[^A-Z0-9-]%')
           OR LEN(@ZNorm) > 200
            SET @ZRes = -11;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
            SET @ZRes = 0;
        ELSE
        BEGIN
            BEGIN TRY
                IF @ZOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreDeliveryZoneSave;

                -- the zones of the parish are locked, so two saves of overlapping zones run one after the other
                SELECT @ZLock = COUNT(1) FROM Parish.StoreDeliveryZone WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId;

                IF @ZoneId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.StoreDeliveryZone WHERE Id = @ZoneId AND ParishId = @ParishId AND IsDeleted = 0)
                    SET @ZRes = 0;
                ELSE IF EXISTS (SELECT 1 FROM Parish.StoreDeliveryZone WHERE ParishId = @ParishId AND IsDeleted = 0 AND Name = @Name AND Id <> ISNULL(@ZoneId, 0))
                    SET @ZRes = -46;
                ELSE
                BEGIN
                    SELECT TOP (1) @ZConflict = z.Id
                    FROM Parish.StoreDeliveryZone AS z
                    CROSS APPLY STRING_SPLIT(z.ZipPrefixes, N',') AS s
                    INNER JOIN @Pfx AS p ON p.Prefix = UPPER(LTRIM(RTRIM(s.value)))
                    WHERE z.ParishId = @ParishId AND z.IsDeleted = 0 AND z.Id <> ISNULL(@ZoneId, 0)
                    ORDER BY z.Id;

                    IF @ZConflict IS NOT NULL
                        SET @ZRes = -43;
                    ELSE IF @ZoneId IS NULL
                    BEGIN
                        INSERT INTO Parish.StoreDeliveryZone (ParishId, Name, ZipPrefixes, Fee, FreeAbove, IsActive, CreatedBy, CreatedAt)
                        VALUES (@ParishId, @Name, @ZNorm, @Fee, @FreeAbove, @IsActive, @UserId, @Now);

                        SELECT @ZNewId = SCOPE_IDENTITY(), @ZRes = 1;
                    END
                    ELSE
                    BEGIN
                        UPDATE Parish.StoreDeliveryZone
                        SET Name = @Name, ZipPrefixes = @ZNorm, Fee = @Fee, FreeAbove = @FreeAbove, IsActive = @IsActive, UpdatedBy = @UserId, UpdatedAt = @Now
                        WHERE Id = @ZoneId AND ParishId = @ParishId;

                        SELECT @ZNewId = @ZoneId, @ZRes = 1;
                    END;
                END;

                IF @ZOwn = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @ZOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreDeliveryZoneSave;
                THROW;
            END CATCH;
        END;

        SELECT @ZRes AS Result, CASE WHEN @ZRes = 1 THEN @ZNewId END AS ZoneId, CASE WHEN @ZRes = -43 THEN @ZConflict END AS ConflictZoneId;
    END
    ELSE IF @ActionId = 4   -- delete a zone (marked deleted; refused while an open delivery order uses it)
    BEGIN
        DECLARE @DzRes int = 0, @DzExists int, @DzOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        BEGIN TRY
            IF @DzOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreDeliveryZoneDeleteSave;

            SELECT @DzExists = Id FROM Parish.StoreDeliveryZone WITH (UPDLOCK, HOLDLOCK) WHERE Id = @ZoneId AND ParishId = @ParishId AND IsDeleted = 0;

            IF @DzExists IS NULL
                SET @DzRes = 0;
            ELSE IF EXISTS (SELECT 1 FROM Parish.StoreOrder WHERE ZoneId = @ZoneId AND Status IN (1, 2, 3, 7, 8, 10))
                SET @DzRes = -44;
            ELSE
            BEGIN
                UPDATE Parish.StoreDeliveryZone SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UserId, UpdatedAt = @Now WHERE Id = @ZoneId AND ParishId = @ParishId;
                SET @DzRes = 1;
            END;

            IF @DzOwn = 1 COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @DzOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreDeliveryZoneDeleteSave;
            THROW;
        END CATCH;

        SELECT @DzRes AS Result, CASE WHEN @DzRes = 1 THEN @ZoneId END AS ZoneId;
    END
    ELSE IF @ActionId = 5   -- delivery queue: one page, the total count, then the cards
    BEGIN
        DECLARE @ToExclusive datetime2(3) = CASE WHEN @DateTo IS NULL THEN NULL ELSE CAST(DATEADD(DAY, 1, @DateTo) AS datetime2(3)) END;
        DECLARE @ByNumber bit = CASE WHEN @Search LIKE N'[Oo]-%' THEN 1 ELSE 0 END;   -- "O-..." searches the order number, anything else the recipient name (two seekable searches, never an OR across both)
        DECLARE @Page5 TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, OrderId bigint NOT NULL);

        INSERT INTO @Page5 (OrderId)
        SELECT o.Id
        FROM Parish.StoreOrder AS o
        WHERE o.ParishId = @ParishId AND o.FulfilmentType = 2
          AND (@OrderStatus IS NULL OR o.Status = @OrderStatus)
          AND (@ZoneId IS NULL OR o.ZoneId = @ZoneId)
          AND (@DateFrom IS NULL OR o.CreatedAt >= CAST(@DateFrom AS datetime2(3)))
          AND (@ToExclusive IS NULL OR o.CreatedAt < @ToExclusive)
          AND (@Search IS NULL OR (@ByNumber = 1 AND o.OrderNumber LIKE @Search + N'%') OR (@ByNumber = 0 AND EXISTS (SELECT 1 FROM Parish.StoreDelivery AS d WHERE d.OrderId = o.Id AND d.RecipientName LIKE @Search + N'%')))
        ORDER BY CASE WHEN @SortBy = N'number' AND @SortDescending = 1 THEN o.OrderNumber END DESC,
                 CASE WHEN @SortBy = N'number' AND @SortDescending = 0 THEN o.OrderNumber END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN o.Status END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN o.Status END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN o.Id END ASC,
                 o.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status,
               CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish', N'Awaiting Payment') AS StatusName,
               d.RecipientName, d.City, d.Zip, o.ZoneId, z.Name AS ZoneName, o.Total, o.DeliveryFee, o.Currency, ISNULL(lc.UnitCount, 0) AS UnitCount, d.Carrier, d.TrackingNumber,
               o.CreatedAt, d.ShippedAt, d.DeliveredAt
        FROM @Page5 AS p
        INNER JOIN Parish.StoreOrder AS o ON o.Id = p.OrderId
        INNER JOIN Parish.StoreDelivery AS d ON d.OrderId = o.Id
        LEFT JOIN Parish.StoreDeliveryZone AS z ON z.Id = o.ZoneId
        OUTER APPLY (SELECT SUM(l.Quantity) AS UnitCount FROM Parish.StoreOrderLine AS l WHERE l.OrderId = o.Id) AS lc
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreOrder AS o
        WHERE o.ParishId = @ParishId AND o.FulfilmentType = 2
          AND (@OrderStatus IS NULL OR o.Status = @OrderStatus)
          AND (@ZoneId IS NULL OR o.ZoneId = @ZoneId)
          AND (@DateFrom IS NULL OR o.CreatedAt >= CAST(@DateFrom AS datetime2(3)))
          AND (@ToExclusive IS NULL OR o.CreatedAt < @ToExclusive)
          AND (@Search IS NULL OR (@ByNumber = 1 AND o.OrderNumber LIKE @Search + N'%') OR (@ByNumber = 0 AND EXISTS (SELECT 1 FROM Parish.StoreDelivery AS d WHERE d.OrderId = o.Id AND d.RecipientName LIKE @Search + N'%')))
        OPTION (RECOMPILE);

        SELECT ISNULL(MAX(CASE WHEN g.Status = 1 THEN g.Cnt END), 0) AS NewCount, ISNULL(MAX(CASE WHEN g.Status = 2 THEN g.Cnt END), 0) AS ConfirmedCount,
               ISNULL(MAX(CASE WHEN g.Status = 3 THEN g.Cnt END), 0) AS PackedCount, ISNULL(MAX(CASE WHEN g.Status = 7 THEN g.Cnt END), 0) AS ShippedCount,
               ISNULL(MAX(CASE WHEN g.Status = 8 THEN g.Cnt END), 0) AS OutForDeliveryCount, ISNULL(MAX(CASE WHEN g.Status = 9 THEN g.Cnt END), 0) AS DeliveredCount,
               ISNULL(MAX(CASE WHEN g.Status = 10 THEN g.Cnt END), 0) AS DeliveryFailedCount, ISNULL(MAX(CASE WHEN g.Status = 11 THEN g.Cnt END), 0) AS ReturnedCount,
               ISNULL(MAX(CASE WHEN g.Status = 6 THEN g.Cnt END), 0) AS CancelledCount,
               ISNULL(SUM(CASE WHEN g.Status IN (1, 2, 3, 7, 8, 10) THEN g.Cnt END), 0) AS OpenCount
        FROM (SELECT o.Status, COUNT(1) AS Cnt FROM Parish.StoreOrder AS o WHERE o.ParishId = @ParishId AND o.FulfilmentType = 2 GROUP BY o.Status) AS g;
    END
    ELSE IF @ActionId = 6   -- get one delivery: header, lines, delivery history
    BEGIN
        DECLARE @GetId bigint = (SELECT TOP (1) o.Id FROM Parish.StoreOrder AS o WHERE o.Id = @OrderId AND o.ParishId = @ParishId AND o.FulfilmentType = 2);

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status,
               CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish', N'Awaiting Payment') AS StatusName,
               o.MemberId, LEFT(m.FirstName + N' ' + m.LastName, 150) AS MemberName, o.Subtotal, o.TaxRate, o.TaxAmount, o.DeliveryFee, o.Total, o.Currency, o.Notes, o.ExpiresAt, o.ZoneId, z.Name AS ZoneName,
               d.RecipientName, d.Phone, d.AddressLine1, d.AddressLine2, d.City, d.State, d.Zip, d.Instructions, d.Carrier, d.TrackingNumber, d.ShippedAt, d.DeliveredAt, d.FailureReason,
               o.SaleId, sa.ReceiptNumber, o.CreatedAt, o.UpdatedAt
        FROM Parish.StoreOrder AS o
        INNER JOIN Parish.StoreDelivery AS d ON d.OrderId = o.Id
        INNER JOIN Parish.Member AS m ON m.Id = o.MemberId
        LEFT JOIN Parish.StoreDeliveryZone AS z ON z.Id = o.ZoneId
        LEFT JOIN Parish.StoreSale AS sa ON sa.Id = o.SaleId
        WHERE o.Id = @GetId;

        SELECT l.Id AS OrderLineId, l.ItemId, l.ItemName, l.ItemCode, l.Quantity, l.UnitPrice, l.LineSubtotal, l.TaxAmount, l.LineTotal
        FROM Parish.StoreOrderLine AS l
        WHERE l.OrderId = @GetId
        ORDER BY l.Id;

        SELECT h.Id AS HistoryId, h.FromStatus, h.ToStatus,
               CHOOSE(h.ToStatus, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish', N'Awaiting Payment') AS ToStatusName,
               h.Note, h.ChangedBy, NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS ChangedByName, h.ChangedAt
        FROM Parish.StoreDeliveryHistory AS h
        LEFT JOIN dbo.UserDetails AS u ON u.Id = h.ChangedBy
        WHERE h.OrderId = @GetId
        ORDER BY h.Id;
    END
    ELSE IF @ActionId = 7   -- pack: New or Confirmed -> Packed
    BEGIN
        DECLARE @PkRes int = 0, @PkNumber nvarchar(30), @PkMember int, @PkStatus tinyint, @PkFul tinyint, @PkExpires datetime2(3), @PkOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        BEGIN TRY
            IF @PkOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreDeliveryPackSave;

            SELECT @PkStatus = Status, @PkFul = FulfilmentType, @PkNumber = OrderNumber, @PkMember = MemberId, @PkExpires = ExpiresAt
            FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @OrderId AND ParishId = @ParishId;

            IF @PkStatus IS NULL
                SET @PkRes = 0;
            ELSE IF @PkFul <> 2
                SET @PkRes = -42;
            ELSE IF @PkStatus = 6 OR (@PkStatus IN (1, 2) AND @PkExpires <= @Now)
                SET @PkRes = -38;
            ELSE IF @PkStatus = 12
                SET @PkRes = -48;   -- awaiting payment: a delivery order is packed only after the payment is confirmed
            ELSE IF @PkStatus NOT IN (1, 2)
                SET @PkRes = -36;
            ELSE
            BEGIN
                UPDATE Parish.StoreOrder SET Status = 3, UpdatedAt = @Now, UpdatedBy = @UserId WHERE Id = @OrderId;

                INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@OrderId, @ParishId, @PkStatus, 3, N'Packed', @UserId, @Now);
                INSERT INTO Parish.StoreDeliveryHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@OrderId, @ParishId, @PkStatus, 3, @Note, @UserId, @Now);

                SET @PkRes = 1;
            END;

            IF @PkOwn = 1 COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @PkOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreDeliveryPackSave;
            THROW;
        END CATCH;

        SELECT @PkRes AS Result, CASE WHEN @PkRes = 1 THEN @OrderId END AS OrderId, CASE WHEN @PkRes = 1 THEN @PkNumber END AS OrderNumber, CASE WHEN @PkRes = 1 THEN @PkMember END AS MemberId,
               CASE WHEN @PkRes = 1 THEN (SELECT UserId FROM Parish.Member WHERE Id = @PkMember) END AS MemberUserId, CASE WHEN @PkRes = 1 THEN CAST(3 AS tinyint) END AS Status;
    END
    ELSE IF @ActionId = 8   -- ship: Packed -> Shipped, the physical stock is deducted and the reservations are fulfilled
    BEGIN
        DECLARE @ShRes int = 0, @ShNumber nvarchar(30), @ShMember int, @ShStatus tinyint, @ShFul tinyint, @ShExpires datetime2(3), @ShFail int, @ShOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        IF @Carrier IS NULL
            SET @ShRes = -11;
        ELSE
        BEGIN
            BEGIN TRY
                IF @ShOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreDeliveryShipSave;

                SELECT @ShStatus = Status, @ShFul = FulfilmentType, @ShNumber = OrderNumber, @ShMember = MemberId, @ShExpires = ExpiresAt
                FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @OrderId AND ParishId = @ParishId;

                DECLARE @ShCalc TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ItemId int NOT NULL, Qty int NOT NULL, Stock int NULL);

                IF @ShStatus IS NULL
                    SET @ShRes = 0;
                ELSE IF @ShFul <> 2
                    SET @ShRes = -42;
                ELSE IF @ShStatus = 6 OR (@ShStatus = 3 AND @ShExpires <= @Now)
                    SET @ShRes = -38;
                ELSE IF @ShStatus = 12
                    SET @ShRes = -48;
                ELSE IF @ShStatus <> 3
                    SET @ShRes = -36;
                ELSE
                BEGIN
                    -- the item rows are locked in item order; the physical stock must cover the order (the reservation of this order is part of the stock that leaves now)
                    INSERT INTO @ShCalc (ItemId, Qty, Stock)
                    SELECT ol.ItemId, ol.Quantity, i.Quantity
                    FROM Parish.StoreOrderLine AS ol
                    LEFT JOIN Parish.StoreItem AS i WITH (UPDLOCK, HOLDLOCK) ON i.Id = ol.ItemId AND i.ParishId = @ParishId
                    WHERE ol.OrderId = @OrderId
                    ORDER BY ol.ItemId;

                    SELECT TOP (1) @ShFail = ItemId FROM @ShCalc WHERE Stock IS NULL OR Qty > Stock ORDER BY RowNo;

                    IF @ShFail IS NOT NULL
                        SET @ShRes = -34;
                    ELSE
                    BEGIN
                        DECLARE @ShMoved TABLE (ItemId int NOT NULL PRIMARY KEY, QuantityBefore int NOT NULL, QuantityAfter int NOT NULL);

                        UPDATE i
                        SET Quantity = i.Quantity - c.Qty,
                            ReservedQuantity = CASE WHEN i.ReservedQuantity > ISNULL(r.Qty, 0) THEN i.ReservedQuantity - ISNULL(r.Qty, 0) ELSE 0 END,
                            QuantityUpdatedAt = @Now, UpdatedBy = @UserId, UpdatedAt = @Now
                        OUTPUT inserted.Id, deleted.Quantity, inserted.Quantity INTO @ShMoved (ItemId, QuantityBefore, QuantityAfter)
                        FROM Parish.StoreItem AS i
                        INNER JOIN @ShCalc AS c ON c.ItemId = i.Id
                        LEFT JOIN (SELECT rv.ItemId, SUM(rv.Quantity) AS Qty FROM Parish.StoreReservation AS rv WHERE rv.OrderId = @OrderId AND rv.Status = 1 GROUP BY rv.ItemId) AS r ON r.ItemId = i.Id
                        WHERE i.ParishId = @ParishId;

                        INSERT INTO Parish.StoreStockMovement (ParishId, ItemId, MovementType, QuantityChange, QuantityBefore, QuantityAfter, Reference, MovementDate, CreatedBy, CreatedAt)
                        SELECT @ParishId, m.ItemId, 8, m.QuantityAfter - m.QuantityBefore, m.QuantityBefore, m.QuantityAfter, @ShNumber, @Today, @UserId, @Now
                        FROM @ShMoved AS m;

                        INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
                        SELECT @ParishId, m.ItemId, N'Quantity', CAST(m.QuantityBefore AS nvarchar(20)), CAST(m.QuantityAfter AS nvarchar(20)), LEFT(N'Delivery Dispatch: ' + @ShNumber, 100), @UserId, @Now
                        FROM @ShMoved AS m;

                        UPDATE Parish.StoreReservation SET Status = 3, ClosedAt = @Now WHERE OrderId = @OrderId AND Status = 1;

                        UPDATE Parish.StoreDelivery SET Carrier = @Carrier, TrackingNumber = @TrackingNumber, ShippedAt = @Now, UpdatedAt = @Now, UpdatedBy = @UserId WHERE OrderId = @OrderId;

                        UPDATE Parish.StoreOrder SET Status = 7, UpdatedAt = @Now, UpdatedBy = @UserId WHERE Id = @OrderId;

                        INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@OrderId, @ParishId, 3, 7, N'Shipped', @UserId, @Now);
                        INSERT INTO Parish.StoreDeliveryHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                        VALUES (@OrderId, @ParishId, 3, 7, ISNULL(@Note, N'Shipped With ' + @Carrier), @UserId, @Now);

                        SET @ShRes = 1;
                    END;
                END;

                -- A refusal is decided before the first write, so ending the transaction is a commit in both cases (and releases the item locks); a failure after the first write is an error:
                -- the CATCH below rolls back.
                IF @ShOwn = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @ShOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreDeliveryShipSave;
                THROW;
            END CATCH;
        END;

        SELECT @ShRes AS Result, CASE WHEN @ShRes = 1 THEN @OrderId END AS OrderId, CASE WHEN @ShRes = 1 THEN @ShNumber END AS OrderNumber, CASE WHEN @ShRes = 1 THEN @ShMember END AS MemberId,
               CASE WHEN @ShRes = 1 THEN (SELECT UserId FROM Parish.Member WHERE Id = @ShMember) END AS MemberUserId, CASE WHEN @ShRes = 1 THEN CAST(7 AS tinyint) END AS Status,
               CASE WHEN @ShRes = -34 THEN @ShFail END AS FailedItemId;
    END
    ELSE IF @ActionId = 9   -- out for delivery: Shipped or Delivery Failed -> Out For Delivery
    BEGIN
        DECLARE @OfRes int = 0, @OfNumber nvarchar(30), @OfMember int, @OfStatus tinyint, @OfFul tinyint, @OfOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        BEGIN TRY
            IF @OfOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreDeliveryOutSave;

            SELECT @OfStatus = Status, @OfFul = FulfilmentType, @OfNumber = OrderNumber, @OfMember = MemberId
            FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @OrderId AND ParishId = @ParishId;

            IF @OfStatus IS NULL
                SET @OfRes = 0;
            ELSE IF @OfFul <> 2
                SET @OfRes = -42;
            ELSE IF @OfStatus = 6
                SET @OfRes = -38;
            ELSE IF @OfStatus NOT IN (7, 10)
                SET @OfRes = -36;
            ELSE
            BEGIN
                UPDATE Parish.StoreOrder SET Status = 8, UpdatedAt = @Now, UpdatedBy = @UserId WHERE Id = @OrderId;

                INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@OrderId, @ParishId, @OfStatus, 8, N'Out For Delivery', @UserId, @Now);
                INSERT INTO Parish.StoreDeliveryHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@OrderId, @ParishId, @OfStatus, 8, @Note, @UserId, @Now);

                SET @OfRes = 1;
            END;

            IF @OfOwn = 1 COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @OfOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreDeliveryOutSave;
            THROW;
        END CATCH;

        SELECT @OfRes AS Result, CASE WHEN @OfRes = 1 THEN @OrderId END AS OrderId, CASE WHEN @OfRes = 1 THEN @OfNumber END AS OrderNumber, CASE WHEN @OfRes = 1 THEN @OfMember END AS MemberId,
               CASE WHEN @OfRes = 1 THEN (SELECT UserId FROM Parish.Member WHERE Id = @OfMember) END AS MemberUserId, CASE WHEN @OfRes = 1 THEN CAST(8 AS tinyint) END AS Status;
    END
    ELSE IF @ActionId = 10  -- delivered: Shipped or Out For Delivery -> Delivered; the receipt with the order's saved prices and the fee line, paid at hand-over
    BEGIN
        DECLARE @Res int = 0, @OutSaleId bigint, @Receipt nvarchar(30), @OutTotal decimal(18, 2) = 0, @OutChange decimal(18, 2) = 0, @Replay bit = 0;
        DECLARE @OStatus tinyint, @OFul tinyint, @OMember int, @ONumber nvarchar(30), @OSub decimal(18, 2), @ORate decimal(5, 2), @OTax decimal(18, 2), @OFee decimal(10, 2), @OTotal decimal(18, 2), @OCurrency nvarchar(3);
        DECLARE @OPayMode tinyint, @OPayStatus tinyint, @IsPaid bit = 0, @PaidAttempt int, @PaidAmount decimal(18, 2), @PaidRef nvarchar(100), @PaidNumber nvarchar(30);
        DECLARE @ExSaleId bigint, @ExOrder bigint, @ExReceipt nvarchar(30), @ExTotal decimal(18, 2), @ExChange decimal(18, 2);

        SELECT @OStatus = Status, @OFul = FulfilmentType, @OMember = MemberId, @ONumber = OrderNumber, @OSub = Subtotal, @ORate = TaxRate, @OTax = TaxAmount, @OFee = DeliveryFee, @OTotal = Total, @OCurrency = Currency, @OPayMode = PaymentMode, @OPayStatus = PaymentStatus
        FROM Parish.StoreOrder
        WHERE Id = @OrderId AND ParishId = @ParishId;

        -- an order that was paid online (Paid or Partially Refunded) is delivered with the Card payment of its attempt: no payment form, no second payment
        SET @IsPaid = CASE WHEN @OPayMode = 2 AND @OPayStatus IN (2, 3) THEN 1 ELSE 0 END;

        IF @IdempotencyKey IS NOT NULL
            SELECT @ExSaleId = Id, @ExOrder = OrderId, @ExReceipt = ReceiptNumber, @ExTotal = Total, @ExChange = ChangeDue
            FROM Parish.StoreSale
            WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

        IF @OStatus IS NULL
            SET @Res = 0;
        ELSE IF @OFul <> 2
            SET @Res = -42;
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
        ELSE IF @OStatus = 6
            SET @Res = -38;
        ELSE IF @OStatus = 12 OR (@OPayMode = 2 AND @OPayStatus = 4)
            SET @Res = -48;   -- awaiting payment, or the payment was refunded: the order is not paid
        ELSE IF @OStatus NOT IN (7, 8)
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
            SET @Res = 2;   -- 2 = the checks of the request passed; the rest is decided under the lock

        IF @Res = 2
        BEGIN
            SET @Res = 0;
            DECLARE @Own bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
            DECLARE @Prefix nvarchar(10), @Paid decimal(18, 2), @Cash decimal(18, 2), @Seq int, @CustomerName nvarchar(150);

            BEGIN TRY
                IF @Own = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreDeliveryDeliveredSave;

                -- the order row is locked again and re-read: another user may have delivered or cancelled it since the first read
                SELECT @OStatus = Status, @OPayStatus = PaymentStatus FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK) WHERE Id = @OrderId AND ParishId = @ParishId;
                SET @IsPaid = CASE WHEN @OPayMode = 2 AND @OPayStatus IN (2, 3) THEN 1 ELSE 0 END;

                -- the key is looked up again under the order lock: a repeat that waited for the first delivery of this order is a replay (never -36)
                SELECT @ExSaleId = NULL, @ExOrder = NULL, @ExReceipt = NULL, @ExTotal = NULL, @ExChange = NULL;
                IF @IdempotencyKey IS NOT NULL
                    SELECT @ExSaleId = Id, @ExOrder = OrderId, @ExReceipt = ReceiptNumber, @ExTotal = Total, @ExChange = ChangeDue
                    FROM Parish.StoreSale
                    WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

                IF @ExSaleId IS NOT NULL
                BEGIN
                    IF ISNULL(@ExOrder, 0) = @OrderId
                       AND ((@IsPaid = 1 AND NOT EXISTS (SELECT 1 FROM @Payments))
                            OR (@IsPaid = 0
                                AND NOT EXISTS (SELECT Method, Amount FROM @Payments EXCEPT SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExSaleId)
                                AND NOT EXISTS (SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExSaleId EXCEPT SELECT Method, Amount FROM @Payments)))
                        SELECT @Res = 1, @Replay = 1, @OutSaleId = @ExSaleId, @Receipt = @ExReceipt, @OutTotal = @ExTotal, @OutChange = @ExChange;
                    ELSE
                        SET @Res = -29;
                END
                ELSE IF @OStatus = 6
                    SET @Res = -38;
                ELSE IF @OStatus = 12 OR (@OPayMode = 2 AND @OPayStatus = 4)
                    SET @Res = -48;
                ELSE IF @OStatus NOT IN (7, 8)
                    SET @Res = -36;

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

                    -- the sale Subtotal holds the items and the delivery fee (the fee is a line of the sale); the tax is the order's (the fee is not taxed)
                    INSERT INTO Parish.StoreSale (ParishId, ReceiptNumber, SaleDate, MemberId, CustomerName, Subtotal, DiscountType, DiscountValue, DiscountAmount, TaxRate, TaxAmount, Total,
                                                  AmountPaid, ChangeDue, Currency, Status, Notes, IdempotencyKey, CreatedBy, CreatedAt, OrderId)
                    VALUES (@ParishId, @Receipt, @Today, @OMember, @CustomerName, @OSub + @OFee, NULL, 0, 0, @ORate, @OTax, @OTotal,
                            @Paid, @Paid - @OTotal, @OCurrency, 1, @Note, @IdempotencyKey, @UserId, @Now, @OrderId);

                    SET @OutSaleId = SCOPE_IDENTITY();

                    INSERT INTO Parish.StoreSaleLine (SaleId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, DiscountAmount, TaxAmount, LineTotal)
                    SELECT @OutSaleId, @ParishId, ol.ItemId, ol.ItemName, ol.ItemCode, ol.Quantity, ol.UnitPrice, ol.LineSubtotal, 0, ol.TaxAmount, ol.LineTotal
                    FROM Parish.StoreOrderLine AS ol
                    WHERE ol.OrderId = @OrderId
                    ORDER BY ol.Id;

                    -- the fee line: no item, one unit, already counted as returned (a delivery fee is never returned through a return)
                    IF @OFee > 0
                        INSERT INTO Parish.StoreSaleLine (SaleId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, DiscountAmount, TaxAmount, LineTotal, ReturnedQuantity, RefundedAmount)
                        VALUES (@OutSaleId, @ParishId, NULL, N'Delivery Fee', NULL, 1, @OFee, @OFee, 0, 0, @OFee, 1, 0);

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

                    UPDATE Parish.StoreDelivery SET DeliveredAt = @Now, UpdatedAt = @Now, UpdatedBy = @UserId WHERE OrderId = @OrderId;

                    UPDATE Parish.StoreOrder SET Status = 9, SaleId = @OutSaleId, UpdatedAt = @Now, UpdatedBy = @UserId WHERE Id = @OrderId;

                    INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@OrderId, @ParishId, @OStatus, 9, N'Delivered And Paid', @UserId, @Now);
                    INSERT INTO Parish.StoreDeliveryHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@OrderId, @ParishId, @OStatus, 9, ISNULL(@Note, N'Delivered And Paid'), @UserId, @Now);

                    SELECT @Res = 1, @OutTotal = @OTotal, @OutChange = @Paid - @OTotal;
                END;

                -- A refusal is decided before the first write, so ending the transaction is a commit in both cases; a failure after the first write is an error: the CATCH below rolls back.
                IF @Own = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @Own = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreDeliveryDeliveredSave;
                THROW;
            END CATCH;
        END;

        SELECT @Res AS Result, CASE WHEN @Res = 1 THEN @OrderId END AS OrderId, CASE WHEN @Res = 1 THEN @OutSaleId END AS SaleId, CASE WHEN @Res = 1 THEN @Receipt END AS ReceiptNumber,
               CASE WHEN @Res = 1 THEN @OutTotal END AS Total, CASE WHEN @Res = 1 THEN @OutChange END AS ChangeDue, @Replay AS Replayed,
               CASE WHEN @Res = 1 THEN @OMember END AS MemberId, CASE WHEN @Res = 1 THEN (SELECT UserId FROM Parish.Member WHERE Id = @OMember) END AS MemberUserId,
               CASE WHEN @Res = 1 THEN @ONumber END AS OrderNumber, CASE WHEN @Res = 1 THEN CAST(9 AS tinyint) END AS Status;
    END
    ELSE IF @ActionId = 11  -- delivery failed: Shipped or Out For Delivery -> Delivery Failed (the reason is required; the stock stays out)
    BEGIN
        DECLARE @FlRes int = 0, @FlNumber nvarchar(30), @FlMember int, @FlStatus tinyint, @FlFul tinyint, @FlOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        IF @Reason IS NULL
            SET @FlRes = -13;
        ELSE
        BEGIN
            BEGIN TRY
                IF @FlOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreDeliveryFailSave;

                SELECT @FlStatus = Status, @FlFul = FulfilmentType, @FlNumber = OrderNumber, @FlMember = MemberId
                FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @OrderId AND ParishId = @ParishId;

                IF @FlStatus IS NULL
                    SET @FlRes = 0;
                ELSE IF @FlFul <> 2
                    SET @FlRes = -42;
                ELSE IF @FlStatus = 6
                    SET @FlRes = -38;
                ELSE IF @FlStatus NOT IN (7, 8)
                    SET @FlRes = -36;
                ELSE
                BEGIN
                    UPDATE Parish.StoreDelivery SET FailureReason = @Reason, UpdatedAt = @Now, UpdatedBy = @UserId WHERE OrderId = @OrderId;
                    UPDATE Parish.StoreOrder SET Status = 10, UpdatedAt = @Now, UpdatedBy = @UserId WHERE Id = @OrderId;

                    INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@OrderId, @ParishId, @FlStatus, 10, N'Delivery Failed', @UserId, @Now);
                    INSERT INTO Parish.StoreDeliveryHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@OrderId, @ParishId, @FlStatus, 10, LEFT(@Reason, 300), @UserId, @Now);

                    SET @FlRes = 1;
                END;

                IF @FlOwn = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @FlOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreDeliveryFailSave;
                THROW;
            END CATCH;
        END;

        SELECT @FlRes AS Result, CASE WHEN @FlRes = 1 THEN @OrderId END AS OrderId, CASE WHEN @FlRes = 1 THEN @FlNumber END AS OrderNumber, CASE WHEN @FlRes = 1 THEN @FlMember END AS MemberId,
               CASE WHEN @FlRes = 1 THEN (SELECT UserId FROM Parish.Member WHERE Id = @FlMember) END AS MemberUserId, CASE WHEN @FlRes = 1 THEN CAST(10 AS tinyint) END AS Status;
    END
    ELSE IF @ActionId = 12  -- return to the parish: Delivery Failed -> Returned To Parish; the quantities go back into stock except the damaged items
    BEGIN
        DECLARE @RtRes int = 0, @RtNumber nvarchar(30), @RtMember int, @RtStatus tinyint, @RtFul tinyint, @RtRestocked int = 0, @RtDamaged int = 0, @RtOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        BEGIN TRY
            IF @RtOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreDeliveryReturnSave;

            SELECT @RtStatus = Status, @RtFul = FulfilmentType, @RtNumber = OrderNumber, @RtMember = MemberId
            FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @OrderId AND ParishId = @ParishId;

            DECLARE @RtCalc TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ItemId int NOT NULL, Qty int NOT NULL, Stock int NULL, IsDamaged bit NOT NULL);

            IF @RtStatus IS NULL
                SET @RtRes = 0;
            ELSE IF @RtFul <> 2
                SET @RtRes = -42;
            ELSE IF @RtStatus = 6
                SET @RtRes = -38;
            ELSE IF @RtStatus <> 10
                SET @RtRes = -36;
            ELSE IF EXISTS (SELECT 1 FROM @Damaged AS dm WHERE NOT EXISTS (SELECT 1 FROM Parish.StoreOrderLine AS ol WHERE ol.OrderId = @OrderId AND ol.ItemId = dm.ItemId))
                SET @RtRes = -11;
            ELSE IF EXISTS (SELECT 1 FROM @Damaged) AND @Note IS NULL
                SET @RtRes = -13;
            ELSE
            BEGIN
                -- the item rows are locked in item order
                INSERT INTO @RtCalc (ItemId, Qty, Stock, IsDamaged)
                SELECT ol.ItemId, ol.Quantity, i.Quantity, CAST(CASE WHEN dm.ItemId IS NULL THEN 0 ELSE 1 END AS bit)
                FROM Parish.StoreOrderLine AS ol
                LEFT JOIN Parish.StoreItem AS i WITH (UPDLOCK, HOLDLOCK) ON i.Id = ol.ItemId AND i.ParishId = @ParishId
                LEFT JOIN @Damaged AS dm ON dm.ItemId = ol.ItemId
                WHERE ol.OrderId = @OrderId
                ORDER BY ol.ItemId;

                IF EXISTS (SELECT 1 FROM @RtCalc WHERE IsDamaged = 0 AND (Stock IS NULL OR Stock + Qty > 99999))
                    SET @RtRes = -11;
                ELSE
                BEGIN
                    DECLARE @RtMoved TABLE (ItemId int NOT NULL PRIMARY KEY, QuantityBefore int NOT NULL, QuantityAfter int NOT NULL);

                    UPDATE i
                    SET Quantity = i.Quantity + c.Qty, QuantityUpdatedAt = @Now, UpdatedBy = @UserId, UpdatedAt = @Now
                    OUTPUT inserted.Id, deleted.Quantity, inserted.Quantity INTO @RtMoved (ItemId, QuantityBefore, QuantityAfter)
                    FROM Parish.StoreItem AS i
                    INNER JOIN @RtCalc AS c ON c.ItemId = i.Id AND c.IsDamaged = 0
                    WHERE i.ParishId = @ParishId;

                    INSERT INTO Parish.StoreStockMovement (ParishId, ItemId, MovementType, QuantityChange, QuantityBefore, QuantityAfter, Reason, Reference, MovementDate, CreatedBy, CreatedAt)
                    SELECT @ParishId, m.ItemId, 9, m.QuantityAfter - m.QuantityBefore, m.QuantityBefore, m.QuantityAfter, LEFT(@Note, 250), @RtNumber, @Today, @UserId, @Now
                    FROM @RtMoved AS m;

                    INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
                    SELECT @ParishId, m.ItemId, N'Quantity', CAST(m.QuantityBefore AS nvarchar(20)), CAST(m.QuantityAfter AS nvarchar(20)), LEFT(N'Delivery Return: ' + @RtNumber, 100), @UserId, @Now
                    FROM @RtMoved AS m;

                    SELECT @RtRestocked = ISNULL(SUM(CASE WHEN IsDamaged = 0 THEN Qty END), 0), @RtDamaged = ISNULL(SUM(CASE WHEN IsDamaged = 1 THEN Qty END), 0) FROM @RtCalc;

                    UPDATE Parish.StoreOrder SET Status = 11, UpdatedAt = @Now, UpdatedBy = @UserId WHERE Id = @OrderId;

                    INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@OrderId, @ParishId, 10, 11, N'Returned To Parish', @UserId, @Now);
                    INSERT INTO Parish.StoreDeliveryHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                    VALUES (@OrderId, @ParishId, 10, 11, ISNULL(@Note, N'Returned To Parish'), @UserId, @Now);

                    SET @RtRes = 1;
                END;
            END;

            IF @RtOwn = 1 COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @RtOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreDeliveryReturnSave;
            THROW;
        END CATCH;

        SELECT @RtRes AS Result, CASE WHEN @RtRes = 1 THEN @OrderId END AS OrderId, CASE WHEN @RtRes = 1 THEN @RtNumber END AS OrderNumber, CASE WHEN @RtRes = 1 THEN @RtMember END AS MemberId,
               CASE WHEN @RtRes = 1 THEN (SELECT UserId FROM Parish.Member WHERE Id = @RtMember) END AS MemberUserId, CASE WHEN @RtRes = 1 THEN CAST(11 AS tinyint) END AS Status,
               CASE WHEN @RtRes = 1 THEN @RtRestocked END AS RestockedUnits, CASE WHEN @RtRes = 1 THEN @RtDamaged END AS DamagedUnits;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_StoreSale_Manage
    @ActionId                int,
    @ParishId                int,
    @UserId                  int            = NULL,
    @RoleId                  int            = NULL,
    @SaleId                  bigint         = NULL,
    @ReceiptNumber           nvarchar(30)   = NULL,
    @ReturnId                bigint         = NULL,
    @MemberId                int            = NULL,
    @CustomerName            nvarchar(150)  = NULL,
    @DiscountType            tinyint        = NULL,
    @DiscountValue           decimal(18, 2) = NULL,
    @Notes                   nvarchar(500)  = NULL,
    @IdempotencyKey          nvarchar(64)   = NULL,
    @Lines                   Parish.StoreSaleLineType    READONLY,
    @Payments                Parish.StoreSalePaymentType READONLY,
    @ReturnLines             Parish.StoreReturnLineType  READONLY,
    @Reason                  nvarchar(250)  = NULL,
    @RefundMethod            tinyint        = NULL,
    @PaymentMethod           tinyint        = NULL,
    @SaleStatus              tinyint        = NULL,
    @CategoryId              int            = NULL,
    @DateFrom                date           = NULL,
    @DateTo                  date           = NULL,
    @TaxRate                 decimal(5, 2)  = NULL,
    @ReceiptPrefix           nvarchar(10)   = NULL,
    @ReceiptFooter           nvarchar(250)  = NULL,
    @ReturnPeriodDays        int            = NULL,
    @StaffMaxDiscountPercent decimal(5, 2)  = NULL,
    @PageNumber              int            = 1,
    @PageSize                int            = 10,
    @Search                  nvarchar(100)  = NULL,
    @SortBy                  nvarchar(50)   = NULL,
    @SortDescending          bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = (SELECT Today FROM Parish.fn_StoreToday(@ParishId));

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @SortBy = LOWER(NULLIF(LTRIM(RTRIM(@SortBy)), N''));
    SET @IdempotencyKey = NULLIF(LTRIM(RTRIM(@IdempotencyKey)), N'');

    IF @ActionId = 1        -- create a sale
    BEGIN
        DECLARE @Res int = 0, @NewSaleId bigint, @Receipt nvarchar(30), @OutTotal decimal(18, 2) = 0, @OutChange decimal(18, 2) = 0, @Replay bit = 0, @FailItem int;
        DECLARE @ExistId bigint, @ExMember int, @ExDType tinyint, @ExDValue decimal(18, 2), @ExReceipt nvarchar(30), @ExTotal decimal(18, 2), @ExChange decimal(18, 2);

        SET @CustomerName = NULLIF(LTRIM(RTRIM(@CustomerName)), N'');
        SET @Notes = NULLIF(LTRIM(RTRIM(@Notes)), N'');
        SET @DiscountValue = ISNULL(@DiscountValue, 0);

        IF @IdempotencyKey IS NOT NULL
            SELECT @ExistId = Id, @ExMember = MemberId, @ExDType = DiscountType, @ExDValue = DiscountValue, @ExReceipt = ReceiptNumber, @ExTotal = Total, @ExChange = ChangeDue
            FROM Parish.StoreSale
            WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

        IF @ExistId IS NOT NULL
        BEGIN
            -- the same key with the same content is a repeat of the first submission; with other content it is refused
            IF ISNULL(@MemberId, 0) = ISNULL(@ExMember, 0) AND ISNULL(@DiscountType, 0) = ISNULL(@ExDType, 0) AND @DiscountValue = @ExDValue
               AND NOT EXISTS (SELECT ItemId, Quantity FROM @Lines EXCEPT SELECT ItemId, Quantity FROM Parish.StoreSaleLine WHERE SaleId = @ExistId)
               AND NOT EXISTS (SELECT ItemId, Quantity FROM Parish.StoreSaleLine WHERE SaleId = @ExistId EXCEPT SELECT ItemId, Quantity FROM @Lines)
               AND NOT EXISTS (SELECT Method, Amount FROM @Payments EXCEPT SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExistId)
               AND NOT EXISTS (SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExistId EXCEPT SELECT Method, Amount FROM @Payments)
                SELECT @Res = 1, @Replay = 1, @NewSaleId = @ExistId, @Receipt = @ExReceipt, @OutTotal = @ExTotal, @OutChange = @ExChange;
            ELSE
                SET @Res = -29;
        END
        ELSE IF (SELECT COUNT(1) FROM @Lines) NOT BETWEEN 1 AND 100
            SET @Res = -28;
        ELSE IF EXISTS (SELECT 1 FROM @Lines WHERE Quantity < 1 OR Quantity > 99999)
            SET @Res = -11;
        ELSE IF EXISTS (SELECT 1 FROM @Payments WHERE Method NOT BETWEEN 1 AND 4)
            SET @Res = -27;
        ELSE IF EXISTS (SELECT 1 FROM @Payments WHERE Amount <= 0 OR Amount > 99999999.99)
            SET @Res = -11;
        ELSE IF EXISTS (SELECT 1 FROM @Payments WHERE Parish.fn_StoreLooksLikeCardNumber(Reference) = 1)
            SET @Res = -30;
        ELSE IF (@DiscountType IS NULL AND @DiscountValue <> 0) OR @DiscountType NOT IN (1, 2) OR @DiscountValue < 0 OR (@DiscountType = 1 AND @DiscountValue > 100)
            SET @Res = -11;
        ELSE IF @MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
            SET @Res = 0;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
            SET @Res = 0;
        ELSE
            SET @Res = 2;   -- 2 = the checks of the request passed; the rest is decided under the item locks

        IF @Res = 2
        BEGIN
            SET @Res = 0;
            DECLARE @Own bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
            DECLARE @Rate decimal(5, 2), @Prefix nvarchar(10), @StaffMax decimal(5, 2), @Currency nvarchar(3);
            DECLARE @Subtotal decimal(18, 2), @DiscAmt decimal(18, 2) = 0, @TaxSum decimal(18, 2), @Total decimal(18, 2), @Paid decimal(18, 2), @Cash decimal(18, 2), @MaxRow int, @Seq int;

            BEGIN TRY
                IF @Own = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreSaleSave;

                DECLARE @Calc TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ItemId int NOT NULL, ItemName nvarchar(150) NULL, ItemCode nvarchar(30) NULL, Qty int NOT NULL, UnitPrice decimal(18, 2) NULL,
                                     Sub decimal(18, 2) NULL, Disc decimal(18, 2) NOT NULL DEFAULT (0), Tax decimal(18, 2) NOT NULL DEFAULT (0), Stock int NULL, ItemStatus tinyint NULL);

                -- the item rows are locked in item order, so two sales of the same items can neither oversell the last units nor deadlock
                INSERT INTO @Calc (ItemId, ItemName, ItemCode, Qty, UnitPrice, Sub, Stock, ItemStatus)
                SELECT l.ItemId, i.Name, i.Code, l.Quantity, CAST(i.Price AS decimal(18, 2)), CAST(i.Price AS decimal(18, 2)) * l.Quantity, i.AvailableQuantity, i.PublishStatus
                FROM @Lines AS l
                LEFT JOIN Parish.StoreItem AS i WITH (UPDLOCK, HOLDLOCK) ON i.Id = l.ItemId AND i.ParishId = @ParishId AND i.IsDeleted = 0
                ORDER BY l.ItemId;

                SELECT TOP (1) @FailItem = ItemId FROM @Calc WHERE ItemStatus IS NULL OR ItemStatus = 4 OR UnitPrice IS NULL ORDER BY RowNo;
                IF @FailItem IS NOT NULL
                    SET @Res = -24;

                IF @Res = 0
                BEGIN
                    SELECT TOP (1) @FailItem = ItemId FROM @Calc WHERE Qty > Stock ORDER BY RowNo;
                    IF @FailItem IS NOT NULL
                        SET @Res = -23;
                END;

                IF @Res = 0
                BEGIN
                    SELECT @Rate = ISNULL(s.TaxRate, 0), @Prefix = ISNULL(s.ReceiptPrefix, N'R'), @StaffMax = ISNULL(s.StaffMaxDiscountPercent, 10)
                    FROM (SELECT 1 AS One) AS o
                    LEFT JOIN Parish.StoreSalesSetting AS s ON s.ParishId = @ParishId;

                    SELECT @Currency = Currency FROM Parish.StoreSetting WHERE ParishId = @ParishId;
                    SELECT @Subtotal = SUM(Sub) FROM @Calc;

                    SET @DiscAmt = CASE WHEN @DiscountType = 1 THEN CAST(ROUND(@Subtotal * @DiscountValue / 100, 2) AS decimal(18, 2)) WHEN @DiscountType = 2 THEN @DiscountValue ELSE 0 END;

                    IF @DiscAmt > @Subtotal
                        SET @Res = -11;
                    ELSE IF (@RoleId IS NULL OR @RoleId NOT IN (1, 6)) AND @DiscAmt > ROUND(@Subtotal * @StaffMax / 100, 2)
                        SET @Res = -21;
                END;

                IF @Res = 0
                BEGIN
                    -- the discount is shared across the lines in proportion to their subtotal; the line with the largest subtotal takes the rounding remainder
                    IF @Subtotal > 0 AND @DiscAmt > 0
                    BEGIN
                        UPDATE @Calc SET Disc = CAST(ROUND(@DiscAmt * Sub / @Subtotal, 2) AS decimal(18, 2));
                        SELECT TOP (1) @MaxRow = RowNo FROM @Calc ORDER BY Sub DESC, RowNo;
                        UPDATE @Calc SET Disc = Disc + (@DiscAmt - (SELECT SUM(Disc) FROM @Calc)) WHERE RowNo = @MaxRow;
                    END;

                    UPDATE @Calc SET Tax = CAST(ROUND((Sub - Disc) * @Rate / 100, 2) AS decimal(18, 2));
                    SELECT @TaxSum = SUM(Tax) FROM @Calc;
                    SET @Total = @Subtotal - @DiscAmt + @TaxSum;

                    SELECT @Paid = ISNULL(SUM(Amount), 0), @Cash = ISNULL(SUM(CASE WHEN Method = 1 THEN Amount ELSE 0 END), 0) FROM @Payments;

                    IF @Paid < @Total OR @Paid - @Total > @Cash
                        SET @Res = -22;
                END;

                IF @Res = 0
                BEGIN
                    UPDATE Parish.StoreNumberSequence WITH (UPDLOCK, HOLDLOCK) SET @Seq = LastNumber = LastNumber + 1 WHERE ParishId = @ParishId AND SequenceType = 1;
                    IF @@ROWCOUNT = 0
                    BEGIN
                        INSERT INTO Parish.StoreNumberSequence (ParishId, SequenceType, LastNumber) VALUES (@ParishId, 1, 1);
                        SET @Seq = 1;
                    END;

                    SET @Receipt = @Prefix + N'-' + CASE WHEN @Seq > 999999 THEN CAST(@Seq AS nvarchar(10)) ELSE RIGHT(N'000000' + CAST(@Seq AS nvarchar(10)), 6) END;

                    IF @CustomerName IS NULL AND @MemberId IS NOT NULL
                        SELECT @CustomerName = LEFT(FirstName + N' ' + LastName, 150) FROM Parish.Member WHERE Id = @MemberId;

                    INSERT INTO Parish.StoreSale (ParishId, ReceiptNumber, SaleDate, MemberId, CustomerName, Subtotal, DiscountType, DiscountValue, DiscountAmount, TaxRate, TaxAmount, Total,
                                                  AmountPaid, ChangeDue, Currency, Status, Notes, IdempotencyKey, CreatedBy, CreatedAt)
                    VALUES (@ParishId, @Receipt, @Today, @MemberId, @CustomerName, @Subtotal, @DiscountType, @DiscountValue, @DiscAmt, @Rate, @TaxSum, @Total,
                            @Paid, @Paid - @Total, @Currency, 1, @Notes, @IdempotencyKey, @UserId, @Now);

                    SET @NewSaleId = SCOPE_IDENTITY();

                    INSERT INTO Parish.StoreSaleLine (SaleId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, DiscountAmount, TaxAmount, LineTotal)
                    SELECT @NewSaleId, @ParishId, c.ItemId, c.ItemName, c.ItemCode, c.Qty, c.UnitPrice, c.Sub, c.Disc, c.Tax, c.Sub - c.Disc + c.Tax
                    FROM @Calc AS c
                    ORDER BY c.RowNo;

                    INSERT INTO Parish.StoreSalePayment (SaleId, ParishId, Method, Amount, Reference)
                    SELECT @NewSaleId, @ParishId, p.Method, p.Amount, NULLIF(LTRIM(RTRIM(p.Reference)), N'')
                    FROM @Payments AS p;

                    -- the Sale movements, set-based: the quantity of every item, one movement and one history row per item
                    DECLARE @Moved TABLE (ItemId int NOT NULL PRIMARY KEY, QuantityBefore int NOT NULL, QuantityAfter int NOT NULL);

                    UPDATE i
                    SET Quantity = i.Quantity - c.Qty, QuantityUpdatedAt = @Now, UpdatedBy = @UserId, UpdatedAt = @Now
                    OUTPUT inserted.Id, deleted.Quantity, inserted.Quantity INTO @Moved (ItemId, QuantityBefore, QuantityAfter)
                    FROM Parish.StoreItem AS i
                    INNER JOIN @Calc AS c ON c.ItemId = i.Id
                    WHERE i.ParishId = @ParishId;

                    INSERT INTO Parish.StoreStockMovement (ParishId, ItemId, MovementType, QuantityChange, QuantityBefore, QuantityAfter, Reference, MovementDate, CreatedBy, CreatedAt)
                    SELECT @ParishId, m.ItemId, 6, m.QuantityAfter - m.QuantityBefore, m.QuantityBefore, m.QuantityAfter, @Receipt, @Today, @UserId, @Now
                    FROM @Moved AS m;

                    INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
                    SELECT @ParishId, m.ItemId, N'Quantity', CAST(m.QuantityBefore AS nvarchar(20)), CAST(m.QuantityAfter AS nvarchar(20)), LEFT(N'Sale: ' + @Receipt, 100), @UserId, @Now
                    FROM @Moved AS m;

                    SELECT @Res = 1, @Receipt = @Receipt, @OutTotal = @Total, @OutChange = @Paid - @Total;
                END;

                -- A refusal is decided before the first write, so ending the transaction is a commit in both cases (and releases the item locks); a ROLLBACK is not allowed
                -- inside an INSERT-EXEC, which a caller may use. A failure after the first write is an error: the CATCH below rolls back.
                IF @Own = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @Own = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreSaleSave;
                THROW;
            END CATCH;
        END;

        SELECT @Res AS Result, CASE WHEN @Res = 1 THEN @NewSaleId END AS SaleId, CASE WHEN @Res = 1 THEN @Receipt END AS ReceiptNumber, CASE WHEN @Res = 1 THEN @OutTotal END AS Total,
               CASE WHEN @Res = 1 THEN @OutChange END AS ChangeDue, @Replay AS Replayed, CASE WHEN @Res IN (-23, -24) THEN @FailItem END AS FailedItemId;
    END
    ELSE IF @ActionId = 2   -- get one sale: header, lines, payments, returns
    BEGIN
        SET @ReceiptNumber = NULLIF(LTRIM(RTRIM(@ReceiptNumber)), N'');

        DECLARE @GetId bigint = (SELECT TOP (1) Id FROM Parish.StoreSale WHERE ParishId = @ParishId AND ((@SaleId IS NOT NULL AND Id = @SaleId) OR (@SaleId IS NULL AND ReceiptNumber = @ReceiptNumber)));
        DECLARE @GetPeriod int = (SELECT CASE WHEN s.ParishId IS NULL THEN 30 ELSE s.ReturnPeriodDays END FROM (SELECT 1 AS One) AS o LEFT JOIN Parish.StoreSalesSetting AS s ON s.ParishId = @ParishId);

        SELECT sa.Id AS SaleId, sa.ReceiptNumber, sa.SaleDate, sa.MemberId, CASE WHEN m.Id IS NULL THEN NULL ELSE LEFT(m.FirstName + N' ' + m.LastName, 150) END AS MemberName, sa.CustomerName,
               sa.Subtotal, sa.DiscountType, sa.DiscountValue, sa.DiscountAmount, sa.TaxRate, sa.TaxAmount, sa.Total, sa.AmountPaid, sa.ChangeDue, sa.Currency, sa.Status, sa.Notes,
               sa.CreatedAt, sa.CreatedBy, NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS CreatedByName,
               ss.StoreName, ss.Location, ss.ContactPhone, sset.ReceiptFooter,
               ISNULL((SELECT SUM(r.RefundAmount) FROM Parish.StoreReturn AS r WHERE r.SaleId = sa.Id), 0) AS RefundedTotal,
               @GetPeriod AS ReturnPeriodDays,
               CAST(CASE WHEN @GetPeriod IS NULL THEN NULL ELSE DATEADD(DAY, @GetPeriod, sa.SaleDate) END AS date) AS ReturnAllowedUntil,
               CAST(CASE WHEN (@GetPeriod IS NULL OR @Today <= DATEADD(DAY, @GetPeriod, sa.SaleDate))
                          AND EXISTS (SELECT 1 FROM Parish.StoreSaleLine AS l WHERE l.SaleId = sa.Id AND l.ReturnedQuantity < l.Quantity) THEN 1 ELSE 0 END AS bit) AS CanReturn
        FROM Parish.StoreSale AS sa
        LEFT JOIN Parish.Member AS m ON m.Id = sa.MemberId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = sa.CreatedBy
        LEFT JOIN Parish.StoreSetting AS ss ON ss.ParishId = sa.ParishId
        LEFT JOIN Parish.StoreSalesSetting AS sset ON sset.ParishId = sa.ParishId
        WHERE sa.Id = @GetId AND sa.ParishId = @ParishId;

        SELECT l.Id AS LineId, l.ItemId, l.ItemName, l.ItemCode, l.Quantity, l.UnitPrice, l.LineSubtotal, l.DiscountAmount, l.TaxAmount, l.LineTotal, l.ReturnedQuantity,
               l.Quantity - l.ReturnedQuantity AS ReturnableQuantity, l.RefundedAmount
        FROM Parish.StoreSaleLine AS l
        WHERE l.SaleId = @GetId AND l.ParishId = @ParishId
        ORDER BY l.Id;

        SELECT p.Id AS PaymentId, p.Method, CHOOSE(p.Method, N'Cash', N'Card', N'Check', N'Other') AS MethodName, p.Amount, p.Reference
        FROM Parish.StoreSalePayment AS p
        WHERE p.SaleId = @GetId AND p.ParishId = @ParishId
        ORDER BY p.Id;

        SELECT r.Id AS ReturnId, r.ReturnNumber, r.ReturnDate, r.RefundAmount, r.RefundMethod
        FROM Parish.StoreReturn AS r
        WHERE r.SaleId = @GetId AND r.ParishId = @ParishId
        ORDER BY r.Id;
    END
    ELSE IF @ActionId = 3   -- sales history: one page, then the total count
    BEGIN
        -- the page of ids first (filter, sort, offset on the covering index), then the item count and the payment methods of those rows only
        DECLARE @Page TABLE (Pos int IDENTITY (1, 1) PRIMARY KEY, SaleId bigint NOT NULL);

        INSERT INTO @Page (SaleId)
        SELECT sa.Id
        FROM Parish.StoreSale AS sa
        WHERE sa.ParishId = @ParishId
          AND (@DateFrom IS NULL OR sa.SaleDate >= @DateFrom)
          AND (@DateTo IS NULL OR sa.SaleDate <= @DateTo)
          AND (@SaleStatus IS NULL OR sa.Status = @SaleStatus)
          AND (@MemberId IS NULL OR sa.MemberId = @MemberId)
          AND (@PaymentMethod IS NULL OR EXISTS (SELECT 1 FROM Parish.StoreSalePayment AS p WHERE p.SaleId = sa.Id AND p.Method = @PaymentMethod))
          AND (@Search IS NULL OR sa.Id IN (SELECT s2.Id FROM Parish.StoreSale AS s2 WHERE s2.ParishId = @ParishId AND s2.ReceiptNumber LIKE @Search + N'%' UNION SELECT s3.Id FROM Parish.StoreSale AS s3 WHERE s3.ParishId = @ParishId AND s3.CustomerName LIKE @Search + N'%'))
        ORDER BY CASE WHEN @SortBy = N'receipt' AND @SortDescending = 1 THEN sa.ReceiptNumber END DESC,
                 CASE WHEN @SortBy = N'receipt' AND @SortDescending = 0 THEN sa.ReceiptNumber END ASC,
                 CASE WHEN @SortBy = N'total' AND @SortDescending = 1 THEN sa.Total END DESC,
                 CASE WHEN @SortBy = N'total' AND @SortDescending = 0 THEN sa.Total END ASC,
                 CASE WHEN @SortBy = N'customer' AND @SortDescending = 1 THEN sa.CustomerName END DESC,
                 CASE WHEN @SortBy = N'customer' AND @SortDescending = 0 THEN sa.CustomerName END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN sa.SaleDate END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN sa.Id END ASC,
                 sa.SaleDate DESC,
                 sa.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT sa.Id AS SaleId, sa.ReceiptNumber, sa.SaleDate, sa.MemberId, sa.CustomerName, sa.Subtotal, sa.DiscountAmount, sa.TaxAmount, sa.Total, sa.Status,
               ISNULL(lc.ItemCount, 0) AS ItemCount, pm.PaymentMethods, sa.CreatedAt
        FROM @Page AS pg
        INNER JOIN Parish.StoreSale AS sa ON sa.Id = pg.SaleId
        OUTER APPLY (SELECT SUM(l.Quantity) AS ItemCount FROM Parish.StoreSaleLine AS l WHERE l.SaleId = sa.Id) AS lc
        OUTER APPLY (SELECT STRING_AGG(x.MethodName, N', ') WITHIN GROUP (ORDER BY x.Method) AS PaymentMethods
                     FROM (SELECT DISTINCT p.Method, CHOOSE(p.Method, N'Cash', N'Card', N'Check', N'Other') AS MethodName FROM Parish.StoreSalePayment AS p WHERE p.SaleId = sa.Id) AS x) AS pm
        ORDER BY pg.Pos;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreSale AS sa
        WHERE sa.ParishId = @ParishId
          AND (@DateFrom IS NULL OR sa.SaleDate >= @DateFrom)
          AND (@DateTo IS NULL OR sa.SaleDate <= @DateTo)
          AND (@SaleStatus IS NULL OR sa.Status = @SaleStatus)
          AND (@MemberId IS NULL OR sa.MemberId = @MemberId)
          AND (@PaymentMethod IS NULL OR EXISTS (SELECT 1 FROM Parish.StoreSalePayment AS p WHERE p.SaleId = sa.Id AND p.Method = @PaymentMethod))
          AND (@Search IS NULL OR sa.Id IN (SELECT s2.Id FROM Parish.StoreSale AS s2 WHERE s2.ParishId = @ParishId AND s2.ReceiptNumber LIKE @Search + N'%' UNION SELECT s3.Id FROM Parish.StoreSale AS s3 WHERE s3.ParishId = @ParishId AND s3.CustomerName LIKE @Search + N'%'))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 4   -- sales summary of a range
    BEGIN
        SET @DateTo = ISNULL(@DateTo, @Today);
        SET @DateFrom = ISNULL(@DateFrom, DATEFROMPARTS(YEAR(@DateTo), MONTH(@DateTo), 1));

        SELECT s.SalesCount, s.GrossSales, s.Discounts, s.Tax, s.TotalSales, r.ReturnsCount, r.ReturnsTotal, s.TotalSales - r.ReturnsTotal AS NetSales, @DateFrom AS DateFrom, @DateTo AS DateTo
        FROM (SELECT COUNT(1) AS SalesCount, ISNULL(SUM(Subtotal), 0) AS GrossSales, ISNULL(SUM(DiscountAmount), 0) AS Discounts, ISNULL(SUM(TaxAmount), 0) AS Tax, ISNULL(SUM(Total), 0) AS TotalSales
              FROM Parish.StoreSale WHERE ParishId = @ParishId AND SaleDate >= @DateFrom AND SaleDate <= @DateTo) AS s
        CROSS JOIN (SELECT COUNT(1) AS ReturnsCount, ISNULL(SUM(RefundAmount), 0) AS ReturnsTotal
                    FROM Parish.StoreReturn WHERE ParishId = @ParishId AND ReturnDate >= @DateFrom AND ReturnDate <= @DateTo) AS r;
    END
    ELSE IF @ActionId = 5   -- items for the New Sale: a short list, unpaged (at most 30)
    BEGIN
        SELECT TOP (30) i.Id AS ItemId, i.Name, i.Code, i.CategoryId, c.Name AS CategoryName, CAST(i.Price AS decimal(18, 2)) AS Price, i.AvailableQuantity AS Quantity, u.Name AS UnitName
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4 AND i.Price IS NOT NULL
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN i.AvailableQuantity > 0 THEN 0 ELSE 1 END, i.Name, i.Id
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- members for the New Sale: a short list, unpaged (at most 20)
    BEGIN
        SELECT TOP (20) m.Id AS MemberId, m.Code, LEFT(m.FirstName + N' ' + m.LastName, 201) AS FullName, m.Mobile, m.Email
        FROM Parish.Member AS m
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND (@Search IS NULL OR m.FirstName LIKE @Search + N'%' OR m.LastName LIKE @Search + N'%' OR m.Code LIKE @Search + N'%' OR m.Mobile LIKE @Search + N'%' OR m.Email LIKE @Search + N'%')
        ORDER BY m.LastName, m.FirstName, m.Id
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- create a return
    BEGIN
        DECLARE @RRes int = 0, @RReturnId bigint, @RNumber nvarchar(30), @RRefund decimal(18, 2) = 0, @RReplay bit = 0, @RFailLine bigint, @RFailItem int;
        DECLARE @RExistId bigint, @RExSale bigint, @RExMethod tinyint, @RExNumber nvarchar(30), @RExAmount decimal(18, 2);

        SET @Reason = NULLIF(LTRIM(RTRIM(@Reason)), N'');
        SET @Notes = NULLIF(LTRIM(RTRIM(@Notes)), N'');

        IF @IdempotencyKey IS NOT NULL
            SELECT @RExistId = Id, @RExSale = SaleId, @RExMethod = RefundMethod, @RExNumber = ReturnNumber, @RExAmount = RefundAmount
            FROM Parish.StoreReturn
            WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

        DECLARE @RSaleDate date = (SELECT SaleDate FROM Parish.StoreSale WHERE Id = @SaleId AND ParishId = @ParishId);

        IF @RExistId IS NOT NULL
        BEGIN
            IF @RExSale = @SaleId AND @RExMethod = @RefundMethod
               AND NOT EXISTS (SELECT SaleLineId, Quantity, Restock FROM @ReturnLines EXCEPT SELECT SaleLineId, Quantity, Restock FROM Parish.StoreReturnLine WHERE ReturnId = @RExistId)
               AND NOT EXISTS (SELECT SaleLineId, Quantity, Restock FROM Parish.StoreReturnLine WHERE ReturnId = @RExistId EXCEPT SELECT SaleLineId, Quantity, Restock FROM @ReturnLines)
                SELECT @RRes = 1, @RReplay = 1, @RReturnId = @RExistId, @RNumber = @RExNumber, @RRefund = @RExAmount;
            ELSE
                SET @RRes = -29;
        END
        ELSE IF @RSaleDate IS NULL
            SET @RRes = 0;
        ELSE IF @Reason IS NULL
            SET @RRes = -13;
        ELSE IF @RefundMethod IS NULL OR @RefundMethod NOT BETWEEN 1 AND 4
            SET @RRes = -27;
        ELSE IF @RefundMethod <> 2 AND EXISTS (SELECT 1 FROM Parish.StoreSalePayment WHERE SaleId = @SaleId AND ParishId = @ParishId AND AttemptId IS NOT NULL)
            SET @RRes = -52;   -- the sale was paid online: its money goes back through the gateway (the refund method Card) and by no other way
        ELSE IF (SELECT COUNT(1) FROM @ReturnLines) NOT BETWEEN 1 AND 100
            SET @RRes = -28;
        ELSE IF EXISTS (SELECT 1 FROM @ReturnLines WHERE Quantity < 1 OR Quantity > 99999)
            SET @RRes = -11;
        ELSE
            SET @RRes = 2;

        IF @RRes = 2
        BEGIN
            SET @RRes = 0;
            DECLARE @ROwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
            DECLARE @RPeriod int = (SELECT CASE WHEN s.ParishId IS NULL THEN 30 ELSE s.ReturnPeriodDays END FROM (SELECT 1 AS One) AS o LEFT JOIN Parish.StoreSalesSetting AS s ON s.ParishId = @ParishId);
            DECLARE @RSeq int, @RPrefix nvarchar(10) = N'RT';
            DECLARE @RKey nvarchar(64), @RRefundId bigint, @RCreateRes int, @RCreateRep bit, @RAStatus tinyint, @ARest decimal(18, 2);

            IF @RPeriod IS NOT NULL AND DATEDIFF(DAY, @RSaleDate, @Today) > @RPeriod
                SET @RRes = -25;

            IF @RRes = 0
            BEGIN
            BEGIN TRY
                IF @ROwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreReturnSave;

                -- the sale row is locked first: two returns of one sale are applied one after the other
                DECLARE @RSaleLock bigint = (SELECT Id FROM Parish.StoreSale WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SaleId AND ParishId = @ParishId);

                -- a sale funded online: its order row and then its attempt row are locked right after the sale row and before any line or item (the lock order of every payment step), so the refund
                -- created below can never wait against a callback, a cancel or a hand-over
                DECLARE @ROrder bigint = (SELECT OrderId FROM Parish.StoreSale WHERE Id = @SaleId AND ParishId = @ParishId);
                DECLARE @RAttempt int = (SELECT TOP (1) AttemptId FROM Parish.StoreSalePayment WHERE SaleId = @SaleId AND ParishId = @ParishId AND AttemptId IS NOT NULL);
                IF @RAttempt IS NOT NULL
                BEGIN
                    SELECT @ROrder = Id FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK) WHERE Id = @ROrder AND ParishId = @ParishId;
                    SELECT @RAttempt = Id FROM Parish.StorePaymentAttempt WITH (UPDLOCK, HOLDLOCK) WHERE Id = @RAttempt;
                END;

                DECLARE @RC TABLE (SaleLineId bigint NOT NULL PRIMARY KEY, ItemId int NULL, Qty int NOT NULL, Restock bit NOT NULL, LineQty int NULL, Returned int NULL, LineTotal decimal(18, 2) NULL,
                                   Refunded decimal(18, 2) NULL, Refund decimal(18, 2) NULL);

                INSERT INTO @RC (SaleLineId, ItemId, Qty, Restock, LineQty, Returned, LineTotal, Refunded)
                SELECT r.SaleLineId, sl.ItemId, r.Quantity, r.Restock, sl.Quantity, sl.ReturnedQuantity, sl.LineTotal, sl.RefundedAmount
                FROM @ReturnLines AS r
                LEFT JOIN Parish.StoreSaleLine AS sl WITH (UPDLOCK, HOLDLOCK) ON sl.Id = r.SaleLineId AND sl.SaleId = @SaleId AND sl.ParishId = @ParishId;

                SELECT TOP (1) @RFailLine = SaleLineId FROM @RC WHERE ItemId IS NULL ORDER BY SaleLineId;
                IF @RFailLine IS NOT NULL
                    SET @RRes = 0;
                ELSE
                BEGIN
                    SELECT TOP (1) @RFailLine = SaleLineId FROM @RC WHERE Qty > LineQty - Returned ORDER BY SaleLineId;
                    IF @RFailLine IS NOT NULL
                        SET @RRes = -26;
                END;

                IF @RFailLine IS NULL
                BEGIN
                    -- the refund of a line is its share of the line total; the last units of a line take what is left, so the refunds of a line never exceed its total
                    UPDATE @RC
                    SET Refund = CASE WHEN Returned + Qty = LineQty THEN LineTotal - Refunded
                                      WHEN CAST(ROUND(LineTotal * Qty / LineQty, 2) AS decimal(18, 2)) > LineTotal - Refunded THEN LineTotal - Refunded
                                      ELSE CAST(ROUND(LineTotal * Qty / LineQty, 2) AS decimal(18, 2)) END;

                    -- a restock may not take an item above the quantity limit (the item rows are locked)
                    SELECT TOP (1) @RFailItem = rc.ItemId
                    FROM @RC AS rc
                    INNER JOIN Parish.StoreItem AS i WITH (UPDLOCK, HOLDLOCK) ON i.Id = rc.ItemId AND i.ParishId = @ParishId
                    WHERE rc.Restock = 1 AND i.Quantity + rc.Qty > 99999;

                    IF @RFailItem IS NOT NULL
                        SET @RRes = -11;
                END;

                -- the refund of a sale funded online is decided before the first write: the payment must still be Paid (or Disputed) and the refunds of the attempt may not exceed what was paid
                IF @RRes = 0 AND @RFailLine IS NULL AND @RAttempt IS NOT NULL
                BEGIN
                    SELECT @RRefund = SUM(Refund) FROM @RC;

                    IF @RRefund > 0
                    BEGIN
                        SELECT @RAStatus = a.Status, @ARest = a.Amount - ISNULL((SELECT SUM(r.Amount) FROM Parish.StorePaymentRefund AS r WHERE r.AttemptId = a.Id AND r.Status <> 4), 0)
                        FROM Parish.StorePaymentAttempt AS a WHERE a.Id = @RAttempt;

                        IF @RAStatus NOT IN (4, 9)
                            SET @RRes = -48;
                        ELSE IF @RRefund > @ARest
                            SET @RRes = -51;
                    END;
                END;

                IF @RRes = 0 AND @RFailLine IS NULL
                BEGIN
                    SELECT @RRefund = SUM(Refund) FROM @RC;

                    UPDATE Parish.StoreNumberSequence WITH (UPDLOCK, HOLDLOCK) SET @RSeq = LastNumber = LastNumber + 1 WHERE ParishId = @ParishId AND SequenceType = 2;
                    IF @@ROWCOUNT = 0
                    BEGIN
                        INSERT INTO Parish.StoreNumberSequence (ParishId, SequenceType, LastNumber) VALUES (@ParishId, 2, 1);
                        SET @RSeq = 1;
                    END;

                    SET @RNumber = @RPrefix + N'-' + CASE WHEN @RSeq > 999999 THEN CAST(@RSeq AS nvarchar(10)) ELSE RIGHT(N'000000' + CAST(@RSeq AS nvarchar(10)), 6) END;

                    INSERT INTO Parish.StoreReturn (ParishId, SaleId, ReturnNumber, ReturnDate, Reason, RefundMethod, RefundAmount, Notes, IdempotencyKey, CreatedBy, CreatedAt)
                    VALUES (@ParishId, @SaleId, @RNumber, @Today, @Reason, @RefundMethod, @RRefund, @Notes, @IdempotencyKey, @UserId, @Now);

                    SET @RReturnId = SCOPE_IDENTITY();

                    -- one refund through the gateway for this return (UX_StorePaymentRefund_Return: one refund per return); the service sends it after the commit
                    IF @RAttempt IS NOT NULL AND @RRefund > 0
                    BEGIN
                        SET @RKey = N'RET-' + CAST(@RReturnId AS nvarchar(20));
                        EXEC Parish.usp_StorePayment_RefundCreate @AttemptId = @RAttempt, @ReturnId = @RReturnId, @Kind = 2, @Amount = @RRefund, @Reason = @Reason, @ApprovedBy = @UserId,
                             @IdempotencyKey = @RKey, @ManualOnly = 0, @RefundId = @RRefundId OUTPUT, @Result = @RCreateRes OUTPUT, @Replayed = @RCreateRep OUTPUT;

                        IF @RCreateRes <> 1
                            THROW 50037, 'The Refund Of The Return Could Not Be Created.', 1;   -- cannot happen after the check above; the CATCH rolls the whole return back
                    END;

                    INSERT INTO Parish.StoreReturnLine (ReturnId, ParishId, SaleLineId, ItemId, Quantity, RefundAmount, Restock)
                    SELECT @RReturnId, @ParishId, rc.SaleLineId, rc.ItemId, rc.Qty, rc.Refund, rc.Restock
                    FROM @RC AS rc
                    ORDER BY rc.SaleLineId;

                    UPDATE sl
                    SET ReturnedQuantity = sl.ReturnedQuantity + rc.Qty, RefundedAmount = sl.RefundedAmount + rc.Refund
                    FROM Parish.StoreSaleLine AS sl
                    INNER JOIN @RC AS rc ON rc.SaleLineId = sl.Id;

                    UPDATE Parish.StoreSale
                    SET Status = CASE WHEN (SELECT SUM(l.Quantity - l.ReturnedQuantity) FROM Parish.StoreSaleLine AS l WHERE l.SaleId = @SaleId) = 0 THEN 3 ELSE 2 END
                    WHERE Id = @SaleId AND ParishId = @ParishId;

                    -- the Return movements of the restocked lines, set-based
                    DECLARE @RMoved TABLE (ItemId int NOT NULL PRIMARY KEY, QuantityBefore int NOT NULL, QuantityAfter int NOT NULL);

                    UPDATE i
                    SET Quantity = i.Quantity + rc.Qty, QuantityUpdatedAt = @Now, UpdatedBy = @UserId, UpdatedAt = @Now
                    OUTPUT inserted.Id, deleted.Quantity, inserted.Quantity INTO @RMoved (ItemId, QuantityBefore, QuantityAfter)
                    FROM Parish.StoreItem AS i
                    INNER JOIN @RC AS rc ON rc.ItemId = i.Id AND rc.Restock = 1
                    WHERE i.ParishId = @ParishId;

                    INSERT INTO Parish.StoreStockMovement (ParishId, ItemId, MovementType, QuantityChange, QuantityBefore, QuantityAfter, Reason, Reference, MovementDate, CreatedBy, CreatedAt)
                    SELECT @ParishId, m.ItemId, 7, m.QuantityAfter - m.QuantityBefore, m.QuantityBefore, m.QuantityAfter, @Reason, @RNumber, @Today, @UserId, @Now
                    FROM @RMoved AS m;

                    INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
                    SELECT @ParishId, m.ItemId, N'Quantity', CAST(m.QuantityBefore AS nvarchar(20)), CAST(m.QuantityAfter AS nvarchar(20)), LEFT(N'Return: ' + @RNumber, 100), @UserId, @Now
                    FROM @RMoved AS m;

                    SET @RRes = 1;
                END;

                -- A refusal is decided before the first write (see action 1), so ending the transaction is a commit in both cases.
                IF @ROwn = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @ROwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StoreReturnSave;
                THROW;
            END CATCH;
            END;
        END;

        SELECT @RRes AS Result, CASE WHEN @RRes = 1 THEN @RReturnId END AS ReturnId, CASE WHEN @RRes = 1 THEN @RNumber END AS ReturnNumber, CASE WHEN @RRes = 1 THEN @RRefund END AS RefundAmount,
               @RReplay AS Replayed, CASE WHEN @RRes IN (0, -26) THEN @RFailLine END AS FailedLineId;
    END
    ELSE IF @ActionId = 8   -- returns list: one page, the total count, the totals
    BEGIN
        -- the page of ids first, then the details of those rows only
        DECLARE @RPage TABLE (Pos int IDENTITY (1, 1) PRIMARY KEY, ReturnId bigint NOT NULL);

        INSERT INTO @RPage (ReturnId)
        SELECT r.Id
        FROM Parish.StoreReturn AS r
        INNER JOIN Parish.StoreSale AS sa ON sa.Id = r.SaleId
        WHERE r.ParishId = @ParishId
          AND (@DateFrom IS NULL OR r.ReturnDate >= @DateFrom)
          AND (@DateTo IS NULL OR r.ReturnDate <= @DateTo)
          AND (@SaleId IS NULL OR r.SaleId = @SaleId)
          AND (@Search IS NULL OR r.ReturnNumber LIKE @Search + N'%' OR sa.ReceiptNumber LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'number' AND @SortDescending = 1 THEN r.ReturnNumber END DESC,
                 CASE WHEN @SortBy = N'number' AND @SortDescending = 0 THEN r.ReturnNumber END ASC,
                 CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN r.RefundAmount END DESC,
                 CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN r.RefundAmount END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN r.ReturnDate END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN r.Id END ASC,
                 r.ReturnDate DESC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id AS ReturnId, r.ReturnNumber, r.ReturnDate, r.SaleId, sa.ReceiptNumber, sa.CustomerName, r.RefundMethod, CHOOSE(r.RefundMethod, N'Cash', N'Card', N'Check', N'Other') AS RefundMethodName,
               r.RefundAmount, r.Reason, ISNULL(lc.UnitCount, 0) AS UnitCount, NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS ApprovedByName
        FROM @RPage AS pg
        INNER JOIN Parish.StoreReturn AS r ON r.Id = pg.ReturnId
        INNER JOIN Parish.StoreSale AS sa ON sa.Id = r.SaleId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = r.CreatedBy
        OUTER APPLY (SELECT SUM(l.Quantity) AS UnitCount FROM Parish.StoreReturnLine AS l WHERE l.ReturnId = r.Id) AS lc
        ORDER BY pg.Pos;

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(r.RefundAmount), 0) AS RefundTotal
        FROM Parish.StoreReturn AS r
        INNER JOIN Parish.StoreSale AS sa ON sa.Id = r.SaleId
        WHERE r.ParishId = @ParishId
          AND (@DateFrom IS NULL OR r.ReturnDate >= @DateFrom)
          AND (@DateTo IS NULL OR r.ReturnDate <= @DateTo)
          AND (@SaleId IS NULL OR r.SaleId = @SaleId)
          AND (@Search IS NULL OR r.ReturnNumber LIKE @Search + N'%' OR sa.ReceiptNumber LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 9   -- get one return: header, lines
    BEGIN
        SELECT r.Id AS ReturnId, r.ReturnNumber, r.ReturnDate, r.SaleId, sa.ReceiptNumber, sa.CustomerName, r.Reason, r.RefundMethod, CHOOSE(r.RefundMethod, N'Cash', N'Card', N'Check', N'Other') AS RefundMethodName,
               r.RefundAmount, r.Notes, r.CreatedAt, NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS ApprovedByName, sa.Currency, ss.StoreName
        FROM Parish.StoreReturn AS r
        INNER JOIN Parish.StoreSale AS sa ON sa.Id = r.SaleId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = r.CreatedBy
        LEFT JOIN Parish.StoreSetting AS ss ON ss.ParishId = r.ParishId
        WHERE r.Id = @ReturnId AND r.ParishId = @ParishId;

        SELECT l.Id AS ReturnLineId, l.SaleLineId, l.ItemId, sl.ItemName, sl.ItemCode, l.Quantity, l.RefundAmount, l.Restock
        FROM Parish.StoreReturnLine AS l
        INNER JOIN Parish.StoreSaleLine AS sl ON sl.Id = l.SaleLineId
        WHERE l.ReturnId = @ReturnId AND l.ParishId = @ParishId
        ORDER BY l.Id;
    END
    ELSE IF @ActionId = 10  -- get the sales settings
    BEGIN
        SELECT ISNULL(s.TaxRate, CAST(0 AS decimal(5, 2))) AS TaxRate, ISNULL(s.ReceiptPrefix, N'R') AS ReceiptPrefix, s.ReceiptFooter,
               CASE WHEN s.ParishId IS NULL THEN 30 ELSE s.ReturnPeriodDays END AS ReturnPeriodDays, ISNULL(s.StaffMaxDiscountPercent, CAST(10 AS decimal(5, 2))) AS StaffMaxDiscountPercent,
               ss.Currency, s.UpdatedAt
        FROM (SELECT 1 AS One) AS o
        LEFT JOIN Parish.StoreSalesSetting AS s ON s.ParishId = @ParishId
        LEFT JOIN Parish.StoreSetting AS ss ON ss.ParishId = @ParishId;
    END
    ELSE IF @ActionId = 11  -- save the sales settings
    BEGIN
        SET @ReceiptPrefix = NULLIF(LTRIM(RTRIM(@ReceiptPrefix)), N'');
        SET @ReceiptFooter = NULLIF(LTRIM(RTRIM(@ReceiptFooter)), N'');

        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        IF @TaxRate IS NULL OR @TaxRate < 0 OR @TaxRate > 100 OR @ReceiptPrefix IS NULL OR @ReceiptPrefix LIKE N'%[^A-Za-z0-9-]%' OR (@ReturnPeriodDays IS NOT NULL AND (@ReturnPeriodDays < 0 OR @ReturnPeriodDays > 3650))
           OR @StaffMaxDiscountPercent IS NULL OR @StaffMaxDiscountPercent < 0 OR @StaffMaxDiscountPercent > 100
        BEGIN
            SELECT -11 AS Result;
            RETURN;
        END;

        UPDATE Parish.StoreSalesSetting
        SET TaxRate = @TaxRate, ReceiptPrefix = @ReceiptPrefix, ReceiptFooter = @ReceiptFooter, ReturnPeriodDays = @ReturnPeriodDays, StaffMaxDiscountPercent = @StaffMaxDiscountPercent,
            UpdatedBy = @UserId, UpdatedAt = @Now
        WHERE ParishId = @ParishId;

        IF @@ROWCOUNT = 0
            INSERT INTO Parish.StoreSalesSetting (ParishId, TaxRate, ReceiptPrefix, ReceiptFooter, ReturnPeriodDays, StaffMaxDiscountPercent, UpdatedBy, UpdatedAt)
            VALUES (@ParishId, @TaxRate, @ReceiptPrefix, @ReceiptFooter, @ReturnPeriodDays, @StaffMaxDiscountPercent, @UserId, @Now);

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 12  -- report: daily sales
    BEGIN
        SET @DateTo = ISNULL(@DateTo, @Today);
        SET @DateFrom = ISNULL(@DateFrom, DATEFROMPARTS(YEAR(@DateTo), MONTH(@DateTo), 1));
        IF DATEDIFF(DAY, @DateFrom, @DateTo) > 365
            SET @DateFrom = DATEADD(DAY, -365, @DateTo);

        DECLARE @Days TABLE (ReportDate date NOT NULL PRIMARY KEY, SalesCount int NOT NULL, Subtotal decimal(18, 2) NOT NULL, Discount decimal(18, 2) NOT NULL, Tax decimal(18, 2) NOT NULL,
                             Total decimal(18, 2) NOT NULL, ReturnsCount int NOT NULL, ReturnsAmount decimal(18, 2) NOT NULL, NetSales decimal(18, 2) NOT NULL);

        INSERT INTO @Days (ReportDate, SalesCount, Subtotal, Discount, Tax, Total, ReturnsCount, ReturnsAmount, NetSales)
        SELECT COALESCE(s.D, r.D), ISNULL(s.SalesCount, 0), ISNULL(s.Subtotal, 0), ISNULL(s.Discount, 0), ISNULL(s.Tax, 0), ISNULL(s.Total, 0), ISNULL(r.ReturnsCount, 0), ISNULL(r.ReturnsAmount, 0),
               ISNULL(s.Total, 0) - ISNULL(r.ReturnsAmount, 0)
        FROM (SELECT SaleDate AS D, COUNT(1) AS SalesCount, SUM(Subtotal) AS Subtotal, SUM(DiscountAmount) AS Discount, SUM(TaxAmount) AS Tax, SUM(Total) AS Total
              FROM Parish.StoreSale WHERE ParishId = @ParishId AND SaleDate >= @DateFrom AND SaleDate <= @DateTo GROUP BY SaleDate) AS s
        FULL OUTER JOIN (SELECT ReturnDate AS D, COUNT(1) AS ReturnsCount, SUM(RefundAmount) AS ReturnsAmount
                         FROM Parish.StoreReturn WHERE ParishId = @ParishId AND ReturnDate >= @DateFrom AND ReturnDate <= @DateTo GROUP BY ReturnDate) AS r ON r.D = s.D;

        SELECT ReportDate, SalesCount, Subtotal, Discount, Tax, Total, ReturnsCount, ReturnsAmount, NetSales
        FROM @Days
        ORDER BY CASE WHEN @SortBy = N'total' AND @SortDescending = 1 THEN Total END DESC,
                 CASE WHEN @SortBy = N'total' AND @SortDescending = 0 THEN Total END ASC,
                 CASE WHEN @SortBy = N'sales' AND @SortDescending = 1 THEN SalesCount END DESC,
                 CASE WHEN @SortBy = N'sales' AND @SortDescending = 0 THEN SalesCount END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN ReportDate END ASC,
                 ReportDate DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Days;

        SELECT ISNULL(SUM(SalesCount), 0) AS SalesCount, ISNULL(SUM(Subtotal), 0) AS Subtotal, ISNULL(SUM(Discount), 0) AS Discount, ISNULL(SUM(Tax), 0) AS Tax, ISNULL(SUM(Total), 0) AS Total,
               ISNULL(SUM(ReturnsCount), 0) AS ReturnsCount, ISNULL(SUM(ReturnsAmount), 0) AS ReturnsAmount, ISNULL(SUM(NetSales), 0) AS NetSales, @DateFrom AS DateFrom, @DateTo AS DateTo
        FROM @Days;
    END
    ELSE IF @ActionId = 13  -- report: item sales
    BEGIN
        SET @DateTo = ISNULL(@DateTo, @Today);
        SET @DateFrom = ISNULL(@DateFrom, DATEFROMPARTS(YEAR(@DateTo), MONTH(@DateTo), 1));

        DECLARE @Items TABLE (ItemId int NOT NULL PRIMARY KEY, ItemCode nvarchar(30) NULL, ItemName nvarchar(150) NOT NULL, CategoryName nvarchar(100) NOT NULL, QuantitySold int NOT NULL,
                              QuantityReturned int NOT NULL, NetQuantity int NOT NULL, GrossAmount decimal(18, 2) NOT NULL, RefundedAmount decimal(18, 2) NOT NULL, NetAmount decimal(18, 2) NOT NULL);

        INSERT INTO @Items (ItemId, ItemCode, ItemName, CategoryName, QuantitySold, QuantityReturned, NetQuantity, GrossAmount, RefundedAmount, NetAmount)
        SELECT i.Id, i.Code, i.Name, c.Name, ISNULL(s.Qty, 0), ISNULL(r.Qty, 0), ISNULL(s.Qty, 0) - ISNULL(r.Qty, 0), ISNULL(s.Amount, 0), ISNULL(r.Amount, 0), ISNULL(s.Amount, 0) - ISNULL(r.Amount, 0)
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN (SELECT l.ItemId, SUM(l.Quantity) AS Qty, SUM(l.LineTotal) AS Amount
                   FROM Parish.StoreSale AS sa
                   INNER JOIN Parish.StoreSaleLine AS l ON l.SaleId = sa.Id
                   WHERE sa.ParishId = @ParishId AND sa.SaleDate >= @DateFrom AND sa.SaleDate <= @DateTo
                   GROUP BY l.ItemId) AS s ON s.ItemId = i.Id
        LEFT JOIN (SELECT rl.ItemId, SUM(rl.Quantity) AS Qty, SUM(rl.RefundAmount) AS Amount
                   FROM Parish.StoreReturn AS rt
                   INNER JOIN Parish.StoreReturnLine AS rl ON rl.ReturnId = rt.Id
                   WHERE rt.ParishId = @ParishId AND rt.ReturnDate >= @DateFrom AND rt.ReturnDate <= @DateTo
                   GROUP BY rl.ItemId) AS r ON r.ItemId = i.Id
        WHERE i.ParishId = @ParishId AND (s.ItemId IS NOT NULL OR r.ItemId IS NOT NULL)
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%');

        SELECT ItemId, ItemCode, ItemName, CategoryName, QuantitySold, QuantityReturned, NetQuantity, GrossAmount, RefundedAmount, NetAmount
        FROM @Items
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN ItemCode END DESC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN ItemCode END ASC,
                 CASE WHEN @SortBy = N'sold' AND @SortDescending = 1 THEN QuantitySold END DESC,
                 CASE WHEN @SortBy = N'sold' AND @SortDescending = 0 THEN QuantitySold END ASC,
                 CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN NetAmount END DESC,
                 CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN NetAmount END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN ItemName END DESC,
                 ItemName ASC,
                 ItemId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Items;

        SELECT COUNT(1) AS TotalItems, ISNULL(SUM(QuantitySold), 0) AS QuantitySold, ISNULL(SUM(QuantityReturned), 0) AS QuantityReturned, ISNULL(SUM(GrossAmount), 0) AS GrossAmount,
               ISNULL(SUM(RefundedAmount), 0) AS RefundedAmount, ISNULL(SUM(NetAmount), 0) AS NetAmount
        FROM @Items;
    END
    ELSE IF @ActionId = 14  -- report: payment summary, always the four methods, then the totals
    BEGIN
        SET @DateTo = ISNULL(@DateTo, @Today);
        SET @DateFrom = ISNULL(@DateFrom, DATEFROMPARTS(YEAR(@DateTo), MONTH(@DateTo), 1));

        DECLARE @Pay TABLE (Method tinyint NOT NULL PRIMARY KEY, MethodName nvarchar(10) NOT NULL, PaymentsCount int NOT NULL, Received decimal(18, 2) NOT NULL, RefundsCount int NOT NULL,
                            Refunds decimal(18, 2) NOT NULL, Net decimal(18, 2) NOT NULL);

        INSERT INTO @Pay (Method, MethodName, PaymentsCount, Received, RefundsCount, Refunds, Net)
        SELECT m.Method, m.MethodName, ISNULL(p.PaymentsCount, 0),
               ISNULL(p.Amount, 0) - CASE WHEN m.Method = 1 THEN ISNULL(ch.ChangeGiven, 0) ELSE 0 END,
               ISNULL(r.RefundsCount, 0), ISNULL(r.Amount, 0),
               ISNULL(p.Amount, 0) - CASE WHEN m.Method = 1 THEN ISNULL(ch.ChangeGiven, 0) ELSE 0 END - ISNULL(r.Amount, 0)
        FROM (VALUES (CAST(1 AS tinyint), N'Cash'), (CAST(2 AS tinyint), N'Card'), (CAST(3 AS tinyint), N'Check'), (CAST(4 AS tinyint), N'Other')) AS m (Method, MethodName)
        LEFT JOIN (SELECT pa.Method, COUNT(1) AS PaymentsCount, SUM(pa.Amount) AS Amount
                   FROM Parish.StoreSale AS sa
                   INNER JOIN Parish.StoreSalePayment AS pa ON pa.SaleId = sa.Id
                   WHERE sa.ParishId = @ParishId AND sa.SaleDate >= @DateFrom AND sa.SaleDate <= @DateTo
                   GROUP BY pa.Method) AS p ON p.Method = m.Method
        LEFT JOIN (SELECT SUM(ChangeDue) AS ChangeGiven FROM Parish.StoreSale WHERE ParishId = @ParishId AND SaleDate >= @DateFrom AND SaleDate <= @DateTo) AS ch ON 1 = 1
        LEFT JOIN (SELECT RefundMethod, COUNT(1) AS RefundsCount, SUM(RefundAmount) AS Amount
                   FROM Parish.StoreReturn WHERE ParishId = @ParishId AND ReturnDate >= @DateFrom AND ReturnDate <= @DateTo GROUP BY RefundMethod) AS r ON r.RefundMethod = m.Method;

        SELECT Method, MethodName, PaymentsCount, Received, RefundsCount, Refunds, Net FROM @Pay ORDER BY Method;

        SELECT ISNULL(SUM(PaymentsCount), 0) AS PaymentsCount, ISNULL(SUM(Received), 0) AS Received, ISNULL(SUM(RefundsCount), 0) AS RefundsCount, ISNULL(SUM(Refunds), 0) AS Refunds,
               ISNULL(SUM(Net), 0) AS Net, @DateFrom AS DateFrom, @DateTo AS DateTo
        FROM @Pay;
    END
    ELSE IF @ActionId = 15  -- sale options of the caller
    BEGIN
        SELECT ISNULL(s.TaxRate, CAST(0 AS decimal(5, 2))) AS TaxRate, ss.Currency, ISNULL(s.ReceiptPrefix, N'R') AS ReceiptPrefix,
               CAST(CASE WHEN @RoleId IN (1, 6) THEN 1 ELSE 0 END AS bit) AS CanDiscountAny,
               CASE WHEN @RoleId IN (1, 6) THEN CAST(100 AS decimal(5, 2)) ELSE ISNULL(s.StaffMaxDiscountPercent, CAST(10 AS decimal(5, 2))) END AS MaxDiscountPercent,
               CASE WHEN s.ParishId IS NULL THEN 30 ELSE s.ReturnPeriodDays END AS ReturnPeriodDays,
               ISNULL(ss.StoreName, N'Parish Store') AS StoreName, CAST(ISNULL(ss.IsEnabled, 0) AS bit) AS IsEnabled, @Today AS Today
        FROM (SELECT 1 AS One) AS o
        LEFT JOIN Parish.StoreSalesSetting AS s ON s.ParishId = @ParishId
        LEFT JOIN Parish.StoreSetting AS ss ON ss.ParishId = @ParishId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO


