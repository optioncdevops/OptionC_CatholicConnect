-- Virtual Store v5, phase C security fixes (review of 2026-11-26). Depends on 583, 584 and 585. Safe to run more than once (CREATE OR ALTER). Run with sqlcmd -I. Three procedures are re-created
-- as the ones of 584 and 585 with these changes only (every other line is copied unchanged):
--   Parish.fn_StoreLooksLikeCardNumber  new: 1 when a payment reference holds 12 or more digits anywhere (separators or words around them no longer hide a card number).
--   Parish.usp_StoreSale_Manage         action 1 (New Sale, and its return path): the card number check uses the function (-30 as before).
--   Parish.usp_StoreOrder_Manage        action 5 (complete the order): the card number check uses the function (-30 as before).
--   Parish.usp_StoreShop_Manage         action 10 (my receipt): a member's receipt no longer answers the office's note, the cashier (id and name) or the payment references, the columns stay
--                                       (they answer NULL); action 5 (place the order): the member row is locked first, then the idempotency key, the cart and the open order limit are read again inside the
--                                       transaction, so a double submit is a replay (or -33 / -37) and never an error, and parallel orders cannot pass the open order limit.
-- Checks: Source/Tests/Database/Parish/virtual-store/db-test-586-security.sql (rolled back).

CREATE OR ALTER FUNCTION Parish.fn_StoreLooksLikeCardNumber (@Reference nvarchar(100))
RETURNS bit
AS
BEGIN
    DECLARE @Text nvarchar(100) = LTRIM(RTRIM(ISNULL(@Reference, N'')));
    DECLARE @Digits int = LEN(@Text) - LEN(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@Text, N'0', N''), N'1', N''), N'2', N''), N'3', N''), N'4', N''), N'5', N''), N'6', N''), N'7', N''), N'8', N''), N'9', N''));

    RETURN CASE WHEN @Digits >= 12 THEN 1 ELSE 0 END;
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

                -- the member row is locked first, so two submissions of the same member (a double click, a retry) run one after the other; what the first one did is read again here:
                -- the key (a replay, never an error), the cart and the open order limit
                SELECT @MemberId = m.Id FROM Parish.Member AS m WITH (UPDLOCK) WHERE m.Id = @MemberId;

                SET @ExistId = NULL;
                IF @IdempotencyKey IS NOT NULL
                    SELECT @ExistId = Id, @ExMember = MemberId, @ExNotes = Notes, @ExNumber = OrderNumber, @ExTotal = Total, @ExExpires = ExpiresAt
                    FROM Parish.StoreOrder
                    WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

                IF @ExistId IS NOT NULL
                BEGIN
                    IF @ExMember = @MemberId AND ISNULL(@ExNotes, N'') = ISNULL(@Notes, N'')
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
