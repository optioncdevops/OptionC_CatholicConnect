-- Virtual Store v5, phase E: review fixes of the delivery scripts (Doc/Backend/VirtualStorePhaseE.md, "Review fixes"). Depends on 588 to 592. Safe to run more than once (CREATE OR ALTER). Run with sqlcmd -I.
-- Both procedures are the latest definitions (590 and 591) with these changes only; every other line is copied unchanged:
--   Parish.usp_StoreShop_Manage
--     action 5  S1 a repeated idempotency key is a replay only when the member, the note, the fulfilment type AND, for a delivery, the saved address (recipient, address line 1, ZIP) match the first order; else -29.
--               S2 inside the transaction (after the member lock, before the item locks) the zone is read again WITH (UPDLOCK, HOLDLOCK): deleted, inactive or no longer covering the ZIP -> -40;
--                  the locked fee and free-above amount are used. Lock order: member, zone, items, then the writes. The zone save and delete (usp_StoreDelivery_Manage 3 and 4) lock a zone row
--                  first and take no member or item lock, so no wait cycle exists; a save or delete waits for a placing order and then sees its order (-44) or the change is seen by the next order.
--     action 7  S4 the member never reads a staff text: the status history shows a fixed text per status (never the office note of a change, complete or extend), CancelReason is answered only for a
--               cancel of the member's own (CancelSource 1) or the system text of an expiry (3), never the office's reason (2). The staff text stays in the history table (office views).
--   Parish.usp_StoreDelivery_Manage
--     action 10 S3 after the order lock the idempotency key is looked up again: a repeat that arrived while the first delivery was running answers the replay (Result 1, Replayed 1), not -36.
--     actions 3 and 4 unchanged logic (comments only).
-- Check: Source/Tests/Database/Parish/virtual-store/db-test-588-delivery.sql, db-test-583-orders.sql and db-test-586-security.sql.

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
               CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish') AS StatusName,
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
               CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish') AS StatusName,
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
               CHOOSE(h.ToStatus, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish') AS ToStatusName,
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
        DECLARE @ExSaleId bigint, @ExOrder bigint, @ExReceipt nvarchar(30), @ExTotal decimal(18, 2), @ExChange decimal(18, 2);

        SELECT @OStatus = Status, @OFul = FulfilmentType, @OMember = MemberId, @ONumber = OrderNumber, @OSub = Subtotal, @ORate = TaxRate, @OTax = TaxAmount, @OFee = DeliveryFee, @OTotal = Total, @OCurrency = Currency
        FROM Parish.StoreOrder
        WHERE Id = @OrderId AND ParishId = @ParishId;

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
            -- the same key for the same order with the same payments is a repeat of the first submission; anything else is refused
            IF ISNULL(@ExOrder, 0) = @OrderId
               AND NOT EXISTS (SELECT Method, Amount FROM @Payments EXCEPT SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExSaleId)
               AND NOT EXISTS (SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExSaleId EXCEPT SELECT Method, Amount FROM @Payments)
                SELECT @Res = 1, @Replay = 1, @OutSaleId = @ExSaleId, @Receipt = @ExReceipt, @OutTotal = @ExTotal, @OutChange = @ExChange;
            ELSE
                SET @Res = -29;
        END
        ELSE IF @OStatus = 6
            SET @Res = -38;
        ELSE IF @OStatus NOT IN (7, 8)
            SET @Res = -36;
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
                SELECT @OStatus = Status FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK) WHERE Id = @OrderId AND ParishId = @ParishId;

                -- the key is looked up again under the order lock: a repeat that waited for the first delivery of this order is a replay (never -36)
                SELECT @ExSaleId = NULL, @ExOrder = NULL, @ExReceipt = NULL, @ExTotal = NULL, @ExChange = NULL;
                IF @IdempotencyKey IS NOT NULL
                    SELECT @ExSaleId = Id, @ExOrder = OrderId, @ExReceipt = ReceiptNumber, @ExTotal = Total, @ExChange = ChangeDue
                    FROM Parish.StoreSale
                    WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

                IF @ExSaleId IS NOT NULL
                BEGIN
                    IF ISNULL(@ExOrder, 0) = @OrderId
                       AND NOT EXISTS (SELECT Method, Amount FROM @Payments EXCEPT SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExSaleId)
                       AND NOT EXISTS (SELECT Method, Amount FROM Parish.StoreSalePayment WHERE SaleId = @ExSaleId EXCEPT SELECT Method, Amount FROM @Payments)
                        SELECT @Res = 1, @Replay = 1, @OutSaleId = @ExSaleId, @Receipt = @ExReceipt, @OutTotal = @ExTotal, @OutChange = @ExChange;
                    ELSE
                        SET @Res = -29;
                END
                ELSE IF @OStatus = 6
                    SET @Res = -38;
                ELSE IF @OStatus NOT IN (7, 8)
                    SET @Res = -36;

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
        DECLARE @ExistId bigint, @ExMember int, @ExNotes nvarchar(500), @ExNumber nvarchar(30), @ExTotal decimal(18, 2), @ExExpires datetime2(3), @ExFul tinyint, @ExRecip nvarchar(100), @ExLine1 nvarchar(120), @ExZip nvarchar(10);
        DECLARE @Fulfil tinyint = ISNULL(@FulfilmentType, 1), @DZoneId int, @DZoneFee decimal(10, 2), @DZoneFree decimal(10, 2), @DFee decimal(10, 2) = 0, @AddrOk bit = 0, @LockedZone int;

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
                   @ExRecip = d.RecipientName, @ExLine1 = d.AddressLine1, @ExZip = d.Zip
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
            IF @ExMember = @MemberId AND ISNULL(@ExNotes, N'') = ISNULL(@Notes, N'') AND @ExFul = @Fulfil
               AND (@Fulfil = 1 OR (ISNULL(@ExRecip, N'') = ISNULL(@RecipientName, N'') AND ISNULL(@ExLine1, N'') = ISNULL(@AddressLine1, N'') AND ISNULL(@ExZip, N'') = ISNULL(@Zip, N'')))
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
                    SELECT @ExistId = o.Id, @ExMember = o.MemberId, @ExNotes = o.Notes, @ExNumber = o.OrderNumber, @ExTotal = o.Total, @ExExpires = o.ExpiresAt, @ExFul = o.FulfilmentType,
                           @ExRecip = d.RecipientName, @ExLine1 = d.AddressLine1, @ExZip = d.Zip
                    FROM Parish.StoreOrder AS o
                    LEFT JOIN Parish.StoreDelivery AS d ON d.OrderId = o.Id
                    WHERE o.ParishId = @ParishId AND o.IdempotencyKey = @IdempotencyKey;

                IF @ExistId IS NOT NULL
                BEGIN
                    IF @ExMember = @MemberId AND ISNULL(@ExNotes, N'') = ISNULL(@Notes, N'') AND @ExFul = @Fulfil
                       AND (@Fulfil = 1 OR (ISNULL(@ExRecip, N'') = ISNULL(@RecipientName, N'') AND ISNULL(@ExLine1, N'') = ISNULL(@AddressLine1, N'') AND ISNULL(@ExZip, N'') = ISNULL(@Zip, N'')))
                        SELECT @Res = 1, @Replay = 1, @NewOrderId = @ExistId, @OrderNumber = @ExNumber, @OutTotal = @ExTotal, @OutExpires = @ExExpires;
                    ELSE
                        SET @Res = -29;
                END
                ELSE IF (SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @MemberId AND ParishId = @ParishId) NOT BETWEEN 1 AND @MaxLines
                    SET @Res = -33;
                ELSE IF (SELECT COUNT(1) FROM Parish.StoreOrder WHERE MemberId = @MemberId AND ParishId = @ParishId AND Status IN (1, 2, 3, 4)) >= @MaxOpen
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
               o.Subtotal, o.TaxRate, o.TaxAmount, o.Total, o.Currency, o.Notes, o.ExpiresAt, CASE WHEN o.CancelSource IN (1, 3) THEN o.CancelReason END AS CancelReason, o.CancelSource, o.SaleId, sa.ReceiptNumber, o.CreatedAt, o.UpdatedAt,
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

        SELECT h.Id AS HistoryId, h.FromStatus, h.ToStatus, CHOOSE(h.ToStatus, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish') AS ToStatusName,
               CASE WHEN h.FromStatus = h.ToStatus THEN N'Hold Extended'
                    WHEN h.ToStatus = 6 THEN CASE o.CancelSource WHEN 1 THEN N'Cancelled By The Member' WHEN 2 THEN N'Cancelled By The Office' ELSE N'Reservation Expired' END
                    ELSE CHOOSE(h.ToStatus, N'Order Placed', N'Confirmed', N'Packed', N'Ready For Pickup', N'Collected And Paid', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered And Paid', N'Delivery Failed', N'Returned To Parish') END AS Note,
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
