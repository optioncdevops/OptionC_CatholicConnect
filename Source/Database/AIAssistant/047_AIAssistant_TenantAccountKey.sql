-- AIAssistant service, step 47: MANY KEYS PER CUSTOMER, the link table (owner decision 2026-12-08: "on the key place I add different keys one after another, for a diocese or a parish, each with its provider;
-- the models come from those keys; in the chatbot the user picks the model"). Safe to run more than once. Depends on 003, 004.
-- Until now an account used ONE key: KeyMode 1 = the one PlatformCredentialId, KeyMode 2 = its latest active client key. From script 047 on, the keys of a customer are
--   (a) its OWN client keys: AIAssistant.ApiCredential rows with Source = 2 and AccountId = the customer (many, at most ONE ACTIVE per provider: scripts 050 and 051 enforce it), and
--   (b) PLATFORM keys (Source = 1) linked to it through the new table below (a platform key is shared by customers, so each customer needs its own assignment row).
-- Tables:
--   AIAssistant.TenantAiAccountKey (AccountId, CredentialId, IsActive, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt): PK (AccountId, CredentialId); FK_TenantAiAccountKey_TenantAiAccount, FK_TenantAiAccountKey_ApiCredential;
--     IX_TenantAiAccountKey_CredentialId (the credential side of the foreign key and "which customers use this platform key"). Unlinking sets IsActive = 0, a link row is NEVER deleted (its history stays).
--     A link may only point to a Source = 1 credential: usp_TenantAccount_Manage ActionId 8 and 9 (script 051) check it; the table has no cross-table check.
-- The old single-key columns of AIAssistant.TenantAiAccount (KeyMode, PlatformCredentialId, FallbackToPlatform) STAY for compatibility but no longer drive anything: the access procedures (script 049) read the keys
--   from ApiCredential and TenantAiAccountKey only, and usp_TenantAccount_Manage (script 051) neither writes nor reads them any more (except to show them on the detail).
-- DATA MIGRATION (idempotent, safe to run again): every account whose PlatformCredentialId is a platform credential (Source 1, no owner) gets a link row with IsActive = 1 (a link that exists is left alone); then KeyMode
--   is set to 2 when the account has an ACTIVE own key (Source 2, Status 1), else to 1 (CK_TenantAiAccount_KeyMode allows 1 and 2 only). The migration writes no history or audit row (it is a one-time structural move).
-- Indexes used by the readers: PK_TenantAiAccountKey (all links of an account), IX_TenantAiAccountKey_CredentialId, IX_ApiCredential_AccountId (own keys of an account).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.TenantAiAccountKey', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.TenantAiAccountKey
    (
        AccountId    int       NOT NULL,
        CredentialId int       NOT NULL,
        IsActive     bit       NOT NULL CONSTRAINT DF_TenantAiAccountKey_IsActive DEFAULT 1,
        CreatedBy    int       NULL,
        CreatedAt    datetime2 NOT NULL CONSTRAINT DF_TenantAiAccountKey_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedBy    int       NULL,
        UpdatedAt    datetime2 NULL,
        CONSTRAINT PK_TenantAiAccountKey PRIMARY KEY (AccountId, CredentialId),
        CONSTRAINT FK_TenantAiAccountKey_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_TenantAiAccountKey_ApiCredential FOREIGN KEY (CredentialId) REFERENCES AIAssistant.ApiCredential (Id)
    );
    CREATE INDEX IX_TenantAiAccountKey_CredentialId ON AIAssistant.TenantAiAccountKey (CredentialId);
END;
GO

-- 1. every PlatformCredentialId becomes a link row
INSERT INTO AIAssistant.TenantAiAccountKey (AccountId, CredentialId, IsActive, CreatedBy)
SELECT a.Id, a.PlatformCredentialId, 1, a.UpdatedBy
FROM AIAssistant.TenantAiAccount AS a
INNER JOIN AIAssistant.ApiCredential AS k ON k.Id = a.PlatformCredentialId AND k.Source = 1 AND k.AccountId IS NULL
WHERE NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountKey AS l WHERE l.AccountId = a.Id AND l.CredentialId = a.PlatformCredentialId);
GO

-- 2. KeyMode: 2 when the account has an active own key, else 1 (only rows that differ are written)
UPDATE a SET KeyMode = CASE WHEN EXISTS (SELECT 1 FROM AIAssistant.ApiCredential AS k WHERE k.AccountId = a.Id AND k.Source = 2 AND k.Status = 1) THEN 2 ELSE 1 END
FROM AIAssistant.TenantAiAccount AS a
WHERE a.KeyMode <> CASE WHEN EXISTS (SELECT 1 FROM AIAssistant.ApiCredential AS k WHERE k.AccountId = a.Id AND k.Source = 2 AND k.Status = 1) THEN 2 ELSE 1 END;
GO
