-- AIAssistant service, step 72: DEFAULT MODELS FOR THE SEEDED PROVIDERS (owner request 2026-12-09: the AI Providers & Models page should come with models to choose from; staff add their own later). Safe to run more
-- than once. Depends on 002 (Provider, Model), 039 (the providers xai and groq), 041 (Model.SizeTier). Data only: no table, column or procedure changes.
--
-- THE CODES BELOW ARE THE PROVIDERS' PUBLIC MODEL NAMES AS OF 2026-12-09. A provider renames, adds and retires models over time, so staff can edit a model (name, size, limits, capability flags, active flag) or add their
-- own on the AI Providers & Models page at any time; the model CODE of a saved model is fixed (a renamed provider model is a new row), and a model is deactivated, never deleted. Check a code against the provider's
-- own model list before relying on it. The context window and output limits are the published figures where they were known on that date and NULL where they were not (NULL means "not stated", nothing reads it
-- to block a chat). The capability flags are informational (no code branches on them: Phase 1 sends plain text chat only). Every model is seeded Untested (ToolChatStatus 0).
--
-- What is seeded (code -> display name, SizeTier 1 Small, 2 Medium, 3 Large):
--   anthropic          claude-fable-5-2 Claude Fable 5.2 (3).  The three Claude models of script 002 (claude-haiku-5-5, claude-sonnet-5-5, claude-opus-5-5) are NOT touched: they already exist with their size from script 041.
--   openai             gpt-4o-mini GPT-4o Mini (1), gpt-4.1-mini GPT-4.1 Mini (1), gpt-4o GPT-4o (2), gpt-4.1 GPT-4.1 (3)
--   gemini             gemini-2.5-flash-lite Gemini 2.5 Flash-Lite (1), gemini-2.5-flash Gemini 2.5 Flash (2), gemini-2.5-pro Gemini 2.5 Pro (3)
--   xai                grok-3-mini Grok 3 Mini (1), grok-3 Grok 3 (2), grok-4 Grok 4 (3)
--   groq               llama-3.1-8b-instant Llama 3.1 8B Instant (1), llama-3.3-70b-versatile Llama 3.3 70B Versatile (2), openai/gpt-oss-120b GPT-OSS 120B (3)
--   openai-compatible  nothing: its models are the customer's own (a self-chosen base URL and model names), staff add them on the page or type them on the key form.
-- Every code passes the model-code rule of the API (letters, digits and . _ : / - only, at most 100 characters, starting with a letter or digit; the "/" of openai/gpt-oss-120b is allowed, and the Gemini adapter
-- escapes the code in the URL). No price row and no token weight row is created (prices are not part of the product since 2026-12-09). NO model is marked as the default: the default is the setting
-- DefaultModelCode (claude-haiku-5-5) or the smallest model of the customer's allowed set, never a column of Model.
--
-- INSERT ONLY: the MERGE has no WHEN MATCHED branch, so a model that exists for the provider (the same ProviderId and ModelCode) keeps every value staff set, including a name, size, limit or an inactive flag; a
-- second run inserts nothing. A provider row that is missing (for example xai or groq not yet created) simply seeds no model for it, and a later run adds them. Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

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
