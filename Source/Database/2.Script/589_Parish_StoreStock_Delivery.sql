-- Virtual Store v5, phase E: the ledger types 8 Delivery Dispatch and 9 Delivery Return (Doc/Backend/VirtualStorePhaseE.md). Depends on 578, 581, 584 and 588 (the widened check constraint of the ledger). Safe to
-- run more than once (CREATE OR ALTER). Run with sqlcmd -I. Two procedures are re-created as the ones of 581 and 584 with these changes only (every other line is copied unchanged):
--   Parish.usp_StoreStock_Post       posts 8 Delivery Dispatch (a positive @Quantity, the change is negative, a stock that is short answers -14, like a Sale) and 9 Delivery Return (a positive @Quantity, the
--                                    change is positive, like a Return); a reversal of an 8 or a 9 is refused with -16 (a delivery is corrected by the delivery steps). The delivery procedure of 590 writes these
--                                    movements itself, set-based, like the order completion writes the Sale movements.
--   Parish.usp_StoreInventory_Manage action 8 (movement report): type 9 counts as a receipt and type 8 as an issue, so opening + receipts - issues + adjustments + reversals = closing still holds;
--                                    action 5 (history): CanReverse is 0 for a movement of type 8 or 9.
-- Ledger types: 1 Opening, 2 Stock In, 3 Stock Out, 4 Adjustment, 5 Reversal, 6 Sale, 7 Return, 8 Delivery Dispatch, 9 Delivery Return.

CREATE OR ALTER PROCEDURE Parish.usp_StoreStock_Post
    @ParishId         int,
    @ItemId           int,
    @MovementType     tinyint,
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
    @UserId           int           = NULL,
    @Result           int           OUTPUT,
    @MovementId       bigint        OUTPUT,
    @QuantityBefore   int           OUTPUT,
    @QuantityAfter    int           OUTPUT,
    @Replayed         bit           OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT @Result = 0, @MovementId = NULL, @QuantityBefore = NULL, @QuantityAfter = NULL, @Replayed = 0;

    SET @Reason = NULLIF(LTRIM(RTRIM(@Reason)), N'');
    SET @Reference = NULLIF(LTRIM(RTRIM(@Reference)), N'');
    SET @Notes = NULLIF(LTRIM(RTRIM(@Notes)), N'');
    SET @IdempotencyKey = NULLIF(LTRIM(RTRIM(@IdempotencyKey)), N'');

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = (SELECT Today FROM Parish.fn_StoreToday(@ParishId));
    DECLARE @LinkedChange int, @LinkedType tinyint;

    IF @MovementType = 5
    BEGIN
        SELECT @LinkedChange = QuantityChange, @LinkedType = MovementType, @ItemId = ItemId
        FROM Parish.StoreStockMovement
        WHERE Id = @LinkedMovementId AND ParishId = @ParishId;

        IF @LinkedType IS NULL
            RETURN;
    END;

    -- The row lock serialises every posting to this item, so two submissions can neither oversell the last units nor post the same key twice.
    DECLARE @Before int, @Status tinyint;
    SELECT @Before = Quantity, @Status = PublishStatus
    FROM Parish.StoreItem WITH (UPDLOCK, HOLDLOCK)
    WHERE Id = @ItemId AND ParishId = @ParishId AND IsDeleted = 0;

    IF @Status IS NULL
        RETURN;

    IF @IdempotencyKey IS NOT NULL
    BEGIN
        SELECT @MovementId = Id, @QuantityBefore = QuantityBefore, @QuantityAfter = QuantityAfter
        FROM Parish.StoreStockMovement
        WHERE ParishId = @ParishId AND IdempotencyKey = @IdempotencyKey;

        IF @MovementId IS NOT NULL
        BEGIN
            SELECT @Result = 1, @Replayed = 1;
            RETURN;
        END;
    END;

    IF @Status = 4
    BEGIN
        SET @Result = -12;
        RETURN;
    END;

    IF (@MovementType IN (1, 2, 3, 6, 7, 8, 9) AND (@Quantity IS NULL OR @Quantity < 1 OR @Quantity > 99999))
       OR (@MovementType = 4 AND (@CountedQuantity IS NULL OR @CountedQuantity < 0 OR @CountedQuantity > 99999))
    BEGIN
        SET @Result = -11;
        RETURN;
    END;

    IF (@MovementType = 2 AND (@SourceType IS NULL OR @SourceType NOT IN (1, 2))) OR (@MovementType = 3 AND (@ReasonCode IS NULL OR @ReasonCode NOT IN (1, 2, 3, 4)))
    BEGIN
        SET @Result = -15;
        RETURN;
    END;

    IF @MovementType IN (4, 5) AND @Reason IS NULL
    BEGIN
        SET @Result = -13;
        RETURN;
    END;

    SET @MovementDate = ISNULL(@MovementDate, @Today);
    IF @MovementDate > @Today OR @MovementDate < DATEADD(YEAR, -5, @Today)
    BEGIN
        SET @Result = -17;
        RETURN;
    END;

    IF @MovementType = 5 AND (@LinkedType IN (5, 6, 7, 8, 9) OR EXISTS (SELECT 1 FROM Parish.StoreStockMovement WHERE LinkedMovementId = @LinkedMovementId AND MovementType = 5))
    BEGIN
        SET @Result = -16;
        RETURN;
    END;

    DECLARE @Change bigint = CASE @MovementType WHEN 1 THEN @Quantity WHEN 2 THEN @Quantity WHEN 3 THEN -CAST(@Quantity AS bigint) WHEN 6 THEN -CAST(@Quantity AS bigint) WHEN 7 THEN @Quantity WHEN 8 THEN -CAST(@Quantity AS bigint) WHEN 9 THEN @Quantity WHEN 4 THEN CAST(@CountedQuantity AS bigint) - @Before
                                                WHEN 5 THEN -CAST(@LinkedChange AS bigint) END;

    IF @Change = 0
    BEGIN
        SELECT @Result = 1, @QuantityBefore = @Before, @QuantityAfter = @Before;     -- an adjustment to the quantity the item already has: nothing to post
        RETURN;
    END;

    IF @Before + @Change < 0
    BEGIN
        SET @Result = -14;
        RETURN;
    END;

    IF @Before + @Change > 99999
    BEGIN
        SET @Result = -11;
        RETURN;
    END;

    DECLARE @After int = CAST(@Before + @Change AS int);

    INSERT INTO Parish.StoreStockMovement (ParishId, ItemId, MovementType, QuantityChange, QuantityBefore, QuantityAfter, SourceType, ReasonCode, Reason, Reference, Notes, MovementDate,
                                           LinkedMovementId, IdempotencyKey, CreatedBy, CreatedAt)
    VALUES (@ParishId, @ItemId, @MovementType, CAST(@Change AS int), @Before, @After, CASE WHEN @MovementType = 2 THEN @SourceType END, CASE WHEN @MovementType = 3 THEN @ReasonCode END,
            @Reason, @Reference, @Notes, @MovementDate, CASE WHEN @MovementType = 5 THEN @LinkedMovementId END, @IdempotencyKey, @UserId, @Now);

    SET @MovementId = SCOPE_IDENTITY();

    UPDATE Parish.StoreItem SET Quantity = @After, QuantityUpdatedAt = @Now, UpdatedBy = @UserId, UpdatedAt = @Now WHERE Id = @ItemId AND ParishId = @ParishId;

    INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
    VALUES (@ParishId, @ItemId, N'Quantity', CAST(@Before AS nvarchar(20)), CAST(@After AS nvarchar(20)),
            LEFT(CASE @MovementType WHEN 1 THEN N'Opening Stock' WHEN 2 THEN N'Stock In' WHEN 3 THEN N'Stock Out' WHEN 4 THEN N'Adjustment' WHEN 6 THEN N'Sale' WHEN 7 THEN N'Return' WHEN 8 THEN N'Delivery Dispatch' WHEN 9 THEN N'Delivery Return' ELSE N'Reversal' END + ISNULL(N': ' + @Reason, N''), 100),
            @UserId, @Now);

    SELECT @Result = 1, @QuantityBefore = @Before, @QuantityAfter = @After;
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
               CAST(CASE WHEN m.MovementType IN (5, 8, 9) OR rv.Id IS NOT NULL THEN 0 ELSE 1 END AS bit) AS CanReverse,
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
                     CAST(SUM(CASE WHEN m.MovementDate >= @DateFrom AND m.MovementType IN (1, 2, 7, 9) THEN m.QuantityChange ELSE 0 END) AS int) AS Receipts,
                     CAST(SUM(CASE WHEN m.MovementDate >= @DateFrom AND m.MovementType IN (3, 6, 8) THEN -m.QuantityChange ELSE 0 END) AS int) AS Issues,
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
