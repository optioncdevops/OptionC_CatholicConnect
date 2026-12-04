-- Parish Store: Stock In for many items in one operation (the Stock In grid of the Inventory tab).
-- Adds the table type Parish.StoreStockInType (ItemId, Quantity) and Parish.usp_StoreInventory_StockInBulk. Safe to run more than once (CREATE OR ALTER, the type only when missing). Run with sqlcmd -C -I -b.
-- Depends on 578_Parish_StoreInventory.sql (movement ledger, Parish.fn_StoreToday) and 589_Parish_StoreStock_Delivery.sql (Parish.usp_StoreStock_Post, the movement types).
-- One transaction: every item that is a live, non-archived item of the parish gets one Stock In movement (type 2) and its quantity goes up by the quantity received; the whole batch is refused when
-- one row is invalid. A batch carries one idempotency key (each movement stores key:ItemId), so a double press or a retry never posts the same delivery twice.
-- Result (first column of the single row): the number of items stocked in, or -11 quantity not 1 to 99,999 or the new quantity above 99,999, -12 an item is not a live item of the parish or is archived,
-- -15 source not 1 or 2, -17 date in the future or older than five years, (no rows is refused by the API validator).
IF TYPE_ID(N'Parish.StoreStockInType') IS NULL
    CREATE TYPE Parish.StoreStockInType AS TABLE
    (
        ItemId   int NOT NULL PRIMARY KEY,
        Quantity int NOT NULL
    );
GO

CREATE OR ALTER PROCEDURE Parish.usp_StoreInventory_StockInBulk
    @ParishId       int,
    @UserId         int           = NULL,
    @SourceType     tinyint       = NULL,
    @Reference      nvarchar(100) = NULL,
    @Notes          nvarchar(500) = NULL,
    @MovementDate   date          = NULL,
    @IdempotencyKey nvarchar(64)  = NULL,
    @Rows           Parish.StoreStockInType READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Reference = NULLIF(LTRIM(RTRIM(@Reference)), N'');
    SET @Notes = NULLIF(LTRIM(RTRIM(@Notes)), N'');
    SET @IdempotencyKey = NULLIF(LTRIM(RTRIM(@IdempotencyKey)), N'');

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = (SELECT Today FROM Parish.fn_StoreToday(@ParishId));

    -- A replay of the same batch answers with what it posted and posts nothing.
    IF @IdempotencyKey IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.StoreStockMovement WHERE ParishId = @ParishId AND IdempotencyKey LIKE @IdempotencyKey + N':%')
    BEGIN
        SELECT COUNT(1) AS Result, CAST(NULL AS bigint) AS MovementId, CAST(NULL AS int) AS QuantityBefore, CAST(NULL AS int) AS QuantityAfter, CAST(1 AS bit) AS Replayed
        FROM Parish.StoreStockMovement
        WHERE ParishId = @ParishId AND IdempotencyKey LIKE @IdempotencyKey + N':%';
        RETURN;
    END;

    DECLARE @Fail int = 0;
    IF NOT EXISTS (SELECT 1 FROM @Rows) SET @Fail = -11;
    ELSE IF EXISTS (SELECT 1 FROM @Rows WHERE Quantity < 1 OR Quantity > 99999) SET @Fail = -11;
    ELSE IF @SourceType IS NULL OR @SourceType NOT IN (1, 2) SET @Fail = -15;
    ELSE IF ISNULL(@MovementDate, @Today) > @Today OR ISNULL(@MovementDate, @Today) < DATEADD(YEAR, -5, @Today) SET @Fail = -17;
    ELSE IF EXISTS (SELECT 1 FROM @Rows AS r
                    WHERE NOT EXISTS (SELECT 1 FROM Parish.StoreItem AS i WHERE i.Id = r.ItemId AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4)) SET @Fail = -12;

    IF @Fail <> 0
    BEGIN
        SELECT @Fail AS Result, CAST(NULL AS bigint) AS MovementId, CAST(NULL AS int) AS QuantityBefore, CAST(NULL AS int) AS QuantityAfter, CAST(0 AS bit) AS Replayed;
        RETURN;
    END;

    SET @MovementDate = ISNULL(@MovementDate, @Today);

    DECLARE @Changed TABLE (ItemId int NOT NULL PRIMARY KEY, QuantityBefore int NOT NULL, QuantityAfter int NOT NULL);

    BEGIN TRY
        BEGIN TRANSACTION;

        -- The row locks serialise the posting with every sale and order that touches the same items.
        UPDATE i
        SET Quantity = i.Quantity + r.Quantity, QuantityUpdatedAt = @Now, UpdatedBy = @UserId, UpdatedAt = @Now
        OUTPUT inserted.Id, deleted.Quantity, inserted.Quantity INTO @Changed (ItemId, QuantityBefore, QuantityAfter)
        FROM Parish.StoreItem AS i WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN @Rows AS r ON r.ItemId = i.Id
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4 AND CAST(i.Quantity AS bigint) + r.Quantity <= 99999;

        IF (SELECT COUNT(1) FROM @Changed) <> (SELECT COUNT(1) FROM @Rows)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT CAST(-11 AS int) AS Result, CAST(NULL AS bigint) AS MovementId, CAST(NULL AS int) AS QuantityBefore, CAST(NULL AS int) AS QuantityAfter, CAST(0 AS bit) AS Replayed;
            RETURN;
        END;

        INSERT INTO Parish.StoreStockMovement (ParishId, ItemId, MovementType, QuantityChange, QuantityBefore, QuantityAfter, SourceType, Reference, Notes, MovementDate, IdempotencyKey, CreatedBy, CreatedAt)
        SELECT @ParishId, c.ItemId, 2, c.QuantityAfter - c.QuantityBefore, c.QuantityBefore, c.QuantityAfter, @SourceType, @Reference, @Notes, @MovementDate,
               CASE WHEN @IdempotencyKey IS NULL THEN NULL ELSE @IdempotencyKey + N':' + CAST(c.ItemId AS nvarchar(10)) END, @UserId, @Now
        FROM @Changed AS c;

        INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
        SELECT @ParishId, c.ItemId, N'Quantity', CAST(c.QuantityBefore AS nvarchar(20)), CAST(c.QuantityAfter AS nvarchar(20)), LEFT(N'Stock In' + ISNULL(N': ' + @Reference, N''), 100), @UserId, @Now
        FROM @Changed AS c;

        COMMIT TRANSACTION;

        SELECT COUNT(1) AS Result, CAST(NULL AS bigint) AS MovementId, CAST(NULL AS int) AS QuantityBefore, CAST(NULL AS int) AS QuantityAfter, CAST(0 AS bit) AS Replayed FROM @Changed;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

        IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreStockMovement_Idempotency%'
        BEGIN
            SELECT COUNT(1) AS Result, CAST(NULL AS bigint) AS MovementId, CAST(NULL AS int) AS QuantityBefore, CAST(NULL AS int) AS QuantityAfter, CAST(1 AS bit) AS Replayed
            FROM Parish.StoreStockMovement
            WHERE ParishId = @ParishId AND IdempotencyKey LIKE @IdempotencyKey + N':%';
            RETURN;
        END;

        THROW;
    END CATCH
END
GO
