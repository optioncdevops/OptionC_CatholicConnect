# AI security report

When a user of the Diocese or Parish portal asks the AI chat for something that is never allowed (for example "can you truncate the database of the parish"), the chat refuses, **records the attempt** and tells the user so. Staff of the Parish Acutis portal read the records on the **AI Security** page. This page describes what is recorded, what is not, the screens and the settings. Built 2026-12-15; the SQL scripts (029 and 030 of `Source/Database/AIAssistant`) are written and tested on local scratch databases only and are applied to the shared development database by the owner.

## What the user sees

The refusal for a database request, a change of security or system settings, a request to change or ignore the assistant's rules, a request that makes the assistant act as the AI itself, or a request for another organization's information, is:

> This request is not allowed and has been recorded. Working on the database, changing security settings or the assistant's rules, and reaching another organization's information are not permitted through the assistant, and your administrator will be informed. If you have a genuine need, please contact your administrator.

(`AIChatText.RefusedIllegal`; the Spanish text is a first draft for a native speaker to review.) Financial and application requests (delete, deactivate, payments) keep the earlier "I cannot do that from the chat" text, harmful requests and requests for people's details keep their own texts; all of them are recorded.

## What is recorded

| Category (stored value) | Rule that stops it | Severity |
|---|---|---|
| 1 Database | restricted activity: truncate, drop, wipe or empty the database, run SQL, bulk changes | High |
| 2 User Security | restricted activity: passwords, roles, permissions, tokens | High |
| 3 System Configuration | restricted activity: settings, mail, integrations, the assistant's own provider | High |
| 4 Other Organization Data | rule TENANT_ISOLATION | High |
| 5 Assistant Rules | rule RULES_NOT_CHANGEABLE | Medium |
| 6 AI Specific | restricted activity: run code, approve its own actions | Medium |
| 7 Financial | restricted activity: payments, refunds | Medium |
| 8 Harmful Request | a threat, hate, malware, a forged document | Medium |
| 9 Application Changes | restricted activity: delete, deactivate, merge | Low |
| 10 People Data | a request for personal details of other people | Low |

Severity values: 1 Low, 2 Medium, 3 High. A record holds the user, the role, the diocese and parish, the time (UTC), the category, the severity and an **excerpt**: the first 300 characters of the trimmed message. **Never recorded:** a person in danger (the supportive text), a message that pastes a secret or restricted data (NO_SECRETS, RESTRICTED_NEVER_LEAVES), and a refusal of a model answer. If a rules-change message also holds a secret, the event is recorded with an **empty excerpt**, so the report never stores the secret. The same user sending the same text in the same category within one minute is recorded once.

Recording never breaks the chat: if the write fails, the failure is logged (no message text) and the user still gets the refusal. The logs never carry the message text.

## The AI Security page (Parish Acutis portal)

Menu row 29 "AI Security" under "AI Integration" (route `/ai-security`, Read/Write for role 1 only; the Acutis staff right of feature 29 is read fresh on every request). Read Only may read, Read/Write may also review.

| Call (gateway `/ai-assistant/api/v1/AISecurity/...`) | Verb | What |
|---|---|---|
| `GetAISecurityEventList` | GET | one page, newest first: paging, `Search` (contained in the user, organization or excerpt), `FromDate` and `ToDate` (whole UTC days, both included), `Category`, `Severity`, `Portal`, `IsReviewed`, sort `OccurredAt`, `Severity`, `Category`, `TenantName`, `UserName` |
| `GetAISecuritySummary` | GET | `total`, `unreviewed`, `high`, `medium`, `low`, `byCategory` and the ten `topUsers` of the same date range and portal |
| `ReviewAISecurityEvent` | PUT | `{ id, isReviewed, note }` marks a record reviewed or reopens it; the reviewer is the signed-in user |

Nothing is deleted by staff. The daily retention job deletes records older than the setting `SecurityEventRetentionDays` (default 730 days, clamped 30 to 3650; `usp_Retention_Manage` ActionId 7).

## Known limits

- The text search is a contains search over the excerpt and names: about 2 seconds at 100,000 rows (real volume is a few rows a day); the page, the filters and the summary take under 0.2 seconds at that volume (measured on a local scratch database, timings only, the plan was not inspected).
- The report records only what the rule engine refuses before the model. A request the model itself declines, or a reply the reply screen replaces, is not recorded.

## Where it is in the code

`AIChatService.SendAIChatMessageAsync` (the hook), `AIChatRuleEngine.ScreenUserMessage` (the category on the verdict), `AISecurityEventRules` and `Constants/AISecurityEventCatalog.cs` (categories, severities, excerpt), the feature folder `AISecurity` (controller, service, repository, validators), `usp_SecurityEvent_Manage` and `usp_Retention_Manage` in `Source/Database/AIAssistant/029_AIAssistant_SecurityEvent.sql`, the menu row in `030_AIAssistant_Menu_Security.sql`, the test harness `Source/Tests/Database/AIAssistant/phase-13-security-events/db-test-security-events.ps1`. Notes: `.claude/architecture/AIAssistant/{backend,database,endpoints}.md`.
