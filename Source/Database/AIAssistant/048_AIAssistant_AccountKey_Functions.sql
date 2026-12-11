-- AIAssistant service, step 48: THE USABLE KEYS AND THE ALLOWED MODELS OF A CUSTOMER ACROSS ALL ITS KEYS (owner decision 2026-12-08, see script 047). Safe to run more than once. Depends on 002, 003, 004, 041, 042, 047.
-- Two inline table-valued functions, each THE ONE DEFINITION of its rule (read by usp_Access_Resolve, usp_Access_ResolveAccount, usp_TenantAccount_Manage, usp_Model_Manage and usp_Chat_Manage, so the rule is written once):
--
-- AIAssistant.fn_AccountKey_Usable(@AccountId): the USABLE keys of an account: its active OWN keys (ApiCredential Source 2, AccountId = the account) plus the PLATFORM keys (Source 1) it is linked to with an active link
--   (TenantAiAccountKey.IsActive = 1); each credential must itself be Active (Status 1) and not expired (ExpiresOn NULL or in the future) and its provider must be active.
--   Returns: CredentialId, KeySource (1 platform, 2 own), ProviderId, ProviderCode, ProviderKind, ProviderName, BaseUrl (the key's own base URL, else the provider's), IsUsedForProvider (bit: 1 = the key used for its
--   provider: when a provider has BOTH an own key and a platform key the OWN key wins; among keys of one kind the newest, the highest id).
--
-- AIAssistant.fn_AccountModel_AllowedAll(@AccountId): the models the account may use ACROSS ALL its usable keys, with the key USED for each model.
--   * every usable key contributes the ACTIVE models of its provider, intersected with the key's own restriction (AIAssistant.ApiCredentialModel: a key with rows allows only those models; no row = every model);
--   * when two usable keys can serve the same model the credential used is the OWN key, else the linked platform key (the newest of its kind): so a Gemini model uses the Gemini key and a Grok model the Grok key;
--   * the customer's own chosen set (AIAssistant.TenantAiAccountModel, scripts 042 and 043) then restricts the list: rows that point at a provider the account has NO usable key for are ignored; when the account has
--     rows for a usable provider the allowed set is exactly those models (an inactive chosen model keeps the restriction, so the set can be empty and the chat says NoModel, staff notice and fix it); when it has no row
--     at all, or every row is ignored, the set is "all" (every model of every usable provider);
--   * the DEFAULT model (IsDefault = 1 on exactly one row, none when the set is empty): the row staff marked, if it is in the set; else the model named by the setting DefaultModelCode; else the smallest SizeTier
--     (unclassified last); else the lowest Id.
--   Returns: ModelId, ModelCode, DisplayName, SizeTier, ProviderId, ProviderName, ProviderCode, ProviderKind, CredentialId (the key used for the model), KeySource, BaseUrl, IsDefault.
-- Performance (measured at 5,000 accounts and 20,000 keys, db-test-account-keys.ps1): a call for one account is a handful of index seeks; the account list calls the functions only for the rows it returns (one page), or for
--   every matching account when it is filtered by status, with OPTION (LOOP JOIN) (about 0.7 s for 5,000 accounts). They are deliberately written on the tables, not on a view over all accounts: a view made the optimizer read every account.
-- The old AIAssistant.fn_AccountModel_Allowed(@AccountId, @CredentialId) of script 042 is no longer used by any procedure (scripts 049 and 052 replaced its callers); it is kept so script 042 stays re-runnable.
-- Indexes used: IX_ApiCredential_AccountId, PK_TenantAiAccountKey, PK_ApiCredential, PK_Provider, IX_Model_ProviderId, PK_ApiCredentialModel, PK_TenantAiAccountModel, PK_Setting.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER FUNCTION AIAssistant.fn_AccountKey_Usable (@AccountId int)
RETURNS TABLE
AS
RETURN
(
    WITH Usable AS
    (
        SELECT k.Id AS CredentialId, CAST(2 AS tinyint) AS KeySource, k.ProviderId, k.BaseUrl AS KeyBaseUrl
        FROM AIAssistant.ApiCredential AS k
        WHERE k.AccountId = @AccountId AND k.Source = 2 AND k.Status = 1 AND (k.ExpiresOn IS NULL OR k.ExpiresOn > SYSUTCDATETIME())
        UNION ALL
        SELECT k.Id, CAST(1 AS tinyint), k.ProviderId, k.BaseUrl
        FROM AIAssistant.TenantAiAccountKey AS l
        INNER JOIN AIAssistant.ApiCredential AS k ON k.Id = l.CredentialId
        WHERE l.AccountId = @AccountId AND l.IsActive = 1 AND k.Source = 1 AND k.AccountId IS NULL AND k.Status = 1 AND (k.ExpiresOn IS NULL OR k.ExpiresOn > SYSUTCDATETIME())
    )
    SELECT u.CredentialId, u.KeySource, u.ProviderId, p.Code AS ProviderCode, p.Kind AS ProviderKind, p.Name AS ProviderName, ISNULL(u.KeyBaseUrl, p.BaseUrl) AS BaseUrl,
           CAST(CASE WHEN ROW_NUMBER() OVER (PARTITION BY u.ProviderId ORDER BY CASE WHEN u.KeySource = 2 THEN 0 ELSE 1 END, u.CredentialId DESC) = 1 THEN 1 ELSE 0 END AS bit) AS IsUsedForProvider
    FROM Usable AS u
    INNER JOIN AIAssistant.Provider AS p ON p.Id = u.ProviderId AND p.IsActive = 1
);
GO
CREATE OR ALTER FUNCTION AIAssistant.fn_AccountModel_AllowedAll (@AccountId int)
RETURNS TABLE
AS
RETURN
(
    WITH Candidate AS
    (
        SELECT m.Id AS ModelId, m.ModelCode, m.DisplayName, m.SizeTier, m.ProviderId, uk.ProviderName, uk.ProviderCode, uk.ProviderKind, uk.CredentialId, uk.KeySource, uk.BaseUrl,
               ROW_NUMBER() OVER (PARTITION BY m.Id ORDER BY CASE WHEN uk.KeySource = 2 THEN 0 ELSE 1 END, uk.CredentialId DESC) AS KeyRank
        FROM AIAssistant.fn_AccountKey_Usable(@AccountId) AS uk
        INNER JOIN AIAssistant.Model AS m ON m.ProviderId = uk.ProviderId AND m.IsActive = 1
        WHERE NOT EXISTS (SELECT 1 FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = uk.CredentialId)
           OR EXISTS (SELECT 1 FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = uk.CredentialId AND cm.ModelId = m.Id)
    ),
    Chosen AS
    (
        SELECT am.ModelId, am.IsDefault
        FROM AIAssistant.TenantAiAccountModel AS am
        INNER JOIN AIAssistant.Model AS xm ON xm.Id = am.ModelId
        WHERE am.AccountId = @AccountId AND EXISTS (SELECT 1 FROM AIAssistant.fn_AccountKey_Usable(@AccountId) AS ukp WHERE ukp.ProviderId = xm.ProviderId)
    ),
    Allowed AS
    (
        SELECT c.ModelId, c.ModelCode, c.DisplayName, c.SizeTier, c.ProviderId, c.ProviderName, c.ProviderCode, c.ProviderKind, c.CredentialId, c.KeySource, c.BaseUrl, ISNULL(ch.IsDefault, 0) AS IsMarked
        FROM Candidate AS c
        LEFT JOIN Chosen AS ch ON ch.ModelId = c.ModelId
        WHERE c.KeyRank = 1 AND (ch.ModelId IS NOT NULL OR NOT EXISTS (SELECT 1 FROM Chosen))
    )
    SELECT a.ModelId, a.ModelCode, a.DisplayName, a.SizeTier, a.ProviderId, a.ProviderName, a.ProviderCode, a.ProviderKind, a.CredentialId, a.KeySource, a.BaseUrl,
           CAST(CASE WHEN ROW_NUMBER() OVER (ORDER BY CASE WHEN a.IsMarked = 1 THEN 0 ELSE 1 END, CASE WHEN a.ModelCode = s.SettingValue THEN 0 ELSE 1 END, ISNULL(a.SizeTier, 255), a.ModelId) = 1 THEN 1 ELSE 0 END AS bit) AS IsDefault
    FROM Allowed AS a
    LEFT JOIN AIAssistant.Setting AS s ON s.SettingKey = N'DefaultModelCode'
);
GO
