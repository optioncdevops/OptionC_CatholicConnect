-- AIAssistant service, step 39: ANY API-KEY PROVIDER (owner decision 2026-12-08: "I must not be restricted to only one provider"). Safe to run more than once. Depends on 002.
-- Until now only the Anthropic adapter existed, so every other provider answered "no adapter yet". The service now has an OpenAI adapter (provider kinds 2 and 4: OpenAI, and every OpenAI compatible API such as
-- xAI Grok, Groq, Mistral, DeepSeek, OpenRouter and Together) and a Gemini adapter (kind 3). This script records that in the catalogue and seeds the two providers the owner has keys for:
--   * Provider.HasAdapter = 1 for every provider of kind 2, 3 and 4 (the flag is informational: the service picks the adapter by Kind, never by this flag).
--   * xai  "xAI Grok", kind 4, BaseUrl https://api.x.ai/v1                    (a Grok key)
--   * groq "Groq",     kind 4, BaseUrl https://api.groq.com/openai/v1          (a Groq key)
-- The base URL of a kind 4 provider INCLUDES the version path; the adapter joins it with /chat/completions. The MERGE only inserts: a provider that exists keeps every value staff set (name, base URL, active flag).
-- NO model and NO price is seeded for these providers: staff add the models of the key they have (AI Providers & Models, with the size: small, medium or large) and the real prices there.
-- Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

MERGE AIAssistant.Provider AS target
USING (VALUES
    (N'xai',  N'xAI Grok', CAST(4 AS tinyint), N'https://api.x.ai/v1',               CAST(1 AS bit)),
    (N'groq', N'Groq',     CAST(4 AS tinyint), N'https://api.groq.com/openai/v1',    CAST(1 AS bit))
) AS source (Code, Name, Kind, BaseUrl, HasAdapter)
ON target.Code = source.Code
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Code, Name, Kind, BaseUrl, HasAdapter) VALUES (source.Code, source.Name, source.Kind, source.BaseUrl, source.HasAdapter);
GO

UPDATE AIAssistant.Provider SET HasAdapter = 1 WHERE Kind IN (2, 3, 4) AND HasAdapter = 0;
GO
