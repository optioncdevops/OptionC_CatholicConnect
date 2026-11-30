-- Virtual Store v5, phase C: stock that is reserved is no longer available (Doc/Backend/VirtualStorePhaseC.md, section 2). Available = Quantity - ReservedQuantity (Parish.StoreItem.AvailableQuantity,
-- script 583). Depends on 485, 578, 579, 580, 582 and 583. Safe to run more than once (CREATE OR ALTER). Run with sqlcmd -I. The three procedures are the ones of 582, 579 and 578 with these changes only
-- (every other line is copied unchanged):
--   Parish.usp_StoreSale_Manage    action 1 (New Sale): the stock check is against the AVAILABLE quantity (a sale cannot take what an order has reserved; -23 as before); action 5 (items for the New
--                                  Sale): the Quantity answered is the available quantity and the items with something available come first. The physical Quantity is still what a sale deducts.
--   Parish.usp_StoreCatalog_Manage every Quantity and every availability status (Out Of Stock, Low Stock, Available) of the member catalogue is computed from the AVAILABLE quantity.
--   Parish.usp_StoreInventory_Manage  action 6 (stock balance) and action 9 (low stock) also answer Reserved and Available; the availability filters and the low stock rule stay on the physical quantity.
-- Plan check: Source/Tests/Database/Parish/virtual-store/db-plan-583-orders.sql; the rules: db-test-583-orders.sql (rolled back).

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
        ELSE IF EXISTS (SELECT 1 FROM @Payments WHERE NULLIF(LTRIM(RTRIM(Reference)), N'') IS NOT NULL
                                                   AND LEN(REPLACE(REPLACE(LTRIM(RTRIM(Reference)), N' ', N''), N'-', N'')) >= 13
                                                   AND REPLACE(REPLACE(LTRIM(RTRIM(Reference)), N' ', N''), N'-', N'') NOT LIKE N'%[^0-9]%')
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

            IF @RPeriod IS NOT NULL AND DATEDIFF(DAY, @RSaleDate, @Today) > @RPeriod
                SET @RRes = -25;

            IF @RRes = 0
            BEGIN
            BEGIN TRY
                IF @ROwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StoreReturnSave;

                -- the sale row is locked first: two returns of one sale are applied one after the other
                DECLARE @RSaleLock bigint = (SELECT Id FROM Parish.StoreSale WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SaleId AND ParishId = @ParishId);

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

CREATE OR ALTER PROCEDURE Parish.usp_StoreCatalog_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int           = NULL,
    @CategoryId     int           = NULL,
    @AvailabilityId tinyint       = NULL,
    @ImageId        int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @DefaultLow int = (SELECT DefaultLowStock FROM Parish.StoreSetting WHERE ParishId = @ParishId);
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = CAST(@Now AS date);
    DECLARE @Enabled bit = 0, @ShowPrices bit = 0, @ShowQuantity bit = 1, @StaleDays int = 30;
    SELECT @Enabled = IsEnabled, @ShowPrices = ShowPrices, @ShowQuantity = ShowQuantity, @StaleDays = StaleAfterDays FROM Parish.StoreSetting WHERE ParishId = @ParishId;
    DECLARE @StaleBefore datetime2(3) = DATEADD(DAY, -@StaleDays, @Now);

    IF @ActionId = 1        -- banner: the store (always answered, so the page can say the store is not available), then the seven hours
    BEGIN
        SELECT ISNULL(s.IsEnabled, 0) AS IsEnabled, ISNULL(s.StoreName, N'Parish Store') AS StoreName, s.About,
               ISNULL(s.Location, CONCAT(p.AddressLine1, N', ', p.City)) AS Location, s.MapLink,
               ISNULL(s.ContactPhone, p.Mobile) AS ContactPhone, ISNULL(s.ContactEmail, p.Email) AS ContactEmail, s.HoursNote,
               CASE WHEN s.NoticeText IS NOT NULL AND (s.NoticeFrom IS NULL OR s.NoticeFrom <= @Today) AND (s.NoticeTo IS NULL OR s.NoticeTo >= @Today) THEN s.NoticeText END AS NoticeText,
               ISNULL(s.ShowPrices, 0) AS ShowPrices, s.Currency, ISNULL(s.ShowQuantity, 1) AS ShowQuantity
        FROM dbo.Parish AS p
        LEFT JOIN Parish.StoreSetting AS s ON s.ParishId = p.Id
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;

        SELECT CAST(d.DayOfWeek AS tinyint) AS DayOfWeek, ISNULL(h.IsOpen, 0) AS IsOpen, h.OpenTime, h.CloseTime
        FROM (VALUES (1), (2), (3), (4), (5), (6), (7)) AS d (DayOfWeek)
        LEFT JOIN Parish.StoreHour AS h ON h.ParishId = @ParishId AND h.DayOfWeek = d.DayOfWeek
        ORDER BY d.DayOfWeek;
    END
    ELSE IF @ActionId = 2   -- list: one page of the published items of the categories in use, then the count
    BEGIN
        SELECT i.Id, i.Name, i.Code, i.ShortDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.AvailableQuantity END AS Quantity, u.Name AS UnitName,
               CAST(CASE WHEN i.AvailableQuantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.AvailableQuantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
               CASE WHEN @ShowPrices = 1 THEN i.Price END AS Price, CASE WHEN @ShowPrices = 1 THEN i.PriceNote END AS PriceNote,
               i.IsFeatured, CAST(CASE WHEN i.NewUntil IS NOT NULL AND i.NewUntil >= @Today THEN 1 ELSE 0 END AS bit) AS IsNew,
               img.Id AS MainImageId, i.QuantityUpdatedAt AS LastUpdated, CAST(CASE WHEN i.QuantityUpdatedAt < @StaleBefore THEN 1 ELSE 0 END AS bit) AS IsStale
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        OUTER APPLY (SELECT TOP (1) m.Id FROM Parish.StoreItemImage AS m WHERE m.ItemId = i.Id ORDER BY m.IsMain DESC, m.SortOrder, m.Id) AS img
        WHERE @Enabled = 1 AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@AvailabilityId IS NULL
               OR (@AvailabilityId = 3 AND i.AvailableQuantity = 0)
               OR (@AvailabilityId = 2 AND i.AvailableQuantity > 0 AND ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.AvailableQuantity <= ISNULL(i.LowStockLevel, @DefaultLow))
               OR (@AvailabilityId = 1 AND i.AvailableQuantity > 0 AND (ISNULL(i.LowStockLevel, @DefaultLow) IS NULL OR i.AvailableQuantity > ISNULL(i.LowStockLevel, @DefaultLow))))
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%' OR i.ShortDescription LIKE N'%' + @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'newest' THEN i.CreatedAt END DESC,
                 CASE WHEN @SortBy = N'newest' THEN i.Id END DESC,
                 CASE WHEN ISNULL(@SortBy, N'featured') = N'featured' THEN i.IsFeatured END DESC,
                 CASE WHEN @SortBy = N'recent' THEN i.QuantityUpdatedAt END DESC,
                 CASE WHEN @SortBy = N'price' AND @ShowPrices = 1 AND @SortDescending = 1 THEN i.Price END DESC,
                 CASE WHEN @SortBy = N'price' AND @ShowPrices = 1 AND @SortDescending = 0 THEN i.Price END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN i.Name END DESC,
                 i.Name ASC,
                 i.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        WHERE @Enabled = 1 AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@AvailabilityId IS NULL
               OR (@AvailabilityId = 3 AND i.AvailableQuantity = 0)
               OR (@AvailabilityId = 2 AND i.AvailableQuantity > 0 AND ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.AvailableQuantity <= ISNULL(i.LowStockLevel, @DefaultLow))
               OR (@AvailabilityId = 1 AND i.AvailableQuantity > 0 AND (ISNULL(i.LowStockLevel, @DefaultLow) IS NULL OR i.AvailableQuantity > ISNULL(i.LowStockLevel, @DefaultLow))))
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%' OR i.ShortDescription LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- item: the item, then its photos; no row when it is not published
    BEGIN
        SELECT i.Id, i.Name, i.Code, i.ShortDescription, i.FullDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.AvailableQuantity END AS Quantity, u.Name AS UnitName,
               CAST(CASE WHEN i.AvailableQuantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.AvailableQuantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
               CASE WHEN @ShowPrices = 1 THEN i.Price END AS Price, CASE WHEN @ShowPrices = 1 THEN i.PriceNote END AS PriceNote,
               i.IsFeatured, CAST(CASE WHEN i.NewUntil IS NOT NULL AND i.NewUntil >= @Today THEN 1 ELSE 0 END AS bit) AS IsNew,
               i.QuantityUpdatedAt AS LastUpdated, CAST(CASE WHEN i.QuantityUpdatedAt < @StaleBefore THEN 1 ELSE 0 END AS bit) AS IsStale
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        WHERE @Enabled = 1 AND i.Id = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1;

        SELECT m.Id, m.IsMain
        FROM Parish.StoreItemImage AS m
        INNER JOIN Parish.StoreItem AS i ON i.Id = m.ItemId
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        WHERE @Enabled = 1 AND m.ItemId = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1
        ORDER BY m.SortOrder, m.Id;
    END
    ELSE IF @ActionId = 4   -- highlights: the featured items, then the new arrivals (at most 12 each, hidden by the page when empty)
    BEGIN
        SELECT TOP (12) i.Id, i.Name, i.Code, i.ShortDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.AvailableQuantity END AS Quantity, u.Name AS UnitName,
               CAST(CASE WHEN i.AvailableQuantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.AvailableQuantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
               CASE WHEN @ShowPrices = 1 THEN i.Price END AS Price, CASE WHEN @ShowPrices = 1 THEN i.PriceNote END AS PriceNote,
               i.IsFeatured, CAST(CASE WHEN i.NewUntil IS NOT NULL AND i.NewUntil >= @Today THEN 1 ELSE 0 END AS bit) AS IsNew,
               img.Id AS MainImageId, i.QuantityUpdatedAt AS LastUpdated, CAST(CASE WHEN i.QuantityUpdatedAt < @StaleBefore THEN 1 ELSE 0 END AS bit) AS IsStale
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        OUTER APPLY (SELECT TOP (1) m.Id FROM Parish.StoreItemImage AS m WHERE m.ItemId = i.Id ORDER BY m.IsMain DESC, m.SortOrder, m.Id) AS img
        WHERE @Enabled = 1 AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1 AND i.IsFeatured = 1
        ORDER BY i.Name, i.Id;

        SELECT TOP (12) i.Id, i.Name, i.Code, i.ShortDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.AvailableQuantity END AS Quantity, u.Name AS UnitName,
               CAST(CASE WHEN i.AvailableQuantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.AvailableQuantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
               CASE WHEN @ShowPrices = 1 THEN i.Price END AS Price, CASE WHEN @ShowPrices = 1 THEN i.PriceNote END AS PriceNote,
               i.IsFeatured, CAST(1 AS bit) AS IsNew,
               img.Id AS MainImageId, i.QuantityUpdatedAt AS LastUpdated, CAST(CASE WHEN i.QuantityUpdatedAt < @StaleBefore THEN 1 ELSE 0 END AS bit) AS IsStale
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        OUTER APPLY (SELECT TOP (1) m.Id FROM Parish.StoreItemImage AS m WHERE m.ItemId = i.Id ORDER BY m.IsMain DESC, m.SortOrder, m.Id) AS img
        WHERE @Enabled = 1 AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1 AND i.NewUntil IS NOT NULL AND i.NewUntil >= @Today
        ORDER BY i.NewUntil DESC, i.Id;
    END
    ELSE IF @ActionId = 5   -- options: the categories in use that hold a published item, with the count (a short list)
    BEGIN
        SELECT c.Id, c.Name, COUNT(1) AS PublishedItems
        FROM Parish.StoreCategory AS c
        INNER JOIN Parish.StoreItem AS i ON i.CategoryId = c.Id AND i.IsDeleted = 0 AND i.PublishStatus = 2
        WHERE @Enabled = 1 AND c.ParishId = @ParishId AND c.IsDeleted = 0 AND c.IsInUse = 1
        GROUP BY c.Id, c.Name, c.DisplayOrder
        ORDER BY CASE WHEN c.DisplayOrder IS NULL THEN 1 ELSE 0 END, c.DisplayOrder, c.Name, c.Id;
    END
    ELSE IF @ActionId = 6   -- image file of a published item
    BEGIN
        SELECT m.StoredFileName, m.OriginalFileName
        FROM Parish.StoreItemImage AS m
        INNER JOIN Parish.StoreItem AS i ON i.Id = m.ItemId
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        WHERE @Enabled = 1 AND m.Id = @ImageId AND m.ItemId = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

CREATE OR ALTER PROCEDURE Parish.usp_StoreInventory_Manage
    @ActionId         int,
    @ParishId         int,
    @UserId           int           = NULL,
    @ItemId           int           = NULL,
    @Quantity         int           = NULL,
    @CountedQuantity  int           = NULL,
    @SourceType       tinyint       = NULL,
    @ReasonCode       tinyint       = NULL,
    @Reason           nvarchar(250) = NULL,
    @Reference        nvarchar(100) = NULL,
    @Notes            nvarchar(500) = NULL,
    @MovementDate     date          = NULL,
    @LinkedMovementId bigint        = NULL,
    @IdempotencyKey   nvarchar(64)  = NULL,
    @Adjustments      Parish.StoreAdjustmentType READONLY,
    @CategoryId       int           = NULL,
    @AvailabilityId   tinyint       = NULL,
    @MovementType     tinyint       = NULL,
    @DateFrom         date          = NULL,
    @DateTo           date          = NULL,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DefaultLow int = (SELECT DefaultLowStock FROM Parish.StoreSetting WHERE ParishId = @ParishId);
    DECLARE @Today date = (SELECT Today FROM Parish.fn_StoreToday(@ParishId));

    IF @ActionId IN (1, 2, 3, 4)    -- 1 stock in, 2 stock out, 3 adjustment, 4 reversal: one posted movement
    BEGIN
        DECLARE @Result int, @MovementId bigint, @QuantityBefore int, @QuantityAfter int, @Replayed bit;
        DECLARE @PostType tinyint = CASE @ActionId WHEN 1 THEN 2 WHEN 2 THEN 3 WHEN 3 THEN 4 ELSE 5 END;

        BEGIN TRY
            BEGIN TRANSACTION;

            EXEC Parish.usp_StoreStock_Post @ParishId = @ParishId, @ItemId = @ItemId, @MovementType = @PostType, @Quantity = @Quantity, @CountedQuantity = @CountedQuantity,
                 @SourceType = @SourceType, @ReasonCode = @ReasonCode, @Reason = @Reason, @Reference = @Reference, @Notes = @Notes, @MovementDate = @MovementDate,
                 @LinkedMovementId = @LinkedMovementId, @IdempotencyKey = @IdempotencyKey, @UserId = @UserId, @Result = @Result OUTPUT, @MovementId = @MovementId OUTPUT,
                 @QuantityBefore = @QuantityBefore OUTPUT, @QuantityAfter = @QuantityAfter OUTPUT, @Replayed = @Replayed OUTPUT;

            COMMIT TRANSACTION;
            SELECT @Result AS Result, @MovementId AS MovementId, @QuantityBefore AS QuantityBefore, @QuantityAfter AS QuantityAfter, @Replayed AS Replayed;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreStockMovement_Idempotency%'
            BEGIN
                SELECT 1 AS Result, m.Id AS MovementId, m.QuantityBefore, m.QuantityAfter, CAST(1 AS bit) AS Replayed
                FROM Parish.StoreStockMovement AS m
                WHERE m.ParishId = @ParishId AND m.IdempotencyKey = LTRIM(RTRIM(@IdempotencyKey));
                RETURN;
            END;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreStockMovement_Reversal%'
            BEGIN
                SELECT -16 AS Result, CAST(NULL AS bigint) AS MovementId, CAST(NULL AS int) AS QuantityBefore, CAST(NULL AS int) AS QuantityAfter, CAST(0 AS bit) AS Replayed;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 5   -- history: one page of the movements, then the total count
    BEGIN
        DECLARE @HistoryDescending bit = CASE WHEN @SortBy IS NULL THEN 1 ELSE @SortDescending END;

        SELECT m.Id, m.ItemId, i.Code AS ItemCode, i.Name AS ItemName, c.Name AS CategoryName, m.MovementType, m.QuantityChange, m.QuantityBefore, m.QuantityAfter, m.SourceType, m.ReasonCode,
               m.Reason, m.Reference, m.Notes, m.MovementDate, m.LinkedMovementId,
               CAST(CASE WHEN m.MovementType = 5 OR rv.Id IS NOT NULL THEN 0 ELSE 1 END AS bit) AS CanReverse,
               CAST(CASE WHEN rv.Id IS NOT NULL THEN 1 ELSE 0 END AS bit) AS IsReversed,
               LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) AS RecordedBy, m.CreatedAt
        FROM Parish.StoreStockMovement AS m
        INNER JOIN Parish.StoreItem AS i ON i.Id = m.ItemId
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.CreatedBy
        OUTER APPLY (SELECT TOP (1) r.Id FROM Parish.StoreStockMovement AS r WHERE r.LinkedMovementId = m.Id AND r.MovementType = 5) AS rv
        WHERE m.ParishId = @ParishId
          AND (@ItemId IS NULL OR m.ItemId = @ItemId)
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@MovementType IS NULL OR m.MovementType = @MovementType)
          AND (@DateFrom IS NULL OR m.MovementDate >= @DateFrom)
          AND (@DateTo IS NULL OR m.MovementDate <= @DateTo)
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%' OR m.Reference LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'item' AND @SortDescending = 1 THEN i.Name END DESC,
                 CASE WHEN @SortBy = N'item' AND @SortDescending = 0 THEN i.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN m.MovementType END DESC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN m.MovementType END ASC,
                 CASE WHEN @SortBy = N'quantity' AND @SortDescending = 1 THEN m.QuantityChange END DESC,
                 CASE WHEN @SortBy = N'quantity' AND @SortDescending = 0 THEN m.QuantityChange END ASC,
                 CASE WHEN ISNULL(@SortBy, N'date') = N'date' AND @HistoryDescending = 1 THEN m.MovementDate END DESC,
                 CASE WHEN ISNULL(@SortBy, N'date') = N'date' AND @HistoryDescending = 0 THEN m.MovementDate END ASC,
                 CASE WHEN @HistoryDescending = 1 THEN m.Id END DESC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreStockMovement AS m
        INNER JOIN Parish.StoreItem AS i ON i.Id = m.ItemId
        WHERE m.ParishId = @ParishId
          AND (@ItemId IS NULL OR m.ItemId = @ItemId)
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@MovementType IS NULL OR m.MovementType = @MovementType)
          AND (@DateFrom IS NULL OR m.MovementDate >= @DateFrom)
          AND (@DateTo IS NULL OR m.MovementDate <= @DateTo)
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%' OR m.Reference LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- stock balance: one page of the live items that are not archived, then the total count
    BEGIN
        SELECT i.Id, i.Code, i.Name, c.Name AS CategoryName, u.Name AS UnitName, i.Quantity, i.ReservedQuantity AS Reserved, i.AvailableQuantity AS Available, ISNULL(i.LowStockLevel, @DefaultLow) AS LowStockLevel,
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
               i.QuantityUpdatedAt AS LastUpdated
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@AvailabilityId IS NULL
               OR (@AvailabilityId = 3 AND i.Quantity = 0)
               OR (@AvailabilityId = 2 AND i.Quantity > 0 AND ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow))
               OR (@AvailabilityId = 1 AND i.Quantity > 0 AND (ISNULL(i.LowStockLevel, @DefaultLow) IS NULL OR i.Quantity > ISNULL(i.LowStockLevel, @DefaultLow))))
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN i.Code END DESC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN i.Code END ASC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 1 THEN c.Name END DESC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 0 THEN c.Name END ASC,
                 CASE WHEN @SortBy = N'quantity' AND @SortDescending = 1 THEN i.Quantity END DESC,
                 CASE WHEN @SortBy = N'quantity' AND @SortDescending = 0 THEN i.Quantity END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN i.Name END DESC,
                 i.Name ASC,
                 i.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreItem AS i
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@AvailabilityId IS NULL
               OR (@AvailabilityId = 3 AND i.Quantity = 0)
               OR (@AvailabilityId = 2 AND i.Quantity > 0 AND ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow))
               OR (@AvailabilityId = 1 AND i.Quantity > 0 AND (ISNULL(i.LowStockLevel, @DefaultLow) IS NULL OR i.Quantity > ISNULL(i.LowStockLevel, @DefaultLow))))
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- summary: the three cards of the stock balance (live items that are not archived)
    BEGIN
        SELECT COUNT(1) AS TotalItems,
               ISNULL(SUM(CASE WHEN i.Quantity > 0 AND ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 1 ELSE 0 END), 0) AS LowStockItems,
               ISNULL(SUM(CASE WHEN i.Quantity = 0 THEN 1 ELSE 0 END), 0) AS OutOfStockItems
        FROM Parish.StoreItem AS i
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- movement report of a period (parish-local days; default: this month): per item the opening balance, receipts, issues, adjustments, reversals, closing balance
    BEGIN
        SET @DateTo = ISNULL(@DateTo, @Today);
        SET @DateFrom = ISNULL(@DateFrom, DATEFROMPARTS(YEAR(@DateTo), MONTH(@DateTo), 1));

        CREATE TABLE #Report (ItemId int NOT NULL PRIMARY KEY, Code nvarchar(30) NULL, Name nvarchar(150) NOT NULL, CategoryName nvarchar(100) NOT NULL, OpeningBalance int NOT NULL,
                              Receipts int NOT NULL, Issues int NOT NULL, Adjustments int NOT NULL, Reversals int NOT NULL, ClosingBalance int NOT NULL);

        INSERT INTO #Report (ItemId, Code, Name, CategoryName, OpeningBalance, Receipts, Issues, Adjustments, Reversals, ClosingBalance)
        SELECT i.Id, i.Code, i.Name, c.Name, p.OpeningBalance, p.Receipts, p.Issues, p.Adjustments, p.Reversals, p.OpeningBalance + p.Receipts - p.Issues + p.Adjustments + p.Reversals
        FROM (SELECT m.ItemId,
                     CAST(SUM(CASE WHEN m.MovementDate < @DateFrom THEN m.QuantityChange ELSE 0 END) AS int) AS OpeningBalance,
                     CAST(SUM(CASE WHEN m.MovementDate >= @DateFrom AND m.MovementType IN (1, 2, 7) THEN m.QuantityChange ELSE 0 END) AS int) AS Receipts,
                     CAST(SUM(CASE WHEN m.MovementDate >= @DateFrom AND m.MovementType IN (3, 6) THEN -m.QuantityChange ELSE 0 END) AS int) AS Issues,
                     CAST(SUM(CASE WHEN m.MovementDate >= @DateFrom AND m.MovementType = 4 THEN m.QuantityChange ELSE 0 END) AS int) AS Adjustments,
                     CAST(SUM(CASE WHEN m.MovementDate >= @DateFrom AND m.MovementType = 5 THEN m.QuantityChange ELSE 0 END) AS int) AS Reversals
              FROM Parish.StoreStockMovement AS m
              WHERE m.ParishId = @ParishId AND m.MovementDate <= @DateTo AND @DateFrom <= @DateTo
              GROUP BY m.ItemId) AS p
        INNER JOIN Parish.StoreItem AS i ON i.Id = p.ItemId
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        WHERE i.IsDeleted = 0
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@ItemId IS NULL OR i.Id = @ItemId)
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%')
          AND (p.OpeningBalance <> 0 OR p.Receipts <> 0 OR p.Issues <> 0 OR p.Adjustments <> 0 OR p.Reversals <> 0);

        SELECT r.ItemId AS Id, r.Code, r.Name, r.CategoryName, r.OpeningBalance, r.Receipts, r.Issues, r.Adjustments, r.Reversals, r.ClosingBalance
        FROM #Report AS r
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN r.Code END DESC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN r.Code END ASC,
                 CASE WHEN @SortBy = N'closing' AND @SortDescending = 1 THEN r.ClosingBalance END DESC,
                 CASE WHEN @SortBy = N'closing' AND @SortDescending = 0 THEN r.ClosingBalance END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.Name END DESC,
                 r.Name ASC,
                 r.ItemId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Report;

        SELECT ISNULL(SUM(OpeningBalance), 0) AS OpeningBalance, ISNULL(SUM(Receipts), 0) AS Receipts, ISNULL(SUM(Issues), 0) AS Issues, ISNULL(SUM(Adjustments), 0) AS Adjustments,
               ISNULL(SUM(Reversals), 0) AS Reversals, ISNULL(SUM(ClosingBalance), 0) AS ClosingBalance
        FROM #Report;
    END
    ELSE IF @ActionId = 9   -- low stock: the items at or below their low stock level, the out of stock items included
    BEGIN
        SELECT i.Id, i.Code, i.Name, c.Name AS CategoryName, u.Name AS UnitName, i.Quantity, i.ReservedQuantity AS Reserved, i.AvailableQuantity AS Available, ISNULL(i.LowStockLevel, @DefaultLow) AS LowStockLevel,
               CAST(CASE WHEN i.Quantity = 0 THEN 3 ELSE 2 END AS tinyint) AS AvailabilityId, i.QuantityUpdatedAt AS LastUpdated
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4
          AND (i.Quantity = 0 OR (ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow)))
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN i.Name END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN i.Name END ASC,
                 CASE WHEN @SortBy = N'quantity' AND @SortDescending = 1 THEN i.Quantity END DESC,
                 i.Quantity ASC,
                 i.Name ASC,
                 i.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreItem AS i
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4
          AND (i.Quantity = 0 OR (ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow)))
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 10  -- bulk adjustment: many items, one transaction, one Adjustment movement per changed item; Result = the items changed (or a negative code)
    BEGIN
        DECLARE @BulkResult int, @BulkReplayed bit;

        BEGIN TRY
            BEGIN TRANSACTION;

            EXEC Parish.usp_StoreStock_PostBulk @ParishId = @ParishId, @UserId = @UserId, @Reason = @Reason, @MovementDate = @MovementDate, @IdempotencyKey = @IdempotencyKey,
                 @Adjustments = @Adjustments, @Result = @BulkResult OUTPUT, @Replayed = @BulkReplayed OUTPUT;

            COMMIT TRANSACTION;
            SELECT @BulkResult AS Result, CAST(NULL AS bigint) AS MovementId, CAST(NULL AS int) AS QuantityBefore, CAST(NULL AS int) AS QuantityAfter, @BulkReplayed AS Replayed;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreStockMovement_Idempotency%'
            BEGIN
                SELECT COUNT(1) AS Result, CAST(NULL AS bigint) AS MovementId, CAST(NULL AS int) AS QuantityBefore, CAST(NULL AS int) AS QuantityAfter, CAST(1 AS bit) AS Replayed
                FROM Parish.StoreStockMovement
                WHERE ParishId = @ParishId AND IdempotencyKey LIKE LTRIM(RTRIM(@IdempotencyKey)) + N':%';
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 11  -- item options for the forms: at most 50 live items that are not archived (the item asked for is always among them)
    BEGIN
        SELECT TOP (50) i.Id, i.Code, i.Name, i.Quantity, u.Name AS UnitName
        FROM Parish.StoreItem AS i
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%' OR i.Id = @ItemId)
        ORDER BY CASE WHEN i.Id = @ItemId THEN 0 ELSE 1 END, i.Name, i.Id
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
