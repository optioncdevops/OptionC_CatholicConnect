# AIAssistant scripts (the "AI Integration" module)

All SQL of the `AIAssistant` service lives **in this folder and nowhere else** (owner decision 2026-12-08: the AI scripts are kept apart from `2.Script`). It has its **own number sequence from `001`**, the same arrangement as `../Optionccom_ed/` for Donor. The objects are in the schema `AIAssistant` of the **`optionccom_parish`** database (the same database as ParishAcutis, Diocese and Parish).

**The set was rebuilt on 2026-12-14 (owner decision: one clean ordered baseline).** The 82 incremental scripts of the first months (001 to 082, with gaps) were folded into the 26 files below: tables first, then functions, then procedures by feature, then the menu, then one retire script. Every table, column, default, check, foreign key, index, seed row and procedure body is the same as the last state of the old history (proved by a fingerprint diff of two fresh databases, see "State"); what was dead was removed (see "What the rebuild removed"). Comments inside the files that say "script 054" and the like cite the OLD numbers; "Earlier script numbers" at the end maps each of them to the file that holds it now.

| Rule | |
|---|---|
| **Run order** | Apply `../2.Script/` first (these scripts read `dbo.Diocese`, `dbo.Parish`, `dbo.UserDetails`, `dbo.Role`, `ParishAcutis.UserDetails`, `ParishAcutis.ModuleFeature`, `ParishAcutis.ModuleRight` and, for the organization-name check of the chat, **`dbo.Congregation` and `dbo.CongregationProvince` (`2.Script/460_dbo_Congregation.sql`) and `Seminary.Seminary` (`2.Script/614_Seminary_Setup.sql`)**; `usp_Knowledge_Freshness` also needs the login to have SELECT on `Diocese.ModuleFeature` and `Parish.ModuleFeature`), then this folder in number order, `001` to `033`. Order matters in two places: **the tables (001 to 009) come before the functions (010)** and an inline function must exist before a function that reads it (`fn_ApiCredential_LimitInfo` before `fn_AccountKey_List`, already so in 010); **the guardrail procedure (018) comes after the guardrail seed (008)**, because the two staff example rules are added by calling it. |
| **Numbering** | `{NNN}_{Schema}_{Topic}.sql`, own sequence, **001 to 033 with no gap; the next free number is 034.** `{Schema}` is `AIAssistant`; only `025_AIAssistant_Menu.sql` writes Acutis menu rows in `ParishAcutis.ModuleFeature`. |
| **Re-runnable, never edited once applied** | As every script of the repository (`../README.md` rules 2, 3, 6, 7, 8): `CREATE OR ALTER` for procedures, guarded tables, insert-only `MERGE` for seed rows. **From now on a change is a new script numbered 027 and up; 001 to 026 are the baseline and are not edited** (the rebuild of 2026-12-14 was the deliberate exception, on the owner's instruction; the chat history and statistics change of the same day, scripts 006, 016, 020, 023 and the regenerated combined file, was edited in place because no database held the baseline yet, on the same instruction). |
| **Apply** | `sqlcmd -C -I -b -d optionccom_parish -i {script}`; run it twice. **One file for a server run: `Combined/AIAssistant_AllInOne_001-033.sql` (regenerated with scripts 031 to 033, so 001-033: it is generated, never edited by hand; its confirmation table expects 39 tables, 46 procedures, menu rows 19 to 31 and 10 feedback-learning objects) is all the scripts joined in order, with a prerequisite check at the top and a PASS/FAIL confirmation table at the end (generated from the numbered scripts, never edited by hand; regenerate it when a script changes; proved on a fresh database and on an old-history database, each run twice).** Or all at once, with a read-only check before and a confirmation after: `scripts/Apply-AIAssistantScripts.ps1 -Mode Check`, then `-Mode Apply` (asks for the SQL login and password in your terminal, runs 001 to the last twice, stops at the first error), `-Mode Verify` any time (`-WindowsAuth` for a local server; `-FromNumber 27` runs only the scripts from 027 up (the default customers), for a database that already holds the baseline; `-Server` and `-Database` default to the shared development server and `optionccom_parish`). |
| **State** | **The shared development database `optionccom_parish` still holds the OLD history (001 to 082) and has NOT had this set applied yet** (no login for that server was available when it was rebuilt). To bring it over, run `-Mode Check`, then `-Mode Apply`, then `-Mode Verify` (expect **39 tables, 46 procedures, 3 triggers** (9 settings, menu rows 19 to 22 and 24 to 31), and the four retired objects gone; 44 procedures before the AI Customer Report, the AI Feedback report and the feedback learning of 2026-12-15 (scripts 031 to 033), 38 and 43 before the AI Security report of 2026-12-15 (scripts 029 and 030), 37 and 41 before the chat history change of 2026-12-14, below: a database or a pilot that was verified at 37 and 41 runs the apply script again to get `MessageFeedback`, `IsDeleted` and the new procedures). Applying the new set over the old history is safe: every table is guarded and every procedure is `CREATE OR ALTER` with the same final body, no data is touched, the menu rows are found as they are, and 026 drops the dead objects. Pilot, Staging and Live have none of the module yet. **Proved on local scratch databases (`.\SQLEXPRESS`):** (1) the old 82 scripts and the new 26 each applied twice to a fresh database give the same fingerprint (every column, default, check, foreign key, index, seed row, row count and the SHA-256 of every procedure, function and trigger body) except what 026 drops and the key order of one JSON seed column; (2) a database built by the old history and then given the new 26 (twice) ends identical to a fresh one; (3) the harnesses of `../../Tests/Database/AIAssistant/` give the same results on both. **The knowledge catalog of Diocese and Parish was loaded into the shared development database and published there as version 1 on 2026-12-08** (`../../Doc/Backend/AIKnowledgeExtractor.md`). Harnesses (13, all in `../../Tests/Database/AIAssistant/phase-*`): `db-test-chat` first (it needs catalog rows the others delete), then `db-test-procedures`, `db-test-knowledge`, `db-test-knowledge-admin`, `db-test-knowledge-freshness` (it deletes catalog rows: re-run the knowledge harnesses after it), `db-test-admin-procedures`, `db-test-faq`, `db-test-faq-menu`, `db-test-usage-savings`, `db-test-models`, `db-test-account-keys`, `db-test-key-limits` (run it after the other harnesses of one database, it cleans up after itself), `db-test-settings`, and the self-applying `db-test-datatools` (needs `db-fixture-portal-tables.sql`), `db-test-actions` and `db-test-choices`; plus the offline `phase-1/test-knowledge-extractor.ps1` and `test-knowledge-drift.ps1`. Plans: `db-plan-knowledge.sql`, `db-plan-usage-ledger.sql`, `phase-2-token-savings/db-plan-faq.sql`, `phase-8-data-tools/db-plan-datatools.ps1`. **A few assertions of the harnesses are stale against the final behaviour and fail in the same way before and after the rebuild** (the seed event count of `db-test-knowledge`, three of `db-test-admin-procedures`, the provider and unknown-action counts of `db-test-models`, some of `db-test-knowledge-coverage`): they are not caused by the baseline and are listed under "Open items". |
| **Secrets and personal data** | None in a script. A client API key exists only as AES-GCM cipher text written by the service (its master key `AIAssistantSecurity:MasterKey` comes from user secrets or the environment, never from a script or a committed file); a platform key is either only the name of a user-secrets or environment entry (`KeyRef`) or AES-GCM cipher text added on the AI Keys screen. |
| **ActionId 3 is reserved** | In every `Manage` procedure of this module `@ActionId = 3` is not "delete": accounts, users, keys, the token ledger and usage rows are never deleted (their history is kept), and neither is a FAQ entry (it is retired) or a question statistic (it is dismissed), so the action ends in `THROW`. A deliberate deviation from the default meaning in `backend-api-standards` rule 0.25. |
| **Headers** | Every file opens with "AIAssistant script NNN", what it holds and "Depends on". A procedure or function file then carries, under dividers, the header comment of **every old script that defined that object**, so the history of an ActionId (what it returned before, why it changed) is still readable next to the final body. The bodies themselves are the final definitions, byte for byte. |

## The 30 files

| Script | What it holds (final state) |
|---|---|
| `001_AIAssistant_Schema.sql` | Schema `AIAssistant`; `Setting` (seed: `MinReserveTokens` 2000, `GraceTokens` 50000, `WarnAtPercent` 80, `ChatTextRetentionDays` 90, `UsageRetentionYears` 7, `MaxOutputTokens` 1024, `DefaultModelCode` `claude-haiku-5-5`, `QuestionStatSingletonPurgeDays`), `ConfigVersion`, `ConfigAuditLog` (the audit of every staff change), `SettingOverride` (the AI Settings page: `Code` = the property name of the settings class, `Value`, `UpdatedBy`, `UpdatedAt`). |
| `002_AIAssistant_ProviderModel.sql` | `Provider` (six seeded: Anthropic, OpenAI, Gemini, OpenAI Compatible, xAI Grok, Groq; `HasAdapter`), `Model` (`SizeTier` 1 Small / 2 Medium / 3 Large / NULL; `IX_Model_ProviderId`; checks `CK_Model_Limits` and `CK_Model_SizeTier`; 17 default models seeded by an insert-only `MERGE` on (ProviderId, ModelCode) that never overwrites a row staff edited), `TokenWeight` (input, output, cache read and cache write weights; check `CK_TokenWeight_Range`; the default row seeded). **No price table: model prices were removed on 2026-12-09.** |
| `003_AIAssistant_Tenant.sql` | `TenantAiAccount` (one row per diocese, `TenantType` 1, or parish, 2; the retired columns `KeyMode`, `PlatformCredentialId`, `FallbackToPlatform` and `ApplyToChildParishes` are still there, see "Open items"), `TenantAiAccountEvent`, `TenantAiUserAccess`, `TenantConsent`. |
| `004_AIAssistant_Credential.sql` | `ApiCredential` (platform key = a name or cipher text; client key = cipher text; `CK_ApiCredential_Value` and the platform-key uniqueness indexes), its foreign key to `TenantAiAccount`, `ApiCredentialModel`, `ApiCredentialEvent`, `TenantAiAccountModel` (the models of a customer; at most one default per account by a filtered unique index) and `TenantAiAccountKey` (many keys per customer: a platform key linked to a customer, switched off rather than deleted). |
| `005_AIAssistant_Token.sql` | `TokenBudget` (scope 1 key / 2 parish / 3 diocese), `TokenLedger` (append only). |
| `006_AIAssistant_Chat.sql` | `Conversation` (with `IsDeleted`, 2026-12-14: bit, default 0, also added by ALTER on an existing table; `IX_Conversation_User` includes it), `ConversationMessage` (with `ChoicesJson` and `ExtrasJson`), `MessageFeedback` (2026-12-14: the thumbs of a user for an assistant message, `Rating` 1 up or 2 down with the `CHECK`, `Comment` up to 300, `UNIQUE (MessageId, UserId)`, `IX_MessageFeedback_UserId`), `AssistantRequest` (one row per model call; `Source`, `SavedTokens`, `CK_AssistantRequest_Source` and the final indexes; `Cost` is retired and always NULL or 0), the foreign key `TokenLedger` to `AssistantRequest`, `PendingAction` (the changes the chat proposes and the user approves), `DataToolExecution` (the audit of one data-tool run). |
| `007_AIAssistant_Knowledge.sql` | The knowledge catalog tables (`KnowledgePortal` seeded: diocese and parish active, the others present and inactive, `KnowledgeVersion`, page, field, action, endpoint, term, related-page and file-rule tables with their `ContentHash`). |
| `008_AIAssistant_Guardrail.sql` | `GuardrailRule`, `GuardrailRuleEvent` (append only), the 3 triggers (a locked rule cannot be updated, deleted or inserted outside the seed; the history cannot be changed), the 9 LOCKED baseline rules (`ALLOWED_USER_ONLY`, `CATALOG_ONLY`, `CONFIRM_BEFORE_CHANGE`, `NO_PERMANENT_DELETE`, ...) and the `Seeded` events. The two staff example rules are added by 018. |
| `009_AIAssistant_Faq.sql` | `FaqEntry` (a staff-approved question and answer of one portal, optionally one page, `en` or `es`; `Status` 1 Draft, 2 Active, 3 Needs Review, 4 Retired), `FaqPhrase`, `QuestionStat` (one row per asked question, never deleted by the chat) and the search indexes `IX_QuestionStat_SampleQuestion`, `IX_FaqEntry_QuestionText`. |
| `010_AIAssistant_Functions.sql` | Inline functions: `fn_AccountKey_Usable(@AccountId)` (a customer's active own keys plus its active platform links, each Active, not expired, provider active), `fn_AccountModel_AllowedAll(@AccountId)` (the allowed models across all usable keys), `fn_ApiCredential_LimitInfo`, `fn_AccountKey_List(@AccountId)` (the key list with status and the key in use), `fn_DataTool_Right`, `fn_DataTool_Period`, `fn_DataTool_Today`. |
| `011_AIAssistant_Provider_Model_Manage.sql` | `usp_Provider_Manage` (1 add a kind-4 provider, 2 update, 3 reserved, 4 get one, 5 catalogue with model counts), `usp_Model_Manage` (1 add, 2 update, 3 and 4 reserved, 5 list, 6 the picker of active models for the AI Customers form), `usp_TokenWeight_Manage` (1 save, 2 to 4 reserved, 5 list). |
| `012_AIAssistant_Tenant_Manage.sql` | `usp_TenantAccount_Manage` (1 insert, 2 update with `@ModelIds` and `@DefaultModelId`, 3 reserved, 4 get one in six result sets, 5 list with `StatusReason`, 6 exists check, 7 the keys of an account, 8 link a platform key, 9 switch a link on or off), `usp_TenantUser_Manage` (1 allow or stop one user, 2 replace the set, 3 reserved, 4 allowed ids, 5 candidates). |
| `013_AIAssistant_ApiCredential_Manage.sql` | `usp_ApiCredentialLimit_Apply`, `usp_ApiCredentialModel_Apply`, `usp_ApiCredential_Manage` (1 add a client key, 2 status, 3 reserved, 4 get one for use by the service, 5 list, 6 list all, 7 add a platform key, 8 edit a key, 9 header of a key) and `usp_CustomerKey_Add` (the "Save key" action, one transaction, no ActionId). The token limit and the models live on the key. |
| `014_AIAssistant_TokenBudget_Manage.sql` | `usp_TokenBudget_Manage`: 1 save a budget, 2 add a ledger entry (grant, adjustment, refund), 3 reserved, 4 get a budget by scope, 5 the ledger of a budget, 6 record the usage of one model call, 7 refresh the budgets that are due (6 and 7 are called by `usp_Usage_Manage` and `usp_Access_Resolve`; no controller calls this procedure; only the key budget is debited). |
| `015_AIAssistant_Access_Resolve.sql` | `usp_Access_Resolve` (may this user use the assistant now, with which account, key and model; `ReasonCode` 0 Ok, 1 NoAccount, 2 Disabled, 3 UserNotAllowed, 4 NoKey, 5 KeyInvalid, 6 NoModel; **7 NoBudget is retired and never reused**) and `usp_Access_ResolveAccount` (the same chain for one account with no user check, for the staff "Send Test Message"). |
| `016_AIAssistant_Chat_Usage_Manage.sql` | `usp_Chat_Manage` (1 start, 2 add a message with `@ChoicesJson` or `@ExtrasJson`, 3 reserved, 4 last messages, 5 list; a conversation belongs to the account it was started on; 6 model calls today, 7 FAQ answers today, 8 the models the user can pick) and `usp_Usage_Manage` (1 record one call, 2 and 3 reserved, 4 get one, 5 list, 6 summary with FAQ savings and cache hit ratio). **Since 2026-12-14 `usp_Chat_Manage` also takes `@MessageId`, `@Rating` and `@Search` and has ActionIds 9 rename the user's own chat, 10 archive it (`IsDeleted`, the text stays until retention), 11 save the thumbs (0 deletes the row; each returns `Affected`); ActionId 4 returns `Rating` (the user's own feedback, LEFT JOIN) and ActionId 5 leaves archived chats out and filters by `@Search` (part of the title).** |
| `017_AIAssistant_Knowledge_Manage.sql` | `usp_Knowledge_RenderPacks`, `usp_Knowledge_Manage` (18 ActionIds: 1 create a Draft, 2 bulk upsert pages by JSON, 3 reserved, 4 endpoints, 5 terms, 6 render packs, 7 diff against Published, 8 publish, 9 to 11, 13 and 14 the version, page, glossary and diff reads, 12 discard a Draft, 15 Draft copy, 16 one page, 17 and 18 staff edits) and `usp_Knowledge_Freshness` (1 summary per portal, 2 findings: uncovered, orphaned, thin). |
| `018_AIAssistant_Guardrail_Manage.sql` | `usp_Guardrail_Manage` (1 add, 2 update, 3 reserved, 4 get one, 5 list, 6 activate or deactivate, 7 render the rules pack, 8 history), then the two staff example rules `PORTAL_ONLY_DIOCESE` and `PORTAL_ONLY_PARISH` added through ActionId 1. |
| `019_AIAssistant_Faq_Manage.sql` | `usp_Faq_Manage` (1 add a Draft, 2 update, 3 reserved, 4 get one, 5 list, 6 set status, 7 record one answer from the FAQ), `usp_Faq_Lookup` (1 exact match, 2 keyword candidates, 3 the Active entry by id), `usp_QuestionStat_Manage` (1 record, 2 dismiss or restore, 3 reserved, 4 get one, 5 list, 6 promote to a Draft entry). |
| `020_AIAssistant_Admin_Support.sql` | `usp_SettingOverride_Manage` (1 list, 2 save a set, 3 reset one, 4 reset all), `usp_Retention_Manage` (daily job: 1 chat text and old pending proposals (and, since 2026-12-14, the `MessageFeedback` of the old messages first), 2 old history rows, 3 reserved, 4 question samples, 5 unedited promoted Draft entries, 6 single-ask question rows) and `usp_StaffAccess_Check(@UserId, @FeatureId)` (the right of an Acutis staff user, read fresh from the Acutis rights tables). |
| `021_AIAssistant_DataTool_Core.sql` | `usp_DataToolAudit_Manage` and `usp_DataTool_Rights`: what every data tool shares. |
| `022_AIAssistant_DataTool_Diocese.sql` | The six read-only Diocese data tools (`usp_DataTool_Diocese...`), scope forced to the signed-in diocese. |
| `023_AIAssistant_DataTool_Parish.sql` | The nine read-only Parish data tools (`usp_DataTool_Parish...`), scope forced to the signed-in parish; since 2026-12-14 two more: `usp_DataTool_ParishGetFamilyStatistics` (right: Parish feature 73) and `usp_DataTool_ParishGetMemberStatistics` (feature 74), counts only, no name and no date of birth. |
| `024_AIAssistant_PendingAction_Manage.sql` | `usp_PendingAction_Manage` (1 create, 2 get one, 3 approve claim, 4 complete, 5 reject, 6 expire sweep, 7 list of a conversation) and `usp_Action_Rights` (the Read/Write right for a proposed change). |
| `025_AIAssistant_Menu.sql` | The Acutis menu in `ParishAcutis.ModuleFeature`, ids 19 to 22 and 24 to 28 (AI Providers & Models is **28**: id 23 belongs to Institutions, and an old AI row on 23 is moved to 28 with its rights), in one transaction with a guard (a different route on one of those ids, or another title on the group 19, stops the script with "already hold another menu", lists the rows that hold the ids and changes nothing; a row that already has the AI route gets the title, icon, parent and sort order of this script): 19 AI Integration (group), 20 AI Customers `/ai-customers`, 21 AI Usage `/ai-usage`, 22 AI Keys `/ai-keys`, 23 AI Providers & Models `/ai-providers`, 24 AI Knowledge `/ai-knowledge`, 25 AI Rules `/ai-rules`, 26 AI FAQ `/ai-faq` (Top Questions `/ai-questions` is part of it), 27 AI Settings `/ai-settings`. Read/Write for role 1 only. |
| `026_AIAssistant_Retire.sql` | Drops what only an older database still holds: `usp_ModelPrice_Manage`, `ModelPrice` (only while it has no row, else `THROW 50010`), `fn_AccountModel_Allowed` and `Message`. Does nothing on a database built from 001 to 025. |
| `027_AIAssistant_Tenant_Default.sql` | Script 027 (2026-12-15, owner request): every live **Active Customer** diocese (TenantType 1, `dbo.Diocese.CustomersType` 1) and Active Customer parish (TenantType 2, `dbo.Parish.CustomersType` 1; Non-Customers 2, Former Customers 3 and Temporarily Closed 4 load nothing) that has no account gets one, **active by default** (`IsEnabled` 1, `AllowAllUsers` 1, language auto, no key and no chosen model; `CreatedBy` -1 marks a script-made row, with a "Created" event and an audit row each); an existing account is never touched, and staff change or stop a default account on the AI Customers page (`IsEnabled` 0; never deleted). A default customer still needs a platform key linked to it before the chat can answer. A diocese or parish created or changed to Active Customers later has no account until 027 is run again (it adds only the missing ones; `-Mode Verify` fails while any is missing; a customer that stops being active keeps its account and staff stop it on the AI Customers page). **Script 028** takes back the accounts the first version of 027 loaded for non-active customers (only a script-made, never-edited, unused account; a "Delete" audit row each; a database that never ran the first version removes nothing). Applied to the shared development database on 2026-12-15 (11 dioceses and 1,729 parishes: 1,740 accounts, all active; 16,823 non-active ones removed by 028); NOT applied to Pilot, Staging or Live. |
| `029_AIAssistant_SecurityEvent.sql` | The AI Security report (2026-12-15; scripts 029 and 030 are written and tested on two local scratch databases only; the owner applies them): table `SecurityEvent` (a chat request the rules refused as a forbidden attempt: `Id` bigint, `OccurredAt` UTC, `Portal` diocese or parish, `TenantType`, `DioceseId`, `ParishId`, `AccountId`, `UserId`, `RoleId`, `Category` 1 to 10, `Severity` 1 to 3, `MessageExcerpt` up to 300 characters (empty when the message held a secret), `IsReviewed`, `ReviewedBy`, `ReviewedAt`, `ReviewNote`; indexes `IX_SecurityEvent_OccurredAt`, `IX_SecurityEvent_User`, `IX_SecurityEvent_Unreviewed`, `IX_SecurityEvent_AccountId`), the insert-only setting `SecurityEventRetentionDays` (730), `usp_SecurityEvent_Manage` (1 add, with no second row for the same user, category and text within a minute; 2 list, page then total; 3 summary, three result sets; 4 review or reopen; 5 and 6 unused) and `usp_Retention_Manage` re-created with **ActionId 7** (delete the events older than the setting, clamped 30 to 3650, in batches; ActionIds 1 to 6 as in 020). |
| `030_AIAssistant_Menu_Security.sql` | The Acutis menu row **29 AI Security** `/ai-security` (icon `ShieldCheck`, child of group 19, sort order 9, Read/Write for role 1 only; the same collision guard as 025; the group 19 must exist). `AIAssistantFeature.Security` = 29. |
| `031_AIAssistant_Feedback_Learning.sql` | Feedback-driven learning (2026-12-15; scripts 031 to 033 are written and tested on local scratch databases only; the owner applies them): the thumbs (`MessageFeedback`, one rating per user per answer) now feed the question statistics. New columns: `QuestionStat.ThumbsUpCount`, `ThumbsDownCount`, `HasFeedback` (a real bit, because a filtered index cannot use OR), `FaqEntry.ThumbsUpCount`, `ThumbsDownCount`, `FeedbackFlaggedAt`, and on the ASSISTANT `ConversationMessage` rows `RoutePath`, `FaqEntryId` (foreign key to `FaqEntry`) and `QuestionTracked` (the link from an answer to the FAQ entry or the question statistic it came from; chat text never goes into `QuestionStat`); checks `CK_QuestionStat_Thumbs`, `CK_FaqEntry_Thumbs` (no negative counter); indexes `IX_QuestionStat_ThumbsUp`, `IX_QuestionStat_Feedback` (filtered, `HasFeedback = 1`), `IX_FaqEntry_FeedbackFlagged`. Re-creates `usp_Chat_Manage` (ActionId 2 stores the link for an assistant message, 11 also returns the previous rating, new 13 reads the question behind a rated answer for its owner) and `usp_QuestionStat_Manage` (4 and 5 return the thumbs counters, new 7 records one rating: moves the counters by the difference between the previous and the new rating, never creates a row, never goes below 0, and on a thumbs down of an Active FAQ entry moves it to Needs Review (Status 3) with `FeedbackFlaggedAt`; an entry is never retired by a rating). Depends on 009, 016 and 019. |
| `032_AIAssistant_Report_Procedures.sql` | The two report procedures (2026-12-15): index `IX_MessageFeedback_CreatedAt`, `usp_CustomerReport_Manage` (ActionId 1: one row per matching AI customer account with its usage in a date range, the thumbs of the range, the key state and the last use; three result sets: the page (22 columns), the total count and the totals row of ALL matching accounts; filters kind, enabled, usage 1 with usage or 2 without, name prefix; sort whitelist CustomerName, IsEnabled, Requests, WeightedTokens (default, highest first), LastUsedAt; `@DateFrom` inclusive and `@DateTo` exclusive, both required, `THROW 50002` otherwise) and `usp_Feedback_Manage` (1 summary: totals row and the thumbs per portal; 2 the ratings, a page of 11 columns then the total, never the chat text; 3 the questions the thumbs touched, a page of 12 columns then the total, only rows with `HasFeedback = 1`, status 1 Learned, 2 Blocked, 3 Waiting). The plan check at 18,000 accounts and 200,000 requests is `../../Tests/Database/AIAssistant/phase-14-reports/db-plan-reports.sql` (rolled back). Depends on 005, 006, 009, 029 and 031. |
| `033_AIAssistant_Menu_Reports.sql` | The Acutis menu rows **30 AI Customer Report** `/ai-customer-report` (icon `UsersRound`, sort order 10) and **31 AI Feedback** `/ai-feedback` (icon `Activity`, sort order 11), children of group 19, Read/Write for role 1 only; the same collision guard as 030. `AIAssistantFeature.CustomerReport` = 30 and `AIAssistantFeature.Feedback` = 31. |

## What the rebuild removed (2026-12-14)

| Object | Why |
|---|---|
| Table `AIAssistant.Message` (14 seeded English and Spanish texts) | No procedure and no service reads it; the API keeps its own texts in `AIChatMessageCatalog`. |
| Function `AIAssistant.fn_AccountModel_Allowed` | No dependent since the keys redesign; `fn_AccountModel_AllowedAll` replaces it. |
| Table `ModelPrice` and `usp_ModelPrice_Manage` | Already dropped by old script 081 (prices removed 2026-12-09); the baseline never creates them and 026 drops them on an older database. |
| Old scripts 047 (data migration of `PlatformCredentialId` into link rows), 070 and 072 (stored data), 073 to 082 as separate steps, and the empty numbers 059 to 069 | Folded in or not needed on a database built from the baseline; the shared development database is already migrated. |

## Open items (found by the audit, not changed because each needs more than SQL)

- **`AssistantRequest.Cost`** is stored NULL (0 for FAQ answers) and read by no procedure. `usp_Faq_Manage` ActionId 7 still inserts it and three harnesses insert it: removing it is a procedure-body edit plus harness edits (a new script 027).
- **`TenantAiAccount.KeyMode`, `PlatformCredentialId`, `FallbackToPlatform`, `ApplyToChildParishes`** are retired in behaviour but still read and written by `usp_TenantAccount_Manage` and `usp_CustomerKey_Add` and carried in the C# DTOs and Results (`AICustomerDTO`, `AICustomerResult`) and the frontend. Removing them is a backend, frontend and database change together.
- Unused ActionIds inside `usp_TokenBudget_Manage` (1, 2, 4, 5: no controller calls them since 2026-12-09) could be retired.
- The stale harness assertions listed under "State".

## Knowledge pack format (version 1)

One page = one text, lines separated by a line feed, fields by `|` (catalog text never holds `|` or a line break: the upsert replaces them). Only the pack of the CURRENT page and the rules pack are sent to the model; both are stable text, so the model provider can cache them.

```
P|route|title|title_es|menu path|purpose                  page (route is - for a module)
F|label|type|r or o|max length|sensitivity 0-3|pattern     field (sensitivity 0 none, 1 personal, 2 sensitive, 3 restricted)
A|code|title|verb|R or W|risk 0-2|flags|METHOD route|note  action (flags C confirm, D destructive, - none)
X|scope|kind|extensions|max MB|r or o|max files            file rule (scope * = the page, else an action code)
L|related route|related title                              related page
R|L or S|CODE|effect|subject|when|instruction             one guardrail rule (rules pack only; L locked, S staff)
```

A real pack rendered by `usp_Knowledge_Manage` (invented sample page, 577 characters, about 145 tokens):

```
P|/sample-registry|Sample Registry|Registro de Muestra|Sample Module|Lists and maintains the sample records of the diocese.
F|Record Name|Text|r|100|0
F|Contact Email|Email|o|200|1|email
F|Private Notes|Text|o|2000|3
A|add|Add Record|create|W|1|C|POST /api/v1/Sample/SaveSample|Creates a sample record.
A|view|View Record|read|R|0|-|GET /api/v1/Sample/GetSample
A|deactivate|Deactivate Record|delete|W|2|C|POST /api/v1/Sample/DeactivateSample|Deactivates the record; it is never removed permanently.
X|*|logo|jpg,png|2|o|1
X|add|document|pdf|10|r|2
L|/sample-other|Sample Other
```

The rules pack of the seeded baseline (9 rules, about 255 tokens, plus a legend of about 120 tokens returned beside it):

```
R|L|ALLOWED_USER_ONLY|refuse|account|-|Work only for an allowed user of an enabled account.
R|L|CATALOG_ONLY|deny|catalog|-|Do only what the published catalog of the current page lists.
R|L|CONFIRM_BEFORE_CHANGE|confirm|action|change|Before any change say exactly what will change and wait for an explicit yes.
R|L|NO_PERMANENT_DELETE|deny|action|destructive|Never delete a record permanently. Only deactivate it.
...
```

Catalog lifecycle: `usp_Knowledge_Manage` 1 creates a Draft for a portal, 2/4/5 fill it (an extractor sends JSON, any order), 7 diffs it against the Published version by per-page `ContentHash`, 8 publishes it in one transaction (the previous Published version is archived), 12 discards a Draft. Nothing is ever deleted: versions are kept. The extractor, the review screens and the drift check are described in `Doc/Backend/AIKnowledgeExtractor.md`.

## Earlier script numbers (old history 001 to 082 to the files of this set)

Comments inside the files, the harness names, `Doc/` and older notes cite the old numbers. Each old script is listed with the file that holds its content now.

| Old script | Now in |
|---|---|
| 001 | 001 (the `Message` table is dropped by 026) |
| 002 | 002 (`ModelPrice` is dropped by 026) |
| 003, 004, 005, 006 | 003, 004, 005, 006 |
| 007, 008 | 012 |
| 009 | 013 |
| 010 | 014 |
| 011 | 015 |
| 012 | 016 |
| 013 | 025 |
| 014 | 020 |
| 015 | 013 |
| 016 | 007 |
| 017 | 017 |
| 018 | 008 (tables, triggers, seed) and 018 (procedure) |
| 019 | 016 |
| 020 | 013 |
| 021, 022 | 011 (and the index in 002) |
| 023 | 026 (dropped) |
| 024 | 011 |
| 025 | 020 (and the indexes in 006) |
| 026 | 015 |
| 027 | 025 |
| 028 | 017 |
| 029 | 009 (and the columns in 006) |
| 030 | 025 |
| 031, 032 | 019 |
| 033 | 020 |
| 034 | 017 |
| 035, 036 | 016 (and the indexes in 006) |
| 037 | 020 (the setting in 001, the index in 009) |
| 038 | 009 |
| 039 | 002 |
| 040 | 011 |
| 041 | 002 and 011 |
| 042 | 004 (the function is dropped by 026) |
| 043 | 012 |
| 044 | 015 |
| 045 | 016 |
| 046 | 004 and 013 |
| 047 | 004 (the data migration is not kept) |
| 048 | 010 |
| 049 | 015 |
| 050 | 013 |
| 051 | 010 and 012 |
| 052 | 016 and 011 |
| 053 | 013, 010 and an index in 006 |
| 054 | 014, 015 and 012 |
| 055 | 012 |
| 056 | 016 and 011 |
| 057 | 016 |
| 058 | 012 |
| 070 | 017 and 018 |
| 071 | 013 |
| 072 | 002 |
| 073 | 020, 001 and 025 |
| 074 | 013 |
| 075 | 021, 010 and 006 |
| 076 | 022 |
| 077 | 023 |
| 078 | 024 and 006 |
| 079 | 020 |
| 080 | 016 and 006 |
| 081 | 026 |
| 082 | 016 and 006 |

Design source (outside the repository): `D:\Project\OptionC_AIChatbotKit\CATHOLIC-CONNECT-AI-DESIGN.md`. Service notes: `.claude/architecture/AIAssistant/database.md`.
