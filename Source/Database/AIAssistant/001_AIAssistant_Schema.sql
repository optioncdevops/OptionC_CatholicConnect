-- AIAssistant script 001: the schema and the platform tables every other AIAssistant script uses (owner decisions 2026-12-07 and 2026-12-10).
--   AIAssistant.Setting          platform-wide settings (token reserve, grace, warn percent, retention); one row per key
--   AIAssistant.ConfigVersion    one-row counter, bumped on every configuration change so the service re-reads its cached configuration
--   AIAssistant.ConfigAuditLog   before/after record of every configuration change (append only, never edited)
--   AIAssistant.SettingOverride  the settings a staff user changed on the AI Settings page; only changed settings have a row (precedence: database, appsettings, code default)
-- Depends on: nothing.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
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

-- the period of the single-ask purge of the question statistics (a row of Setting, like ChatTextRetentionDays); existing rows are never overwritten
IF NOT EXISTS (SELECT 1 FROM AIAssistant.Setting WHERE SettingKey = N'QuestionStatSingletonPurgeDays')
    INSERT INTO AIAssistant.Setting (SettingKey, SettingValue, Description)
    VALUES (N'QuestionStatSingletonPurgeDays', N'365', N'Days a question that was asked once, holds no sample and was never promoted or dismissed is kept in the question statistics (30 to 3650).');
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

-- AI Settings: only the settings a staff user changed have a row. A new table, not Setting: Setting is read by the stored procedures and is unchanged by the page.
IF OBJECT_ID(N'AIAssistant.SettingOverride', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.SettingOverride
    (
        Code      varchar(60)    NOT NULL,
        Value     nvarchar(1000) NOT NULL,
        UpdatedBy int            NULL,
        UpdatedAt datetime2      NOT NULL CONSTRAINT DF_SettingOverride_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SettingOverride PRIMARY KEY (Code)
    );
END;
GO
