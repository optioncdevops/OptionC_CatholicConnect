-- Virtual Store v5, phase E: delivery (Doc/Backend/VirtualStorePhaseE.md): the delivery setting, the zones, the address and the steps of a delivery order, the order columns, the new order statuses, the new
-- ledger types and the right of the new tab. Depends on 485, 578, 580, 583 (the order tables), 064_Parish_People.sql and 054/057 (the menu and rights tables). Safe to run more than once. Run with sqlcmd -I.
--
-- Tables (schema Parish, database optionccom_parish)
--   Parish.StoreDeliverySetting   one row per parish (a parish without a row uses the defaults: delivery OFF): DeliveryEnabled, AllowCashOnDelivery (pay when the order is handed over; the only payment until
--                                 Phase D), DeliveryNote (shown to the member), UpdatedBy, UpdatedAt.
--   Parish.StoreDeliveryZone      Name (unique per parish among the live zones), ZipPrefixes (comma-separated, 3 to 10 characters each, saved upper case, a prefix belongs to one zone of the parish), Fee (flat, 0 allowed),
--                                 FreeAbove (the item subtotal from which the fee is 0, NULL = never), IsActive, IsDeleted (a zone that orders used is never removed: it is marked deleted), audit columns.
--   Parish.StoreDelivery          one row per delivery order (OrderId): the address as a COPY taken at placing (RecipientName, Phone, AddressLine1/2, City, State, Zip, Instructions), then Carrier, TrackingNumber,
--                                 ShippedAt, DeliveredAt and FailureReason. Personal data: never written to a log or an error text; the office list shows the city and ZIP only.
--   Parish.StoreDeliveryHistory   append-only: every step of a delivery order (a delete only in a purge session: SESSION_CONTEXT 'StoreLedgerPurge' = 1, like 583).
--   Parish.StoreOrder             new columns DeliveryFee decimal(10,2) (0 for a pickup), ZoneId (NULL for a pickup); FulfilmentType (1 Pickup, 2 Delivery) exists since 583. Status now 1 to 11: 7 Shipped,
--                                 8 Out For Delivery, 9 Delivered, 10 Delivery Failed, 11 Returned To Parish. Total = Subtotal + TaxAmount + DeliveryFee (the fee is not taxed).
--   Parish.StoreOrderStatusHistory  accepts the statuses 1 to 11.
--   Parish.StoreSaleLine          ItemId is nullable: the delivery fee of a delivered order is a sale line WITHOUT an item (ItemId NULL, ItemName 'Delivery Fee', Quantity 1, ReturnedQuantity 1 = nothing left to return,
--                                 RefundedAmount 0). The sale Subtotal then includes the fee and Total = Subtotal - DiscountAmount + TaxAmount still holds (no other sale column or constraint changes).
--   Parish.StoreStockMovement     MovementType 8 Delivery Dispatch (stock leaves at Shipped) and 9 Delivery Return (stock back at Returned To Parish) are allowed (the check constraint is widened).
-- Table type: Parish.StoreDeliveryDamagedType (ItemId): the items of a returned order that are damaged and are not put back into stock.
-- Menu:     Parish.ModuleFeature 125 "Store Delivery" (/virtual-store/delivery): child row of 117 with a route marker (tab right, not drawn in the sidebar). Default rights: Admin (1), Pastor (6), Staff (7) Read/Write.
-- Indexes:  UX_StoreDeliveryZone_Name, IX_StoreDeliveryZone_Parish, IX_StoreDelivery_Recipient, IX_StoreDeliveryHistory_Order, IX_StoreOrder_Delivery (the delivery queue and its cards), IX_StoreOrder_Zone.

IF OBJECT_ID(N'Parish.StoreDeliverySetting', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreDeliverySetting
    (
        ParishId            int           NOT NULL,
        DeliveryEnabled     bit           NOT NULL CONSTRAINT DF_StoreDeliverySetting_Enabled DEFAULT (0),
        AllowCashOnDelivery bit           NOT NULL CONSTRAINT DF_StoreDeliverySetting_Cash DEFAULT (0),
        DeliveryNote        nvarchar(500) NULL,
        UpdatedBy           int           NULL,
        UpdatedAt           datetime2(3)  NULL,
        CONSTRAINT PK_StoreDeliverySetting PRIMARY KEY CLUSTERED (ParishId),
        CONSTRAINT FK_StoreDeliverySetting_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreDeliveryZone', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreDeliveryZone
    (
        Id          int            IDENTITY (1, 1) NOT NULL,
        ParishId    int            NOT NULL,
        Name        nvarchar(80)   NOT NULL,
        ZipPrefixes nvarchar(200)  NOT NULL,
        Fee         decimal(10, 2) NOT NULL,
        FreeAbove   decimal(10, 2) NULL,
        IsActive    bit            NOT NULL CONSTRAINT DF_StoreDeliveryZone_IsActive DEFAULT (1),
        IsDeleted   bit            NOT NULL CONSTRAINT DF_StoreDeliveryZone_IsDeleted DEFAULT (0),
        CreatedBy   int            NULL,
        CreatedAt   datetime2(3)   NOT NULL CONSTRAINT DF_StoreDeliveryZone_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int            NULL,
        UpdatedAt   datetime2(3)   NULL,
        CONSTRAINT PK_StoreDeliveryZone PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreDeliveryZone_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_StoreDeliveryZone_Fee CHECK (Fee >= 0 AND (FreeAbove IS NULL OR FreeAbove > 0))
    );
END
GO

IF OBJECT_ID(N'Parish.StoreDelivery', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreDelivery
    (
        OrderId        bigint        NOT NULL,
        ParishId       int           NOT NULL,
        RecipientName  nvarchar(100) NOT NULL,
        Phone          nvarchar(30)  NOT NULL,
        AddressLine1   nvarchar(120) NOT NULL,
        AddressLine2   nvarchar(120) NULL,
        City           nvarchar(80)  NOT NULL,
        State          nvarchar(50)  NOT NULL,
        Zip            nvarchar(10)  NOT NULL,
        Instructions   nvarchar(300) NULL,
        Carrier        nvarchar(60)  NULL,
        TrackingNumber nvarchar(80)  NULL,
        ShippedAt      datetime2(3)  NULL,
        DeliveredAt    datetime2(3)  NULL,
        FailureReason  nvarchar(300) NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_StoreDelivery_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      datetime2(3)  NULL,
        UpdatedBy      int           NULL,
        CONSTRAINT PK_StoreDelivery PRIMARY KEY CLUSTERED (OrderId),
        CONSTRAINT FK_StoreDelivery_StoreOrder FOREIGN KEY (OrderId) REFERENCES Parish.StoreOrder (Id),
        CONSTRAINT FK_StoreDelivery_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreDeliveryHistory', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreDeliveryHistory
    (
        Id         bigint        IDENTITY (1, 1) NOT NULL,
        OrderId    bigint        NOT NULL,
        ParishId   int           NOT NULL,
        FromStatus tinyint       NULL,
        ToStatus   tinyint       NOT NULL,
        Note       nvarchar(300) NULL,
        ChangedBy  int           NULL,
        ChangedAt  datetime2(3)  NOT NULL CONSTRAINT DF_StoreDeliveryHistory_ChangedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_StoreDeliveryHistory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreDeliveryHistory_StoreOrder FOREIGN KEY (OrderId) REFERENCES Parish.StoreOrder (Id),
        CONSTRAINT FK_StoreDeliveryHistory_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_StoreDeliveryHistory_Status CHECK (ToStatus BETWEEN 1 AND 11 AND (FromStatus IS NULL OR FromStatus BETWEEN 1 AND 11))
    );
END
GO

-- The order: the fee and the zone (a pickup has fee 0 and no zone)
IF COL_LENGTH(N'Parish.StoreOrder', N'DeliveryFee') IS NULL
    ALTER TABLE Parish.StoreOrder ADD DeliveryFee decimal(10, 2) NOT NULL CONSTRAINT DF_StoreOrder_DeliveryFee DEFAULT (0);
GO

IF COL_LENGTH(N'Parish.StoreOrder', N'ZoneId') IS NULL
    ALTER TABLE Parish.StoreOrder ADD ZoneId int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StoreOrder_StoreDeliveryZone')
    ALTER TABLE Parish.StoreOrder ADD CONSTRAINT FK_StoreOrder_StoreDeliveryZone FOREIGN KEY (ZoneId) REFERENCES Parish.StoreDeliveryZone (Id);
GO

-- the statuses 1 to 11
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrder_Status' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrder') AND definition NOT LIKE N'%(11)%')
    ALTER TABLE Parish.StoreOrder DROP CONSTRAINT CK_StoreOrder_Status;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrder_Status' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrder'))
    ALTER TABLE Parish.StoreOrder ADD CONSTRAINT CK_StoreOrder_Status CHECK (Status BETWEEN 1 AND 11);
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrderStatusHistory_Status' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrderStatusHistory') AND definition NOT LIKE N'%(11)%')
    ALTER TABLE Parish.StoreOrderStatusHistory DROP CONSTRAINT CK_StoreOrderStatusHistory_Status;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrderStatusHistory_Status' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrderStatusHistory'))
    ALTER TABLE Parish.StoreOrderStatusHistory ADD CONSTRAINT CK_StoreOrderStatusHistory_Status CHECK (ToStatus BETWEEN 1 AND 11 AND (FromStatus IS NULL OR FromStatus BETWEEN 1 AND 11));
GO

-- the money of an order: Total = Subtotal + TaxAmount + DeliveryFee (the fee is not taxed)
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrder_Money' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrder') AND definition NOT LIKE N'%DeliveryFee%')
    ALTER TABLE Parish.StoreOrder DROP CONSTRAINT CK_StoreOrder_Money;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrder_Money' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrder'))
    ALTER TABLE Parish.StoreOrder ADD CONSTRAINT CK_StoreOrder_Money CHECK (Subtotal >= 0 AND TaxAmount >= 0 AND DeliveryFee >= 0 AND Total = Subtotal + TaxAmount + DeliveryFee);
GO

-- a pickup order has no fee and no zone
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrder_Delivery' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrder'))
    ALTER TABLE Parish.StoreOrder ADD CONSTRAINT CK_StoreOrder_Delivery CHECK (FulfilmentType = 2 OR (DeliveryFee = 0 AND ZoneId IS NULL));
GO

-- the fee line of a sale has no item
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Parish.StoreSaleLine') AND name = N'ItemId' AND is_nullable = 0)
    ALTER TABLE Parish.StoreSaleLine ALTER COLUMN ItemId int NULL;
GO

-- the ledger types 8 and 9
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreStockMovement_Type' AND parent_object_id = OBJECT_ID(N'Parish.StoreStockMovement') AND definition NOT LIKE N'%(9)%')
    ALTER TABLE Parish.StoreStockMovement DROP CONSTRAINT CK_StoreStockMovement_Type;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreStockMovement_Type' AND parent_object_id = OBJECT_ID(N'Parish.StoreStockMovement'))
    ALTER TABLE Parish.StoreStockMovement ADD CONSTRAINT CK_StoreStockMovement_Type CHECK (MovementType BETWEEN 1 AND 9);
GO

IF TYPE_ID(N'Parish.StoreDeliveryDamagedType') IS NULL
    CREATE TYPE Parish.StoreDeliveryDamagedType AS TABLE
    (
        ItemId int NOT NULL PRIMARY KEY
    );
GO

-- Indexes (created with the tables, named for the columns they serve)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreDeliveryZone') AND name = N'UX_StoreDeliveryZone_Name')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreDeliveryZone_Name ON Parish.StoreDeliveryZone (ParishId, Name) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreDeliveryZone') AND name = N'IX_StoreDeliveryZone_Parish')
    CREATE NONCLUSTERED INDEX IX_StoreDeliveryZone_Parish ON Parish.StoreDeliveryZone (ParishId, IsActive, Id) INCLUDE (Name, ZipPrefixes, Fee, FreeAbove) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreDelivery') AND name = N'IX_StoreDelivery_Recipient')
    CREATE NONCLUSTERED INDEX IX_StoreDelivery_Recipient ON Parish.StoreDelivery (ParishId, RecipientName) INCLUDE (City, Zip);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreDeliveryHistory') AND name = N'IX_StoreDeliveryHistory_Order')
    CREATE NONCLUSTERED INDEX IX_StoreDeliveryHistory_Order ON Parish.StoreDeliveryHistory (OrderId, Id) INCLUDE (FromStatus, ToStatus, Note, ChangedBy, ChangedAt);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrder') AND name = N'IX_StoreOrder_Delivery')
    CREATE NONCLUSTERED INDEX IX_StoreOrder_Delivery ON Parish.StoreOrder (ParishId, Status, Id DESC) INCLUDE (OrderNumber, MemberId, Total, DeliveryFee, ZoneId, Currency, CreatedAt) WHERE FulfilmentType = 2;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrder') AND name = N'IX_StoreOrder_Zone')
    CREATE NONCLUSTERED INDEX IX_StoreOrder_Zone ON Parish.StoreOrder (ZoneId, Status) WHERE ZoneId IS NOT NULL;
GO

-- The delivery history is append-only. A DELETE is carried out only in a purge session (see the header); an UPDATE is never carried out.
CREATE OR ALTER TRIGGER Parish.TR_StoreDeliveryHistory_Immutable ON Parish.StoreDeliveryHistory
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM inserted) AND ISNULL(TRY_CAST(SESSION_CONTEXT(N'StoreLedgerPurge') AS int), 0) = 1
    BEGIN
        DELETE h FROM Parish.StoreDeliveryHistory AS h INNER JOIN deleted AS d ON d.Id = h.Id;
        RETURN;
    END;

    THROW 50029, 'A Delivery History Row Cannot Be Changed Or Deleted.', 1;
END
GO

-- Menu row 125 and its default rights (the same guard as 119 to 124: stop when an id is used by another row).
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 125)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (125, 117, N'Store Delivery', 2, N'/virtual-store/delivery', NULL, 110, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 125 AND Title = N'Store Delivery' AND RoutePath = N'/virtual-store/delivery')
    THROW 50004, 'Parish.ModuleFeature 125 is used by another row: choose the next free id for Store Delivery.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, d.FeatureId, d.AccessRight
FROM (VALUES (1, 125, 1), (6, 125, 1), (7, 125, 1)) AS d (RoleId, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = d.FeatureId);
GO
