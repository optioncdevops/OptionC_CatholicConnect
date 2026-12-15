-- AIAssistant script 003: the diocese / parish accounts, the users allowed to use the assistant and the consent record.
--   AIAssistant.TenantAiAccount       one row per diocese or parish that has the "AI Integration" module (IsEnabled is the switch); the portal decides the account: the parish portal uses only the parish account, the diocese portal only the diocese account
--   AIAssistant.TenantAiAccountEvent  history of every change of an account (append only)
--   AIAssistant.TenantAiUserAccess    the users Acutis staff allow (or no longer allow) to use the assistant
--   AIAssistant.TenantConsent         the data-policy acceptance entered by staff, naming the provider
-- KeyMode, PlatformCredentialId, FallbackToPlatform and ApplyToChildParishes are RETIRED: the stored procedures still accept and return them (the service DTOs carry them) but nothing reads them to decide anything.
-- PlatformCredentialId points at AIAssistant.ApiCredential: the foreign key is added in 004, after that table exists.
-- Depends on: 001, 002 and the tables dbo.Diocese, dbo.Parish, dbo.UserDetails.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.TenantAiAccount', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.TenantAiAccount
    (
        Id                   int           IDENTITY(1, 1) NOT NULL,
        TenantType           tinyint       NOT NULL,   -- 1 Diocese, 2 Parish
        DioceseId            int           NOT NULL,   -- a parish row also carries its diocese
        ParishId             int           NULL,
        IsEnabled            bit           NOT NULL CONSTRAINT DF_TenantAiAccount_IsEnabled DEFAULT 0,
        ApplyToChildParishes bit           NOT NULL CONSTRAINT DF_TenantAiAccount_ApplyToChildParishes DEFAULT 0,
        DefaultLanguage      nvarchar(10)  NOT NULL CONSTRAINT DF_TenantAiAccount_DefaultLanguage DEFAULT N'auto',   -- en, es or auto
        AssistantName        nvarchar(100) NULL,
        Greeting             nvarchar(500) NULL,
        Tone                 nvarchar(50)  NULL,
        SupportContactTextEn nvarchar(500) NULL,
        SupportContactTextEs nvarchar(500) NULL,
        KeyMode              tinyint       NOT NULL CONSTRAINT DF_TenantAiAccount_KeyMode DEFAULT 1,   -- 1 platform key, 2 client key
        PlatformCredentialId int           NULL,
        FallbackToPlatform   bit           NOT NULL CONSTRAINT DF_TenantAiAccount_FallbackToPlatform DEFAULT 0,
        AllowAllUsers        bit           NOT NULL CONSTRAINT DF_TenantAiAccount_AllowAllUsers DEFAULT 0,
        CreatedBy            int           NULL,
        CreatedAt            datetime2     NOT NULL CONSTRAINT DF_TenantAiAccount_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedBy            int           NULL,
        UpdatedAt            datetime2     NULL,
        CONSTRAINT PK_TenantAiAccount PRIMARY KEY (Id),
        CONSTRAINT FK_TenantAiAccount_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_TenantAiAccount_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_TenantAiAccount_TenantType CHECK ((TenantType = 1 AND ParishId IS NULL) OR (TenantType = 2 AND ParishId IS NOT NULL AND ApplyToChildParishes = 0)),
        CONSTRAINT CK_TenantAiAccount_DefaultLanguage CHECK (DefaultLanguage IN (N'en', N'es', N'auto')),
        CONSTRAINT CK_TenantAiAccount_KeyMode CHECK (KeyMode IN (1, 2))
    );
    CREATE UNIQUE INDEX UX_TenantAiAccount_Diocese ON AIAssistant.TenantAiAccount (DioceseId) WHERE TenantType = 1;
    CREATE UNIQUE INDEX UX_TenantAiAccount_Parish ON AIAssistant.TenantAiAccount (ParishId) WHERE TenantType = 2;
    CREATE INDEX IX_TenantAiAccount_DioceseId ON AIAssistant.TenantAiAccount (DioceseId) INCLUDE (TenantType, ParishId, IsEnabled, ApplyToChildParishes);
END;
GO

IF OBJECT_ID(N'AIAssistant.TenantAiAccountEvent', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.TenantAiAccountEvent
    (
        Id        bigint         IDENTITY(1, 1) NOT NULL,
        AccountId int            NOT NULL,
        EventType nvarchar(50)   NOT NULL,
        Detail    nvarchar(1000) NULL,
        ChangedBy int            NULL,
        ChangedAt datetime2      NOT NULL CONSTRAINT DF_TenantAiAccountEvent_ChangedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_TenantAiAccountEvent PRIMARY KEY (Id),
        CONSTRAINT FK_TenantAiAccountEvent_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id)
    );
    CREATE INDEX IX_TenantAiAccountEvent_AccountId ON AIAssistant.TenantAiAccountEvent (AccountId, Id DESC);
END;
GO

IF OBJECT_ID(N'AIAssistant.TenantAiUserAccess', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.TenantAiUserAccess
    (
        Id        int          IDENTITY(1, 1) NOT NULL,
        AccountId int          NOT NULL,
        UserId    int          NOT NULL,
        IsAllowed bit          NOT NULL,
        Language  nvarchar(10) NULL,   -- en, es or NULL = the account's default
        GrantedBy int          NULL,
        GrantedOn datetime2    NOT NULL CONSTRAINT DF_TenantAiUserAccess_GrantedOn DEFAULT SYSUTCDATETIME(),
        RevokedBy int          NULL,
        RevokedOn datetime2    NULL,
        CONSTRAINT PK_TenantAiUserAccess PRIMARY KEY (Id),
        CONSTRAINT FK_TenantAiUserAccess_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_TenantAiUserAccess_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT UX_TenantAiUserAccess_Account_User UNIQUE (AccountId, UserId),
        CONSTRAINT CK_TenantAiUserAccess_Language CHECK (Language IS NULL OR Language IN (N'en', N'es'))
    );
    CREATE INDEX IX_TenantAiUserAccess_UserId ON AIAssistant.TenantAiUserAccess (UserId) INCLUDE (AccountId, IsAllowed);
END;
GO

IF OBJECT_ID(N'AIAssistant.TenantConsent', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.TenantConsent
    (
        Id                int           IDENTITY(1, 1) NOT NULL,
        AccountId         int           NOT NULL,
        DataPolicyVersion nvarchar(50)  NOT NULL,
        ProviderId        int           NULL,
        AcceptedByName    nvarchar(200) NOT NULL,
        AcceptedOn        date          NOT NULL,
        Reference         nvarchar(200) NULL,
        EnteredBy         int           NULL,
        EnteredAt         datetime2     NOT NULL CONSTRAINT DF_TenantConsent_EnteredAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_TenantConsent PRIMARY KEY (Id),
        CONSTRAINT FK_TenantConsent_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_TenantConsent_Provider FOREIGN KEY (ProviderId) REFERENCES AIAssistant.Provider (Id)
    );
    CREATE INDEX IX_TenantConsent_AccountId ON AIAssistant.TenantConsent (AccountId, Id DESC);
END;
GO
