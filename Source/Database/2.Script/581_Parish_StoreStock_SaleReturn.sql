-- Virtual Store v5, phase B: Parish.usp_StoreStock_Post (created by 578) now also posts the movement types the ledger reserved for the sales: 6 Sale (a positive @Quantity, the change is negative, a stock
-- that is short answers -14) and 7 Return (a positive @Quantity, the change is positive). @Reference carries the receipt or the return number. A reversal of a Sale or a Return, or of a Reversal, is
-- refused with -16 (a sale is corrected by a return). Everything else is as in 578 (rule: an applied script is not edited, so the whole procedure is created again). The caller owns the transaction.
-- Depends on 578_Parish_StoreInventory.sql. Safe to run more than once.
-- Parish.usp_StoreStock_Post: posts ONE movement of one item. The caller owns the transaction and passes the type: 1 Opening, 2 Stock In, 3 Stock Out, 4 Adjustment, 5 Reversal.
-- @Quantity is the positive quantity of an Opening, Stock In or Stock Out; @CountedQuantity the counted quantity of an Adjustment; @LinkedMovementId the movement a Reversal undoes (the item
-- is then the item of that movement). Outputs: @Result (see the header of this script), @MovementId (NULL when nothing was posted: an adjustment to the same quantity), the quantity before
-- and after, and @Replayed = 1 when the IdempotencyKey had already been posted (the original movement is answered, nothing is posted again).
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

    IF (@MovementType IN (1, 2, 3, 6, 7) AND (@Quantity IS NULL OR @Quantity < 1 OR @Quantity > 99999))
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

    IF @MovementType = 5 AND (@LinkedType IN (5, 6, 7) OR EXISTS (SELECT 1 FROM Parish.StoreStockMovement WHERE LinkedMovementId = @LinkedMovementId AND MovementType = 5))
    BEGIN
        SET @Result = -16;
        RETURN;
    END;

    DECLARE @Change bigint = CASE @MovementType WHEN 1 THEN @Quantity WHEN 2 THEN @Quantity WHEN 3 THEN -CAST(@Quantity AS bigint) WHEN 6 THEN -CAST(@Quantity AS bigint) WHEN 7 THEN @Quantity WHEN 4 THEN CAST(@CountedQuantity AS bigint) - @Before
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
            LEFT(CASE @MovementType WHEN 1 THEN N'Opening Stock' WHEN 2 THEN N'Stock In' WHEN 3 THEN N'Stock Out' WHEN 4 THEN N'Adjustment' WHEN 6 THEN N'Sale' WHEN 7 THEN N'Return' ELSE N'Reversal' END + ISNULL(N': ' + @Reason, N''), 100),
            @UserId, @Now);

    SELECT @Result = 1, @QuantityBefore = @Before, @QuantityAfter = @After;
END
GO
