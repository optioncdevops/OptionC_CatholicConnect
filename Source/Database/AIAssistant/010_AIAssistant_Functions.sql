-- AIAssistant script 010: the inline functions: the usable keys and the allowed models of a customer, the limit of a key, and the shared rules of the data tools.
-- fn_AccountModel_Allowed (the single-key design) is retired and is not created; 026 drops it from a database that still holds it.
-- Depends on: 001 to 006.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ======================================================================================================================================================
-- fn_AccountKey_Usable
-- ======================================================================================================================================================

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

-- ======================================================================================================================================================
-- fn_AccountModel_AllowedAll
-- ======================================================================================================================================================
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

-- ======================================================================================================================================================
-- fn_ApiCredential_LimitInfo
-- ======================================================================================================================================================

-- AIAssistant service, step 53: THE TOKEN LIMIT AND THE MODELS ON THE KEY ITSELF (owner decisions 2026-12-09: "Token Budgets" are gone as a product; a limit is typed on the key form; the models a key was bought for are
-- chosen or typed on the key form; model prices are not wanted). Safe to run more than once. Depends on 004, 005, 006, 009, 015, 020, 022, 041, 046, 050.
-- Scripts 009, 020, 046 and 050 created AIAssistant.usp_ApiCredential_Manage and 015/050 AIAssistant.usp_CustomerKey_Add; this script re-creates both (CREATE OR ALTER) so no applied script is edited.
--
-- THE LIMIT IS THE KEY'S OWN CREDENTIAL-SCOPE BUDGET (AIAssistant.TokenBudget ScopeType 1, ScopeId = the credential id), the existing engine: usage debits it (usp_TokenBudget_Manage 6), the access check refuses a chat when
--   its balance is under MinReserveTokens (ReasonCode 6), the ledger keeps the history. No limit (NULL or 0) = NO budget row that is active = the key is NEVER blocked. Account (parish and diocese) budgets are not created by
--   anyone any more and are ignored by script 054.
--   AIAssistant.usp_ApiCredentialLimit_Apply(@CredentialId, @TokenLimit, @LimitPeriod, @ActorId, @Outcome OUTPUT, @ValidateOnly = 0): no ActionId (single purpose), NO TRANSACTION of its own (the caller wraps it, XACT_ABORT ON).
--     @Outcome 0 ok, -4 the limit is invalid (negative, above 1,000,000,000,000, or a limit with a period that is not 1 Total or 2 Monthly; a limit with no period means 1). @ValidateOnly = 1 checks and writes nothing.
--     No limit: an existing active budget is set IsActive 0 (never deleted, the ledger stays) with an audit row. A limit: NEW budget (Total: PeriodType 1, ledger Grant; Monthly: PeriodType 2, MonthlyAllowance, NextResetOn = the
--     first day of next month UTC, ledger Reset 'First monthly allowance.'; balance = period granted = the limit; WarnAtPercent 80, HardStop 1, CountsKeySource 1); EXISTING ACTIVE budget: what was used in the period
--     (PeriodGrantedTokens - BalanceTokens) is kept, PeriodGrantedTokens = the new limit, BalanceTokens = new limit - used, one ledger row EntryType 3 Adjustment of (new balance - old balance, skipped when 0) 'Token limit changed.',
--     PeriodType/MonthlyAllowance/NextResetOn follow the period (NULL for Total; ExpiresOn NULL); EXISTING INACTIVE budget (the limit was removed before): reactivated fresh, balance = granted = the limit, ledger Adjustment
--     (new balance - old balance) 'Token limit set again.'. Each change writes a ConfigAuditLog row (TableName TokenBudget) and bumps ConfigVersion.
--   AIAssistant.usp_ApiCredentialModel_Apply(@CredentialId, @ProviderId, @ModelIds, @NewModelCode, @NewModelDisplayName, @ReplaceAll, @ActorId, @Outcome OUTPUT, @ValidateOnly = 0): no ActionId, NO TRANSACTION of its own.
--     @Outcome 0 ok, -3 a model is invalid: an id that is not an ACTIVE model of @ProviderId, or a typed code that exists for the provider but is inactive. @ModelIds is a comma list (empty or NULL = none). A typed code
--     (trimmed) that does not exist for the provider is CREATED here as an active AIAssistant.Model (SizeTier 2 Medium, display name = the typed name else the code, no price, never) with a ConfigAuditLog row and a
--     ConfigVersion bump (under UPDLOCK, HOLDLOCK: two concurrent adds cannot create it twice); one that exists is reused. The key is then linked to the chosen ids plus that model through AIAssistant.ApiCredentialModel (the
--     key's restriction: no row = every active model of the provider, script 048). @ReplaceAll = 1 (an edit) replaces the key's rows by exactly the chosen set; 0 (an add) only inserts. @ValidateOnly = 1 checks and writes nothing.
--     WHY @ValidateOnly: usp_CustomerKey_Add reaches usp_ApiCredential_Manage through INSERT ... EXEC, where a ROLLBACK is not allowed, so every expected refusal is found BEFORE the first write; the real call then cannot refuse.
--   AIAssistant.fn_ApiCredential_LimitInfo(@CredentialId): one row: TokenLimit (the active key budget's PeriodGrantedTokens, NULL = no limit), LimitPeriod (PeriodType 1 Total / 2 Monthly, NULL = no limit), TokensUsed (limited:
--     max(PeriodGrantedTokens - BalanceTokens, 0), the tokens used in the current period; unlimited: the weighted tokens of all the key's model calls, 0 when none), TokensRemaining (limited: max(BalanceTokens, 0); NULL = no limit).
--
-- AIAssistant.usp_ApiCredential_Manage. @ActionId, in ascending order with no gaps (1 to 6 of script 050 unchanged except what is marked CHANGED; 7 CHANGED; 8 NEW): 1 = add a key (DefaultNumber.One; CHANGED: the new params
--   @TokenLimit, @LimitPeriod, @ModelIds, @NewModelCode, @NewModelDisplayName are applied in the same transaction; a refusal answers Id -3 (a model is invalid) or -4 (the limit is invalid) and nothing is written; Id and
--   ReplacedKeyId as before), 2 = change the status (Two), 3 = RESERVED (Three; THROW), 4 = get one key for the service (Four, the only action that returns the cipher text; unchanged), 5 = list keys (Five; CHANGED: four columns
--   appended TokenLimit, LimitPeriod, TokensUsed, TokensRemaining; a SECOND result set with the models of the listed keys: KeyId, ModelId, ModelCode, DisplayName, SizeTier), 6 = list all keys (Six; CHANGED: the same four columns
--   appended; result sets: the page, the total count, then the models of the keys of the page), 7 = add a platform key with cipher text (Seven; CHANGED: the same new params, Id -3 and -4 as in 1; -1 provider not active, -2 label
--   exists), 8 = NEW update a key (Eight): @Id, @TokenLimit, @LimitPeriod, @ModelIds, @NewModelCode, @NewModelDisplayName, @UpdatedBy: a FULL REPLACEMENT of the limit (NULL or 0 removes it) and of the model set (none = every model
--   of the provider); one row RowsAffected: 1 done, 0 no such key, -3 a model is invalid, -4 the limit is invalid; an ApiCredentialEvent 'Updated' and a ConfigAuditLog row ('ApiCredential', 'Update') in the same transaction.
-- AIAssistant.usp_CustomerKey_Add (no ActionId, one unit of work): as script 050 with the same five new parameters passed to usp_ApiCredential_Manage ActionId 1; Id = the new key, -1 no account, -2 provider not active (or unknown),
--   -3 a model is invalid, -4 the limit is invalid; ReplacedKeyId as before.
-- Indexes used: IX_AssistantRequest_CredentialId (widened here with WeightedTokens and Source: the all-time tokens of an unlimited key are one index seek), UX_TokenBudget_Scope, PK_ApiCredentialModel, UX_Model_Provider_ModelCode,
--   IX_ApiCredential_AccountId, UX_ApiCredential_Platform_Label, PK_TenantAiAccount, PK_Provider.
GO

CREATE OR ALTER FUNCTION AIAssistant.fn_ApiCredential_LimitInfo (@CredentialId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE WHEN b.Id IS NOT NULL THEN b.PeriodGrantedTokens END AS bigint) AS TokenLimit,
           CAST(CASE WHEN b.Id IS NOT NULL THEN b.PeriodType END AS tinyint) AS LimitPeriod,
           CAST(CASE WHEN b.Id IS NOT NULL THEN CASE WHEN b.PeriodGrantedTokens - b.BalanceTokens > 0 THEN b.PeriodGrantedTokens - b.BalanceTokens ELSE 0 END
                     ELSE ISNULL((SELECT SUM(r.WeightedTokens) FROM AIAssistant.AssistantRequest AS r WHERE r.CredentialId = @CredentialId AND r.Source = 1), 0) END AS bigint) AS TokensUsed,
           CAST(CASE WHEN b.Id IS NOT NULL THEN CASE WHEN b.BalanceTokens > 0 THEN b.BalanceTokens ELSE 0 END END AS bigint) AS TokensRemaining
    FROM (SELECT 1 AS One) AS x
    LEFT JOIN AIAssistant.TokenBudget AS b ON b.ScopeType = 1 AND b.ScopeId = @CredentialId AND b.IsActive = 1
);
GO

-- ======================================================================================================================================================
-- fn_AccountKey_List
-- ======================================================================================================================================================

-- AIAssistant.usp_TenantAccount_Manage, step 51: MANY KEYS PER CUSTOMER, THE STATUS REASON (owner decision 2026-12-08, see scripts 047 to 050). Safe to run more than once. Depends on 003, 004, 005, 043, 047, 048.
-- Script 007 created this procedure and script 043 re-created it; this script re-creates it (CREATE OR ALTER) so no applied script is edited. NEW parameters: @CredentialId and @IsActive (the platform-key link actions).
-- NEW function AIAssistant.fn_AccountKey_List(@AccountId): the keys of one customer, one row per key: KeyId, Source (2 own client key, 1 linked platform key), ProviderId, ProviderName, ProviderKind, Label, Last4, Status (the credential
--   status 1 Active, 2 Invalid, 3 Disabled), IsLinkActive (bit: 1 for an own key, TenantAiAccountKey.IsActive for a platform key), ExpiresOn, LastValidatedOn, CreatedAt, ModelCount (rows of the key's own restriction ApiCredentialModel;
--   0 = every model of the provider), UsedForProvider (bit: this key is the one used for its provider, own key before platform key, script 048). No key value, cipher text, master key id or settings name is ever part of it.
--
-- @ActionId, in ascending order with no gaps: 1 = insert an account (DefaultNumber.One), 2 = update an account (Two),
--   3 = RESERVED (Three; accounts are disabled with IsEnabled = 0, never deleted, because their history is kept: the action ends in THROW),
--   4 = get one account (Four): SIX result sets: the account (with Status and StatusReason, NEW), the latest consent, the KEYS (CHANGED: the rows of fn_AccountKey_List, own keys and linked platform keys), the budgets (a key budget of an own or
--       a linked key shows), the allowed-user count, the account's stored models (IsStale = the account has a usable key and the model is of a provider it has no usable key for),
--   5 = get the list (Five): one page, then the total count: the list now returns StatusReason (NEW),
--   6 = exists check (Six): one row with the id of the account of that diocese or parish, if any,
--   7 = NEW (Seven): the keys of one account: the rows of fn_AccountKey_List ordered by provider name, then own keys before platform keys, then newest first. Bounded (a customer holds a handful of keys, history included), so it is not paged.
--   8 = NEW (Eight): LINK a platform key to the account (@Id = the account, @CredentialId = the platform key). One row, RowsAffected: 1 linked (a new link, or an inactive link switched on again), 0 it was already linked and active (idempotent),
--       -1 the account does not exist, -2 the credential does not exist, is not a platform key (Source 1, no owner), -3 the credential is not Active, -4 its provider is not active. A TenantAiAccountEvent row ('Key linked'), a
--       before/after ConfigAuditLog row (TableName TenantAiAccountKey, RecordId account-credential) and a ConfigVersion bump are written in the same transaction; the link row is never deleted.
--   9 = NEW (Nine): switch a platform key link on or off (@Id = the account, @CredentialId, @IsActive). RowsAffected: 1 done (also when the link already had that value: nothing is written), 0 there is no such link, -1 the account does not
--       exist, -3 and -4 only when switching ON: the credential is not Active or its provider is not active. 'Key linked' or 'Key unlinked' event, audit row and ConfigVersion bump when it changed.
-- Insert: id -1 = the diocese (or the parish, for a parish account) does not exist or is deleted; a parish account always takes its diocese from dbo.Parish; id -3 = the diocese or parish already has an account (checked in the transaction);
--   id -4 = a chosen model does not exist or is not active, id -6 = the default model is not one of the chosen models (or models were not chosen). RETIRED: id -2 (a chosen platform key is not a platform key) and id -5 (a chosen model is not
--   of the key's provider): a new account has no key yet, so the models are saved as they are and checked again at chat time and when a key exists (the numbers are never reused).
-- Update: RowsAffected -2 = a chosen model does not exist or is not active, -3 = the account has a usable key and a chosen model is of a provider it has no usable key for, -4 = the default model is not one of the chosen models. RETIRED: -1 (the
--   chosen platform key is not a platform key).
-- KEYS: @KeyMode, @PlatformCredentialId and @FallbackToPlatform are still ACCEPTED (an old caller that sends them does not break) but IGNORED: an insert stores KeyMode 1, no PlatformCredentialId and FallbackToPlatform 0, an update leaves the three
--   columns exactly as they are. The keys of a customer are its own client keys (usp_CustomerKey_Add) and its platform key links (ActionId 8 and 9); the customer save no longer needs a key.
-- MODELS (script 043, unchanged): @ModelIds is a comma separated list of AIAssistant.Model ids. NULL = leave the account's models as they are; an EMPTY text = "all" (the stored rows are removed); ids = exactly those models (replaced).
--   @DefaultModelId marks the default and must be one of @ModelIds. The models are saved in the SAME transaction as the account; a change writes a TenantAiAccountEvent row ('Models changed') and a ConfigAuditLog row.
-- STATUS (list and get) is derived and no longer from the budget only. StatusReason (tinyint): 0 none, 1 NO TOKEN BUDGET (the account has no budget and the key of its default model is a platform key with no budget of its own: a platform key with no
--   budget is refused by the access check), 2 NO USABLE KEY (no active own key and no active link to a usable platform key, see fn_AccountKey_Usable), 3 NO ALLOWED MODEL (usable keys but no allowed active model, fn_AccountModel_AllowedAll),
--   4 BALANCE BELOW THE RESERVE (the account's budget balance is under the setting MinReserveTokens), 5 DISABLED (IsEnabled = 0). The first that applies wins in the order 5, 2, 3, 1, 4. Status: 4 Disabled for reason 5, 3 Blocked for 1 to 4, else
--   2 Warning (used percent at or above the warn percent) or 1 Active. CHANGED against script 043: an account with an own client key and no budget is no longer Blocked (the access check does not limit a client key without a budget), and an account with
--   no usable key or no model is now Blocked (it could never answer). The Status values and the @StatusFilter values (1 to 4) are unchanged.
-- No scan per row: the list reads the matching accounts once into a table variable (the number of accounts is bounded by the dioceses and parishes), scores ONLY THE ROWS THAT ARE RETURNED (the page) by calling the two inline
--   functions of script 048 per row (index seeks on IX_ApiCredential_AccountId and PK_TenantAiAccountKey; OPTION (FORCE ORDER, LOOP JOIN, RECOMPILE)), and scores every matching account only when @StatusFilter is given (the filter needs it).
-- Measured at 5,000 accounts and 20,000 keys (db-test-account-keys.ps1, rolled back): page 1 about 0.3 s and 2,500 reads, page 100 sorted descending about 0.25 s, the filter by status Blocked about 1.7 s.
-- Indexes used: UX_TenantAiAccount_Diocese / UX_TenantAiAccount_Parish, UX_TokenBudget_Scope, IX_ApiCredential_AccountId, PK_TenantAiAccountKey, IX_TenantAiAccountKey_CredentialId, PK_TenantAiAccountModel.
GO

-- the key lists of a customer (script 051) get the limit columns, appended at the end of the column list
CREATE OR ALTER FUNCTION AIAssistant.fn_AccountKey_List (@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT k.Id AS KeyId, CAST(k.Source AS tinyint) AS Source, k.ProviderId, p.Name AS ProviderName, p.Kind AS ProviderKind, k.Label, k.Last4, k.Status,
           CAST(1 AS bit) AS IsLinkActive, k.ExpiresOn, k.LastValidatedOn, k.CreatedAt,
           (SELECT COUNT(1) FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = k.Id) AS ModelCount,
           ISNULL(u.IsUsedForProvider, CAST(0 AS bit)) AS UsedForProvider,
           li.TokenLimit, li.LimitPeriod, li.TokensUsed, li.TokensRemaining
    FROM AIAssistant.ApiCredential AS k
    INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
    LEFT JOIN AIAssistant.fn_AccountKey_Usable(@AccountId) AS u ON u.CredentialId = k.Id
    CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li
    WHERE k.AccountId = @AccountId AND k.Source = 2
    UNION ALL
    SELECT k.Id, CAST(k.Source AS tinyint), k.ProviderId, p.Name, p.Kind, k.Label, k.Last4, k.Status,
           l.IsActive, k.ExpiresOn, k.LastValidatedOn, k.CreatedAt,
           (SELECT COUNT(1) FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = k.Id),
           ISNULL(u.IsUsedForProvider, CAST(0 AS bit)),
           li.TokenLimit, li.LimitPeriod, li.TokensUsed, li.TokensRemaining
    FROM AIAssistant.TenantAiAccountKey AS l
    INNER JOIN AIAssistant.ApiCredential AS k ON k.Id = l.CredentialId
    INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
    LEFT JOIN AIAssistant.fn_AccountKey_Usable(@AccountId) AS u ON u.CredentialId = k.Id
    CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li
    WHERE l.AccountId = @AccountId
);
GO

-- ======================================================================================================================================================
-- fn_DataTool_Right
-- ======================================================================================================================================================

-- AI data answers, phase 3 (owner request 2026-12-10): the Diocese and Parish portal chat can answer a question with DATA of the signed-in diocese or parish ("give me the Bishop's message", "how many members have
-- a birthday this month"), read-only, through a fixed set of curated tools. THIS script holds what every tool shares; the tools are scripts 076 (Diocese portal) and 077 (Parish portal).
-- Rules that hold for every tool (design file CATHOLIC-CONNECT-AI-DESIGN.md sections 9, 11 and decision E2):
--   * NO model-written SQL. The model only picks a tool by name and gives a period, a small limit and a short search text; the service validates them. The scope (portal, diocese, parish, user, role) is passed by the
--     service from the signed-in user's token, never from the model or the request body, and every tool procedure re-checks the Read right of the user's role on the portal feature(s) of the page that shows the
--     same data (fn_DataTool_Right mirrors Diocese.usp_ModuleRight_GetAccess and Parish.usp_ModuleRight_GetAccess exactly, fail closed).
--   * Operational data only: counts, dates, titles, published messages and announcements, names of ADULT people for birthdays. Never returned: sacramental records, minors' names or details (under 18 or an
--     implausible date of birth: counted in the total, never named), donor or giving amounts, ID numbers, passwords, tokens, addresses, phones or e-mail of people, the YEAR of a date of birth.
--   * Every tool procedure has the same parameters (@DioceseId, @ParishId, @UserId, @RoleId, @Period, @Limit, @Search, @Today) and returns two result sets: 1 the header (Outcome 1 Ok or 2 Denied, TotalCount
--     = the real number of matching rows, WithheldCount = rows counted but not shown by name, PeriodStart, PeriodEnd, TimeZoneId) and 2 the rows (Label, Detail, OnDate, EndDate, Number), at most @Limit rows (below 1 or NULL = 20, above 50 = 50: the hard cap).
--     @Today is for tests only (the diocese-local day replaces it when it is NULL); the service never passes it.
-- Objects of THIS script:
--   AIAssistant.DataToolExecution          the audit of one tool run: account, user, portal, tool code, outcome (1 Success, 2 Denied, 3 Error), rows returned, duration, conversation id. It NEVER holds the returned
--                                          data, a name, the arguments or any free text (the procedure refuses a tool code that is not a plain code). Rows are not purged by the retention job yet (no personal data in them).
--   AIAssistant.usp_DataToolAudit_Manage   @ActionId 1 = add one row (the repository passes the values the service computed; the account comes from the access check, the user from the token).
--   AIAssistant.fn_DataTool_Today          the diocese-local calendar day (the seven USA zones of dbo.Diocese.TimeZoneId, script 159; the parish uses its diocese's zone; UTC when none is set: nothing is assumed;
--                                          precedent Parish.fn_StoreToday, script 578).
--   AIAssistant.fn_DataTool_Period         the period of a tool: today, week (Monday to Sunday of the current week), month (first to last day of the current month) or next30 (today and the 29 days after).
--   AIAssistant.fn_DataTool_Right          the access right (0 none, 1 Read/Write, 2 Read Only) of the user's role on one feature of the portal, read fresh from the database like the portals' own access check.
--   AIAssistant.usp_DataTool_Rights        the features, among a comma list the service gives, on which the user's role holds a Read right (the service uses it to offer a tool only when the right exists).
-- Depends on 001 (schema), dbo.Diocese (TimeZoneId, script 159), dbo.Parish, dbo.UserDetails, dbo.UserRole, Diocese.ModuleRight, Parish.ModuleRight, Parish.ModuleFeature (2.Script). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_parish.
GO

-- AIAssistant.fn_DataTool_Right: the access right of a user's role on one portal feature: 1 Read/Write, 2 Read Only, 0 none (also when there is no right row, the account is not allowed, or the portal is unknown).
-- It repeats the portals' own check so the answer is the same as the page's:
--   diocese  = Diocese.usp_ModuleRight_GetAccess: the account must be in @DioceseId, active, unlocked, not deleted, allowed in the Diocese portal and hold @RoleId (primary role or dbo.UserRole); the right is the
--              Diocese.ModuleRight row of (diocese, role, feature), none = 0.
--   parish   = Parish.usp_ModuleRight_GetAccess: the account must be in @ParishId (a parish that is not deleted), active, unlocked, not deleted, allowed in the Parish portal (or the parish administrator) and hold @RoleId;
--              the right is the parish's own row, else the default row (ParishId NULL), else 0; the feature must also be active (the menu shows only active features).
-- @PortalCode is diocese or parish (the Portal claim of the token). The scalar function reads a handful of indexed rows once per call.
CREATE OR ALTER FUNCTION AIAssistant.fn_DataTool_Right (@PortalCode varchar(10), @DioceseId int, @ParishId int, @UserId int, @RoleId int, @FeatureId int)
RETURNS tinyint
AS
BEGIN
    DECLARE @Right tinyint = 0;

    IF @UserId > 0 AND @RoleId > 0 AND @FeatureId > 0
    BEGIN
        IF @PortalCode = 'diocese' AND @DioceseId > 0
        BEGIN
            SELECT @Right = ISNULL((SELECT mr.AccessRight
                                    FROM Diocese.ModuleRight AS mr
                                    WHERE mr.DioceseId = @DioceseId AND mr.RoleId = @RoleId AND mr.FeatureId = @FeatureId
                                      AND EXISTS (SELECT 1
                                                  FROM dbo.UserDetails AS u
                                                  WHERE u.Id = @UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasDiocesePortalAccess = 1
                                                    AND (u.PrimaryRoleId = @RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @RoleId)))),
                                   CAST(0 AS tinyint));
        END
        ELSE IF @PortalCode = 'parish' AND @ParishId > 0
        BEGIN
            IF EXISTS (SELECT 1
                       FROM dbo.UserDetails AS u
                       INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
                       WHERE u.Id = @UserId AND u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
                         AND (u.HasParishPortalAccess = 1 OR p.AdminUserId = u.Id)
                         AND (u.PrimaryRoleId = @RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @RoleId)))
               AND EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f WHERE f.Id = @FeatureId AND f.IsActive = 1)
                SELECT @Right = COALESCE((SELECT pr.AccessRight FROM Parish.ModuleRight AS pr WHERE pr.ParishId = @ParishId AND pr.RoleId = @RoleId AND pr.FeatureId = @FeatureId),
                                         (SELECT dr.AccessRight FROM Parish.ModuleRight AS dr WHERE dr.ParishId IS NULL AND dr.RoleId = @RoleId AND dr.FeatureId = @FeatureId),
                                         0);
        END
    END

    RETURN @Right;
END
GO

-- ======================================================================================================================================================
-- fn_DataTool_Period
-- ======================================================================================================================================================
GO

-- AIAssistant.fn_DataTool_Period: the first and last day of a period for a given local day. Codes: today, week (Monday to Sunday of the week that holds @Today), month (the calendar month of @Today), next30 (@Today and the
-- 29 days after it). An unknown or empty @Period uses @DefaultPeriod, and an unknown default is next30. Returns PeriodCode, PeriodStart, PeriodEnd (the window is at most 31 days).
CREATE OR ALTER FUNCTION AIAssistant.fn_DataTool_Period (@Today date, @Period varchar(10), @DefaultPeriod varchar(10))
RETURNS TABLE
AS
RETURN
(
    SELECT x.PeriodCode,
           CASE x.PeriodCode WHEN 'today' THEN @Today WHEN 'week' THEN w.WeekStart WHEN 'month' THEN DATEFROMPARTS(YEAR(@Today), MONTH(@Today), 1) ELSE @Today END AS PeriodStart,
           CASE x.PeriodCode WHEN 'today' THEN @Today WHEN 'week' THEN DATEADD(DAY, 6, w.WeekStart) WHEN 'month' THEN EOMONTH(@Today) ELSE DATEADD(DAY, 29, @Today) END AS PeriodEnd
    FROM (SELECT CASE WHEN @Period IN ('today', 'week', 'month', 'next30') THEN @Period WHEN @DefaultPeriod IN ('today', 'week', 'month', 'next30') THEN @DefaultPeriod ELSE 'next30' END AS PeriodCode) AS x
    CROSS APPLY (SELECT DATEADD(DAY, -(DATEDIFF(DAY, CONVERT(date, '19000101'), @Today) % 7), @Today) AS WeekStart) AS w
);
GO

-- ======================================================================================================================================================
-- fn_DataTool_Today
-- ======================================================================================================================================================
GO

-- AIAssistant.fn_DataTool_Today: the diocese-local calendar day and the zone that gave it. @ParishId > 0 (the Parish portal) takes the zone of the parish's diocese, otherwise @DioceseId is used. The seven USA
-- zones of dbo.Diocese.TimeZoneId map to their Windows names; no zone (NULL) is the UTC day and TimeZoneId says UTC. @UtcNow NULL = now (the parameter exists so a test can place the clock).
CREATE OR ALTER FUNCTION AIAssistant.fn_DataTool_Today (@DioceseId int, @ParishId int, @UtcNow datetime2(0))
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE WHEN z.WindowsId IS NULL THEN CAST(COALESCE(@UtcNow, SYSUTCDATETIME()) AS date)
                     ELSE CAST(COALESCE(@UtcNow, SYSUTCDATETIME()) AT TIME ZONE N'UTC' AT TIME ZONE z.WindowsId AS date) END AS date) AS Today,
           CAST(COALESCE(z.IanaId, N'UTC') AS nvarchar(50)) AS TimeZoneId
    FROM (SELECT 1 AS One) AS o
    LEFT JOIN dbo.Parish AS p ON p.Id = @ParishId AND @ParishId > 0
    LEFT JOIN dbo.Diocese AS d ON d.Id = COALESCE(p.DioceseId, @DioceseId)
    LEFT JOIN (VALUES (N'America/New_York', N'Eastern Standard Time'), (N'America/Chicago', N'Central Standard Time'), (N'America/Denver', N'Mountain Standard Time'),
                      (N'America/Phoenix', N'US Mountain Standard Time'), (N'America/Los_Angeles', N'Pacific Standard Time'), (N'America/Anchorage', N'Alaskan Standard Time'),
                      (N'Pacific/Honolulu', N'Hawaiian Standard Time')) AS z (IanaId, WindowsId) ON z.IanaId = d.TimeZoneId
);
GO
