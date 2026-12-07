-- AIAssistant service, step 1 (owner decisions 2026-12-07): the schema and the platform tables every other AIAssistant script uses.
--   AIAssistant.Setting          platform-wide settings (token reserve, grace, warn percent, retention); one row per key
--   AIAssistant.ConfigVersion    one-row counter, bumped on every configuration change so the service re-reads its cached configuration
--   AIAssistant.ConfigAuditLog   before/after record of every configuration change (append only, never edited)
--   AIAssistant.Message          the texts the assistant shows, one row per code and locale (English and Spanish)
-- The Spanish texts are a first draft: a native speaker reviews them before the pilot (open item M of the decision sheet).
-- Depends on: nothing. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'AIAssistant')
    EXEC (N'CREATE SCHEMA AIAssistant');
GO

IF OBJECT_ID(N'AIAssistant.Setting', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.Setting
    (
        SettingKey   nvarchar(100)  NOT NULL,
        SettingValue nvarchar(1000) NOT NULL,
        Description  nvarchar(500)  NULL,
        UpdatedBy    int            NULL,
        UpdatedAt    datetime2      NOT NULL CONSTRAINT DF_Setting_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_Setting PRIMARY KEY (SettingKey)
    );
END;
GO

MERGE AIAssistant.Setting AS target
USING (VALUES
    (N'MinReserveTokens',       N'2000',  N'A call is refused before it is made when the balance of a budget is below this many tokens.'),
    (N'GraceTokens',            N'50000', N'How far below zero a balance may fall (the running call finishes); at this deficit even a tool round stops.'),
    (N'WarnAtPercent',          N'80',    N'Default percent of a budget used at which the warning shows (a budget can override it).'),
    (N'ChatTextRetentionDays',  N'90',    N'Days the text of a chat is kept (7 to 365); usage, ledger and audit rows are kept longer.'),
    (N'UsageRetentionYears',    N'7',     N'Years the usage, ledger, key events and audit rows are kept (confirm with accounting).'),
    (N'MaxOutputTokens',        N'1024',  N'Maximum tokens of one answer of the Phase 1 chat.'),
    (N'DefaultModelCode',       N'claude-haiku-5-5', N'The model the Phase 1 chat uses when the key allows it (staff may change it; routing rules come later).')
) AS source (SettingKey, SettingValue, Description)
ON target.SettingKey = source.SettingKey
WHEN NOT MATCHED BY TARGET THEN
    INSERT (SettingKey, SettingValue, Description) VALUES (source.SettingKey, source.SettingValue, source.Description);
GO

IF OBJECT_ID(N'AIAssistant.ConfigVersion', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.ConfigVersion
    (
        Id            tinyint   NOT NULL,
        VersionNumber bigint    NOT NULL CONSTRAINT DF_ConfigVersion_VersionNumber DEFAULT 1,
        ChangedAt     datetime2 NOT NULL CONSTRAINT DF_ConfigVersion_ChangedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_ConfigVersion PRIMARY KEY (Id),
        CONSTRAINT CK_ConfigVersion_Single CHECK (Id = 1)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM AIAssistant.ConfigVersion WHERE Id = 1)
    INSERT INTO AIAssistant.ConfigVersion (Id) VALUES (1);
GO

IF OBJECT_ID(N'AIAssistant.ConfigAuditLog', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.ConfigAuditLog
    (
        Id         bigint         IDENTITY(1, 1) NOT NULL,
        TableName  nvarchar(100)  NOT NULL,
        RecordId   nvarchar(50)   NOT NULL,
        ActionName nvarchar(50)   NOT NULL,
        BeforeJson nvarchar(max)  NULL,
        AfterJson  nvarchar(max)  NULL,
        ChangedBy  int            NULL,
        ChangedAt  datetime2      NOT NULL CONSTRAINT DF_ConfigAuditLog_ChangedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_ConfigAuditLog PRIMARY KEY (Id)
    );
    CREATE INDEX IX_ConfigAuditLog_Table_Record ON AIAssistant.ConfigAuditLog (TableName, RecordId, Id DESC);
END;
GO

IF OBJECT_ID(N'AIAssistant.Message', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.Message
    (
        Id          int           IDENTITY(1, 1) NOT NULL,
        Code        nvarchar(100) NOT NULL,
        Locale      nvarchar(10)  NOT NULL,
        MessageText nvarchar(1000) NOT NULL,
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2     NOT NULL CONSTRAINT DF_Message_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_Message PRIMARY KEY (Id),
        CONSTRAINT UX_Message_Code_Locale UNIQUE (Code, Locale),
        CONSTRAINT CK_Message_Locale CHECK (Locale IN (N'en', N'es'))
    );
END;
GO

MERGE AIAssistant.Message AS target
USING (VALUES
    (N'LimitReached',    N'en', N'The token limit of your organization is reached. Please contact OptionC to add more tokens.'),
    (N'LimitReached',    N'es', N'Se alcanzó el límite de tokens de su organización. Comuníquese con OptionC para agregar más tokens.'),
    (N'LimitWarning',    N'en', N'Your organization has used most of its tokens. Please contact OptionC to add more.'),
    (N'LimitWarning',    N'es', N'Su organización ha usado la mayor parte de sus tokens. Comuníquese con OptionC para agregar más.'),
    (N'NotAvailable',    N'en', N'The assistant is not available for you right now.'),
    (N'NotAvailable',    N'es', N'El asistente no está disponible para usted en este momento.'),
    (N'NotEnabled',      N'en', N'The assistant is not enabled for your organization.'),
    (N'NotEnabled',      N'es', N'El asistente no está habilitado para su organización.'),
    (N'UserNotAllowed',  N'en', N'You do not have access to the assistant. Please contact your administrator.'),
    (N'UserNotAllowed',  N'es', N'Usted no tiene acceso al asistente. Comuníquese con su administrador.'),
    (N'KeyUnavailable',  N'en', N'The assistant is not available because its connection needs attention. Please contact OptionC.'),
    (N'KeyUnavailable',  N'es', N'El asistente no está disponible porque su conexión requiere atención. Comuníquese con OptionC.'),
    (N'ProviderError',   N'en', N'The assistant could not answer right now. Please try again in a moment.'),
    (N'ProviderError',   N'es', N'El asistente no pudo responder en este momento. Inténtelo de nuevo en unos instantes.')
) AS source (Code, Locale, MessageText)
ON target.Code = source.Code AND target.Locale = source.Locale
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Code, Locale, MessageText) VALUES (source.Code, source.Locale, source.MessageText);
GO
