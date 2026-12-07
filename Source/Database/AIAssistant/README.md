# AIAssistant scripts (the "AI Integration" module)

All SQL of the `AIAssistant` service lives **in this folder and nowhere else** (owner decision 2026-12-08: the AI scripts are kept apart from `2.Script`). It has its **own number sequence from `001`**, the same arrangement as `../Optionccom_ed/` for Donor. The objects are in the schema `AIAssistant` of the **`optionccom_parish`** database (the same database as ParishAcutis, Diocese and Parish).

| Rule | |
|---|---|
| **Run order** | Apply `../2.Script/` first (these scripts read `dbo.Diocese`, `dbo.Parish`, `dbo.UserDetails`, `dbo.Role`, `ParishAcutis.UserDetails`, `ParishAcutis.ModuleFeature`, `ParishAcutis.ModuleRight`), then this folder in number order `001` to `014`. |
| **Numbering** | `{NNN}_{Schema}_{Topic}.sql`, own sequence; the next free number is **015**. `{Schema}` is `AIAssistant`, except `013`, which seeds the Acutis menu rows in `ParishAcutis.ModuleFeature` and is named for that schema. |
| **Re-runnable, never edited once applied** | As every script of the repository (`../README.md` rules 2, 3, 6, 7, 8): `CREATE OR ALTER` for procedures, guarded tables, `MERGE` for seed rows; a change is a new, higher-numbered script. |
| **Apply** | `sqlcmd -C -I -b -d optionccom_parish -i {script}`; run it twice. |
| **State** | **Not yet applied to the shared development database, Pilot, Staging or Live.** Proved only on a throwaway local database (`aiassistant_scratch`, SQL Server 2022 Express): applied twice with no change, 70 behaviour checks pass, list timings at 200,000 rows measured. Test assets: `../../Tests/Database/AIAssistant/phase-1/`. |
| **Secrets and personal data** | None in a script. A client API key exists only as AES-GCM cipher text written by the service; a platform key is only the name of an `appsettings` entry. |
| **ActionId 3 is reserved** | In every `Manage` procedure of this module `@ActionId = 3` is not "delete": accounts, users, keys, the token ledger and usage rows are never deleted (their history is kept), so the action ends in `THROW`. A deliberate deviation from the default meaning in `backend-api-standards` rule 0.25. |

| Script | What it does |
|---|---|
| `001_AIAssistant_Schema.sql` | Schema `AIAssistant`; `Setting` (seed: `MinReserveTokens` 2000, `GraceTokens` 50000, `WarnAtPercent` 80, `ChatTextRetentionDays` 90, `UsageRetentionYears` 7, `MaxOutputTokens` 1024, `DefaultModelCode` `claude-haiku-5-5`), `ConfigVersion`, `ConfigAuditLog`, `Message` (English and Spanish texts; the Spanish is a first draft for a native reviewer). |
| `002_AIAssistant_ProviderModel.sql` | `Provider` (Anthropic, OpenAI, Gemini, OpenAI Compatible), `Model` (the three Claude models seeded), `ModelPrice` (effective-dated; **no price seeded**), `TokenWeight` (input 1, output 1, cache-write 1, cache-read 0.1). |
| `003_AIAssistant_Tenant.sql` | `TenantAiAccount` (one row per diocese, `TenantType` 1, or parish, 2; `ApplyToChildParishes`; `KeyMode` 1 platform key / 2 client key), `TenantAiAccountEvent`, `TenantAiUserAccess`, `TenantConsent`. |
| `004_AIAssistant_Credential.sql` | `ApiCredential` (platform key = a name; client key = cipher text), `ApiCredentialModel`, `ApiCredentialEvent`. |
| `005_AIAssistant_Token.sql` | `TokenBudget` (scope 1 key / 2 parish / 3 diocese), `TokenLedger` (append only). |
| `006_AIAssistant_Chat.sql` | `Conversation`, `ConversationMessage`, `AssistantRequest` (one row per model call). |
| `007_AIAssistant_TenantAccount_Manage.sql` | `usp_TenantAccount_Manage`: 1 insert (a parish account takes its diocese from `dbo.Parish`; id -1 when the diocese or parish does not exist, -2 when the chosen platform key is not a platform key, -3 when it already has an account), 2 update, 3 reserved, 4 get one, 5 list, 6 exists check. |
| `008_AIAssistant_TenantUser_Manage.sql` | `usp_TenantUser_Manage`: 1 allow or stop one user, 2 replace the set, 3 reserved, 4 allowed ids, 5 candidate list. |
| `009_AIAssistant_ApiCredential_Manage.sql` | `usp_ApiCredential_Manage`: 1 add (a new client key replaces the old, which is kept Disabled), 2 status, 3 reserved, 4 get for use by the service, 5 list. |
| `010_AIAssistant_TokenBudget_Manage.sql` | `usp_TokenBudget_Manage`: 1 save budget, 2 ledger entry (grant, adjustment, refund), 3 reserved, 4 get by scope, 5 ledger page, 6 record usage, 7 refresh due budgets (monthly reset, prepaid expiry). |
| `011_AIAssistant_Access_Resolve.sql` | `usp_Access_Resolve`: may this user use the assistant now, with which account, key and model. `ReasonCode` 0 Ok, 1 NoAccount, 2 Disabled, 3 UserNotAllowed, 4 NoKey, 5 KeyInvalid, 6 LimitReached, 7 NoBudget, 8 NoModel. |
| `012_AIAssistant_ChatUsage_Manage.sql` | `usp_Chat_Manage` (1 start, 2 add message, 3 reserved, 4 last messages, 5 list) and `usp_Usage_Manage` (1 record one call with weighted tokens and cost computed in SQL, 2 and 3 reserved, 4 get one, 5 list). |
| `013_ParishAcutis_ModuleFeature_AIIntegration.sql` | Acutis menu rows in `ParishAcutis.ModuleFeature`: 18 AI Integration (group), 19 AI Customers `/ai-customers`, 20 AI Usage `/ai-usage`, 21 AI Keys `/ai-keys`, 22 AI Providers & Models `/ai-providers`; Read/Write for role 1 only. |
| `014_AIAssistant_StaffAccess_Check.sql` | `usp_StaffAccess_Check(@UserId, @FeatureId)`: the right of an Acutis staff user, read fresh from `ParishAcutis.UserDetails` and `ParishAcutis.ModuleRight` (a deliberate read of the Acutis rights tables). |

Design source (outside the repository): `D:\Project\OptionC_AIChatbotKit\CATHOLIC-CONNECT-AI-DESIGN.md`. Service notes: `.claude/architecture/AIAssistant/database.md`.
