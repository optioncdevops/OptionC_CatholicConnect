-- Virtual Store v5, phase D: online card payment of member orders with MattMoney (Doc/Backend/VirtualStorePhaseD.md): the payment settings and merchant account of a parish, the payment attempt,
-- the gateway event ledger, the refunds and the payment history, the new order columns and the order status 12 Awaiting Payment, and the right of the new tab. Depends on 485, 578, 580, 583, 588
-- (the order, sale and delivery tables) and 054/057 (the menu and rights tables). Safe to run more than once. Run with sqlcmd -I.
--
-- NO card data and NO secret value in any column or in this script: the card is entered only on the provider's hosted page; the tables hold references, amounts and statuses. The merchant key of a parish
-- (OrgKey) is stored ONLY encrypted (ENCRYPTBYPASSPHRASE, the pass phrase comes from the service's secret configuration at run time and is never in a script or a table).
--
-- Tables (schema Parish, database optionccom_parish; every key, check and index is created with the table)
--   Parish.StorePaymentSetting     one row per parish (no row = the defaults: online payment OFF): OnlinePaymentEnabled, AllowPayAtPickup, PaymentHoldMinutes (5 to 240, default 30), UpdatedBy, UpdatedAt.
--   Parish.StorePaymentAccount     one row per parish: the merchant account at the provider: ProviderOrganizationId, OrgKeyEncrypted (varbinary, never selected by a list), IsActive, IsCardEnabled,
--                                  LastSettingsPushAt, audit columns.
--   Parish.StorePaymentAttempt     one try to pay an order. Id (int identity) IS the gateway PaymentId. Status: 1 Created, 2 Redirected, 3 Processing, 4 Paid, 5 Failed, 6 Cancelled, 7 Expired, 8 Reversed, 9 Disputed.
--                                  GatewayReference (the provider's TransRefID), FailureCode (our fixed codes: 1 Card Declined, 2 Provider Start Failed, 4 Amount Mismatch), IdempotencyKey, PageExpiresAt, PaymentNumber
--                                  (PA-000001, sequence type 4), IsExtra (a payment that is not THE payment of the order: a double payment or a late payment that could not revive the order), HasMismatch (a callback
--                                  named another amount: flagged for the office). One successful payment per order: UX_StorePaymentAttempt_Order_Paid (OrderId) WHERE Status IN (4, 8, 9) AND IsExtra = 0.
--   Parish.StorePaymentEvent       the idempotency and audit ledger of the gateway callbacks (append-only: only ReceivedCount and LastReceivedAt of a repeat change; a delete only in a purge session): one row
--                                  per distinct event, UNIQUE (GatewayReference, GatewayStatus, BodyHash) and UNIQUE EventKey (when the provider sends one). BodyHash is the SHA-256 of the raw body (the body itself is never stored).
--                                  Outcome 1 Applied, 2 Duplicate (first stored as Applied: the repeat only counts), 3 Ignored, 4 Refused.
--   Parish.StorePaymentRefund      a refund through the gateway. Kind 1 Cancelled Order, 2 Return, 3 Double Payment, 4 Late Payment. Status 1 Requested, 2 Sent, 3 Done, 4 Failed, 5 Manual Pending.
--                                  One refund per return (UX_StorePaymentRefund_Return), one per (attempt, idempotency key), the sum of the refunds of an attempt that are not Failed never exceeds its amount (trigger).
--                                  RefundNumber is computed (RF-000001 from the identity).
--   Parish.StorePaymentHistory     append-only: every status change of an attempt or a refund (ChangedBy NULL = the gateway or the system).
--   Parish.StoreOrder              new columns PaymentMode (1 Pay At Handover, 2 Pay Online), PaymentStatus (0 Not Applicable, 1 Awaiting, 2 Paid, 3 Partially Refunded, 4 Refunded), PaidAt, PaidAmount; the status is now
--                                  1 to 12 (12 Awaiting Payment: PaymentMode 2 and PaymentStatus 1, enforced by CK_StoreOrder_Payment); the expiry index covers the status 12. A paid order has no hold: its ExpiresAt is set far in the future.
--   Parish.StoreOrderStatusHistory accepts the statuses 1 to 12.
--   Parish.StoreSalePayment        new column AttemptId (the payment attempt that funded this payment; one attempt funds one payment).
--   Parish.StoreNumberSequence     SequenceType 4 (Payment Attempt) is allowed now.
-- Menu:     Parish.ModuleFeature 126 "Store Online Payment" (/virtual-store/payments): child row of 117 with a route marker (tab right, not drawn in the sidebar). Default rights: Admin (1) and Pastor (6)
--           Read/Write, Staff (7) Read Only. The refund right is 126 Read/Write AND 121 (checked by the API).
-- Indexes:  UX_StorePaymentAttempt_Order_Paid, UX_StorePaymentAttempt_Gateway, UX_StorePaymentAttempt_Key, UX_StorePaymentAttempt_Number, IX_StorePaymentAttempt_Order, IX_StorePaymentAttempt_Parish,
--           IX_StorePaymentAttempt_Queue, IX_StorePaymentAttempt_Open, IX_StorePaymentAttempt_Processing, IX_StorePaymentAttempt_Paid, IX_StorePaymentAttempt_Failed, UX_StorePaymentEvent_Event,
--           UX_StorePaymentEvent_EventKey, IX_StorePaymentEvent_Attempt, UX_StorePaymentRefund_Return, UX_StorePaymentRefund_Key, IX_StorePaymentRefund_Attempt, IX_StorePaymentRefund_Order,
--           IX_StorePaymentRefund_Status, IX_StorePaymentRefund_Retry, IX_StorePaymentRefund_Done, IX_StorePaymentHistory_Attempt, IX_StorePaymentHistory_Refund, UX_StoreSalePayment_Attempt, IX_StoreOrder_Expiry (rebuilt).

-- ===== the order: the status 12, the payment columns =====
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrder_Status' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrder') AND definition NOT LIKE N'%(12)%')
    ALTER TABLE Parish.StoreOrder DROP CONSTRAINT CK_StoreOrder_Status;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrder_Status' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrder'))
    ALTER TABLE Parish.StoreOrder ADD CONSTRAINT CK_StoreOrder_Status CHECK (Status BETWEEN 1 AND 12);
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrderStatusHistory_Status' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrderStatusHistory') AND definition NOT LIKE N'%(12)%')
    ALTER TABLE Parish.StoreOrderStatusHistory DROP CONSTRAINT CK_StoreOrderStatusHistory_Status;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrderStatusHistory_Status' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrderStatusHistory'))
    ALTER TABLE Parish.StoreOrderStatusHistory ADD CONSTRAINT CK_StoreOrderStatusHistory_Status CHECK (ToStatus BETWEEN 1 AND 12 AND (FromStatus IS NULL OR FromStatus BETWEEN 1 AND 12));
GO

IF COL_LENGTH(N'Parish.StoreOrder', N'PaymentMode') IS NULL
    ALTER TABLE Parish.StoreOrder ADD PaymentMode tinyint NOT NULL CONSTRAINT DF_StoreOrder_PaymentMode DEFAULT (1);
GO
IF COL_LENGTH(N'Parish.StoreOrder', N'PaymentStatus') IS NULL
    ALTER TABLE Parish.StoreOrder ADD PaymentStatus tinyint NOT NULL CONSTRAINT DF_StoreOrder_PaymentStatus DEFAULT (0);
GO
IF COL_LENGTH(N'Parish.StoreOrder', N'PaidAt') IS NULL
    ALTER TABLE Parish.StoreOrder ADD PaidAt datetime2(3) NULL;
GO
IF COL_LENGTH(N'Parish.StoreOrder', N'PaidAmount') IS NULL
    ALTER TABLE Parish.StoreOrder ADD PaidAmount decimal(18, 2) NOT NULL CONSTRAINT DF_StoreOrder_PaidAmount DEFAULT (0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreOrder_Payment' AND parent_object_id = OBJECT_ID(N'Parish.StoreOrder'))
    ALTER TABLE Parish.StoreOrder ADD CONSTRAINT CK_StoreOrder_Payment CHECK (PaymentMode IN (1, 2) AND PaymentStatus BETWEEN 0 AND 4 AND PaidAmount >= 0
                                                                              AND (PaymentMode = 2 OR PaymentStatus = 0) AND (Status <> 12 OR (PaymentMode = 2 AND PaymentStatus = 1)));
GO

-- The expiry index also covers the status 12 (the job reads it). A filtered index cannot be altered: it is dropped and created again when its filter has no 12 yet.
IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrder') AND name = N'IX_StoreOrder_Expiry' AND filter_definition NOT LIKE N'%(12)%')
    DROP INDEX IX_StoreOrder_Expiry ON Parish.StoreOrder;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreOrder') AND name = N'IX_StoreOrder_Expiry')
    CREATE NONCLUSTERED INDEX IX_StoreOrder_Expiry ON Parish.StoreOrder (ExpiresAt, Id) INCLUDE (ParishId, MemberId, OrderNumber) WHERE Status IN (1, 2, 3, 4, 12);
GO

-- The number sequence: type 4 (the payment attempt number) is allowed.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreNumberSequence_Type' AND parent_object_id = OBJECT_ID(N'Parish.StoreNumberSequence') AND definition NOT LIKE N'%(4)%')
    ALTER TABLE Parish.StoreNumberSequence DROP CONSTRAINT CK_StoreNumberSequence_Type;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreNumberSequence_Type' AND parent_object_id = OBJECT_ID(N'Parish.StoreNumberSequence'))
    ALTER TABLE Parish.StoreNumberSequence ADD CONSTRAINT CK_StoreNumberSequence_Type CHECK (SequenceType IN (1, 2, 3, 4));
GO

-- ===== the settings and the merchant account =====
IF OBJECT_ID(N'Parish.StorePaymentSetting', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StorePaymentSetting
    (
        ParishId            int          NOT NULL,
        OnlinePaymentEnabled bit         NOT NULL CONSTRAINT DF_StorePaymentSetting_Enabled DEFAULT (0),
        AllowPayAtPickup    bit          NOT NULL CONSTRAINT DF_StorePaymentSetting_PayAtPickup DEFAULT (1),
        PaymentHoldMinutes  int          NOT NULL CONSTRAINT DF_StorePaymentSetting_Hold DEFAULT (30),
        UpdatedBy           int          NULL,
        UpdatedAt           datetime2(3) NULL,
        CONSTRAINT PK_StorePaymentSetting PRIMARY KEY CLUSTERED (ParishId),
        CONSTRAINT FK_StorePaymentSetting_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_StorePaymentSetting_Hold CHECK (PaymentHoldMinutes BETWEEN 5 AND 240)
    );
END
GO

IF OBJECT_ID(N'Parish.StorePaymentAccount', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StorePaymentAccount
    (
        ParishId             int            NOT NULL,
        ProviderOrganizationId int          NULL,
        OrgKeyEncrypted      varbinary(1024) NULL,
        IsActive             bit            NOT NULL CONSTRAINT DF_StorePaymentAccount_Active DEFAULT (0),
        IsCardEnabled        bit            NOT NULL CONSTRAINT DF_StorePaymentAccount_Card DEFAULT (0),
        LastSettingsPushAt   datetime2(3)   NULL,
        CreatedBy            int            NULL,
        CreatedAt            datetime2(3)   NOT NULL CONSTRAINT DF_StorePaymentAccount_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy            int            NULL,
        UpdatedAt            datetime2(3)   NULL,
        CONSTRAINT PK_StorePaymentAccount PRIMARY KEY CLUSTERED (ParishId),
        CONSTRAINT FK_StorePaymentAccount_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
END
GO

-- ===== the payment attempt =====
IF OBJECT_ID(N'Parish.StorePaymentAttempt', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StorePaymentAttempt
    (
        Id               int            IDENTITY (1, 1) NOT NULL,
        ParishId         int            NOT NULL,
        OrderId          bigint         NOT NULL,
        MemberId         int            NOT NULL,
        PaymentNumber    nvarchar(30)   NOT NULL,
        Amount           decimal(18, 2) NOT NULL,
        Currency         nvarchar(3)    NULL,
        Status           tinyint        NOT NULL CONSTRAINT DF_StorePaymentAttempt_Status DEFAULT (1),
        GatewayReference nvarchar(100)  NULL,
        AccountType      tinyint        NULL,
        FailureCode      tinyint        NULL,
        IdempotencyKey   nvarchar(64)   NULL,
        PageExpiresAt    datetime2(3)   NULL,
        IsExtra          bit            NOT NULL CONSTRAINT DF_StorePaymentAttempt_Extra DEFAULT (0),
        HasMismatch      bit            NOT NULL CONSTRAINT DF_StorePaymentAttempt_Mismatch DEFAULT (0),
        CreatedBy        int            NULL,
        CreatedAt        datetime2(3)   NOT NULL CONSTRAINT DF_StorePaymentAttempt_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt        datetime2(3)   NOT NULL CONSTRAINT DF_StorePaymentAttempt_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        PaidAt           datetime2(3)   NULL,
        CONSTRAINT PK_StorePaymentAttempt PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StorePaymentAttempt_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StorePaymentAttempt_StoreOrder FOREIGN KEY (OrderId) REFERENCES Parish.StoreOrder (Id),
        CONSTRAINT FK_StorePaymentAttempt_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT CK_StorePaymentAttempt_Status CHECK (Status BETWEEN 1 AND 9),
        CONSTRAINT CK_StorePaymentAttempt_Amount CHECK (Amount > 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentAttempt') AND name = N'UX_StorePaymentAttempt_Order_Paid')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StorePaymentAttempt_Order_Paid ON Parish.StorePaymentAttempt (OrderId) WHERE Status IN (4, 8, 9) AND IsExtra = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentAttempt') AND name = N'UX_StorePaymentAttempt_Gateway')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StorePaymentAttempt_Gateway ON Parish.StorePaymentAttempt (ParishId, GatewayReference) WHERE GatewayReference IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentAttempt') AND name = N'UX_StorePaymentAttempt_Key')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StorePaymentAttempt_Key ON Parish.StorePaymentAttempt (OrderId, IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentAttempt') AND name = N'UX_StorePaymentAttempt_Number')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StorePaymentAttempt_Number ON Parish.StorePaymentAttempt (ParishId, PaymentNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentAttempt') AND name = N'IX_StorePaymentAttempt_Order')
    CREATE NONCLUSTERED INDEX IX_StorePaymentAttempt_Order ON Parish.StorePaymentAttempt (OrderId, Id) INCLUDE (Status, Amount, IsExtra, GatewayReference, PaymentNumber, FailureCode, UpdatedAt, PaidAt);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentAttempt') AND name = N'IX_StorePaymentAttempt_Parish')
    CREATE NONCLUSTERED INDEX IX_StorePaymentAttempt_Parish ON Parish.StorePaymentAttempt (ParishId, Id DESC) INCLUDE (Status, Amount);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentAttempt') AND name = N'IX_StorePaymentAttempt_Queue')
    CREATE NONCLUSTERED INDEX IX_StorePaymentAttempt_Queue ON Parish.StorePaymentAttempt (ParishId, Status, Id DESC) INCLUDE (Amount);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentAttempt') AND name = N'IX_StorePaymentAttempt_Open')
    CREATE NONCLUSTERED INDEX IX_StorePaymentAttempt_Open ON Parish.StorePaymentAttempt (PageExpiresAt, Id) INCLUDE (ParishId, OrderId) WHERE Status IN (1, 2);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentAttempt') AND name = N'IX_StorePaymentAttempt_Processing')
    CREATE NONCLUSTERED INDEX IX_StorePaymentAttempt_Processing ON Parish.StorePaymentAttempt (UpdatedAt, Id) INCLUDE (ParishId, OrderId) WHERE Status = 3;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentAttempt') AND name = N'IX_StorePaymentAttempt_Paid')
    CREATE NONCLUSTERED INDEX IX_StorePaymentAttempt_Paid ON Parish.StorePaymentAttempt (ParishId, PaidAt) INCLUDE (Amount) WHERE Status IN (4, 8, 9);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentAttempt') AND name = N'IX_StorePaymentAttempt_Failed')
    CREATE NONCLUSTERED INDEX IX_StorePaymentAttempt_Failed ON Parish.StorePaymentAttempt (ParishId, UpdatedAt) WHERE Status = 5;
GO

-- ===== the gateway event ledger =====
IF OBJECT_ID(N'Parish.StorePaymentEvent', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StorePaymentEvent
    (
        Id               bigint         IDENTITY (1, 1) NOT NULL,
        ParishId         int            NOT NULL,
        AttemptId        int            NOT NULL,
        GatewayReference nvarchar(100)  NOT NULL,
        GatewayStatus    tinyint        NOT NULL,
        EventKey         nvarchar(100)  NULL,
        BodyHash         binary(32)     NOT NULL,
        Amount           decimal(18, 2) NULL,
        Outcome          tinyint        NOT NULL,
        ReceivedAt       datetime2(3)   NOT NULL CONSTRAINT DF_StorePaymentEvent_ReceivedAt DEFAULT (SYSUTCDATETIME()),
        ReceivedCount    int            NOT NULL CONSTRAINT DF_StorePaymentEvent_Count DEFAULT (1),
        LastReceivedAt   datetime2(3)   NOT NULL CONSTRAINT DF_StorePaymentEvent_Last DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_StorePaymentEvent PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StorePaymentEvent_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StorePaymentEvent_Attempt FOREIGN KEY (AttemptId) REFERENCES Parish.StorePaymentAttempt (Id),
        CONSTRAINT CK_StorePaymentEvent_Status CHECK (GatewayStatus BETWEEN 0 AND 7),
        CONSTRAINT CK_StorePaymentEvent_Outcome CHECK (Outcome BETWEEN 1 AND 4)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentEvent') AND name = N'UX_StorePaymentEvent_Event')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StorePaymentEvent_Event ON Parish.StorePaymentEvent (GatewayReference, GatewayStatus, BodyHash);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentEvent') AND name = N'UX_StorePaymentEvent_EventKey')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StorePaymentEvent_EventKey ON Parish.StorePaymentEvent (EventKey) WHERE EventKey IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentEvent') AND name = N'IX_StorePaymentEvent_Attempt')
    CREATE NONCLUSTERED INDEX IX_StorePaymentEvent_Attempt ON Parish.StorePaymentEvent (AttemptId, Id) INCLUDE (GatewayStatus, Outcome, Amount, ReceivedAt, ReceivedCount);
GO

-- The ledger is append-only: a repeat only counts (ReceivedCount, LastReceivedAt); a DELETE is carried out only in a purge session (SESSION_CONTEXT 'StoreLedgerPurge' = 1).
CREATE OR ALTER TRIGGER Parish.TR_StorePaymentEvent_Update ON Parish.StorePaymentEvent
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF UPDATE(ParishId) OR UPDATE(AttemptId) OR UPDATE(GatewayReference) OR UPDATE(GatewayStatus) OR UPDATE(EventKey) OR UPDATE(BodyHash) OR UPDATE(Amount) OR UPDATE(Outcome) OR UPDATE(ReceivedAt)
        THROW 50031, 'A Payment Event Cannot Be Changed After It Is Stored.', 1;
END
GO

CREATE OR ALTER TRIGGER Parish.TR_StorePaymentEvent_Delete ON Parish.StorePaymentEvent
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF ISNULL(TRY_CAST(SESSION_CONTEXT(N'StoreLedgerPurge') AS int), 0) = 1
    BEGIN
        DELETE e FROM Parish.StorePaymentEvent AS e INNER JOIN deleted AS d ON d.Id = e.Id;
        RETURN;
    END;

    THROW 50032, 'A Payment Event Cannot Be Deleted.', 1;
END
GO

-- ===== the refunds =====
IF OBJECT_ID(N'Parish.StorePaymentRefund', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StorePaymentRefund
    (
        Id                     bigint         IDENTITY (1, 1) NOT NULL,
        ParishId               int            NOT NULL,
        AttemptId              int            NOT NULL,
        OrderId                bigint         NOT NULL,
        ReturnId               bigint         NULL,
        RefundNumber           AS (N'RF-' + CASE WHEN Id > 999999 THEN CAST(Id AS nvarchar(20)) ELSE RIGHT(N'000000' + CAST(Id AS nvarchar(20)), 6) END) PERSISTED,
        Amount                 decimal(18, 2) NOT NULL,
        Reason                 nvarchar(250)  NULL,
        Kind                   tinyint        NOT NULL,
        Status                 tinyint        NOT NULL CONSTRAINT DF_StorePaymentRefund_Status DEFAULT (1),
        GatewayRefundReference nvarchar(100)  NULL,
        FailureCode            tinyint        NULL,
        IdempotencyKey         nvarchar(64)   NOT NULL,
        AttemptCount           tinyint        NOT NULL CONSTRAINT DF_StorePaymentRefund_Attempts DEFAULT (0),
        NextRetryAt            datetime2(3)   NULL,
        ApprovedBy             int            NULL,
        CreatedAt              datetime2(3)   NOT NULL CONSTRAINT DF_StorePaymentRefund_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt              datetime2(3)   NOT NULL CONSTRAINT DF_StorePaymentRefund_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        DoneAt                 datetime2(3)   NULL,
        CONSTRAINT PK_StorePaymentRefund PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StorePaymentRefund_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StorePaymentRefund_Attempt FOREIGN KEY (AttemptId) REFERENCES Parish.StorePaymentAttempt (Id),
        CONSTRAINT FK_StorePaymentRefund_StoreOrder FOREIGN KEY (OrderId) REFERENCES Parish.StoreOrder (Id),
        CONSTRAINT FK_StorePaymentRefund_StoreReturn FOREIGN KEY (ReturnId) REFERENCES Parish.StoreReturn (Id),
        CONSTRAINT CK_StorePaymentRefund_Amount CHECK (Amount > 0),
        CONSTRAINT CK_StorePaymentRefund_Kind CHECK (Kind BETWEEN 1 AND 4),
        CONSTRAINT CK_StorePaymentRefund_Status CHECK (Status BETWEEN 1 AND 5)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentRefund') AND name = N'UX_StorePaymentRefund_Return')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StorePaymentRefund_Return ON Parish.StorePaymentRefund (ReturnId) WHERE ReturnId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentRefund') AND name = N'UX_StorePaymentRefund_Key')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StorePaymentRefund_Key ON Parish.StorePaymentRefund (AttemptId, IdempotencyKey);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentRefund') AND name = N'IX_StorePaymentRefund_Attempt')
    CREATE NONCLUSTERED INDEX IX_StorePaymentRefund_Attempt ON Parish.StorePaymentRefund (AttemptId, Id) INCLUDE (Status, Amount, Kind);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentRefund') AND name = N'IX_StorePaymentRefund_Order')
    CREATE NONCLUSTERED INDEX IX_StorePaymentRefund_Order ON Parish.StorePaymentRefund (OrderId, Id) INCLUDE (Status, Amount);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentRefund') AND name = N'IX_StorePaymentRefund_Status')
    CREATE NONCLUSTERED INDEX IX_StorePaymentRefund_Status ON Parish.StorePaymentRefund (ParishId, Status, Id DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentRefund') AND name = N'IX_StorePaymentRefund_Retry')
    CREATE NONCLUSTERED INDEX IX_StorePaymentRefund_Retry ON Parish.StorePaymentRefund (NextRetryAt, Id) INCLUDE (ParishId, AttemptId, OrderId, Amount, AttemptCount, IdempotencyKey) WHERE Status IN (1, 2);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentRefund') AND name = N'IX_StorePaymentRefund_Done')
    CREATE NONCLUSTERED INDEX IX_StorePaymentRefund_Done ON Parish.StorePaymentRefund (ParishId, DoneAt) INCLUDE (Amount) WHERE Status = 3;
GO

-- The amount, the attempt, the order, the return and the kind of a refund never change; the refunds of an attempt that are not Failed never add up to more than the attempt's amount (the procedures check it
-- under the attempt lock, this trigger is the second line). A delete only in a purge session.
CREATE OR ALTER TRIGGER Parish.TR_StorePaymentRefund_Update ON Parish.StorePaymentRefund
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF UPDATE(ParishId) OR UPDATE(AttemptId) OR UPDATE(OrderId) OR UPDATE(ReturnId) OR UPDATE(Amount) OR UPDATE(Kind) OR UPDATE(IdempotencyKey) OR UPDATE(CreatedAt)
        THROW 50033, 'A Refund Cannot Be Changed After It Is Created.', 1;
END
GO

CREATE OR ALTER TRIGGER Parish.TR_StorePaymentRefund_Cap ON Parish.StorePaymentRefund
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1
               FROM (SELECT DISTINCT AttemptId FROM inserted) AS i
               INNER JOIN Parish.StorePaymentAttempt AS a ON a.Id = i.AttemptId
               WHERE (SELECT ISNULL(SUM(r.Amount), 0) FROM Parish.StorePaymentRefund AS r WHERE r.AttemptId = a.Id AND r.Status <> 4) > a.Amount)
        THROW 50034, 'The Refunds Of A Payment Cannot Be More Than The Amount Paid.', 1;
END
GO

CREATE OR ALTER TRIGGER Parish.TR_StorePaymentRefund_Delete ON Parish.StorePaymentRefund
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF ISNULL(TRY_CAST(SESSION_CONTEXT(N'StoreLedgerPurge') AS int), 0) = 1
    BEGIN
        DELETE r FROM Parish.StorePaymentRefund AS r INNER JOIN deleted AS d ON d.Id = r.Id;
        RETURN;
    END;

    THROW 50035, 'A Refund Cannot Be Deleted.', 1;
END
GO

-- ===== the payment history =====
IF OBJECT_ID(N'Parish.StorePaymentHistory', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StorePaymentHistory
    (
        Id         bigint        IDENTITY (1, 1) NOT NULL,
        ParishId   int           NOT NULL,
        AttemptId  int           NOT NULL,
        RefundId   bigint        NULL,
        FromStatus tinyint       NULL,
        ToStatus   tinyint       NOT NULL,
        Note       nvarchar(250) NULL,
        ChangedBy  int           NULL,
        ChangedAt  datetime2(3)  NOT NULL CONSTRAINT DF_StorePaymentHistory_ChangedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_StorePaymentHistory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StorePaymentHistory_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StorePaymentHistory_Attempt FOREIGN KEY (AttemptId) REFERENCES Parish.StorePaymentAttempt (Id),
        CONSTRAINT FK_StorePaymentHistory_Refund FOREIGN KEY (RefundId) REFERENCES Parish.StorePaymentRefund (Id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentHistory') AND name = N'IX_StorePaymentHistory_Attempt')
    CREATE NONCLUSTERED INDEX IX_StorePaymentHistory_Attempt ON Parish.StorePaymentHistory (AttemptId, Id) INCLUDE (RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StorePaymentHistory') AND name = N'IX_StorePaymentHistory_Refund')
    CREATE NONCLUSTERED INDEX IX_StorePaymentHistory_Refund ON Parish.StorePaymentHistory (RefundId, Id) WHERE RefundId IS NOT NULL;
GO

CREATE OR ALTER TRIGGER Parish.TR_StorePaymentHistory_Immutable ON Parish.StorePaymentHistory
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM inserted) AND ISNULL(TRY_CAST(SESSION_CONTEXT(N'StoreLedgerPurge') AS int), 0) = 1
    BEGIN
        DELETE h FROM Parish.StorePaymentHistory AS h INNER JOIN deleted AS d ON d.Id = h.Id;
        RETURN;
    END;

    THROW 50036, 'A Payment History Row Cannot Be Changed Or Deleted.', 1;
END
GO

-- ===== the receipt payment links to the attempt that funded it =====
IF COL_LENGTH(N'Parish.StoreSalePayment', N'AttemptId') IS NULL
    ALTER TABLE Parish.StoreSalePayment ADD AttemptId int NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StoreSalePayment_Attempt')
    ALTER TABLE Parish.StoreSalePayment ADD CONSTRAINT FK_StoreSalePayment_Attempt FOREIGN KEY (AttemptId) REFERENCES Parish.StorePaymentAttempt (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.StoreSalePayment') AND name = N'UX_StoreSalePayment_Attempt')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreSalePayment_Attempt ON Parish.StoreSalePayment (AttemptId) WHERE AttemptId IS NOT NULL;
GO

-- ===== the menu row 126 and its default rights (the same guard as 119 to 125: stop when an id is used by another row) =====
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 126)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (126, 117, N'Store Online Payment', 2, N'/virtual-store/payments', NULL, 120, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 126 AND Title = N'Store Online Payment' AND RoutePath = N'/virtual-store/payments')
    THROW 50004, 'Parish.ModuleFeature 126 is used by another row: choose the next free id for Store Online Payment.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, d.FeatureId, d.AccessRight
FROM (VALUES (1, 126, 1), (6, 126, 1), (7, 126, 2)) AS d (RoleId, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = d.FeatureId);
GO
