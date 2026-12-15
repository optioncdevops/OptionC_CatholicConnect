-- AIAssistant script 002: providers, models and token weights (owner decision 2026-12-07: any API-key provider is allowed; owner decision 2026-12-09: no model prices).
--   AIAssistant.Provider     one row per provider; Kind picks the adapter of the service (1 Anthropic, 2 OpenAI, 3 Gemini, 4 OpenAI Compatible)
--   AIAssistant.Model        one row per model with capability flags and a size tier (1 Small, 2 Medium, 3 Large); ToolChatStatus says whether the model passed the tool-chat evaluation
--   AIAssistant.TokenWeight  how many budget tokens one real token costs (the row with ModelId NULL is the default; a model row overrides it)
-- Seed: six providers (Anthropic, OpenAI, Google Gemini, OpenAI Compatible, xAI Grok, Groq) and 17 models. Insert only: a row staff edited is never overwritten, and no price is seeded (there are no prices).
-- Depends on: 001.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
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

-- Providers. xAI and Groq speak the OpenAI-compatible protocol, so they are kind 4 with their own base URL; every kind has an adapter in the service (HasAdapter is informational).
MERGE AIAssistant.Provider AS target
USING (VALUES
    (N'anthropic',         N'Anthropic',         CAST(1 AS tinyint), CAST(NULL AS nvarchar(500)),            CAST(1 AS bit)),
    (N'openai',            N'OpenAI',            CAST(2 AS tinyint), CAST(NULL AS nvarchar(500)),            CAST(1 AS bit)),
    (N'gemini',            N'Google Gemini',     CAST(3 AS tinyint), CAST(NULL AS nvarchar(500)),            CAST(1 AS bit)),
    (N'openai-compatible', N'OpenAI Compatible', CAST(4 AS tinyint), CAST(NULL AS nvarchar(500)),            CAST(1 AS bit)),
    (N'xai',               N'xAI Grok',          CAST(4 AS tinyint), N'https://api.x.ai/v1',                 CAST(1 AS bit)),
    (N'groq',              N'Groq',              CAST(4 AS tinyint), N'https://api.groq.com/openai/v1',      CAST(1 AS bit))
) AS source (Code, Name, Kind, BaseUrl, HasAdapter)
ON target.Code = source.Code
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Code, Name, Kind, BaseUrl, HasAdapter) VALUES (source.Code, source.Name, source.Kind, source.BaseUrl, source.HasAdapter);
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
        SizeTier          tinyint       NULL,                                                    -- 1 Small, 2 Medium, 3 Large, NULL none
        IsActive          bit           NOT NULL CONSTRAINT DF_Model_IsActive DEFAULT 1,
        CreatedBy         int           NULL,
        CreatedAt         datetime2     NOT NULL CONSTRAINT DF_Model_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedBy         int           NULL,
        UpdatedAt         datetime2     NULL,
        CONSTRAINT PK_Model PRIMARY KEY (Id),
        CONSTRAINT FK_Model_Provider FOREIGN KEY (ProviderId) REFERENCES AIAssistant.Provider (Id),
        CONSTRAINT UX_Model_Provider_ModelCode UNIQUE (ProviderId, ModelCode),
        CONSTRAINT CK_Model_ToolChatStatus CHECK (ToolChatStatus IN (0, 1, 2)),
        CONSTRAINT CK_Model_SizeTier CHECK (SizeTier IS NULL OR SizeTier IN (1, 2, 3))
    );
    CREATE INDEX IX_Model_ProviderId ON AIAssistant.Model (ProviderId) INCLUDE (IsActive);
END;
GO

-- The limits of a model stay positive and the output stays below the context window.
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Model_Limits' AND parent_object_id = OBJECT_ID(N'AIAssistant.Model'))
    ALTER TABLE AIAssistant.Model WITH CHECK ADD CONSTRAINT CK_Model_Limits
        CHECK ((ContextWindow IS NULL OR ContextWindow > 0) AND (MaxOutputTokens IS NULL OR MaxOutputTokens > 0)
               AND (ContextWindow IS NULL OR MaxOutputTokens IS NULL OR MaxOutputTokens <= ContextWindow));
GO

-- Claude models (ids from the platform notes). Capability flags are left for staff to set after the model is tested.
MERGE AIAssistant.Model AS target
USING (SELECT p.Id AS ProviderId, v.ModelCode, v.DisplayName, v.SizeTier
       FROM AIAssistant.Provider AS p
       CROSS JOIN (VALUES (N'claude-opus-5-5',   N'Claude Opus 5.5',   CAST(3 AS tinyint)),
                          (N'claude-sonnet-5-5', N'Claude Sonnet 5.5', CAST(2 AS tinyint)),
                          (N'claude-haiku-5-5',  N'Claude Haiku 5.5',  CAST(1 AS tinyint))) AS v (ModelCode, DisplayName, SizeTier)
       WHERE p.Code = N'anthropic') AS source
ON target.ProviderId = source.ProviderId AND target.ModelCode = source.ModelCode
WHEN NOT MATCHED BY TARGET THEN
    INSERT (ProviderId, ModelCode, DisplayName, SizeTier) VALUES (source.ProviderId, source.ModelCode, source.DisplayName, source.SizeTier);
GO

-- Default models of the other providers (data only; the codes are the providers' public names at 2026-12-09; staff edit or add models on AI Providers & Models, and a re-run never overwrites an edited row).
MERGE AIAssistant.Model WITH (HOLDLOCK) AS target
USING (
    SELECT p.Id AS ProviderId, v.ModelCode, v.DisplayName, v.SizeTier, v.SupportsTools, v.SupportsStreaming, v.SupportsCaching, v.SupportsThinking, v.ContextWindow, v.MaxOutputTokens
    FROM (VALUES
        -- provider, code, display name, size, tools, streaming, caching, thinking, context window, max output tokens
        (N'anthropic', N'claude-fable-5-2',        N'Claude Fable 5.2',        CAST(3 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(NULL AS int),    CAST(NULL AS int)),

        (N'openai',    N'gpt-4o-mini',             N'GPT-4o Mini',             CAST(1 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(0 AS bit), CAST(128000 AS int),  CAST(16384 AS int)),
        (N'openai',    N'gpt-4.1-mini',            N'GPT-4.1 Mini',            CAST(1 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(0 AS bit), CAST(1047576 AS int), CAST(32768 AS int)),
        (N'openai',    N'gpt-4o',                  N'GPT-4o',                  CAST(2 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(0 AS bit), CAST(128000 AS int),  CAST(16384 AS int)),
        (N'openai',    N'gpt-4.1',                 N'GPT-4.1',                 CAST(3 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(0 AS bit), CAST(1047576 AS int), CAST(32768 AS int)),

        (N'gemini',    N'gemini-2.5-flash-lite',   N'Gemini 2.5 Flash-Lite',   CAST(1 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(1048576 AS int), CAST(65536 AS int)),
        (N'gemini',    N'gemini-2.5-flash',        N'Gemini 2.5 Flash',        CAST(2 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(1048576 AS int), CAST(65536 AS int)),
        (N'gemini',    N'gemini-2.5-pro',          N'Gemini 2.5 Pro',          CAST(3 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(1048576 AS int), CAST(65536 AS int)),

        (N'xai',       N'grok-3-mini',             N'Grok 3 Mini',             CAST(1 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(131072 AS int),  CAST(NULL AS int)),
        (N'xai',       N'grok-3',                  N'Grok 3',                  CAST(2 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(0 AS bit), CAST(131072 AS int),  CAST(NULL AS int)),
        (N'xai',       N'grok-4',                  N'Grok 4',                  CAST(3 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(256000 AS int),  CAST(NULL AS int)),

        (N'groq',      N'llama-3.1-8b-instant',    N'Llama 3.1 8B Instant',    CAST(1 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(0 AS bit), CAST(0 AS bit), CAST(131072 AS int),  CAST(131072 AS int)),
        (N'groq',      N'llama-3.3-70b-versatile', N'Llama 3.3 70B Versatile', CAST(2 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(0 AS bit), CAST(0 AS bit), CAST(131072 AS int),  CAST(32768 AS int)),
        (N'groq',      N'openai/gpt-oss-120b',     N'GPT-OSS 120B',            CAST(3 AS tinyint), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), CAST(131072 AS int),  CAST(65536 AS int))
    ) AS v (ProviderCode, ModelCode, DisplayName, SizeTier, SupportsTools, SupportsStreaming, SupportsCaching, SupportsThinking, ContextWindow, MaxOutputTokens)
    INNER JOIN AIAssistant.Provider AS p ON p.Code = v.ProviderCode
) AS source
ON target.ProviderId = source.ProviderId AND target.ModelCode = source.ModelCode
WHEN NOT MATCHED BY TARGET THEN
    INSERT (ProviderId, ModelCode, DisplayName, SizeTier, SupportsTools, SupportsStreaming, SupportsCaching, SupportsThinking, ContextWindow, MaxOutputTokens, ToolChatStatus, IsActive)
    VALUES (source.ProviderId, source.ModelCode, source.DisplayName, source.SizeTier, source.SupportsTools, source.SupportsStreaming, source.SupportsCaching, source.SupportsThinking, source.ContextWindow, source.MaxOutputTokens, 0, 1);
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

-- Input, output and cache-write count 1, a cache read counts 0.1; every weight is between 0 and 10.
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TokenWeight_Range' AND parent_object_id = OBJECT_ID(N'AIAssistant.TokenWeight'))
    ALTER TABLE AIAssistant.TokenWeight WITH CHECK ADD CONSTRAINT CK_TokenWeight_Range
        CHECK (InputWeight BETWEEN 0 AND 10 AND OutputWeight BETWEEN 0 AND 10 AND CacheWriteWeight BETWEEN 0 AND 10 AND CacheReadWeight BETWEEN 0 AND 10);
GO

-- Decision 18: input, output and cache-write count 1, a cache read counts 0.1.
IF NOT EXISTS (SELECT 1 FROM AIAssistant.TokenWeight WHERE ModelId IS NULL)
    INSERT INTO AIAssistant.TokenWeight (ModelId, InputWeight, OutputWeight, CacheWriteWeight, CacheReadWeight) VALUES (NULL, 1, 1, 1, 0.1);
GO
