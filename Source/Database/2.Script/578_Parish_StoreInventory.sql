-- Virtual Store v5, phase A: the inventory ledger (Doc/Backend/VirtualStoreV5.md). Stock is no longer a number that staff overwrite: every change of the quantity of an item is a
-- movement of an append-only ledger, and Parish.StoreItem.Quantity is the physical stock cached from it. Depends on 485_Parish_VirtualStore.sql (the store tables), 013_dbo_Parish.sql,
-- 005_dbo_UserDetails.sql, 159_Diocese_TimeZone_BishopMessage_V2.sql (dbo.Diocese.TimeZoneId) and 054/057 (the menu and rights tables). Safe to run more than once. Run with sqlcmd -I.
--
-- Tables and types (schema Parish, database optionccom_parish)
--   Parish.StoreStockMovement  the ledger: ParishId, ItemId, MovementType (1 Opening, 2 Stock In, 3 Stock Out, 4 Adjustment, 5 Reversal, 6 Sale and 7 Return are reserved for the
--                              next phases), QuantityChange (signed, never 0), QuantityBefore, QuantityAfter (the three always agree: a check constraint), SourceType (Stock In: 1 Purchase,
--                              2 Donation), ReasonCode (Stock Out: 1 Damage, 2 Loss, 3 Internal Use, 4 Free Distribution), Reason, Reference, Notes, MovementDate (the parish-local day), LinkedMovementId
--                              (a reversal points at the movement it undoes), IdempotencyKey (unique per parish: a repeated submission posts nothing twice), CreatedBy, CreatedAt (UTC).
--                              A posted movement is never changed or deleted: the trigger TR_StoreStockMovement_Immutable refuses every UPDATE and DELETE (a correction is a linked
--                              reversal). The only exception is a session that sets SESSION_CONTEXT 'StoreLedgerPurge' = 1, which is for the go-live clearing script and for test clean-up.
--   Parish.StoreSetting.DefaultLowStock  the store's default low stock level, used for an item that has none of its own (NULL = none).
--   Parish.StoreAdjustmentType  table type of a bulk adjustment: ItemId, CountedQuantity, Reason.
-- Functions:  Parish.fn_StoreToday(@ParishId): the parish-local calendar day (the zone of the diocese, dbo.Diocese.TimeZoneId; the UTC day while the diocese has no zone set: nothing is assumed).
-- Menu:       Parish.ModuleFeature 119 "Store Inventory" (a child row of 117 with a route marker, granted on User Rights, not drawn in the sidebar, like 118) with default rights for
--             Admin (1), Pastor (6) and Staff (7) Read/Write; no default right for the Associate Pastor, Assistant Pastor and Member.
--
-- Procedures. Every Result is: 1 done, 0 not found, -11 quantity or date out of range, -12 the item is archived, -13 a reason is required, -14 more than the physical stock (a stock out, an
-- adjustment cannot, a reversal that would leave less than 0), -15 the source or the reason code is not valid, -16 the movement cannot be reversed (it is a reversal, or already reversed), -17 the date
-- is in the future (or older than five years).
--   Parish.usp_StoreStock_Post      the one place that posts a movement of one item (a reversal is posted by the movement it undoes): locks the item row (UPDLOCK, HOLDLOCK), answers a repeated
--                                   IdempotencyKey with the original movement, checks the rules, inserts the movement, updates Quantity and writes the item history row. It starts no transaction:
--                                   its callers do.
--   Parish.usp_StoreStock_PostBulk  adjusts many items in ONE set-based statement (each changed item gets its own Adjustment movement); the key of item n is {IdempotencyKey}:{n}.
--   Parish.usp_StoreInventory_Manage  @ActionId, in ascending order with no gaps: 1 stock in (DefaultNumber.One), 2 stock out (Two), 3 adjustment (Three), 4 reversal (Four), 5 history (Five: page then
--                                   count; filters item, category, type, date range, search; sort date (default, newest first) / item / type / quantity), 6 stock balance (Six: page then count; filters
--                                   category, availability, search; sort name / code / category / quantity), 7 summary (Seven: total, low stock, out of stock), 8 movement report of a period (Eight:
--                                   page, count, totals), 9 low stock list (Nine: page then count), 10 bulk adjustment (Ten), 11 item options for the forms (Eleven: at most 50 items).
-- Indexes: IX_StoreStockMovement_Item, IX_StoreStockMovement_Date, UX_StoreStockMovement_Idempotency, UX_StoreStockMovement_Reversal.
-- Plan check: Source/Tests/Database/Parish/virtual-store/db-test-578-inventory.sql proves the rules (rolled back). The 100,000-row plan check is db-plan-578-inventory.sql.

IF COL_LENGTH(N'Parish.StoreSetting', N'DefaultLowStock') IS NULL
    ALTER TABLE Parish.StoreSetting ADD DefaultLowStock int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreSetting_DefaultLowStock')
    ALTER TABLE Parish.StoreSetting ADD CONSTRAINT CK_StoreSetting_DefaultLowStock CHECK (DefaultLowStock IS NULL OR DefaultLowStock BETWEEN 0 AND 99998);
GO

IF OBJECT_ID(N'Parish.StoreStockMovement', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreStockMovement
    (
        Id               bigint         IDENTITY (1, 1) NOT NULL,
        ParishId         int            NOT NULL,
        ItemId           int            NOT NULL,
        MovementType     tinyint        NOT NULL,
        QuantityChange   int            NOT NULL,
        QuantityBefore   int            NOT NULL,
        QuantityAfter    int            NOT NULL,
        SourceType       tinyint        NULL,
        ReasonCode       tinyint        NULL,
        Reason           nvarchar(250)  NULL,
        Reference        nvarchar(100)  NULL,
        Notes            nvarchar(500)  NULL,
        MovementDate     date           NOT NULL,
        LinkedMovementId bigint         NULL,
        IdempotencyKey   nvarchar(64)   NULL,
        CreatedBy        int            NULL,
        CreatedAt        datetime2(3)   NOT NULL CONSTRAINT DF_StoreStockMovement_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_StoreStockMovement PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreStockMovement_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StoreStockMovement_StoreItem FOREIGN KEY (ItemId) REFERENCES Parish.StoreItem (Id),
        CONSTRAINT FK_StoreStockMovement_Linked FOREIGN KEY (LinkedMovementId) REFERENCES Parish.StoreStockMovement (Id),
        CONSTRAINT CK_StoreStockMovement_Type CHECK (MovementType BETWEEN 1 AND 7),
        CONSTRAINT CK_StoreStockMovement_Change CHECK (QuantityChange <> 0),
        CONSTRAINT CK_StoreStockMovement_Quantities CHECK (QuantityBefore >= 0 AND QuantityAfter >= 0 AND QuantityAfter = QuantityBefore + QuantityChange)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreStockMovement') AND name = N'IX_StoreStockMovement_Item')
    CREATE NONCLUSTERED INDEX IX_StoreStockMovement_Item ON Parish.StoreStockMovement (ParishId, ItemId, Id DESC) INCLUDE (MovementType, QuantityChange, MovementDate);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreStockMovement') AND name = N'IX_StoreStockMovement_Date')
    CREATE NONCLUSTERED INDEX IX_StoreStockMovement_Date ON Parish.StoreStockMovement (ParishId, MovementDate, Id) INCLUDE (ItemId, MovementType, QuantityChange);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreStockMovement') AND name = N'UX_StoreStockMovement_Idempotency')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreStockMovement_Idempotency ON Parish.StoreStockMovement (ParishId, IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreStockMovement') AND name = N'UX_StoreStockMovement_Reversal')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreStockMovement_Reversal ON Parish.StoreStockMovement (LinkedMovementId) WHERE MovementType = 5;
GO

-- A posted movement is never changed or deleted. INSTEAD OF fires for every UPDATE and DELETE and refuses them. A DELETE is carried out only when the session says it is a purge
-- (sp_set_session_context 'StoreLedgerPurge', 1): the one-time go-live clearing script and the clean-up of the end-to-end tests do that; an UPDATE is never carried out.
CREATE OR ALTER TRIGGER Parish.TR_StoreStockMovement_Immutable ON Parish.StoreStockMovement
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM inserted) AND ISNULL(TRY_CAST(SESSION_CONTEXT(N'StoreLedgerPurge') AS int), 0) = 1
    BEGIN
        DELETE m
        FROM Parish.StoreStockMovement AS m
        INNER JOIN deleted AS d ON d.Id = m.Id;
        RETURN;
    END;

    THROW 50020, 'A Stock Movement Cannot Be Changed Or Deleted.', 1;
END
GO

IF TYPE_ID(N'Parish.StoreAdjustmentType') IS NULL
    CREATE TYPE Parish.StoreAdjustmentType AS TABLE
    (
        ItemId          int           NOT NULL PRIMARY KEY,
        CountedQuantity int           NOT NULL,
        Reason          nvarchar(250) NULL
    );
GO

-- The parish-local calendar day: the zone of the diocese (the seven USA zones of Unified/UsaTimeZones.cs), the UTC day while the diocese has no zone.
CREATE OR ALTER FUNCTION Parish.fn_StoreToday (@ParishId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE WHEN z.WindowsId IS NULL THEN CAST(SYSUTCDATETIME() AS date)
                     ELSE CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE z.WindowsId AS date) END AS date) AS Today
    FROM (SELECT 1 AS One) AS o
    LEFT JOIN dbo.Parish AS p ON p.Id = @ParishId
    LEFT JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
    LEFT JOIN (VALUES (N'America/New_York', N'Eastern Standard Time'), (N'America/Chicago', N'Central Standard Time'), (N'America/Denver', N'Mountain Standard Time'),
                      (N'America/Phoenix', N'US Mountain Standard Time'), (N'America/Los_Angeles', N'Pacific Standard Time'), (N'America/Anchorage', N'Alaskan Standard Time'),
                      (N'Pacific/Honolulu', N'Hawaiian Standard Time')) AS z (IanaId, WindowsId) ON z.IanaId = d.TimeZoneId
);
GO

-- Migration: an item that already has a quantity gets one Opening movement for it, so the ledger agrees with the cached quantity. Run again, it adds nothing.
INSERT INTO Parish.StoreStockMovement (ParishId, ItemId, MovementType, QuantityChange, QuantityBefore, QuantityAfter, Reason, MovementDate, CreatedBy)
SELECT i.ParishId, i.Id, 1, i.Quantity, 0, i.Quantity, N'Opening Stock (From The Quantity Before The Stock Ledger)', CAST(i.CreatedAt AS date), i.CreatedBy
FROM Parish.StoreItem AS i
WHERE i.Quantity > 0
  AND NOT EXISTS (SELECT 1 FROM Parish.StoreStockMovement AS m WHERE m.ItemId = i.Id);
GO

-- Menu: 119 Store Inventory, a child row of 117 with a route marker (the sidebar draws only the rows with no route marker or a parent without a route, so it is a tab right, like 118).
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 119)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
    VALUES (119, 117, N'Store Inventory', 2, N'/virtual-store/inventory', NULL, 50, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 119 AND Title = N'Store Inventory' AND RoutePath = N'/virtual-store/inventory')
    THROW 50004, 'Parish.ModuleFeature 119 is used by another row: choose the next free id for Store Inventory.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, d.FeatureId, d.AccessRight
FROM (VALUES (1, 119, 1), (6, 119, 1), (7, 119, 1)) AS d (RoleId, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = d.FeatureId);
GO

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

    IF (@MovementType IN (1, 2, 3) AND (@Quantity IS NULL OR @Quantity < 1 OR @Quantity > 99999))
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

    IF @MovementType = 5 AND (@LinkedType = 5 OR EXISTS (SELECT 1 FROM Parish.StoreStockMovement WHERE LinkedMovementId = @LinkedMovementId AND MovementType = 5))
    BEGIN
        SET @Result = -16;
        RETURN;
    END;

    DECLARE @Change bigint = CASE @MovementType WHEN 1 THEN @Quantity WHEN 2 THEN @Quantity WHEN 3 THEN -CAST(@Quantity AS bigint) WHEN 4 THEN CAST(@CountedQuantity AS bigint) - @Before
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
            LEFT(CASE @MovementType WHEN 1 THEN N'Opening Stock' WHEN 2 THEN N'Stock In' WHEN 3 THEN N'Stock Out' WHEN 4 THEN N'Adjustment' ELSE N'Reversal' END + ISNULL(N': ' + @Reason, N''), 100),
            @UserId, @Now);

    SELECT @Result = 1, @QuantityBefore = @Before, @QuantityAfter = @After;
END
GO

-- Parish.usp_StoreStock_PostBulk: the adjustments of many items in one statement. Each changed item gets its own Adjustment movement; an item that is not a live, non-archived item of the
-- parish, or already has the counted quantity, is left out. @Result = the items changed, or -11 / -13 / -17 (see the header). The caller owns the transaction.
CREATE OR ALTER PROCEDURE Parish.usp_StoreStock_PostBulk
    @ParishId       int,
    @UserId         int           = NULL,
    @Reason         nvarchar(250) = NULL,
    @MovementDate   date          = NULL,
    @IdempotencyKey nvarchar(64)  = NULL,
    @Adjustments    Parish.StoreAdjustmentType READONLY,
    @Result         int           OUTPUT,
    @Replayed       bit           OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT @Result = 0, @Replayed = 0;

    SET @Reason = NULLIF(LTRIM(RTRIM(@Reason)), N'');
    SET @IdempotencyKey = NULLIF(LTRIM(RTRIM(@IdempotencyKey)), N'');

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = (SELECT Today FROM Parish.fn_StoreToday(@ParishId));

    IF @IdempotencyKey IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.StoreStockMovement WHERE ParishId = @ParishId AND IdempotencyKey LIKE @IdempotencyKey + N':%')
    BEGIN
        SELECT @Result = COUNT(1), @Replayed = 1 FROM Parish.StoreStockMovement WHERE ParishId = @ParishId AND IdempotencyKey LIKE @IdempotencyKey + N':%';
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM @Adjustments WHERE CountedQuantity < 0 OR CountedQuantity > 99999)
    BEGIN
        SET @Result = -11;
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM @Adjustments AS a WHERE COALESCE(NULLIF(LTRIM(RTRIM(a.Reason)), N''), @Reason) IS NULL)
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

    DECLARE @Changed TABLE (ItemId int NOT NULL PRIMARY KEY, QuantityBefore int NOT NULL, QuantityAfter int NOT NULL);

    UPDATE i
    SET Quantity = a.CountedQuantity, QuantityUpdatedAt = @Now, UpdatedBy = @UserId, UpdatedAt = @Now
    OUTPUT inserted.Id, deleted.Quantity, inserted.Quantity INTO @Changed (ItemId, QuantityBefore, QuantityAfter)
    FROM Parish.StoreItem AS i WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN @Adjustments AS a ON a.ItemId = i.Id
    WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4 AND i.Quantity <> a.CountedQuantity;

    INSERT INTO Parish.StoreStockMovement (ParishId, ItemId, MovementType, QuantityChange, QuantityBefore, QuantityAfter, Reason, MovementDate, IdempotencyKey, CreatedBy, CreatedAt)
    SELECT @ParishId, c.ItemId, 4, c.QuantityAfter - c.QuantityBefore, c.QuantityBefore, c.QuantityAfter, COALESCE(NULLIF(LTRIM(RTRIM(a.Reason)), N''), @Reason), @MovementDate,
           CASE WHEN @IdempotencyKey IS NULL THEN NULL ELSE @IdempotencyKey + N':' + CAST(c.ItemId AS nvarchar(10)) END, @UserId, @Now
    FROM @Changed AS c
    INNER JOIN @Adjustments AS a ON a.ItemId = c.ItemId;

    INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
    SELECT @ParishId, c.ItemId, N'Quantity', CAST(c.QuantityBefore AS nvarchar(20)), CAST(c.QuantityAfter AS nvarchar(20)),
           LEFT(N'Adjustment: ' + COALESCE(NULLIF(LTRIM(RTRIM(a.Reason)), N''), @Reason), 100), @UserId, @Now
    FROM @Changed AS c
    INNER JOIN @Adjustments AS a ON a.ItemId = c.ItemId;

    SELECT @Result = COUNT(1) FROM @Changed;
END
GO

-- Parish.usp_StoreInventory_Manage: the stock of the store of the signed-in parish (the staff side). See the header of this script for the actions.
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
        SELECT i.Id, i.Code, i.Name, c.Name AS CategoryName, u.Name AS UnitName, i.Quantity, ISNULL(i.LowStockLevel, @DefaultLow) AS LowStockLevel,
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
        SELECT i.Id, i.Code, i.Name, c.Name AS CategoryName, u.Name AS UnitName, i.Quantity, ISNULL(i.LowStockLevel, @DefaultLow) AS LowStockLevel,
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
