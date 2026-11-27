-- Virtual Store v5, phase B: physical sales (Doc/Backend/VirtualStorePhaseB.md): the sales settings, the receipt and return number sequence, the sale, its lines and payments, the return and its
-- lines, the table types of the procedures and the rights of the three new tabs. Depends on 485_Parish_VirtualStore.sql (the store tables), 578_Parish_StoreInventory.sql (the ledger),
-- 064_Parish_People.sql (Parish.Member), 013_dbo_Parish.sql and 054/057 (the menu and rights tables). Safe to run more than once. Run with sqlcmd -I.
--
-- Tables (schema Parish, database optionccom_parish)
--   Parish.StoreSalesSetting   one row per parish (a parish without a row uses the defaults): TaxRate (one rate per store, percent), ReceiptPrefix, ReceiptFooter, ReturnPeriodDays (NULL = no
--                              limit), StaffMaxDiscountPercent (the most a role other than Admin and Pastor may give; Admin and Pastor are not limited). The currency is Parish.StoreSetting.Currency.
--   Parish.StoreNumberSequence ParishId + SequenceType (1 Receipt, 2 Return) -> LastNumber, increased atomically by the procedure that posts a sale or a return.
--   Parish.StoreSale           the receipt: ReceiptNumber (unique per parish), SaleDate (the parish-local day), MemberId or CustomerName, Subtotal, the discount (type 1 Percent / 2 Amount, value, amount),
--                              TaxRate and TaxAmount, Total, AmountPaid, ChangeDue, Currency, Status (1 Completed, 2 Partially Returned, 3 Fully Returned), IdempotencyKey. The money columns never change after the
--                              insert (AFTER UPDATE trigger) and a sale is never deleted (INSTEAD OF DELETE trigger); only Status is updated, by a return.
--   Parish.StoreSaleLine       the item, its name and code and the price AS SOLD, Quantity, LineSubtotal, DiscountAmount (the share of the sale discount), TaxAmount, LineTotal; ReturnedQuantity
--                              and RefundedAmount are the only columns a return updates.
--   Parish.StoreSalePayment    Method (1 Cash, 2 Card, 3 Check, 4 Other), Amount, Reference (a check number or an approval code, never a card number). Never changed or deleted.
--   Parish.StoreReturn         ReturnNumber (unique per parish), ReturnDate, Reason, RefundMethod, RefundAmount, CreatedBy = the approver. Never changed or deleted.
--   Parish.StoreReturnLine     SaleLineId, ItemId, Quantity, RefundAmount, Restock. Never changed or deleted.
--   A DELETE of these rows is carried out only in a session that sets SESSION_CONTEXT 'StoreLedgerPurge' = 1 (the go-live clearing script and the clean-up of the tests), like the ledger of 578;
--   an UPDATE of a protected column is never carried out.
-- Table types: Parish.StoreSaleLineType (ItemId, Quantity), Parish.StoreSalePaymentType (Method, Amount, Reference), Parish.StoreReturnLineType (SaleLineId, Quantity, Restock).
-- Menu:        Parish.ModuleFeature 120 "Store Sales" (/virtual-store/sales), 121 "Store Returns And Refunds" (/virtual-store/returns), 122 "Store Financial Reports" (/virtual-store/reports): child
--              rows of 117 with a route marker (tab rights, not drawn in the sidebar, like 118 and 119). Default rights: 120 Admin (1), Pastor (6), Staff (7) Read/Write; 121 and 122 Admin and Pastor.
-- Indexes:     IX_StoreSale_Date, IX_StoreSale_Customer, UX_StoreSale_Receipt, UX_StoreSale_Idempotency, IX_StoreSale_Member, IX_StoreSaleLine_Sale, IX_StoreSaleLine_Item, IX_StoreSalePayment_Sale,
--              IX_StoreReturn_Date, IX_StoreReturn_Sale, UX_StoreReturn_Number, UX_StoreReturn_Idempotency, IX_StoreReturnLine_Return, IX_StoreReturnLine_SaleLine.

IF OBJECT_ID(N'Parish.StoreSalesSetting', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreSalesSetting
    (
        ParishId                int           NOT NULL,
        TaxRate                 decimal(5, 2) NOT NULL CONSTRAINT DF_StoreSalesSetting_TaxRate DEFAULT (0),
        ReceiptPrefix           nvarchar(10)  NOT NULL CONSTRAINT DF_StoreSalesSetting_ReceiptPrefix DEFAULT (N'R'),
        ReceiptFooter           nvarchar(250) NULL,
        ReturnPeriodDays        int           NULL CONSTRAINT DF_StoreSalesSetting_ReturnPeriodDays DEFAULT (30),
        StaffMaxDiscountPercent decimal(5, 2) NOT NULL CONSTRAINT DF_StoreSalesSetting_StaffMaxDiscount DEFAULT (10),
        UpdatedBy               int           NULL,
        UpdatedAt               datetime2(3)  NULL,
        CONSTRAINT PK_StoreSalesSetting PRIMARY KEY CLUSTERED (ParishId),
        CONSTRAINT FK_StoreSalesSetting_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_StoreSalesSetting_TaxRate CHECK (TaxRate BETWEEN 0 AND 100),
        CONSTRAINT CK_StoreSalesSetting_ReturnPeriod CHECK (ReturnPeriodDays IS NULL OR ReturnPeriodDays BETWEEN 0 AND 3650),
        CONSTRAINT CK_StoreSalesSetting_StaffDiscount CHECK (StaffMaxDiscountPercent BETWEEN 0 AND 100)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreNumberSequence', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreNumberSequence
    (
        ParishId     int     NOT NULL,
        SequenceType tinyint NOT NULL,
        LastNumber   int     NOT NULL,
        CONSTRAINT PK_StoreNumberSequence PRIMARY KEY CLUSTERED (ParishId, SequenceType),
        CONSTRAINT FK_StoreNumberSequence_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_StoreNumberSequence_Type CHECK (SequenceType IN (1, 2)),
        CONSTRAINT CK_StoreNumberSequence_Last CHECK (LastNumber >= 0)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreSale', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreSale
    (
        Id             bigint         IDENTITY (1, 1) NOT NULL,
        ParishId       int            NOT NULL,
        ReceiptNumber  nvarchar(30)   NOT NULL,
        SaleDate       date           NOT NULL,
        MemberId       int            NULL,
        CustomerName   nvarchar(150)  NULL,
        Subtotal       decimal(18, 2) NOT NULL,
        DiscountType   tinyint        NULL,
        DiscountValue  decimal(18, 2) NOT NULL CONSTRAINT DF_StoreSale_DiscountValue DEFAULT (0),
        DiscountAmount decimal(18, 2) NOT NULL CONSTRAINT DF_StoreSale_DiscountAmount DEFAULT (0),
        TaxRate        decimal(5, 2)  NOT NULL,
        TaxAmount      decimal(18, 2) NOT NULL,
        Total          decimal(18, 2) NOT NULL,
        AmountPaid     decimal(18, 2) NOT NULL,
        ChangeDue      decimal(18, 2) NOT NULL,
        Currency       nvarchar(3)    NULL,
        Status         tinyint        NOT NULL CONSTRAINT DF_StoreSale_Status DEFAULT (1),
        Notes          nvarchar(500)  NULL,
        IdempotencyKey nvarchar(64)   NULL,
        CreatedBy      int            NULL,
        CreatedAt      datetime2(3)   NOT NULL CONSTRAINT DF_StoreSale_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_StoreSale PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreSale_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StoreSale_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT CK_StoreSale_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_StoreSale_DiscountType CHECK (DiscountType IS NULL OR DiscountType IN (1, 2)),
        CONSTRAINT CK_StoreSale_Money CHECK (Subtotal >= 0 AND DiscountAmount >= 0 AND DiscountAmount <= Subtotal AND TaxAmount >= 0 AND Total >= 0 AND AmountPaid >= Total
                                             AND ChangeDue >= 0 AND Total = Subtotal - DiscountAmount + TaxAmount AND ChangeDue = AmountPaid - Total)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreSaleLine', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreSaleLine
    (
        Id               bigint         IDENTITY (1, 1) NOT NULL,
        SaleId           bigint         NOT NULL,
        ParishId         int            NOT NULL,
        ItemId           int            NOT NULL,
        ItemName         nvarchar(150)  NOT NULL,
        ItemCode         nvarchar(30)   NULL,
        Quantity         int            NOT NULL,
        UnitPrice        decimal(18, 2) NOT NULL,
        LineSubtotal     decimal(18, 2) NOT NULL,
        DiscountAmount   decimal(18, 2) NOT NULL CONSTRAINT DF_StoreSaleLine_DiscountAmount DEFAULT (0),
        TaxAmount        decimal(18, 2) NOT NULL,
        LineTotal        decimal(18, 2) NOT NULL,
        ReturnedQuantity int            NOT NULL CONSTRAINT DF_StoreSaleLine_ReturnedQuantity DEFAULT (0),
        RefundedAmount   decimal(18, 2) NOT NULL CONSTRAINT DF_StoreSaleLine_RefundedAmount DEFAULT (0),
        CONSTRAINT PK_StoreSaleLine PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreSaleLine_StoreSale FOREIGN KEY (SaleId) REFERENCES Parish.StoreSale (Id),
        CONSTRAINT FK_StoreSaleLine_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StoreSaleLine_StoreItem FOREIGN KEY (ItemId) REFERENCES Parish.StoreItem (Id),
        CONSTRAINT CK_StoreSaleLine_Quantity CHECK (Quantity BETWEEN 1 AND 99999 AND ReturnedQuantity BETWEEN 0 AND Quantity),
        CONSTRAINT CK_StoreSaleLine_Money CHECK (UnitPrice >= 0 AND LineSubtotal >= 0 AND DiscountAmount >= 0 AND DiscountAmount <= LineSubtotal AND TaxAmount >= 0
                                                 AND LineTotal = LineSubtotal - DiscountAmount + TaxAmount AND RefundedAmount BETWEEN 0 AND LineTotal)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreSalePayment', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreSalePayment
    (
        Id        bigint         IDENTITY (1, 1) NOT NULL,
        SaleId    bigint         NOT NULL,
        ParishId  int            NOT NULL,
        Method    tinyint        NOT NULL,
        Amount    decimal(18, 2) NOT NULL,
        Reference nvarchar(50)   NULL,
        CONSTRAINT PK_StoreSalePayment PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreSalePayment_StoreSale FOREIGN KEY (SaleId) REFERENCES Parish.StoreSale (Id),
        CONSTRAINT FK_StoreSalePayment_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_StoreSalePayment_Method CHECK (Method BETWEEN 1 AND 4),
        CONSTRAINT CK_StoreSalePayment_Amount CHECK (Amount > 0)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreReturn', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreReturn
    (
        Id             bigint         IDENTITY (1, 1) NOT NULL,
        ParishId       int            NOT NULL,
        SaleId         bigint         NOT NULL,
        ReturnNumber   nvarchar(30)   NOT NULL,
        ReturnDate     date           NOT NULL,
        Reason         nvarchar(250)  NOT NULL,
        RefundMethod   tinyint        NOT NULL,
        RefundAmount   decimal(18, 2) NOT NULL,
        Notes          nvarchar(500)  NULL,
        IdempotencyKey nvarchar(64)   NULL,
        CreatedBy      int            NULL,
        CreatedAt      datetime2(3)   NOT NULL CONSTRAINT DF_StoreReturn_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_StoreReturn PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreReturn_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StoreReturn_StoreSale FOREIGN KEY (SaleId) REFERENCES Parish.StoreSale (Id),
        CONSTRAINT CK_StoreReturn_Method CHECK (RefundMethod BETWEEN 1 AND 4),
        CONSTRAINT CK_StoreReturn_Amount CHECK (RefundAmount >= 0)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreReturnLine', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreReturnLine
    (
        Id           bigint         IDENTITY (1, 1) NOT NULL,
        ReturnId     bigint         NOT NULL,
        ParishId     int            NOT NULL,
        SaleLineId   bigint         NOT NULL,
        ItemId       int            NOT NULL,
        Quantity     int            NOT NULL,
        RefundAmount decimal(18, 2) NOT NULL,
        Restock      bit            NOT NULL,
        CONSTRAINT PK_StoreReturnLine PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreReturnLine_StoreReturn FOREIGN KEY (ReturnId) REFERENCES Parish.StoreReturn (Id),
        CONSTRAINT FK_StoreReturnLine_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StoreReturnLine_StoreSaleLine FOREIGN KEY (SaleLineId) REFERENCES Parish.StoreSaleLine (Id),
        CONSTRAINT FK_StoreReturnLine_StoreItem FOREIGN KEY (ItemId) REFERENCES Parish.StoreItem (Id),
        CONSTRAINT CK_StoreReturnLine_Quantity CHECK (Quantity BETWEEN 1 AND 99999),
        CONSTRAINT CK_StoreReturnLine_Amount CHECK (RefundAmount >= 0)
    );
END
GO

-- Indexes (created with the tables, named for the columns they serve)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreSale') AND name = N'IX_StoreSale_Date')
    CREATE NONCLUSTERED INDEX IX_StoreSale_Date ON Parish.StoreSale (ParishId, SaleDate, Id) INCLUDE (ReceiptNumber, MemberId, CustomerName, Subtotal, DiscountAmount, TaxAmount, Total, Status);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreSale') AND name = N'UX_StoreSale_Receipt')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreSale_Receipt ON Parish.StoreSale (ParishId, ReceiptNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreSale') AND name = N'UX_StoreSale_Idempotency')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreSale_Idempotency ON Parish.StoreSale (ParishId, IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreSale') AND name = N'IX_StoreSale_Customer')
    CREATE NONCLUSTERED INDEX IX_StoreSale_Customer ON Parish.StoreSale (ParishId, CustomerName) WHERE CustomerName IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreSale') AND name = N'IX_StoreSale_Member')
    CREATE NONCLUSTERED INDEX IX_StoreSale_Member ON Parish.StoreSale (MemberId) WHERE MemberId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreSaleLine') AND name = N'IX_StoreSaleLine_Sale')
    CREATE NONCLUSTERED INDEX IX_StoreSaleLine_Sale ON Parish.StoreSaleLine (SaleId) INCLUDE (ItemId, Quantity, LineTotal);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreSaleLine') AND name = N'IX_StoreSaleLine_Item')
    CREATE NONCLUSTERED INDEX IX_StoreSaleLine_Item ON Parish.StoreSaleLine (ParishId, ItemId) INCLUDE (SaleId, Quantity, ReturnedQuantity, LineTotal, RefundedAmount);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreSalePayment') AND name = N'IX_StoreSalePayment_Sale')
    CREATE NONCLUSTERED INDEX IX_StoreSalePayment_Sale ON Parish.StoreSalePayment (SaleId) INCLUDE (Method, Amount);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreReturn') AND name = N'IX_StoreReturn_Date')
    CREATE NONCLUSTERED INDEX IX_StoreReturn_Date ON Parish.StoreReturn (ParishId, ReturnDate, Id) INCLUDE (SaleId, ReturnNumber, RefundMethod, RefundAmount);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreReturn') AND name = N'IX_StoreReturn_Sale')
    CREATE NONCLUSTERED INDEX IX_StoreReturn_Sale ON Parish.StoreReturn (SaleId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreReturn') AND name = N'UX_StoreReturn_Number')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreReturn_Number ON Parish.StoreReturn (ParishId, ReturnNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreReturn') AND name = N'UX_StoreReturn_Idempotency')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreReturn_Idempotency ON Parish.StoreReturn (ParishId, IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreReturnLine') AND name = N'IX_StoreReturnLine_Return')
    CREATE NONCLUSTERED INDEX IX_StoreReturnLine_Return ON Parish.StoreReturnLine (ReturnId) INCLUDE (SaleLineId, ItemId, Quantity, RefundAmount, Restock);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreReturnLine') AND name = N'IX_StoreReturnLine_SaleLine')
    CREATE NONCLUSTERED INDEX IX_StoreReturnLine_SaleLine ON Parish.StoreReturnLine (SaleLineId);
GO

-- A sale is never deleted and only its Status changes. The DELETE is carried out only in a purge session (see the header).
CREATE OR ALTER TRIGGER Parish.TR_StoreSale_Delete ON Parish.StoreSale
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF ISNULL(TRY_CAST(SESSION_CONTEXT(N'StoreLedgerPurge') AS int), 0) = 1
    BEGIN
        DELETE s FROM Parish.StoreSale AS s INNER JOIN deleted AS d ON d.Id = s.Id;
        RETURN;
    END;

    THROW 50021, 'A Sale Cannot Be Deleted.', 1;
END
GO

CREATE OR ALTER TRIGGER Parish.TR_StoreSale_Update ON Parish.StoreSale
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF UPDATE(ParishId) OR UPDATE(ReceiptNumber) OR UPDATE(SaleDate) OR UPDATE(MemberId) OR UPDATE(CustomerName) OR UPDATE(Subtotal) OR UPDATE(DiscountType) OR UPDATE(DiscountValue)
       OR UPDATE(DiscountAmount) OR UPDATE(TaxRate) OR UPDATE(TaxAmount) OR UPDATE(Total) OR UPDATE(AmountPaid) OR UPDATE(ChangeDue) OR UPDATE(Currency) OR UPDATE(Notes)
       OR UPDATE(IdempotencyKey) OR UPDATE(CreatedBy) OR UPDATE(CreatedAt)
        THROW 50022, 'A Sale Cannot Be Changed After It Is Posted.', 1;
END
GO

CREATE OR ALTER TRIGGER Parish.TR_StoreSaleLine_Delete ON Parish.StoreSaleLine
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF ISNULL(TRY_CAST(SESSION_CONTEXT(N'StoreLedgerPurge') AS int), 0) = 1
    BEGIN
        DELETE l FROM Parish.StoreSaleLine AS l INNER JOIN deleted AS d ON d.Id = l.Id;
        RETURN;
    END;

    THROW 50023, 'A Sale Line Cannot Be Deleted.', 1;
END
GO

CREATE OR ALTER TRIGGER Parish.TR_StoreSaleLine_Update ON Parish.StoreSaleLine
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF UPDATE(SaleId) OR UPDATE(ParishId) OR UPDATE(ItemId) OR UPDATE(ItemName) OR UPDATE(ItemCode) OR UPDATE(Quantity) OR UPDATE(UnitPrice) OR UPDATE(LineSubtotal)
       OR UPDATE(DiscountAmount) OR UPDATE(TaxAmount) OR UPDATE(LineTotal)
        THROW 50024, 'A Sale Line Cannot Be Changed After It Is Posted.', 1;
END
GO

-- Payments, returns and return lines: never changed or deleted (a delete only in a purge session).
CREATE OR ALTER TRIGGER Parish.TR_StoreSalePayment_Immutable ON Parish.StoreSalePayment
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM inserted) AND ISNULL(TRY_CAST(SESSION_CONTEXT(N'StoreLedgerPurge') AS int), 0) = 1
    BEGIN
        DELETE p FROM Parish.StoreSalePayment AS p INNER JOIN deleted AS d ON d.Id = p.Id;
        RETURN;
    END;

    THROW 50025, 'A Sale Payment Cannot Be Changed Or Deleted.', 1;
END
GO

CREATE OR ALTER TRIGGER Parish.TR_StoreReturn_Immutable ON Parish.StoreReturn
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM inserted) AND ISNULL(TRY_CAST(SESSION_CONTEXT(N'StoreLedgerPurge') AS int), 0) = 1
    BEGIN
        DELETE r FROM Parish.StoreReturn AS r INNER JOIN deleted AS d ON d.Id = r.Id;
        RETURN;
    END;

    THROW 50026, 'A Return Cannot Be Changed Or Deleted.', 1;
END
GO

CREATE OR ALTER TRIGGER Parish.TR_StoreReturnLine_Immutable ON Parish.StoreReturnLine
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM inserted) AND ISNULL(TRY_CAST(SESSION_CONTEXT(N'StoreLedgerPurge') AS int), 0) = 1
    BEGIN
        DELETE l FROM Parish.StoreReturnLine AS l INNER JOIN deleted AS d ON d.Id = l.Id;
        RETURN;
    END;

    THROW 50027, 'A Return Line Cannot Be Changed Or Deleted.', 1;
END
GO

IF TYPE_ID(N'Parish.StoreSaleLineType') IS NULL
    CREATE TYPE Parish.StoreSaleLineType AS TABLE
    (
        ItemId   int NOT NULL PRIMARY KEY,
        Quantity int NOT NULL
    );
GO

IF TYPE_ID(N'Parish.StoreSalePaymentType') IS NULL
    CREATE TYPE Parish.StoreSalePaymentType AS TABLE
    (
        Method    tinyint        NOT NULL,
        Amount    decimal(18, 2) NOT NULL,
        Reference nvarchar(50)   NULL
    );
GO

IF TYPE_ID(N'Parish.StoreReturnLineType') IS NULL
    CREATE TYPE Parish.StoreReturnLineType AS TABLE
    (
        SaleLineId bigint NOT NULL PRIMARY KEY,
        Quantity   int    NOT NULL,
        Restock    bit    NOT NULL
    );
GO

-- Menu rows 120 to 122 and their default rights (the same guard as 119: stop when an id is used by another row).
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 120)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (120, 117, N'Store Sales', 2, N'/virtual-store/sales', NULL, 60, 1);
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 121)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (121, 117, N'Store Returns And Refunds', 2, N'/virtual-store/returns', NULL, 70, 1);
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 122)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (122, 117, N'Store Financial Reports', 2, N'/virtual-store/reports', NULL, 80, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 120 AND Title = N'Store Sales' AND RoutePath = N'/virtual-store/sales')
    THROW 50004, 'Parish.ModuleFeature 120 is used by another row: choose the next free id for Store Sales.', 1;
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 121 AND Title = N'Store Returns And Refunds' AND RoutePath = N'/virtual-store/returns')
    THROW 50004, 'Parish.ModuleFeature 121 is used by another row: choose the next free id for Store Returns And Refunds.', 1;
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 122 AND Title = N'Store Financial Reports' AND RoutePath = N'/virtual-store/reports')
    THROW 50004, 'Parish.ModuleFeature 122 is used by another row: choose the next free id for Store Financial Reports.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, d.FeatureId, d.AccessRight
FROM (VALUES (1, 120, 1), (6, 120, 1), (7, 120, 1), (1, 121, 1), (6, 121, 1), (1, 122, 1), (6, 122, 1)) AS d (RoleId, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = d.FeatureId);
GO
