-- AIAssistant service, step 5: token budgets and the ledger (owner decisions 2026-12-07, decisions 18 and 19).
--   AIAssistant.TokenBudget  one budget per scope: ScopeType 1 = one API key, 2 = one parish, 3 = one diocese (a pool that includes its parishes).
--                            All models count together. BalanceTokens is a counter kept in the same transaction as the ledger row, reconciled by the ledger sum.
--   AIAssistant.TokenLedger  append only: grants (+), usage (-), adjustments (+/-), expiry, monthly reset and refunds. Rows are never edited or deleted.
-- PeriodType 1 = Prepaid (grants, optional ExpiresOn), 2 = Monthly (MonthlyAllowance, refilled on NextResetOn, no rollover).
-- CountsKeySource decides which keys a parish/diocese budget counts: 1 platform keys only (default for a diocese), 2 client keys only, 3 all.
-- PeriodGrantedTokens is the total granted in the current period; it is the 100 percent of the used-percent shown to staff.
-- Depends on: 700_AIAssistant_Credential.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.TokenBudget', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.TokenBudget
    (
        Id                  int       IDENTITY(1, 1) NOT NULL,
        ScopeType           tinyint   NOT NULL,   -- 1 Credential, 2 Parish, 3 Diocese
        ScopeId             int       NOT NULL,
        CountsKeySource     tinyint   NOT NULL CONSTRAINT DF_TokenBudget_CountsKeySource DEFAULT 1,
        PeriodType          tinyint   NOT NULL CONSTRAINT DF_TokenBudget_PeriodType DEFAULT 1,
        MonthlyAllowance    bigint    NULL,
        WarnAtPercent       tinyint   NOT NULL CONSTRAINT DF_TokenBudget_WarnAtPercent DEFAULT 80,
        HardStop            bit       NOT NULL CONSTRAINT DF_TokenBudget_HardStop DEFAULT 1,
        IsActive            bit       NOT NULL CONSTRAINT DF_TokenBudget_IsActive DEFAULT 1,
        BalanceTokens       bigint    NOT NULL CONSTRAINT DF_TokenBudget_BalanceTokens DEFAULT 0,
        PeriodGrantedTokens bigint    NOT NULL CONSTRAINT DF_TokenBudget_PeriodGrantedTokens DEFAULT 0,
        ExpiresOn           datetime2 NULL,
        NextResetOn         datetime2 NULL,
        CreatedBy           int       NULL,
        CreatedAt           datetime2 NOT NULL CONSTRAINT DF_TokenBudget_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedBy           int       NULL,
        UpdatedAt           datetime2 NULL,
        CONSTRAINT PK_TokenBudget PRIMARY KEY (Id),
        CONSTRAINT UX_TokenBudget_Scope UNIQUE (ScopeType, ScopeId),
        CONSTRAINT CK_TokenBudget_ScopeType CHECK (ScopeType IN (1, 2, 3)),
        CONSTRAINT CK_TokenBudget_CountsKeySource CHECK (CountsKeySource IN (1, 2, 3)),
        CONSTRAINT CK_TokenBudget_PeriodType CHECK (PeriodType IN (1, 2)),
        CONSTRAINT CK_TokenBudget_WarnAtPercent CHECK (WarnAtPercent BETWEEN 1 AND 100),
        CONSTRAINT CK_TokenBudget_Monthly CHECK (PeriodType = 1 OR (MonthlyAllowance IS NOT NULL AND MonthlyAllowance > 0 AND NextResetOn IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'AIAssistant.TokenLedger', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.TokenLedger
    (
        Id           bigint         IDENTITY(1, 1) NOT NULL,
        BudgetId     int            NOT NULL,
        EntryType    tinyint        NOT NULL,   -- 1 Grant, 2 Usage, 3 Adjustment, 4 Expire, 5 Reset, 6 Refund
        Tokens       bigint         NOT NULL,   -- signed: + adds, - uses
        BalanceAfter bigint         NOT NULL,
        Reference    nvarchar(200)  NULL,
        Reason       nvarchar(500)  NULL,
        RequestId    bigint         NULL,       -- the AssistantRequest a usage row belongs to (script 006)
        CreatedBy    int            NULL,
        CreatedAt    datetime2      NOT NULL CONSTRAINT DF_TokenLedger_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_TokenLedger PRIMARY KEY (Id),
        CONSTRAINT FK_TokenLedger_TokenBudget FOREIGN KEY (BudgetId) REFERENCES AIAssistant.TokenBudget (Id),
        CONSTRAINT CK_TokenLedger_EntryType CHECK (EntryType IN (1, 2, 3, 4, 5, 6))
    );
    CREATE INDEX IX_TokenLedger_BudgetId ON AIAssistant.TokenLedger (BudgetId, Id DESC) INCLUDE (EntryType, Tokens, BalanceAfter, CreatedAt);
    CREATE INDEX IX_TokenLedger_RequestId ON AIAssistant.TokenLedger (RequestId) WHERE RequestId IS NOT NULL;
END;
GO
