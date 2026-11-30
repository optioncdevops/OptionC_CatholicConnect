-- Virtual Store, review fixes of the validation check (2026-11-27): online-only payment at the database and the delivery zone in use. Depends on 588, 594, 595 and 597. Safe to run more than once
-- (guarded ALTER, CREATE OR ALTER). Run with sqlcmd -I.
--   1 Parish.fn_StorePaymentCanPay: AllowPayAtPickup is always 0 (members pay online only), so a parish that never saved its payment settings can no longer take an order paid at hand-over
--     (usp_StoreOrder_Manage 1 answers -45 for payment mode 1). The column default of Parish.StorePaymentSetting.AllowPayAtPickup is 0 and the rows that held 1 are set to 0.
--   2 Parish.usp_StoreDelivery_Manage (the 597 definition, copied unchanged except two lists): the zone in use check (delete or change a zone, the open orders of a zone in the zone list) counts
--     status 12 Awaiting Payment too, so a delivery order that waits for its payment keeps its zone. The Open Deliveries cards (OpenCount) are unchanged.
-- Check: Source/Tests/Database/Parish/virtual-store/db-test-594-payment.sql (the pay-at-hand-over cases now answer -45), db-test-588-delivery.sql (zone in use with status 12).

CREATE OR ALTER FUNCTION Parish.fn_StorePaymentCanPay (@ParishId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE WHEN ISNULL(ss.IsEnabled, 0) = 1 AND ISNULL(os.OrderingEnabled, 0) = 1 AND ISNULL(ps.OnlinePaymentEnabled, 0) = 1
                      AND ISNULL(pa.IsActive, 0) = 1 AND ISNULL(pa.IsCardEnabled, 0) = 1 AND pa.OrgKeyEncrypted IS NOT NULL THEN 1 ELSE 0 END AS bit) AS CanPay,
           CAST(0 AS bit) AS AllowPayAtPickup,
           ISNULL(ps.PaymentHoldMinutes, 30) AS PaymentHoldMinutes,
           CAST(CASE WHEN ISNULL(pa.IsActive, 0) = 1 AND ISNULL(pa.IsCardEnabled, 0) = 1 AND pa.OrgKeyEncrypted IS NOT NULL THEN 1 ELSE 0 END AS bit) AS AccountReady,
           pa.ProviderOrganizationId
    FROM (SELECT 1 AS One) AS o
    LEFT JOIN Parish.StoreSetting AS ss ON ss.ParishId = @ParishId
    LEFT JOIN Parish.StoreOrderSetting AS os ON os.ParishId = @ParishId
    LEFT JOIN Parish.StorePaymentSetting AS ps ON ps.ParishId = @ParishId
    LEFT JOIN Parish.StorePaymentAccount AS pa ON pa.ParishId = @ParishId
);
GO

IF EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_StorePaymentSetting_PayAtPickup' AND definition = N'((1))')
BEGIN
    ALTER TABLE Parish.StorePaymentSetting DROP CONSTRAINT DF_StorePaymentSetting_PayAtPickup;
    ALTER TABLE Parish.StorePaymentSetting ADD CONSTRAINT DF_StorePaymentSetting_PayAtPickup DEFAULT (0) FOR AllowPayAtPickup;
END
GO

UPDATE Parish.StorePaymentSetting SET AllowPayAtPickup = 0 WHERE AllowPayAtPickup = 1;
GO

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
               (SELECT COUNT(1) FROM Parish.StoreOrder AS o WHERE o.ZoneId = z.Id AND o.Status IN (1, 2, 3, 7, 8, 10, 12)) AS OpenOrders, z.UpdatedAt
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
            ELSE IF EXISTS (SELECT 1 FROM Parish.StoreOrder WHERE ZoneId = @ZoneId AND Status IN (1, 2, 3, 7, 8, 10, 12))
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
