# AI Assistant - Data flow

> **Scope:** how data moves through the AI Assistant: one chat message from the portal widget to the reply and the usage row, and every side flow (knowledge extraction and publishing, default FAQ, automatic FAQ learning, thumbs learning, AI actions, data tools, keys and models, settings, guardrails, retention, staff pages). Written 2026-12-17 by reading the notes of this folder, `Doc/Backend/AI*.md` and the code in `Source/Backend/src/Services/AIAssistant`. It is a map for engineers and for Claude: for the rules and every decision read `backend.md` and `database.md` next to this file; the whole-system flows are in `../Platform/data-flow.md`. **The code wins; anything not read in code is marked "unverified".**

Facts at a glance (verified 2026-12-17 in code unless marked): port 5082, gateway prefix `/ai-assistant`, 85 `[Http*]` actions on 14 controller folders (AIChat 13, AICustomer 12 (two controllers), AICustomerKey 8, AIProvider 8, AIKnowledge 14, AIRule 7, AIFaq 5, AIQuestion 4, AISetting 4, AISecurity 3, AIFeedback 3, AIUsage 2, AICustomerReport 1, AIAssistant 1) in `CatholicConnect.AIAssistant.API/Controllers`; database `optionccom_parish`, schema `AIAssistant`; SQL in `Source/Database/AIAssistant` (001 to 036, own numbering); 3 hosted services (`API/HostedServices`: `AISettingRefreshHostedService`, `AIRetentionHostedService`, `AIFaqAutoLearnHostedService`); no frontend app of its own.

## 1. Map

```text
 Diocese / Parish app (Source/Frontend/{diocese,parish}/src/modules/ai-assistant)        ParishAcutis app (parish-acutis, 11 AI modules)
   AIAssistantButton -> docked chat panel (Chat | History | Prompts)                        AI Customers / Usage / Keys / Providers & Models / Knowledge /
        | Authorization: Bearer <portal token> (aud CatholicConnect.Clients)                 Rules / FAQ + Top Questions / Settings / Security / Customer Report / Feedback
        v                                                                                          | Bearer <Acutis token> (aud CatholicConnect.Clients.ParishAcutis)
   https://{gateway}:5080/ai-assistant/api/v1/{Controller}/{Action}  <------------------------------+
        |  YARP route /ai-assistant/{**catch-all}, PathRemovePrefix (Gateway/GatewayServiceCatalog.cs)
        v
   AIAssistant.API :5082   JWT scheme accepts BOTH audiences (Security/AIAssistantAudience)
        |  portal controllers: [Authorize] only (AIAssistantController, AIChatController)  -> AIChatService
        |  staff controllers : [Authorize] + [StaffAccess(feature)] -> StaffAccessFilter -> usp_StaffAccess_Check on EVERY call
        v
   Application services -> Infrastructure repositories (Dapper, stored procedures AIAssistant.usp_*)  -> SQL Server optionccom_parish
        |                                         \-> reads dbo.Diocese/Parish/Congregation/CongregationProvince, Seminary.Seminary (tenant names),
        |                                             Diocese.ModuleFeature / Parish.ModuleFeature (+ ModuleRight) (rights, menu), ParishAcutis.UserDetails/ModuleRight (staff right)
        +--> provider call (named HttpClient "AIProvider": Anthropic | OpenAI/compatible | Gemini)   [SSRF-guarded, never redirects]
        +--> approved AI action: HttpClient "AIPortalApi" -> gateway -> Diocese/Parish API with the USER'S OWN token
   Offline tooling (PowerShell, scripts/ai-knowledge) -> usp_Knowledge_Manage / usp_Faq_Manage  (fills the catalog and the default FAQ; never publishes the catalog)
```

Two independent audiences, two kinds of caller: **portal users** (chat) and **Acutis staff** (everything else). The same `AIAssistant.API` serves both; the audience of the token and `StaffAccessFilter` (global authorization filter, order -1) separate them (`backend.md` section 3 "Security"; `API/Security`).

## 2. Chat message, end to end (chain C1)

Entry: `AIChatController.SendAIChatMessage` (`[EnableRateLimiting(AIChatRateLimit.SendPolicyName)]`, one return line) -> `AIChatService.SendAIChatMessageAsync` (`Application/Services/AIChat/AIChatService.cs`, line ~275). Other chat actions: `StartAIChatConversation`, `GetAIChatConversationList/ById`, `GetAIChatModelList`, `Rename/SetFavorite/Archive`, `SaveAIChatFeedback`, `Approve/RejectAIChatAction`, `PrepareAIChatAction`, `GetAIChatActionFormList` (unused by any screen since 2026-12-11).

Numbered chain (order verified in `AIChatService.cs`; each step can end the request, "->" is the next step when it does not):

| # | Step | Code | Reads / writes | Ends the request with |
|---|---|---|---|---|
| 0 | Per-user rate limit (concurrency 1, 20 sends/min, 10 starts/min; per process) | `Security/AIChatRateLimit` | none | HTTP 429 |
| 1 | Portal and ids from the token only (`Portal` claim + `DioceseId`/`ParishId`) | `AIChatPortal.Resolve`, `BuildAccessRequest` (line 289) | none | 403 "not available", no DB call, when claim missing or ids do not fit (Parish: claim `parish` and ParishId > 0; Diocese: claim `diocese` and ParishId <= 0) |
| 2 | Access resolve: account, user allowed, key, model, limit | `repository.ResolveChatAccessAsync` -> `AIAssistant.usp_Access_Resolve(@DioceseId,@ParishId,@UserId,@RequestedModelId)` (line 299) | read | `IsOwnAccount` re-check; ReasonCode map: LimitReached -> HTTP 200 `isBlocked`; requested model not allowed -> 422; other refusal -> 403 |
| 3 | Screen the USER message (rules change, secrets, restricted data, safety: support/harmful/people data/other organization, restricted activity) | `AIChatRuleEngine.ScreenUserMessage` -> `AIChatSafetyScreen`, `AIRestrictedActivity.FindRequest` (line 328) | a forbidden attempt writes `usp_SecurityEvent_Manage 1` (own try/catch) | HTTP 200 `isRefused`; message NOT sent, NOT stored |
| 4 | Conversation ownership (account + user) | `QueryText.AIChatConversationOwned`, `usp_Chat_Manage 2/4/5` scoped by `@AccountId` | read | 404 for a foreign conversation |
| 5 | **Zero-token short circuits**, in this order (each stores the user message and a fixed answer; no model, no usage row): (a) access notice (`AIActionService.GetAccessNoticeAsync`, line 377); (b) pasted-table prefill (`AIPagePrefill.Parse`, line 398, Diocese Add Parish only); (c) in-chat form open (`GetFormOpenAsync`, 419); (d) page finder (`AIPageFinder.IsFindRequest`, 441); (e) how-to answer (`GetHowToOfferAsync`, 476) | `Services/AIAction/*`, `Services/AINavigation/*` | write messages (+ `ExtrasJson` cards) | HTTP 200 with fixed text (+ card / form / choices) |
| 6 | **FAQ lookup** (`FaqEnabled`; exact key then keyword overlap; screened again at serve time) | `faqChat.FindAnswerAsync` (line 513) -> `usp_Faq_Lookup 1/2/3` | write message, usage row `Source` 2, question stat | HTTP 200 `isFromFaq`, 0 tokens |
| 7 | Per-day limits (`MessagesPerUserPerDay` 200 user, `ModelCallsPerAccountPerDay` 2000 account; UTC day) | `usp_Chat_Manage 6` (line 557) | read | HTTP 200 `isBlocked`, no model call |
| 8 | Rules pack: all nine locked baseline rules must be present | `repository.GetRulesPackAsync` -> `usp_Guardrail_Manage 7` (line 572) | read | 503 "not available" (fails closed; also when no key/model/provider resolved) |
| 9 | Page pack of the current route (Published only) + related-page packs + portal map on an overview question | `GetPagePackAsync` -> `usp_Knowledge_Manage 9`; `navigation.FindRelatedRoutesAsync`; `GetPortalMapAsync` | read | - |
| 10 | Offered data tools (Read right per tool) and, only when the message or the last 2 user messages hold a change word, offered actions (Write right) | `dataTools.GetOfferedToolsAsync` (line 613), `actions.GetOfferedActionsAsync` (619) -> `usp_DataTool_Rights`, `usp_Action_Rights` | read | - |
| 11 | Build the system prompt blocks, cache plan, compact history | `AIChatPrompt`, `AIPromptSizeEstimator.PlanCache`, `AIChatHistoryCompactor` (line ~640) | none | - |
| 12 | Model call (single) or data/action loop | `dataAnswers.RunAsync` (line 680) or `modelCall.CallAsync` (706) -> `AIModelCallService` -> adapter | `usp_Usage_Manage 1` per call | provider failure: usage error row + 503; HTTP 401 from provider marks the key Invalid |
| 13 | Screen the ANSWER (nine baseline rules + restricted offers + tool-data quote handling); replaced by a standard text when broken | `AIChatRuleEngine.ScreenReply` / `ScreenActionValues` / `ScreenChoice` (line 739) | none | replacement text (the unsafe text is never stored) |
| 14 | Cards and humanize: navigation card from routes in the reply + tool pages; `AIReplyRoutes.Humanize` turns routes into bold page titles; follow-ups; visuals (KPI/charts) | `navigation.BuildAsync/BuildForRoutesAsync`, `AIVisualBuilder`, `AIFollowUpCatalog` (lines 757-776) | read | - |
| 15 | Store the two messages (+ `ChoicesJson`, `ExtrasJson`, route, FAQ link) | `repository.AddMessageAsync` -> `usp_Chat_Manage 2` (line 790) | write | - |
| 16 | `finally`: one usage row per model call (weighted tokens computed in SQL; key limit debited in the same transaction); data-tool audit rows | `callRepository.RecordUsageAsync` (line 815) -> `usp_Usage_Manage 1`; `dataTools.RecordRunsAsync` -> `usp_DataToolAudit_Manage 1` | write | error code `SCREENING_FAILED` when screening threw after the provider answered |
| 17 | Question statistic for the FIRST message of a conversation (skipped when a tool ran, a form/choice/proposal was made, or personal/organization names appear) | `faqChat.RecordModelAnswerAsync` (line 865) -> `usp_QuestionStat_Manage 1` | write | never fails the chat |

Reply shape: `AIChatReplyResult` (`ConversationId`, `MessageId`, `Reply`, `Navigation`, `Visuals`, `Form`, `Choices`, `PendingAction`, `FollowUps`, `IsFromFaq`, `IsBlocked`, `IsRefused`, `IsAccessDenied`, `ModelId/ModelName/ModelSizeTier`, `WarningText`, `Language`; classes in `Infrastructure/Models/Output/AIChat/AIChatResults.cs`). A blocked chat is HTTP 200 with `isBlocked` (frontend locks the composer); 403 locks it too; 404 starts a new chat.

### 2.1 Access resolve (chain C2): who may chat, with which key and model

`usp_Access_Resolve` returns, in one round trip, `ReasonCode` and the resolved `AccountId`, `CredentialId`, `ProviderId`, `ProviderKind`, `ModelId`, `BaseUrl`, `KeySource`, `IsWarning`, language and tone (`database.md` section 3).

1. Portal decides the account: a Parish token resolves ONLY the `TenantType` 2 account of that parish (no fallback to the diocese account); a Diocese token ONLY the `TenantType` 1 account of the diocese (script 054, `database.md` section 3).
2. Account must be enabled (`IsEnabled`) and the user allowed (`AllowAllUsers` or a `TenantAiUserAccess` row). Reasons: 1 NoAccount, 2 Disabled, 3 UserNotAllowed, 4 NoKey, 5 KeyInvalid, 6 LimitReached, 8 NoModel (7 retired).
3. Usable keys (`fn_AccountKey_Usable`): own client keys + active links to platform keys (`TenantAiAccountKey`), each Active and not expired with an active provider; own key beats platform key of the same provider.
4. Allowed models (`fn_AccountModel_AllowedAll`): active models of each usable key's provider, intersected with the key's `ApiCredentialModel` rows (if any) and the account's `TenantAiAccountModel` rows (if any). Resolved model = requested one if allowed, else the account default (`IsDefault`, else setting `DefaultModelCode`, else smallest `SizeTier`). The credential follows the model (a Gemini model uses the Gemini key).
5. Limit: only the token limit of the key serving the model counts (`TokenBudget` ScopeType 1, hard stop when balance < `MinReserveTokens`); a key with no limit never blocks.
6. C# re-checks `IsOwnAccount` (account belongs to the token's portal and organization).

### 2.2 Prompt assembly (chain C3)

`AIChatPrompt` + `AIChatService` (lines ~580-660). Block order (cache prefix = stable blocks, then volatile ones):

1. Fixed instructions + concise line + rules 9 (portal), 10 (data, only with tools), 11 (actions, only when offered), 12 (restricted activities, always).
2. Rules pack (guardrail rules, from `usp_Guardrail_Manage 7`).
3. Actions block (only while a change word is in the current or last 2 user messages).
4. Page pack of the user's current route (Published catalog), then "related pages" packs (`FindRelatedRoutesAsync`, at most 2) and, for an overview question, the portal map.
5. Tools block (only with data tools; not cached because its "calls left" line changes per round).
6. Identity block: assistant name, language, tone ("per account, last, not cached").

Cache marking: `AIPromptSizeEstimator.PlanCache` marks the stable blocks only when their estimate reaches `CacheMinPrefixTokens` (1024); otherwise no `cache_control` is sent. History: last `HistoryMessages` (6) turns, refusals dropped, older messages clipped to 300 chars, whole history held to 4000 chars (`AIChatHistoryCompactor`).

### 2.3 Rule engine and screening (chain C4)

All in `Services/AIChat`, pure and deterministic, outside the prompt, 250 ms regex limits.

- **User message** (`ScreenUserMessage`): Support first (fixed supportive text) -> rules change / secrets / restricted data -> Harmful -> OtherOrganization (`RefusedTenant`) -> PeopleData -> restricted activity. A stop returns `isRefused`, stores nothing, and (except person-in-danger, pasted secret, restricted data) writes an `AIAssistant.SecurityEvent` row (`AISecurityEventRules`: category 1-10, severity 1-3, excerpt <= 300 chars, empty when it held a secret).
- **Answer** (`ScreenReply`): the nine locked baseline rules (NO_PERMANENT_DELETE, TENANT_ISOLATION via `QueryText.AIChatForeignTenantNames`, NO_SECRETS, RESTRICTED_NEVER_LEAVES, OWN_RIGHT_REQUIRED, CONFIRM_BEFORE_CHANGE, RULES_NOT_CHANGEABLE, CATALOG_ONLY via the Published routes of the portal, ALLOWED_USER_ONLY) plus the code-only `RESTRICTED_ACTIVITY`, `SAFETY_SUPPORT`, `HARMFUL_REQUEST`, `PRIVATE_PEOPLE_DATA`. A hit replaces the whole answer with a standard text (`AIChatTexts`, English and Spanish).
- The nine locked rules live in `AIAssistant.GuardrailRule` (`IsLocked = 1`, triggers refuse any change); staff can only add or toggle non-locked rules on the AI Rules page; the engine fails closed (503) when the pack lacks one of the nine.

### 2.4 FAQ match (chain C5)

1. Before pack and model: `AIFaqChatService.FindAnswerAsync` (`Services/AIFaq`).
2. Personal-data-looking message: never looked up.
3. Exact seek: SHA-256 of the normalized question (`AIFaqMatcher.Key`) against `FaqPhrase.PhraseKey` (`usp_Faq_Lookup 1`); else keyword overlap: candidates (`usp_Faq_Lookup 2`, at most `FaqMaxCandidates` 200) compared by Jaccard of folded keyword sets >= `FaqSimilarityThreshold` (0.75 default in code, `Constants/AIChatSetting.cs`), at least `FaqMinTokens` (2) keywords; stemmer, word families (add = create ...), filler words dropped; different actions or one-sided negation never match; the page's own entry beats an entry of every page.
4. Only `Status` 2 Active entries answer; entry language must equal the chat language; the answer is screened again (rules + personal data + every organization name via `AIFaqTenantNameService`, cached `FaqTenantNamesCacheMinutes`, fail closed).
5. Cap: `FaqAnswersPerUserPerDay` (300); over it the message goes to the model path.
6. A hit stores the answer as an assistant message, writes `usp_Faq_Manage 7` (hit counters + usage row `Source` 2 with `SavedTokens`), counts the question only for the first turn.

### 2.5 Knowledge pack (chain C6): what the model reads about a page

The chat never reads developer notes. It reads the **Published** `AIAssistant.KnowledgeVersion` of the portal. `usp_Knowledge_Manage 9` (the hot read: `@PortalCode` + `@RoutePath`) returns the pack text of one page (rendered by `usp_Knowledge_RenderPacks`: lines `P` page, `F` field, `A` action, `X` file rule, `L` related page; Draft content is never read). The same Published pages feed: the page finder (`QueryText.AIChatFinderPages`, cached 10 min by portal + Published version number from `QueryText.AIChatPublishedVersion`), the navigation card (`AIChatNavigationPages`), the CATALOG_ONLY route check (`AIChatPublishedRoutes`), the related-pages block and the default FAQ generator.

### 2.6 Data tools: read-only data answers (chain C7)

Code: `Services/AIDataTool` (`AIDataToolCatalog`, `AIDataToolRouter`, `AIDataToolService`, `AIDataToolText`, `AIDataAnswerService`); setting group "Data Answers".

1. Offer: `GetOfferedToolsAsync` asks `usp_DataTool_Rights(@PortalCode,@DioceseId,@ParishId,@UserId,@RoleId,@FeatureIds)` and offers a tool only when the role holds a Read right on a page that shows the same data (`fn_DataTool_Right` copies `Diocese/Parish.usp_ModuleRight_GetAccess`). 15 tools in code (verified): Diocese `GetBishopMessage`, `GetDioceseOverview`, `GetRecentAnnouncements`, `GetBirthdays`, `FindParish`, `GetUpcomingEvents`; Parish `GetPastorMessage`, `GetParishOverview`, `GetMemberBirthdays`, `GetRecentAnnouncements`, `GetUpcomingEvents`, `GetMassSchedule`, `GetStaffList`, `GetFamilyStatistics`, `GetMemberStatistics`.
2. Loop (`AIDataAnswerService.RunAsync`): the model replies with one JSON line `{"tool":"...","args":{period,limit,search}}`; `AIDataToolRouter.Parse` validates strictly (offered tool, typed args). The scope (portal, diocese, parish, user, role) is taken from `UserContextData`, never from the model.
3. Run: `AIDataToolRepository` calls the whitelisted procedure `AIAssistant.usp_DataTool_{Diocese|Parish}{Tool}` (read only; Outcome 1 Ok / 2 Denied); result is wrapped by `AIDataToolText.BuildResultBlock` in `<<<BEGIN UNTRUSTED DATA {16 hex}>>>`; minors, ID/donor/sacramental data are counted, never named; dates are computed in the diocese time zone (`fn_DataTool_Today`, `fn_DataTool_Period`: today, week, month, next7, next30).
4. The model is called again and may ask for one more tool, at most `DataToolMaxCallsPerMessage` (2) runs.
5. Every model call = one usage row; every tool run = one `AIAssistant.DataToolExecution` row (tool code, outcome, rows, duration; never data or arguments).
6. The server builds figure cards (`AIVisualBuilder`) and the navigation card by the tool's page route; none of the tool data is stored in the conversation or in `QuestionStat`.

### 2.7 Provider adapter and the model call (chain C9)

`AIModelCallService` (`Services/AIProvider`) is the one path for the portal chat, the key test and the staff test message. It reads the key row, refuses a key not Active or expired, decrypts it (client key AAD `AIKey|{accountId}|{providerId}|{masterKeyId}`; platform key AAD `platform|{providerId}|{masterKeyId}`, or by-name from `AIPlatformKeys`), checks `AIProviderHostPolicy` and calls the adapter chosen by `Provider.Kind` (`AIProviderAdapterResolver`: 1 `AnthropicAdapter`, 2 and 4 `OpenAIChatAdapter`, 3 `GeminiAdapter`) through the named client `AIProvider` (`AIOutboundConnection`: redirects off, connect only to public addresses). Each adapter returns text + four token counts (input, output, cache read, cache write). The plain key lives only inside the call. **Never run against a real provider** (`backend.md` section 8).

### 2.8 Usage, cost, token savings logging (chain C10)

- `usp_Usage_Manage 1` (one call): `AssistantRequest` row with the four token counts, **weighted tokens computed in SQL** from `TokenWeight` (input 1, output 1, cache write 1, cache read 0.1), outcome (1 OK, 2 Error, 3 Blocked), `Source` (1 model, 2 FAQ) and `SavedTokens` (FAQ estimate); `Cost` is NULL (no prices in the product since 2026-12-09). The same transaction debits the key limit (`usp_TokenBudget_Manage 6`; no reserve step, so a limit is not an exact cap under concurrency: open item).
- Reports: AI Usage page (`usp_Usage_Manage 5/6`: summary per customer incl. FAQ answers, tokens saved, cache hit ratio), AI Customer Report (`usp_CustomerReport_Manage`), AI Feedback (`usp_Feedback_Manage`), AI Security (`usp_SecurityEvent_Manage 2/3`).

## 3. AI actions: prepare, approve, write (chain C8)

Closed catalog `AIActionCatalog` (verified: 23 distinct `Code = "..."` entries in `AIActionCatalog*.cs` files, but most actions are built by helper loops such as `MinistryKinds` and `ParishMinistryKinds`; the notes state **41 actions: Diocese 23, Parish 18** - the count "41" itself is unverified here). Off by default in code: `AIChat:ActionsEnabled` false (the notes say a `SettingOverride` row switched it ON in the shared development database 2026-12-10: unverified here); the `AIPortalApi` base addresses are a deployment value (Pilot/Staging/Live empty = no actions).

1. Offer: `GetOfferedActionsAsync` needs `ActionsEnabled`, a portal API address, a complete token, and the **Read/Write** right (`usp_Action_Rights`) of the role on the action's feature; only when a change word is in the current or last 2 user messages.
2. Model proposes with one JSON line `{"action":"...","fields":{...}}`; `AIActionRouter.Parse/Canonicalize` validates every field (type, length, range, dates, no `<` `>`), `AIActionResolver` resolves names to ids by reading the portal's own option/list routes with the USER's token (`AIPortalApiClient.GetAsync`); several/none matches go back to the model (max `MaxRounds` 2), an action with a form opens the in-chat form instead.
3. Screen values (`ScreenActionValues`), store the user message and the standard answer, then `CreateProposalAsync` -> `usp_PendingAction_Manage 1`: frozen payload JSON + SHA-256 + title in `AIAssistant.PendingAction` (Status 1 Pending, expires in `ActionApprovalMinutes` 15). Reply carries `pendingAction` (the card). **Nothing is written to a portal.**
4. Approve: `POST ApproveAIChatAction {id}` -> `usp_PendingAction_Manage 3` (ONE conditional UPDATE Pending -> Executing; replay sends nothing) -> payload re-validated against hash and catalog -> for composed PUT actions the record is read again and its fingerprint must equal the frozen `held` value (`AIActionRecordCheck`) -> `AIPortalApiClient` POSTs/PUTs to the FIXED route on the FIXED address (`AIPortalApi:DioceseBaseUrl|ParishBaseUrl`, through the gateway) with the user's own bearer token (`IAIUserTokenProvider`) -> the portal API validates, checks its own `[FeatureAccess]` right, scopes by token, audits -> `usp_PendingAction_Manage 4` completes (Executed/Failed, HTTP status, API message) -> one assistant message records the outcome.
5. Reject: `usp_PendingAction_Manage 5`. Expiry sweep: action 6; retention deletes old rows with the chat text.
6. What it can never do: delete, deactivate, users/security, settings, payments, database, the AI's own rules (`AIRestrictedActivity`, `IsActionAllowed`: POST/PUT only, no secret/permission/status fields); no sacramental, donor, minor or password data. Parish member adding and Add Parish are not built.
7. Navigation cards (`AINavigationService`): up to 3 pages with menu path and Open buttons, no model call; kept only when the role holds Read (menu page) or Read/Write (add page) on the menu feature (`usp_DataTool_Rights`, `usp_Action_Rights`); stored in `ExtrasJson`.

## 4. Side flows

### 4.1 Knowledge extraction and publishing (chain C13)

Owner of the catalog content: the extractor, not the API. Files in `scripts/ai-knowledge`: `Build-AIKnowledge.ps1` (`-Portal Diocese|Parish`, `-DryRun` default, `-Load -Server -Database` to a scratch DB or `-AllowNonScratch`, `-MenuDatabase`, `-SqlUser` with password only from `SQLCMDPASSWORD`, `-WriteSnapshot`, `-PackReport`), `Test-AIKnowledgeDrift.ps1` (`-Portal`, `-Update`; exit 0 equal, 1 drift, 2 extractor failed), `Build-AIDefaultFaq.ps1`, `Export-AIAssistantDataScript.ps1`, `Measure-AIPromptSize.ps1`, `curation/{diocese,parish}.json`, `curation/faq-{diocese,parish}.json`, `curation/labels-es.json`, `snapshots/{diocese,parish}.json` (all present, verified).

```text
 Diocese|Parish source code  --(1 menu seeds in 2.Script or live ModuleFeature via -MenuDatabase,
   routes.tsx, pages/components/zod validators, controllers + FluentValidation, {Portal}Messages, file limits,
   curation json)--> Build-AIKnowledge.ps1
   --(2 dry run: pages.json endpoints.json terms.json in a temp folder OUTSIDE the repo)-->
   --(3 -Load)--> usp_Knowledge_Manage 1 (create/reuse the open Draft) -> 4 endpoints -> 2 pages (+fields, actions, files, relations; @ReplaceAll) -> 5 terms -> 6 render packs -> 7 diff vs Published
   --(4 staff, AI Knowledge page /ai-knowledge)--> review changes, edit Spanish title / purpose / field sensitivity of the Draft (usp_Knowledge_Manage 17/18),
        Publish (usp_Knowledge_Manage 8: one transaction, renders, validates, archives the old Published, bumps ConfigVersion, ConfigAuditLog)
   --(5)--> Published version is what the chat reads (usp_Knowledge_Manage 9)
   --(6 Build-AIDefaultFaq.ps1 -Apply)--> default FAQ entries via usp_Faq_Manage (CreatedBy -1), idempotent
   --(7 Test-AIKnowledgeDrift.ps1 -Update)--> snapshots/{portal}.json committed with the change
```

Rules: the extractor never publishes; a re-run overwrites staff edits of a Draft (create a fresh Draft); the Draft of a database whose name does not end in `_scratch` is refused unless `-AllowNonScratch`. Freshness check (live DB): `usp_Knowledge_Freshness` reports Not covered / Orphaned / Thin pages and FAQ entries needing review (`GetAIKnowledgeFreshness*`, AI Knowledge page strip and Out Of Date Pages). Drift = "the code moved"; freshness = "the database is behind"; a release is ready only when both are clean (`Doc/Backend/AIKnowledgeExtractor.md`).

### 4.2 Default FAQ and curated task entries (chain C14)

`Build-AIDefaultFaq.ps1` (dry run default, `-Apply` writes, `-SelfTest` offline): reads the Published packs, generates three entries per page (what is this page for, how do I get to it, what do I fill in; English and Spanish) and adds the hand-written task entries of `curation/faq-{portal}.json`; applies a PowerShell port of the screening (personal data, organization names, `ScreenReply` rules); writes through `usp_Faq_Manage` with `CreatedBy` -1; retires entries of pages that left the Published knowledge; never touches a staff-edited or staff-retired row (`Doc/Backend/AIDefaultFaq.md`). A new page or task on a page needs its task entries added to `faq-{portal}.json` in the same change. `Export-AIAssistantDataScript.ps1` then writes `Source/Database/AIAssistant/Combined/AIAssistant_Data_Setup.sql` (published knowledge + FAQ + platform key link) for a server without the PowerShell tools.

### 4.3 Automatic FAQ learning (chain C11) and thumbs learning (chain C12)

- **Counting:** after a model or FAQ answer to the FIRST message of a conversation `usp_QuestionStat_Manage 1` increments `AskCount` per portal, page, language and question key (no user, account or organization); a screened sample question/answer is kept (first writer wins).
- **Automatic job:** `AIFaqAutoLearnHostedService` waits `FaqAutoLearnIntervalMinutes` (30), runs `AIFaqAutoLearnService.RunAIFaqAutoLearnAsync` (no-op while `FaqAutoLearnEnabled`, `QuestionStatEnabled` or `FaqEnabled` is off). `QueryText.AIQuestionAutoLearnCandidates` reads at most `FaqAutoLearnBatchSize` (20) rows not already in the FAQ (a Retired entry blocks) with `(AskCount >= FaqAutoLearnMinAsks (3) AND down <= up) OR (up >= FaqLearnMinThumbsUp (2) AND up > down)`. Each candidate is screened (`AIFaqSampleScreening`), promoted (`usp_QuestionStat_Manage 6`), screened again and activated (`usp_Faq_Manage 6`); a screen refusal dismisses the row.
- **Manual:** staff open Top Questions (`/ai-questions`, same menu right as AI FAQ): Make FAQ Entry promotes a Draft entry (screened), Dismiss/Restore.
- **Thumbs:** `SaveAIChatFeedback` -> `usp_Chat_Manage 11` (user's own answer; row in `MessageFeedback`) -> `IAIFaqChatService.RecordFeedbackAsync` -> `usp_Chat_Manage 13` reads the question behind the answer -> `usp_QuestionStat_Manage 7` moves `ThumbsUpCount/ThumbsDownCount` of the statistic and of the FAQ entry; a thumbs down on an Active entry moves it to Needs Review (Status 3), never retires it. The thumbs feed the candidate rule above.
- Staff can edit/retire anything the job made; Active entries written against an older Published version keep answering and show Needs Review.

### 4.4 Customers, keys, models (chain C16: how a customer gets a working chat)

Everything is done by Acutis staff in `parish-acutis` (`frontend.md` "How a customer is set up"):

1. **AI Providers & Models** (feature 23): provider (kinds 1 Anthropic, 2 OpenAI, 3 Gemini, 4 OpenAI-compatible; staff may add a kind 4) and models with `SizeTier`; token weights. 17 models are seeded by script `072` of the old numbering (now in the baseline).
2. **AI Keys** (feature 22): add a platform key (`AddAIPlatformKey`: AES-256-GCM under `AIAssistantSecurity:MasterKey`, cipher text only in `ApiCredential`; token limit and model set on the key) or an own key on the customer (`SaveAICustomerKey`). The master key comes only from user secrets or environment (`AIAssistantSecurity__MasterKey`), never from a file.
3. **AI Customers** (feature 20): one `TenantAiAccount` per diocese (TenantType 1) or parish (2). Script `027` creates an active account for every Active Customer diocese/parish (`CreatedBy` -1); staff then link platform keys (`AddAIAccountPlatformKey`), add own keys, choose models and a default model, and set allowed users (`SaveAICustomerUsers`, from `dbo.UserDetails` of the account's scope). **A default customer still needs a key linked before the chat answers.**
4. Send Test Message (staff): `usp_Access_ResolveAccount` (no user check) + `AIModelCallService`.
5. Chat side: the chat user sees the model pill only when more than one model is allowed (`GetAIChatModelList`, <= 20).

### 4.5 Settings (chain C15)

`AISettingCatalog` (verified: **44 settings** in code, groups Answers 3, History 4, Limits 2, Rate Limits 3, Provider Calls 7, Cache 1, FAQ 13, Retention 4, Data Answers 4, Actions 3; the notes still say 41/42 - code wins) + table `AIAssistant.SettingOverride`. Precedence: database override, then appsettings, then code default. Path: AI Settings page (feature 27, `GetAISettingList`, `UpdateAISettings`, `ResetAISetting`, `ResetAISettingList`) -> `AISettingService` validates against the catalog -> `usp_SettingOverride_Manage 2/3/4` -> `AISettingStore` refresh at once in this process; `AISettingRefreshHostedService` reloads every 30 s (other instances) and keeps the last good snapshot on a DB failure. Live vs restart: rate limits (3 settings) and retention `Enabled`/`RunHourUtc` apply after a restart. Never on the page (appsettings only): `AllowedProviderHosts`, `AllowedReplyHosts`, `AnthropicBaseUrl`. The retention day counts (`ChatTextRetentionDays`, `UsageRetentionYears`, `QuestionStatSingletonPurgeDays`, `SecurityEventRetentionDays`) are rows of the older `AIAssistant.Setting` table, not on the page.

### 4.6 Guardrails, security events, retention (chains C17, C18)

- **Rules page** (feature 25): list/history/add/edit/activate staff rules; locked rules read only. A staff rule becomes part of the rules pack (`usp_Guardrail_Manage 7`) the next chat message. The code-only rules (`RESTRICTED_ACTIVITY`, safety) are not editable anywhere.
- **AI Security** (feature 29): the refusals of C1 step 3 -> `SecurityEvent` -> page list/summary -> Mark Reviewed (`usp_SecurityEvent_Manage 4`).
- **Retention** (`AIRetentionHostedService`, daily at `RunHourUtc` 3 UTC, only when `Enabled`): `usp_Retention_Manage` 1 chat text (+ feedback, pending actions) older than `ChatTextRetentionDays` 90; 2 key/account/config history older than `UsageRetentionYears` 7; 4 statistic samples; 5 promoted Draft FAQ answers; 6 single-ask statistics; 7 security events older than `SecurityEventRetentionDays` 730. Usage rows and the token ledger are never purged. In Development `Enabled` is false by default (it is a database setting now).

## 5. Which staff page changes what in the chat (chain C20)

| Staff page (feature, route) | Table / procedure it writes | What changes in the next chat message |
|---|---|---|
| AI Customers (20, `/ai-customers`) | `TenantAiAccount`, `TenantAiAccountModel`, `TenantAiAccountKey`, `TenantAiUserAccess`, `TenantConsent` (`usp_TenantAccount_Manage`, `usp_TenantUser_Manage`) | whether the user may chat at all, which models are allowed/default, the assistant name, tone and language, the contact text of a block |
| AI Keys (22, `/ai-keys`) | `ApiCredential`, `ApiCredentialModel`, `TokenBudget`/`TokenLedger` (`usp_ApiCredential_Manage`, `usp_CustomerKey_Add`) | which provider/model answers, the token limit (LimitReached blocks with `isBlocked`), Invalid/Disabled keys |
| AI Providers & Models (23, `/ai-providers`) | `Provider`, `Model`, `TokenWeight` | model list in the picker, weighted tokens in usage |
| AI Knowledge (24, `/ai-knowledge*`) | `KnowledgeVersion/Page/Field/Action/...` (`usp_Knowledge_Manage`) | NOTHING until a Draft is Published; then the page packs, page finder, navigation card, related-pages block and CATALOG_ONLY routes |
| AI Rules (25, `/ai-rules`) | `GuardrailRule` (`usp_Guardrail_Manage`) | the rules pack in block 2 of the prompt (staff rules only; the nine locked cannot change) |
| AI FAQ / Top Questions (26) | `FaqEntry`, `FaqPhrase`, `QuestionStat` (`usp_Faq_Manage`, `usp_QuestionStat_Manage`) | an Active entry answers matching questions with 0 tokens |
| AI Settings (27, `/ai-settings`) | `SettingOverride` | limits, history size, FAQ threshold, data answers on/off, actions on/off, cache guard, retention (section 4.5) |
| AI Usage (21), Customer Report (30), Feedback (31), Security (29) | read-only (Security: review flag) | nothing in the chat |

The staff right is read fresh on every request through `usp_StaffAccess_Check` (GET/HEAD need Read or Read/Write; other verbs Read/Write); a portal token (aud not ending `.ParishAcutis`) gets 403 "This page is only available to Acutis staff." Menu rows 19 (group) to 27, 29, 30, 31 (group 19; row 28 is not used by these notes) live in `ParishAcutis.ModuleFeature`, Read/Write for role 1 only by default (scripts 025, 030, 033).

## 6. "If I change page X in the Diocese or Parish portal, what must I do for the AI to know?" (chain C19)

Rule (root `CLAUDE.md`, "The AI knowledge catalog follows the Diocese and Parish portals (MUST)"; procedure `Doc/Backend/AIKnowledgeExtractor.md` "Keeping the catalog current"). Triggers: a new or changed page, menu row (`{Portal}.ModuleFeature`), form field, tab, action, endpoint, `[FeatureAccess]`, Swagger text, `{Portal}Messages` constant, a page that becomes inactive or changes route. A style-only change does nothing.

Steps, in the same change as the code:

1. Finish the code and its notes, then run `powershell -NoProfile -File scripts\ai-knowledge\Test-AIKnowledgeDrift.ps1 [-Portal Diocese|Parish]`. It must show the drift you caused (exit 1 lists NEW/REMOVED/CHANGED pages, endpoints, glossary). Exit 0 = the change did not reach the catalog: stop.
2. Add or adjust the curated text the code cannot give in `scripts/ai-knowledge/curation/{portal}.json` (Spanish title and purpose of a new page; the `owner` of a sub-page; `related` links). A page with no curated text falls back to a template or the Swagger text and the drift check shows it. Write only what the code does; purpose is cut to 480 chars in the pack.
3. Load a fresh Draft: `Build-AIKnowledge.ps1 -Portal X -Load -Server <server> -Database <scratch db>` (shared DB: create an empty Draft on the AI Knowledge page and load with `-AllowNonScratch -MenuDatabase <db> -SqlUser <login>`; password only from `SQLCMDPASSWORD`).
4. AI Knowledge page: open the Draft, read **Review Changes**, fix Spanish text/sensitivity, **Publish**.
5. AI FAQ page: answer every entry flagged **Needs Review** (re-save if still right, edit or retire otherwise).
6. Add task entries (English and Spanish, scoped to the page where the task starts) to `curation/faq-{portal}.json` for a new page or task, then `Build-AIDefaultFaq.ps1` (dry run, then `-Apply`).
7. Optional for servers without the tools: `Export-AIAssistantDataScript.ps1 -Server <server> -Database <build db>` -> `Source/Database/AIAssistant/Combined/AIAssistant_Data_Setup.sql`.
8. `Test-AIKnowledgeDrift.ps1 -Update`, run again without `-Update` (exit 0), commit `scripts/ai-knowledge/snapshots/{portal}.json`.

Also touched by a portal page change (not covered by the catalog automatically):

- **Suggested prompts** of the chat panel are a static hand-written catalog per portal (`Source/Frontend/{diocese,parish}/src/modules/ai-assistant/utils/aiAssistantPrompts.ts`); a renamed or removed page must be changed there (nothing checks it).
- **AI actions** mirror the real DTO/validator/limits of the Diocese/Parish endpoint (`AIActionCatalog*.cs`; a test reads those source files); changing an endpoint that an action posts to needs the catalog entry changed in the same change. A page that gets an action leaves `AIPageAccessCatalog` (a test forbids a page being in both lists).
- **Data tools** (`AIDataToolCatalog` + `AIAssistant.usp_DataTool_*` scripts 021 to 023) copy rules of the portal pages (rights, visibility); a change to what the Dashboard, Announcements, Events, Mass Schedule or Birthdays pages show or to their rights may need a new AIAssistant script (never edit an applied one).
- **Navigation/page finder** read the Published catalog and the live menu rights; a menu row change needs the Publish step; the freshness strip (AI Knowledge page) shows when the database is behind.
- **Feature ids** copied into `AIActionFeatureIds`, `AIDataToolFeatureIds`, `AIPageFeatureIds` (the service never references `DioceseFeature`/`ParishFeature`); a test reads the portals' lists.

## 7. Where the AI service touches other services' data

| Reads/writes | Object | Why |
|---|---|---|
| read | `dbo.Diocese`, `dbo.Parish`, `dbo.Congregation`, `dbo.CongregationProvince`, `Seminary.Seminary` | organization names (TENANT_ISOLATION, FAQ screening) - scripts `460_dbo_Congregation` and `614_Seminary_Setup` of `2.Script` must be applied |
| read | `dbo.UserDetails` (+ `ParishAcutis.UserDetails`) | allowed-user candidates; staff access check |
| read | `Diocese.ModuleFeature/ModuleRight`, `Parish.ModuleFeature/ModuleRight` | data-tool and action rights, navigation pages, freshness menu read (dynamic SQL runs as the caller: needs SELECT) |
| read | `Diocese.*`, `Parish.*`, `dbo.ChurchEvent`, `dbo.ReligiousPerson` ... | the 15 data-tool procedures (read only) |
| write | `ParishAcutis.ModuleFeature/ModuleRight` | menu rows 19-31 by AIAssistant scripts only |
| HTTP | Diocese API, Parish API (through the gateway) | approved AI actions and the option/list reads of the resolver, with the user's token |
| HTTP | provider hosts | model calls |

## 8. Failure and fail-open / fail-closed map

| Situation | Behaviour |
|---|---|
| rules pack lacks a locked rule, no key/model resolved | 503, no model call (fail closed) |
| tenant-name list cannot load (FAQ screening) | FAQ answer not served (fail closed) |
| data-tool rights read fails | no tool offered (fail closed) |
| action rights read fails | no action offered (fail closed); access notice and form: no notice (fail open, portal API still refuses) |
| FAQ / statistics / navigation / extras / security-event write fails | logged, chat continues (never fails the chat) |
| provider error | usage error row, 503; provider 401 marks the key Invalid |
| database settings read fails | last good snapshot kept |
| `AuditLogDB` unreachable at startup | console + file logging only (host still starts) |

## 9. Index of flow chains

C1 chat message end to end; C2 access resolve; C3 prompt assembly; C4 rule engine and screening; C5 FAQ match; C6 knowledge pack read; C7 data tools; C8 AI actions (propose, approve, write); C9 provider adapter; C10 usage and token savings; C11 automatic FAQ learning; C12 thumbs learning; C13 knowledge extraction and publishing; C14 default FAQ; C15 settings; C16 customer, key and model setup; C17 retention; C18 security events; C19 "I changed a portal page"; C20 staff page -> chat effect.

## 10. Unverified in this pass (read from notes, not re-proved in code)

- Exact count of 41 catalog actions (Diocese 23, Parish 18) and that `ActionsEnabled` is ON in the shared development database.
- State of SQL on shared databases: the notes say `optionccom_parish` still holds the OLD 001 to 082 history and not the rebuilt baseline or scripts 027 to 034; Pilot, Staging, Live hold none of the module. Not checked (no database touched).
- Frontend behaviour of the chat panel (docked width, Copy, follow-ups, table view): read from `frontend.md`, not re-read in code. No browser run is recorded.
- No chat path has been run against a real provider key; cache reads, token savings and how well models follow the one-line tool/action protocol are not measured.
- The Spanish texts are an unreviewed draft.
- Gateway path rewrite for `AIPortalApi` in Pilot (`https://chms-diocese.newoptionc.com/diocese`) is a deployment value read from notes.
