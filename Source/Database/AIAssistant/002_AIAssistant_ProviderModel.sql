-- AIAssistant service, step 2: providers, models, prices and token weights (owner decision 2026-12-07: any API-key provider is allowed).
--   AIAssistant.Provider     one row per provider; Kind picks the adapter of the service (Anthropic, OpenAI, Gemini, OpenAICompatible)
--   AIAssistant.Model        one row per model with capability flags; ToolChatStatus says whether the model passed the evaluation for tool chat
--   AIAssistant.ModelPrice   effective-dated prices per million tokens; NO price is seeded: staff enter the real prices on the AI Providers & Models page
--   AIAssistant.TokenWeight  how many budget tokens one real token costs (Id with ModelId NULL is the default row; a model row overrides it)
-- Seed: the three provider kinds and the Claude models; Anthropic only has an adapter in Phase 1.
-- Depends on: 697_AIAssistant_Schema.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.Provider', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.Provider
    (
        Id          int           IDENTITY(1, 1) NOT NULL,
        Code        nvarchar(50)  NOT NULL,
        Name        nvarchar(100) NOT NULL,
        Kind        tinyint       NOT NULL,   -- 1 Anthropic, 2 OpenAI, 3 Gemini, 4 OpenAICompatible
        BaseUrl     nvarchar(500) NULL,       -- NULL = the provider's public endpoint; a value is required for OpenAICompatible
        HasAdapter  bit           NOT NULL CONSTRAINT DF_Provider_HasAdapter DEFAULT 0,
        IsActive    bit           NOT NULL CONSTRAINT DF_Provider_IsActive DEFAULT 1,
        CreatedBy   int           NULL,
        CreatedAt   datetime2     NOT NULL CONSTRAINT DF_Provider_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2     NULL,
        CONSTRAINT PK_Provider PRIMARY KEY (Id),
        CONSTRAINT UX_Provider_Code UNIQUE (Code),
        CONSTRAINT CK_Provider_Kind CHECK (Kind IN (1, 2, 3, 4))
    );
END;
GO

MERGE AIAssistant.Provider AS target
USING (VALUES
    (N'anthropic',         N'Anthropic',         CAST(1 AS tinyint), CAST(1 AS bit)),
    (N'openai',            N'OpenAI',            CAST(2 AS tinyint), CAST(0 AS bit)),
    (N'gemini',            N'Google Gemini',     CAST(3 AS tinyint), CAST(0 AS bit)),
    (N'openai-compatible', N'OpenAI Compatible', CAST(4 AS tinyint), CAST(0 AS bit))
) AS source (Code, Name, Kind, HasAdapter)
ON target.Code = source.Code
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Code, Name, Kind, HasAdapter) VALUES (source.Code, source.Name, source.Kind, source.HasAdapter);
GO

IF OBJECT_ID(N'AIAssistant.Model', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.Model
    (
        Id                int           IDENTITY(1, 1) NOT NULL,
        ProviderId        int           NOT NULL,
        ModelCode         nvarchar(100) NOT NULL,
        DisplayName       nvarchar(100) NOT NULL,
        SupportsTools     bit           NOT NULL CONSTRAINT DF_Model_SupportsTools DEFAULT 0,
        SupportsStreaming bit           NOT NULL CONSTRAINT DF_Model_SupportsStreaming DEFAULT 0,
        SupportsCaching   bit           NOT NULL CONSTRAINT DF_Model_SupportsCaching DEFAULT 0,
        SupportsThinking  bit           NOT NULL CONSTRAINT DF_Model_SupportsThinking DEFAULT 0,
        ContextWindow     int           NULL,
        MaxOutputTokens   int           NULL,
        ToolChatStatus    tinyint       NOT NULL CONSTRAINT DF_Model_ToolChatStatus DEFAULT 0,   -- 0 Untested, 1 Passed, 2 Failed
        IsActive          bit           NOT NULL CONSTRAINT DF_Model_IsActive DEFAULT 1,
        CreatedBy         int           NULL,
        CreatedAt         datetime2     NOT NULL CONSTRAINT DF_Model_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedBy         int           NULL,
        UpdatedAt         datetime2     NULL,
        CONSTRAINT PK_Model PRIMARY KEY (Id),
        CONSTRAINT FK_Model_Provider FOREIGN KEY (ProviderId) REFERENCES AIAssistant.Provider (Id),
        CONSTRAINT UX_Model_Provider_ModelCode UNIQUE (ProviderId, ModelCode),
        CONSTRAINT CK_Model_ToolChatStatus CHECK (ToolChatStatus IN (0, 1, 2))
    );
END;
GO

-- Claude models (ids from the platform notes). Capability flags are left for staff to set after the model is tested; chat without tools is all Phase 1 uses.
MERGE AIAssistant.Model AS target
USING (SELECT p.Id AS ProviderId, v.ModelCode, v.DisplayName
       FROM AIAssistant.Provider AS p
       CROSS JOIN (VALUES (N'claude-opus-5-5',   N'Claude Opus 5.5'),
                          (N'claude-sonnet-5-5', N'Claude Sonnet 5.5'),
                          (N'claude-haiku-5-5',  N'Claude Haiku 5.5')) AS v (ModelCode, DisplayName)
       WHERE p.Code = N'anthropic') AS source
ON target.ProviderId = source.ProviderId AND target.ModelCode = source.ModelCode
WHEN NOT MATCHED BY TARGET THEN
    INSERT (ProviderId, ModelCode, DisplayName) VALUES (source.ProviderId, source.ModelCode, source.DisplayName);
GO

IF OBJECT_ID(N'AIAssistant.ModelPrice', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.ModelPrice
    (
        Id                  int            IDENTITY(1, 1) NOT NULL,
        ModelId             int            NOT NULL,
        EffectiveFrom       date           NOT NULL,
        Currency            char(3)        NOT NULL,
        InputPerMillion     decimal(18, 6) NOT NULL,
        OutputPerMillion    decimal(18, 6) NOT NULL,
        CacheReadPerMillion decimal(18, 6) NULL,
        CacheWritePerMillion decimal(18, 6) NULL,
        CreatedBy           int            NULL,
        CreatedAt           datetime2      NOT NULL CONSTRAINT DF_ModelPrice_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_ModelPrice PRIMARY KEY (Id),
        CONSTRAINT FK_ModelPrice_Model FOREIGN KEY (ModelId) REFERENCES AIAssistant.Model (Id),
        CONSTRAINT UX_ModelPrice_Model_EffectiveFrom UNIQUE (ModelId, EffectiveFrom)
    );
END;
GO

IF OBJECT_ID(N'AIAssistant.TokenWeight', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.TokenWeight
    (
        Id               int           IDENTITY(1, 1) NOT NULL,
        ModelId          int           NULL,   -- NULL = the default row
        InputWeight      decimal(9, 4) NOT NULL,
        OutputWeight     decimal(9, 4) NOT NULL,
        CacheWriteWeight decimal(9, 4) NOT NULL,
        CacheReadWeight  decimal(9, 4) NOT NULL,
        UpdatedBy        int           NULL,
        UpdatedAt        datetime2     NOT NULL CONSTRAINT DF_TokenWeight_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_TokenWeight PRIMARY KEY (Id),
        CONSTRAINT FK_TokenWeight_Model FOREIGN KEY (ModelId) REFERENCES AIAssistant.Model (Id)
    );
    CREATE UNIQUE INDEX UX_TokenWeight_ModelId ON AIAssistant.TokenWeight (ModelId) WHERE ModelId IS NOT NULL;
END;
GO

-- Decision 18: input, output and cache-write count 1, a cache read counts 0.1.
IF NOT EXISTS (SELECT 1 FROM AIAssistant.TokenWeight WHERE ModelId IS NULL)
    INSERT INTO AIAssistant.TokenWeight (ModelId, InputWeight, OutputWeight, CacheWriteWeight, CacheReadWeight) VALUES (NULL, 1, 1, 1, 0.1);
GO
