-- AIAssistant script 004: API keys, the models of a key, the keys and models of a customer (owner decisions 2026-12-07, 2026-12-08 and 2026-12-09).
--   AIAssistant.ApiCredential        one row per key. Source 1 = Platform key (bought by OptionC; stored as the NAME of a user-secrets or environment entry, KeyRef, or as AES-GCM cipher text added on the AI Keys screen),
--                                    Source 2 = Client key (given by a diocese or parish; the value is stored ONLY as AES-GCM cipher text, never as plain text)
--   AIAssistant.ApiCredentialModel   the models a key may be used with (no row = every active model of the provider)
--   AIAssistant.ApiCredentialEvent   history of every key action (added, tested, failed, replaced, disabled); append only
--   AIAssistant.TenantAiAccountModel the models a customer chose (no rows = every model its keys allow); at most one default per account
--   AIAssistant.TenantAiAccountKey   a platform key linked to a customer, switched off rather than deleted (a customer may have many keys)
-- A platform key has AccountId NULL (a catalogue row shared by customers). A client key belongs to one account.
-- The cipher text is written and read only by the service, which holds the master key (user secrets or environment, never committed); no procedure returns it to a screen.
-- Depends on: 002, 003.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.ApiCredential', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.ApiCredential
    (
        Id              int            IDENTITY(1, 1) NOT NULL,
        AccountId       int            NULL,
        ProviderId      int            NOT NULL,
        Source          tinyint        NOT NULL,   -- 1 Platform key, 2 Client key
        Label           nvarchar(100)  NOT NULL,
        KeyRef          nvarchar(100)  NULL,       -- platform key: the appsettings entry name
        CipherText      varbinary(max) NULL,       -- client key: AES-GCM cipher text (nonce + tag + data)
        MasterKeyId     nvarchar(50)   NULL,       -- which master key encrypted it (for rotation)
        Last4           nvarchar(8)    NULL,
        BaseUrl         nvarchar(500)  NULL,
        Status          tinyint        NOT NULL CONSTRAINT DF_ApiCredential_Status DEFAULT 1,   -- 1 Active, 2 Invalid, 3 Disabled
        LastValidatedOn datetime2      NULL,
        ExpiresOn       datetime2      NULL,
        CreatedBy       int            NULL,
        CreatedAt       datetime2      NOT NULL CONSTRAINT DF_ApiCredential_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedBy       int            NULL,
        UpdatedAt       datetime2      NULL,
        CONSTRAINT PK_ApiCredential PRIMARY KEY (Id),
        CONSTRAINT FK_ApiCredential_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_ApiCredential_Provider FOREIGN KEY (ProviderId) REFERENCES AIAssistant.Provider (Id),
        CONSTRAINT CK_ApiCredential_Source CHECK (Source IN (1, 2)),
        CONSTRAINT CK_ApiCredential_Status CHECK (Status IN (1, 2, 3)),
        CONSTRAINT CK_ApiCredential_Value CHECK
            ((Source = 1 AND AccountId IS NULL AND ((KeyRef IS NOT NULL AND CipherText IS NULL) OR (KeyRef IS NULL AND CipherText IS NOT NULL AND MasterKeyId IS NOT NULL AND Last4 IS NOT NULL)))
          OR (Source = 2 AND CipherText IS NOT NULL AND KeyRef IS NULL AND AccountId IS NOT NULL))
    );
    CREATE INDEX IX_ApiCredential_AccountId ON AIAssistant.ApiCredential (AccountId, Status) INCLUDE (ProviderId, Source);
    CREATE INDEX IX_ApiCredential_ProviderId ON AIAssistant.ApiCredential (ProviderId);
    CREATE UNIQUE INDEX UX_ApiCredential_Platform_KeyRef ON AIAssistant.ApiCredential (KeyRef) WHERE Source = 1 AND KeyRef IS NOT NULL;
    CREATE UNIQUE INDEX UX_ApiCredential_Platform_Label ON AIAssistant.ApiCredential (ProviderId, Label) WHERE Source = 1;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TenantAiAccount_ApiCredential')
    ALTER TABLE AIAssistant.TenantAiAccount ADD CONSTRAINT FK_TenantAiAccount_ApiCredential FOREIGN KEY (PlatformCredentialId) REFERENCES AIAssistant.ApiCredential (Id);
GO

IF OBJECT_ID(N'AIAssistant.ApiCredentialModel', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.ApiCredentialModel
    (
        CredentialId int NOT NULL,
        ModelId      int NOT NULL,
        CONSTRAINT PK_ApiCredentialModel PRIMARY KEY (CredentialId, ModelId),
        CONSTRAINT FK_ApiCredentialModel_ApiCredential FOREIGN KEY (CredentialId) REFERENCES AIAssistant.ApiCredential (Id),
        CONSTRAINT FK_ApiCredentialModel_Model FOREIGN KEY (ModelId) REFERENCES AIAssistant.Model (Id)
    );
    CREATE INDEX IX_ApiCredentialModel_ModelId ON AIAssistant.ApiCredentialModel (ModelId);
END;
GO

IF OBJECT_ID(N'AIAssistant.ApiCredentialEvent', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.ApiCredentialEvent
    (
        Id           bigint         IDENTITY(1, 1) NOT NULL,
        CredentialId int            NOT NULL,
        EventType    nvarchar(50)   NOT NULL,
        Detail       nvarchar(1000) NULL,
        ChangedBy    int            NULL,
        ChangedAt    datetime2      NOT NULL CONSTRAINT DF_ApiCredentialEvent_ChangedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_ApiCredentialEvent PRIMARY KEY (Id),
        CONSTRAINT FK_ApiCredentialEvent_ApiCredential FOREIGN KEY (CredentialId) REFERENCES AIAssistant.ApiCredential (Id)
    );
    CREATE INDEX IX_ApiCredentialEvent_CredentialId ON AIAssistant.ApiCredentialEvent (CredentialId, Id DESC);
END;
GO

IF OBJECT_ID(N'AIAssistant.TenantAiAccountModel', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.TenantAiAccountModel
    (
        AccountId int       NOT NULL,
        ModelId   int       NOT NULL,
        IsDefault bit       NOT NULL CONSTRAINT DF_TenantAiAccountModel_IsDefault DEFAULT 0,
        CreatedBy int       NULL,
        CreatedAt datetime2 NOT NULL CONSTRAINT DF_TenantAiAccountModel_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_TenantAiAccountModel PRIMARY KEY (AccountId, ModelId),
        CONSTRAINT FK_TenantAiAccountModel_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_TenantAiAccountModel_Model FOREIGN KEY (ModelId) REFERENCES AIAssistant.Model (Id)
    );
    CREATE INDEX IX_TenantAiAccountModel_ModelId ON AIAssistant.TenantAiAccountModel (ModelId);
    CREATE UNIQUE INDEX UX_TenantAiAccountModel_Default ON AIAssistant.TenantAiAccountModel (AccountId) WHERE IsDefault = 1;
END;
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
