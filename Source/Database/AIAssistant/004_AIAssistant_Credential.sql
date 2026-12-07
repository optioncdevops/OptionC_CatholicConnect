-- AIAssistant service, step 4: API keys (owner decisions 2026-12-07).
--   AIAssistant.ApiCredential       one row per key. Source 1 = Platform key (bought by OptionC; only the NAME of the appsettings entry is stored, KeyRef),
--                                   Source 2 = Client key (given by a diocese/parish; the value is stored ONLY as AES-GCM cipher text, never as plain text)
--   AIAssistant.ApiCredentialModel  the models a key may be used with (no row = every active model of the provider)
--   AIAssistant.ApiCredentialEvent  history of every key action (added, tested, failed, replaced, disabled); append only
-- A platform key has AccountId NULL (a catalogue row shared by tenants). A client key belongs to one account.
-- The cipher text is written and read only by the service, which holds the master key (appsettings, never committed); no procedure returns it to a screen.
-- Depends on: 698_AIAssistant_ProviderModel.sql, 699_AIAssistant_Tenant.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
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
        CONSTRAINT CK_ApiCredential_Value CHECK ((Source = 1 AND KeyRef IS NOT NULL AND CipherText IS NULL AND AccountId IS NULL)
                                              OR (Source = 2 AND CipherText IS NOT NULL AND KeyRef IS NULL AND AccountId IS NOT NULL))
    );
    CREATE INDEX IX_ApiCredential_AccountId ON AIAssistant.ApiCredential (AccountId, Status) INCLUDE (ProviderId, Source);
    CREATE INDEX IX_ApiCredential_ProviderId ON AIAssistant.ApiCredential (ProviderId);
    CREATE UNIQUE INDEX UX_ApiCredential_Platform_KeyRef ON AIAssistant.ApiCredential (KeyRef) WHERE Source = 1;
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
