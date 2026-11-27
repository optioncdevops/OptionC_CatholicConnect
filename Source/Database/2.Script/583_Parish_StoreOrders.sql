-- Virtual Store v5, phase C: member shopping without online payment (Doc/Backend/VirtualStorePhaseC.md): the reservation of stock, the cart, the order and its history, the order settings and the
-- rights of the two new tabs. Depends on 485_Parish_VirtualStore.sql (the store tables), 578_Parish_StoreInventory.sql (the ledger), 580_Parish_StoreSales.sql (the sale and the number sequence),
-- 064_Parish_People.sql (Parish.Member) and 054/057 (the menu and rights tables). Safe to run more than once. Run with sqlcmd -I.
--
-- Stock: Parish.StoreItem gets ReservedQuantity (the sum of the active reservations of the item, changed only by the order procedures under the item row lock; never below 0) and the persisted
-- computed column AvailableQuantity = Quantity - ReservedQuantity (never below 0). A reservation lowers the available quantity only; the physical Quantity is deducted when the order is completed.
-- Tables (schema Parish, database optionccom_parish)
--   Parish.StoreOrderSetting         one row per parish (a parish without a row uses the defaults: ordering OFF): OrderingEnabled, ReservationHours (the time an order is held), MaxOpenOrdersPerMember,
--                                    MaxLinesPerOrder, PickupInstructions.
--   Parish.StoreCartLine             the cart of a member: one row per item (unique per member and item). It reserves nothing.
--   Parish.StoreOrder                the order: OrderNumber (sequence type 3, unique per parish), MemberId, Status (1 New, 2 Confirmed, 3 Packed, 4 Ready For Pickup, 5 Completed, 6 Cancelled), FulfilmentType
--                                    (1 Pickup), the prices and tax saved at placing, ExpiresAt (UTC), CancelReason and CancelSource (1 Member, 2 Office, 3 Expired), SaleId (set at completion), IdempotencyKey.
--   Parish.StoreOrderLine            the lines of an order with the name, code and price as ordered.
--   Parish.StoreReservation          one row per order line: Status (1 Active, 2 Released, 3 Fulfilled), ExpiresAt, ReleasedReason (1 Cancelled, 2 Expired).
--   Parish.StoreOrderStatusHistory   append-only: every change of the status of an order (a delete only in a purge session: SESSION_CONTEXT 'StoreLedgerPurge' = 1, like the ledger of 578).
--   Parish.StoreSale.OrderId         the order a sale completed (NULL for a walk-in sale).
--   Parish.StoreNumberSequence       SequenceType 3 (Order) is allowed now (the check constraint is widened).
-- Menu:     Parish.ModuleFeature 123 "Store Orders" (/virtual-store/orders) and 124 "Store Shopping" (/virtual-store/shop): child rows of 117 with a route marker (tab rights, not drawn in the sidebar).
--           Default rights: 123 Admin (1), Pastor (6), Staff (7) Read/Write; 124 Admin (1), Pastor (6), Staff (7), Associate Pastor (11), Assistant Pastor (12) and Member (10) Read/Write.
-- Indexes:  UX_StoreCartLine_Member, IX_StoreCartLine_Item, IX_StoreOrder_Queue, IX_StoreOrder_Status (the cards), IX_StoreOrder_Member, IX_StoreOrder_Expiry, UX_StoreOrder_Number, UX_StoreOrder_Idempotency, IX_StoreOrderLine_Order,
--           IX_StoreReservation_Order, IX_StoreReservation_Item, IX_StoreReservation_Expiry, IX_StoreOrderStatusHistory_Order, IX_StoreSale_Order.

IF COL_LENGTH(N'Parish.StoreItem', N'ReservedQuantity') IS NULL
    ALTER TABLE Parish.StoreItem ADD ReservedQuantity int NOT NULL CONSTRAINT DF_StoreItem_ReservedQuantity DEFAULT (0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreItem_Reserved')
    ALTER TABLE Parish.StoreItem ADD CONSTRAINT CK_StoreItem_Reserved CHECK (ReservedQuantity >= 0);
GO

IF COL_LENGTH(N'Parish.StoreItem', N'AvailableQuantity') IS NULL
    ALTER TABLE Parish.StoreItem ADD AvailableQuantity AS (CASE WHEN Quantity > ReservedQuantity THEN Quantity - ReservedQuantity ELSE 0 END) PERSISTED;
GO

-- The number sequence of the orders: type 3 is allowed.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreNumberSequence_Type' AND parent_object_id = OBJECT_ID(N'Parish.StoreNumberSequence') AND definition NOT LIKE N'%3%')
    ALTER TABLE Parish.StoreNumberSequence DROP CONSTRAINT CK_StoreNumberSequence_Type;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreNumberSequence_Type' AND parent_object_id = OBJECT_ID(N'Parish.StoreNumberSequence'))
    ALTER TABLE Parish.StoreNumberSequence ADD CONSTRAINT CK_StoreNumberSequence_Type CHECK (SequenceType IN (1, 2, 3));
GO

IF OBJECT_ID(N'Parish.StoreOrderSetting', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreOrderSetting
    (
        ParishId               int           NOT NULL,
        OrderingEnabled        bit           NOT NULL CONSTRAINT DF_StoreOrderSetting_OrderingEnabled DEFAULT (0),
        ReservationHours       int           NOT NULL CONSTRAINT DF_StoreOrderSetting_ReservationHours DEFAULT (48),
        MaxOpenOrdersPerMember int           NOT NULL CONSTRAINT DF_StoreOrderSetting_MaxOpenOrders DEFAULT (5),
        MaxLinesPerOrder       int           NOT NULL CONSTRAINT DF_StoreOrderSetting_MaxLines DEFAULT (30),
        PickupInstructions     nvarchar(500) NULL,
        UpdatedBy              int           NULL,
        UpdatedAt              datetime2(3)  NULL,
        CONSTRAINT PK_StoreOrderSetting PRIMARY KEY CLUSTERED (ParishId),
        CONSTRAINT FK_StoreOrderSetting_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_StoreOrderSetting_Hours CHECK (ReservationHours BETWEEN 1 AND 720),
        CONSTRAINT CK_StoreOrderSetting_MaxOpen CHECK (MaxOpenOrdersPerMember BETWEEN 1 AND 50),
        CONSTRAINT CK_StoreOrderSetting_MaxLines CHECK (MaxLinesPerOrder BETWEEN 1 AND 100)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreCartLine', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreCartLine
    (
        Id        bigint       IDENTITY (1, 1) NOT NULL,
        ParishId  int          NOT NULL,
        MemberId  int          NOT NULL,
        ItemId    int          NOT NULL,
        Quantity  int          NOT NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_StoreCartLine_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt datetime2(3) NULL,
        CONSTRAINT PK_StoreCartLine PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreCartLine_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StoreCartLine_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT FK_StoreCartLine_StoreItem FOREIGN KEY (ItemId) REFERENCES Parish.StoreItem (Id),
        CONSTRAINT CK_StoreCartLine_Quantity CHECK (Quantity BETWEEN 1 AND 99999)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreOrder', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreOrder
    (
        Id             bigint         IDENTITY (1, 1) NOT NULL,
        ParishId       int            NOT NULL,
        OrderNumber    nvarchar(30)   NOT NULL,
        MemberId       int            NOT NULL,
        Status         tinyint        NOT NULL CONSTRAINT DF_StoreOrder_Status DEFAULT (1),
        FulfilmentType tinyint        NOT NULL CONSTRAINT DF_StoreOrder_FulfilmentType DEFAULT (1),
        Subtotal       decimal(18, 2) NOT NULL,
        TaxRate        decimal(5, 2)  NOT NULL,
        TaxAmount      decimal(18, 2) NOT NULL,
        Total          decimal(18, 2) NOT NULL,
        Currency       nvarchar(3)    NULL,
        Notes          nvarchar(500)  NULL,
        ExpiresAt      datetime2(3)   NOT NULL,
        CancelReason   nvarchar(250)  NULL,
        CancelSource   tinyint        NULL,
        SaleId         bigint         NULL,
        IdempotencyKey nvarchar(64)   NULL,
        CreatedAt      datetime2(3)   NOT NULL CONSTRAINT DF_StoreOrder_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      datetime2(3)   NULL,
        UpdatedBy      int            NULL,
        CONSTRAINT PK_StoreOrder PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreOrder_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StoreOrder_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT FK_StoreOrder_StoreSale FOREIGN KEY (SaleId) REFERENCES Parish.StoreSale (Id),
        CONSTRAINT CK_StoreOrder_Status CHECK (Status BETWEEN 1 AND 6),
        CONSTRAINT CK_StoreOrder_Fulfilment CHECK (FulfilmentType IN (1, 2)),
        CONSTRAINT CK_StoreOrder_CancelSource CHECK (CancelSource IS NULL OR CancelSource IN (1, 2, 3)),
        CONSTRAINT CK_StoreOrder_Money CHECK (Subtotal >= 0 AND TaxAmount >= 0 AND Total = Subtotal + TaxAmount)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreOrderLine', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreOrderLine
    (
        Id           bigint         IDENTITY (1, 1) NOT NULL,
        OrderId      bigint         NOT NULL,
        ParishId     int            NOT NULL,
        ItemId       int            NOT NULL,
        ItemName     nvarchar(150)  NOT NULL,
        ItemCode     nvarchar(30)   NULL,
        Quantity     int            NOT NULL,
        UnitPrice    decimal(18, 2) NOT NULL,
        LineSubtotal decimal(18, 2) NOT NULL,
        TaxAmount    decimal(18, 2) NOT NULL,
        LineTotal    decimal(18, 2) NOT NULL,
        CONSTRAINT PK_StoreOrderLine PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreOrderLine_StoreOrder FOREIGN KEY (OrderId) REFERENCES Parish.StoreOrder (Id),
        CONSTRAINT FK_StoreOrderLine_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StoreOrderLine_StoreItem FOREIGN KEY (ItemId) REFERENCES Parish.StoreItem (Id),
        CONSTRAINT CK_StoreOrderLine_Quantity CHECK (Quantity BETWEEN 1 AND 99999),
        CONSTRAINT CK_StoreOrderLine_Money CHECK (UnitPrice >= 0 AND LineSubtotal >= 0 AND TaxAmount >= 0 AND LineTotal = LineSubtotal + TaxAmount)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreReservation', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreReservation
    (
        Id             bigint       IDENTITY (1, 1) NOT NULL,
        ParishId       int          NOT NULL,
        OrderId        bigint       NOT NULL,
        OrderLineId    bigint       NOT NULL,
        ItemId         int          NOT NULL,
        Quantity       int          NOT NULL,
        Status         tinyint      NOT NULL CONSTRAINT DF_StoreReservation_Status DEFAULT (1),
        ExpiresAt      datetime2(3) NOT NULL,
        ReleasedReason tinyint      NULL,
        CreatedAt      datetime2(3) NOT NULL CONSTRAINT DF_StoreReservation_CreatedAt DEFAULT (SYSUTCDATETIME()),
        ClosedAt       datetime2(3) NULL,
        CONSTRAINT PK_StoreReservation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreReservation_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StoreReservation_StoreOrder FOREIGN KEY (OrderId) REFERENCES Parish.StoreOrder (Id),
        CONSTRAINT FK_StoreReservation_StoreOrderLine FOREIGN KEY (OrderLineId) REFERENCES Parish.StoreOrderLine (Id),
        CONSTRAINT FK_StoreReservation_StoreItem FOREIGN KEY (ItemId) REFERENCES Parish.StoreItem (Id),
        CONSTRAINT CK_StoreReservation_Quantity CHECK (Quantity BETWEEN 1 AND 99999),
        CONSTRAINT CK_StoreReservation_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_StoreReservation_Reason CHECK (ReleasedReason IS NULL OR ReleasedReason IN (1, 2))
    );
END
GO

IF OBJECT_ID(N'Parish.StoreOrderStatusHistory', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreOrderStatusHistory
    (
        Id         bigint        IDENTITY (1, 1) NOT NULL,
        OrderId    bigint        NOT NULL,
        ParishId   int           NOT NULL,
        FromStatus tinyint       NULL,
        ToStatus   tinyint       NOT NULL,
        Note       nvarchar(250) NULL,
        ChangedBy  int           NULL,
        ChangedAt  datetime2(3)  NOT NULL CONSTRAINT DF_StoreOrderStatusHistory_ChangedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_StoreOrderStatusHistory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreOrderStatusHistory_StoreOrder FOREIGN KEY (OrderId) REFERENCES Parish.StoreOrder (Id),
        CONSTRAINT FK_StoreOrderStatusHistory_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_StoreOrderStatusHistory_Status CHECK (ToStatus BETWEEN 1 AND 6 AND (FromStatus IS NULL OR FromStatus BETWEEN 1 AND 6))
    );
END
GO

IF COL_LENGTH(N'Parish.StoreSale', N'OrderId') IS NULL
    ALTER TABLE Parish.StoreSale ADD OrderId bigint NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StoreSale_StoreOrder')
    ALTER TABLE Parish.StoreSale ADD CONSTRAINT FK_StoreSale_StoreOrder FOREIGN KEY (OrderId) REFERENCES Parish.StoreOrder (Id);
GO

-- Indexes (created with the tables, named for the columns they serve)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreCartLine') AND name = N'UX_StoreCartLine_Member')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreCartLine_Member ON Parish.StoreCartLine (MemberId, ItemId) INCLUDE (Quantity);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreCartLine') AND name = N'IX_StoreCartLine_Item')
    CREATE NONCLUSTERED INDEX IX_StoreCartLine_Item ON Parish.StoreCartLine (ItemId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrder') AND name = N'IX_StoreOrder_Queue')
    CREATE NONCLUSTERED INDEX IX_StoreOrder_Queue ON Parish.StoreOrder (ParishId, Status, Id DESC) INCLUDE (OrderNumber, MemberId, Total, ExpiresAt, CreatedAt);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrder') AND name = N'IX_StoreOrder_Status')
    CREATE NONCLUSTERED INDEX IX_StoreOrder_Status ON Parish.StoreOrder (ParishId, Status);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrder') AND name = N'IX_StoreOrder_Member')
    CREATE NONCLUSTERED INDEX IX_StoreOrder_Member ON Parish.StoreOrder (MemberId, Id DESC) INCLUDE (ParishId, Status, OrderNumber, Total, Currency, ExpiresAt, CreatedAt, SaleId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrder') AND name = N'IX_StoreOrder_Expiry')
    CREATE NONCLUSTERED INDEX IX_StoreOrder_Expiry ON Parish.StoreOrder (ExpiresAt, Id) INCLUDE (ParishId, MemberId, OrderNumber) WHERE Status IN (1, 2, 3, 4);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrder') AND name = N'UX_StoreOrder_Number')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreOrder_Number ON Parish.StoreOrder (ParishId, OrderNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrder') AND name = N'UX_StoreOrder_Idempotency')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreOrder_Idempotency ON Parish.StoreOrder (ParishId, IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrderLine') AND name = N'IX_StoreOrderLine_Order')
    CREATE NONCLUSTERED INDEX IX_StoreOrderLine_Order ON Parish.StoreOrderLine (OrderId) INCLUDE (ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreReservation') AND name = N'IX_StoreReservation_Order')
    CREATE NONCLUSTERED INDEX IX_StoreReservation_Order ON Parish.StoreReservation (OrderId) INCLUDE (ItemId, Quantity, Status);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreReservation') AND name = N'IX_StoreReservation_Item')
    CREATE NONCLUSTERED INDEX IX_StoreReservation_Item ON Parish.StoreReservation (ItemId) INCLUDE (Quantity) WHERE Status = 1;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreReservation') AND name = N'IX_StoreReservation_Expiry')
    CREATE NONCLUSTERED INDEX IX_StoreReservation_Expiry ON Parish.StoreReservation (ExpiresAt) INCLUDE (OrderId) WHERE Status = 1;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrderStatusHistory') AND name = N'IX_StoreOrderStatusHistory_Order')
    CREATE NONCLUSTERED INDEX IX_StoreOrderStatusHistory_Order ON Parish.StoreOrderStatusHistory (OrderId, Id) INCLUDE (FromStatus, ToStatus, Note, ChangedBy, ChangedAt);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreSale') AND name = N'IX_StoreSale_Order')
    CREATE NONCLUSTERED INDEX IX_StoreSale_Order ON Parish.StoreSale (OrderId) WHERE OrderId IS NOT NULL;
GO

-- The history of an order is append-only. A DELETE is carried out only in a purge session (see the header); an UPDATE is never carried out.
CREATE OR ALTER TRIGGER Parish.TR_StoreOrderStatusHistory_Immutable ON Parish.StoreOrderStatusHistory
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM inserted) AND ISNULL(TRY_CAST(SESSION_CONTEXT(N'StoreLedgerPurge') AS int), 0) = 1
    BEGIN
        DELETE h FROM Parish.StoreOrderStatusHistory AS h INNER JOIN deleted AS d ON d.Id = h.Id;
        RETURN;
    END;

    THROW 50028, 'An Order History Row Cannot Be Changed Or Deleted.', 1;
END
GO

-- Menu rows 123 and 124 and their default rights (the same guard as 119 to 122: stop when an id is used by another row).
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 123)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (123, 117, N'Store Orders', 2, N'/virtual-store/orders', NULL, 90, 1);
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 124)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (124, 117, N'Store Shopping', 2, N'/virtual-store/shop', NULL, 100, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 123 AND Title = N'Store Orders' AND RoutePath = N'/virtual-store/orders')
    THROW 50004, 'Parish.ModuleFeature 123 is used by another row: choose the next free id for Store Orders.', 1;
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 124 AND Title = N'Store Shopping' AND RoutePath = N'/virtual-store/shop')
    THROW 50004, 'Parish.ModuleFeature 124 is used by another row: choose the next free id for Store Shopping.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, d.FeatureId, d.AccessRight
FROM (VALUES (1, 123, 1), (6, 123, 1), (7, 123, 1),
             (1, 124, 1), (6, 124, 1), (7, 124, 1), (10, 124, 1), (11, 124, 1), (12, 124, 1)) AS d (RoleId, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = d.FeatureId);
GO
