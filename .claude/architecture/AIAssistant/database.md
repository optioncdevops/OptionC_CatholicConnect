# AI Assistant Service - Database

> **Scope:** The SQL Server side of the AI Assistant microservice - its schema (AIAssistant), tables, stored procedures, the QueryText.cs / StoredProcedure.cs / Params.cs files, scripts 001 to 014 (own folder `Source/Database/AIAssistant/`), the test assets and audit-log tables. Read it before adding or changing any table, column, procedure or SQL text for AI Assistant; update it in the same change.

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database.md` and `Source/Database/README.md`; the service code is `backend.md` next to this file. The design source is outside the repository: `D:\Project\OptionC_AIChatbotKit\CATHOLIC-CONNECT-AI-DESIGN.md`.

## 1. Where the service stores data

| Item | Value |
|---|---|
| Database | `optionccom_parish` (the same database as ParishAcutis, **not** `optionccom_ed`) through `ConnectionStrings:ConnString` (`IDapperHandler`, stored procedures only, no Entity Framework) |
| Schema | `AIAssistant` (created by `001_AIAssistant_Schema.sql`) |
| State | scripts 001 to 014 (own folder `Source/Database/AIAssistant/`) are written. **They were applied only to a throwaway local scratch database (`aiassistant_scratch`, a local SQL Server 2022 Express), not yet to the shared development database.** Run twice with no change on a fresh database; 70 behaviour checks pass, 0 failed (`Source/Tests/Database/AIAssistant/phase-1/`, section 5; 63 before script 007 was changed, 2026-12-07). The service API of `backend.md` (7 endpoints) was also run against that scratch database by hand on 2026-12-07 |
| Common objects | an object shared by all services is created in `dbo`, never in `AIAssistant`. The only object of this feature outside the schema is the Acutis menu rows of script 013 (`ParishAcutis.ModuleFeature`, `ParishAcutis.ModuleRight`) |
| Script names | `{NNN}_{AIAssistant}_{Topic}.sql` in `Source/Database/AIAssistant/` (own number sequence from 001, applied after `2.Script/`, owner decision 2026-12-08; never edit an applied script). Next free number: 015 (own sequence from 001; the folder is run after `2.Script`) |

## 2. Objects of this service

20 tables and 8 procedures (counts from the scripts). Every script's header comment states its tables, ActionIds and indexes; this table is the index.

| Script | Objects | Notes |
|---|---|---|
| `001_AIAssistant_Schema.sql` | schema; `Setting`, `ConfigVersion`, `ConfigAuditLog`, `Message` | platform settings (seed below), a one-row counter bumped on every configuration change, before/after audit rows (append only), the assistant's texts per code and locale (English and Spanish; the Spanish is a first draft for a native speaker to review before the pilot) |
| `002_AIAssistant_ProviderModel.sql` | `Provider`, `Model`, `ModelPrice`, `TokenWeight` | `Provider.Kind` 1 Anthropic, 2 OpenAI, 3 Gemini, 4 OpenAICompatible (any API-key provider is allowed, owner decision; only Anthropic has an adapter in Phase 1); `Model.ToolChatStatus`; **`ModelPrice` is effective-dated and no price is seeded** (staff enter prices on the AI Providers & Models page); `TokenWeight` default row (`ModelId` NULL) and per-model overrides: input 1, output 1, cache-write 1, cache-read 0.1 |
| `003_AIAssistant_Tenant.sql` | `TenantAiAccount`, `TenantAiAccountEvent`, `TenantAiUserAccess`, `TenantConsent` | one account row per diocese (`TenantType` 1) or parish (2); history rows append only; the allowed users; the data-policy acceptance entered by staff naming the provider |
| `004_AIAssistant_Credential.sql` | `ApiCredential`, `ApiCredentialModel`, `ApiCredentialEvent` | `Source` 1 platform key (only the name of the appsettings entry, `KeyRef`) or 2 client key; a client key is stored **only as AES-GCM cipher text** (`CipherText`), written and read only by the service, never returned by a list and never in an audit or history row; history append only |
| `005_AIAssistant_Token.sql` | `TokenBudget`, `TokenLedger` | scopes 1 key / 2 parish / 3 diocese; `PeriodType` 1 Prepaid, 2 Monthly; `CountsKeySource` 1 platform keys, 2 client keys, 3 all; `TokenLedger` is append only (`EntryType` 1 Grant, 2 Usage, 3 Adjustment, 4 Expire, 5 Reset, 6 Refund) |
| `006_AIAssistant_Chat.sql` | `Conversation`, `ConversationMessage`, `AssistantRequest` | chat text purged after `ChatTextRetentionDays`; the per-call usage row (key, source, provider, model, the four token counts, weighted tokens, outcome) never holds chat text and is kept `UsageRetentionYears` |
| `007_AIAssistant_TenantAccount_Manage.sql` | `usp_TenantAccount_Manage` | 1 insert (**edited before its first apply, 2026-12-07:** a parish account (`TenantType` 2) takes `DioceseId` from `dbo.Parish`, a diocese account clears `ParishId`, and an unknown or deleted diocese or parish returns Id -1 without inserting; Id -2 = the chosen platform key is not a platform key, Id -3 = the diocese or parish already has an account, checked under UPDLOCK, HOLDLOCK inside the transaction), 2 update (-1 = the platform key is not a platform key), **3 reserved**, 4 get one (five result sets), 5 list (paged), 6 exists check (kept, no longer called by the service); list status 1 Active, 2 Warning, 3 Blocked, 4 Disabled |
| `008_AIAssistant_TenantUser_Manage.sql` | `usp_TenantUser_Manage` | 1 allow or stop one user, 2 replace the allowed set, **3 reserved**, 4 allowed ids, 5 candidate list (paged); candidates come from `dbo.UserDetails` in the account's scope |
| `009_AIAssistant_ApiCredential_Manage.sql` | `usp_ApiCredential_Manage` | 1 add (a client key replaces the account's active one, the old is Disabled, never deleted), 2 status, **3 reserved**, 4 get for use by the service (the only action that returns the cipher text), 5 list |
| `010_AIAssistant_TokenBudget_Manage.sql` | `usp_TokenBudget_Manage` | 1 save budget, 2 ledger entry (grant, adjustment, refund), **3 reserved**, 4 get by scope, 5 ledger page, 6 record usage (debits every applicable budget, one conditional UPDATE with the ledger row in one transaction), 7 refresh due budgets (monthly reset without rollover of credit, prepaid expiry) |
| `011_AIAssistant_Access_Resolve.sql` | `usp_Access_Resolve` | may this user use the assistant now, with which account, key and model (section 3) |
| `012_AIAssistant_ChatUsage_Manage.sql` | `usp_Chat_Manage`, `usp_Usage_Manage` | Chat: 1 start, 2 add message (NULL when the conversation is not the user's), **3 reserved**, 4 last messages, 5 list; Usage: 1 record one call (weights and cost computed in SQL, never from the caller), **2 and 3 reserved**, 4 get one, 5 list (paged) |
| `013_ParishAcutis_ModuleFeature_AIIntegration.sql` | Acutis menu rows | `ParishAcutis.ModuleFeature` **18 AI Integration** (group, no route), **19 AI Customers** `/ai-customers`, **20 AI Usage** `/ai-usage`, **21 AI Keys** `/ai-keys` (separate so key entry can go to fewer people), **22 AI Providers & Models** `/ai-providers`; Read/Write for role 1 only (every other role through the User Rights page). Ids 17 and below were already used. A guard stops the script when one of the ids holds a different menu. The service has its own `AIAssistantFeature` enum (Customers 19, Usage 20, Keys 21, Providers 22); the `ParishAcutisFeature` enum of the ParishAcutis service is not extended. Only feature 19 has endpoints so far |
| `014_AIAssistant_StaffAccess_Check.sql` | `usp_StaffAccess_Check` | the right of the signed-in Acutis staff user to one page: `AccessRight` 0 none, 1 Read/Write, 2 Read only, read fresh from `ParishAcutis.UserDetails` and `ParishAcutis.ModuleRight` (a deliberate read of the Acutis rights tables; the AIAssistant API calls it on every management request, through `StaffAccessFilter`, `backend.md` section 3: GET needs Read only or Read/Write, other verbs Read/Write; no right, unknown, inactive or locked gives 403) |

**ActionId 3 is reserved in the Manage procedures (deliberate deviation from the default "3 = delete").** Accounts, users, keys, the ledger and usage rows are never deleted (their history is kept): accounts are disabled with `IsEnabled = 0`, users revoked with `IsAllowed = 0`, keys disabled. The reserved action ends in `THROW` (`usp_Usage_Manage` reserves 2 and 3). The numbers stay in order with no gap and are never reused.

**Seed `AIAssistant.Setting`:** `MinReserveTokens` 2000, `GraceTokens` 50000, `WarnAtPercent` 80, `ChatTextRetentionDays` 90, `UsageRetentionYears` 7, `MaxOutputTokens` 1024, `DefaultModelCode` `claude-haiku-5-5`.

## 3. Tenant model and access rules

- `TenantAiAccount`: one row per diocese (`TenantType` 1) or parish (2). `ApplyToChildParishes` (diocese rows only): 1 = the diocese account also covers its parishes. **Resolution:** a parish's own row wins (a disabled parish row opts the parish out, even when the diocese covers parishes); without a parish row the diocese account is used when its flag is 1; a diocese-level user uses the diocese account.
- `KeyMode` 1 uses the account's platform key, 2 its active client key; `FallbackToPlatform` (optional) uses the platform key when the client key is missing or invalid; there is no silent fallback otherwise. A key must be Active and not past `ExpiresOn`.
- `usp_Access_Resolve(@DioceseId, @ParishId, @UserId)` is called by the service before every model call with the values of the **verified token**, never values sent by the browser. `ReasonCode`: 0 Ok, 1 NoAccount, 2 Disabled, 3 UserNotAllowed, 4 NoKey, 5 KeyInvalid, 6 LimitReached, 7 NoBudget, 8 NoModel (first failure wins). A platform key with no budget is refused (7); a client key with no budget is not limited. A balance below `MinReserveTokens` blocks (6). `IsWarning` = 1 when an applicable budget used its `WarnAtPercent`. Due budgets are refreshed first.
- Token weights: input 1, output 1, cache-write 1, cache-read 0.1 (`TokenWeight`). `TokenLedger` is append only; the balance is a counter kept with its ledger row in one transaction.
- Every configuration change writes a history row, a before/after `ConfigAuditLog` row and bumps `ConfigVersion`; audit columns come from the signed-in user, never from the request.

## 4. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` (`CatholicConnect.AIAssistant.Infrastructure.QueryText`) | empty; T-SQL text only for statements that are not procedures |
| `StoredProcedure.cs` | 3 of the 8 procedures are wired (2026-12-07): `TenantAccountManage` (`AIAssistant.usp_TenantAccount_Manage`), `TenantUserManage` (`usp_TenantUser_Manage`), `StaffAccessCheck` (`usp_StaffAccess_Check`); the other five are not called yet (`usp_ApiCredential_Manage`, `usp_TokenBudget_Manage`, `usp_Access_Resolve`, `usp_Chat_Manage`, `usp_Usage_Manage`) |
| `Params.cs` | `Params.Common` (`ActionId`, paging, `Search`, `SortBy`, `SortDescending`, and the shared `UserId`, `ParishId`), `Params.AICustomer`, `Params.AICustomerUser`, and `Params.StaffAccess` (the empty skeleton `Params.AIAssistant` is gone) |

A repository never writes SQL text, a procedure name or a parameter name inline. Every list is paged, sorted and searched in SQL (`PagedQueryDTO` in, `PagedResult<T>` out, total count in the same call), with SARGable predicates and indexes created with the table.

Audit and log tables: created by the logger at startup when `AuditLogDB` is reachable (not yet verified against a real SQL Server): `AIAssistant_audit_log`, `AIAssistant_error_logs`, `AIAssistant_warning_logs`, `AIAssistant_debug_logs`. They are never read by the application.

## 5. Tests and timings

Test assets that are not xUnit (`Source/Tests/Database/AIAssistant/phase-1/`):

| File | What |
|---|---|
| `db-stub-prerequisites.sql` | stand-ins for the existing tables the scripts depend on (`dbo.Diocese`, `dbo.Parish`, `dbo.Role`, `dbo.UserDetails`, `ParishAcutis.Role`, `ParishAcutis.UserDetails`, `ParishAcutis.ModuleFeature`, `ParishAcutis.ModuleRight`) so the scripts run on an empty scratch database |
| `db-test-procedures.ps1` | 70 behaviour checks; refuses any database not named `*_scratch` |
| `db-plan-usage-ledger.sql` | the plan and timing check of the usage list (`usp_Usage_Manage` 5) and the ledger page (`usp_TokenBudget_Manage` 5) at 200,000 rows each, seeded in one transaction and rolled back; also refuses a database not named `*_scratch` |

Timings at 200,000 rows on the scratch database: usage list page 1 about 38 ms, a deep page sorted by tokens about 142 ms, ledger page 1 about 54 ms.

## 6. Open items

- The scripts must still be applied to the shared development database (with the owner's go-ahead), and then to Pilot, Staging and Live. Script 007 was edited on 2026-12-07 **before any shared apply**; once applied anywhere it is never edited (a change is a new script).
- The Spanish texts in `AIAssistant.Message` are a first draft: a native speaker reviews them before the pilot.
- No model price is seeded: staff enter real prices on the AI Providers & Models page.
- `usp_StaffAccess_Check` reads the Acutis rights tables on purpose; the API tells an Acutis staff token from a portal token by the `aud` claim (`.ParishAcutis`) and then calls it on every management request (settled for the staff side 2026-12-07, `backend.md` sections 3 and 8).
- Which objects are common to all services (and so go in `dbo`) is unchanged: none of this feature.

## 7. Keep this note current

Update it in the same change as the script: a new table, column, index, procedure, function, seed row, or a settled or new open item. **Also update the Platform note**: `../Platform/schema-index.md` (counts and script name of this schema) and, for a new rule, `../Platform/database.md` sections 3 and 5, plus the script index in `Source/Database/AIAssistant/README.md`.
