| The assistant claims to have written something | The data tools never write; the rule engine still replaces such a claim (a change is only ever prepared as an approval card and saved by the portal after the user approves: `AIActions.md`).# AI data answers (the data tools of the portal chat)

> **Update 2026-12-10 (later):** the chat can now also PREPARE a create or add that the user approves on a card (off by default): `Doc/Backend/AIActions.md`. It reuses this loop and router style; the read tools below are unchanged and a data answer never writes.

> **Scope:** how the Diocese and Parish portal chat answers a question with DATA of the signed-in diocese or parish ("give me the Bishop's message", "who has a birthday this month"), read only, through a fixed set of tools; what it can and cannot read, how it is kept safe, what staff can switch, how to apply and test it. Built 2026-12-10 (phase 3 of `D:\Project\OptionC_AIChatbotKit\CATHOLIC-CONNECT-AI-DESIGN.md`). The service notes are `.claude/architecture/AIAssistant/{backend,database}.md`.

## 1. What changed for the user

Until now the chat only explained how a page works and named the page to open. With data answers on, a user whose role may read a page can also ask for what the page shows, and the assistant answers from the data, for **its own diocese or parish only**, the way the portal would show it. A user whose role cannot read the page gets "your role has no access to that information", never the data.

## 2. How an answer is made

1. The message goes through the same chain as before: sign-in token, access check, the screen of the user message, the FAQ (a matching FAQ entry still answers first, with no model call), the per-day limits, the rules pack and the page pack.
2. The service asks the database which pages the user's role may read (`AIAssistant.usp_DataTool_Rights`, the portal's own access rule read fresh), and offers **only the tools that those pages open**. No tool offered = the prompt is exactly the ordinary one.
3. **Router call.** The prompt lists the offered tools (name, one line, arguments) and the model either answers or replies with ONE strict JSON line, for example `{"tool":"GetBirthdays","args":{"period":"month"}}`. Nothing depends on the native function calling of a provider: it works with Anthropic, OpenAI, Gemini and OpenAI-compatible providers such as Grok.
4. The reply is read defensively (`AIDataToolRouter.Parse`): a code fence or text around the line is tolerated; a tool that is not offered, an unknown property or argument, a wrong type, a duplicate, more than one request, or junk is **never run** (the user sees "I could not look that information up right now").
5. The service runs the tool: a stored procedure that only reads, with the scope from the token, the Read right checked again, the rows capped, and a timeout.
6. **Answer call.** The result goes to the model as a clearly delimited block (`<<<BEGIN UNTRUSTED DATA {random token}>>>` ... `<<<END UNTRUSTED DATA {random token}>>>`) in a user turn, after the model's own request in canonical form. The model writes the final answer in the user's language. It may ask for one more tool, up to `DataToolMaxCallsPerMessage` (default 2).
7. The answer is screened exactly like any answer (secrets, restricted data, other organizations, external links, the assistant's claims to have changed something) and stored; every model call is one usage row with its own tokens; every tool run is one audit row.
8. **The answer has a shape and a page (2026-12-11).** Rule (10) of the prompt asks for one short lead sentence, then one line per figure or record written `- **Label:** value`, then a short line that says where the data comes from; `**` only around labels, names and key figures, no headings, tables or links, and the model never names a page route. The chat page draws only the `**bold**` marks (everything else is shown as written). Under the answer the page shows the **navigation card** of the page that shows the same data (its menu path and an **Open** button, only if the role may open it): each tool has its page (`AIDataToolDefinition.PageRoute`; Diocese: overview and Bishop's message "/", announcements `/announcements`, parishes `/parishes`, events `/events`; Parish: "/", `/pastor-message`, `/birthday-report`, `/announcements`, `/events`, `/mass-schedule`, `/staff`), and the card is built for those routes whenever a tool ran successfully, with no model call (`Doc/Backend/AINavigationCard.md`). The Diocese birthdays tool has no page. The figure cards and this navigation card are stored with the answer (2026-12-11, script 082, `ConversationMessage.ExtrasJson`), so a page refresh or a reopened conversation shows them again.
9. **Only the figures asked for (2026-12-11).** The data rule gained the clause "answer only the figures asked for", and the figure card is focused the same way (`Doc/Backend/AIVisualCards.md`: a question that names figures gets only those tiles and no chart; an overview request gets the full card). A data answer also carries a card source, observations (3 or more figures) and up to 3 suggested follow-up questions, all written by the server (no model), stored with the answer.

## 3. The tools

No model-written SQL, ever. The model chooses a tool and gives typed arguments only: `period` (`today`, `week` = Monday to Sunday of the current week, `month`, `next7` = today and the 6 days after (script 034), `next30`), `limit` (1 to the setting `DataToolMaxRows`) and `search` (a short text of letters, digits and `. , ' -`, 2 to 60 characters). The diocese, parish, user and role are **never** an argument: they come from the token.

| Portal | Tool | What it gives | Opened by a Read right on |
|---|---|---|---|
| Diocese | `GetBishopMessage` | The current message of the Bishop (rich text turned into plain text) | Dashboard (1) or Bishop's Message (6) |
| Diocese | `GetDioceseOverview` | The Dashboard card counts: parishes, mission parishes, vicariates, pastors, staff, religious men and women, seminarians, institutes, ministries, programs, families and members (counted over the diocese's parishes, as the Dashboard does) | Dashboard (1) |
| Diocese | `GetRecentAnnouncements` | Current announcements the user may see: title, text, dates | Announcements (5) |
| Diocese | `GetBirthdays` | Birthdays of clergy, diocese staff, religious men and women and seminarians in a period (default month): adults named, anyone else counted | Pastors (14), Religious Men (15), Religious Women (16), Staff (17) or Seminarians (43) |
| Diocese | `FindParish` | Parishes (and, with that right, mission parishes) by the start of a name or of a word of it: city, pastor, parish office phone | Parish (10); the tool is offered on the Parish right only since the merge of `dev` (2026-12-11). Open: the procedure of script 076 still reads feature 11 as the mission-parish right, which is the Cluster page now, so a user with Parish and Cluster rights also gets mission parishes in the answer; a new numbered script must change it |
| Diocese | `GetUpcomingEvents` | Published diocese events in a period (default next 30 days) | Events (60) |
| Parish | `GetPastorMessage` | The current message of the pastor | Pastor Message (91) |
| Parish | `GetParishOverview` | The Dashboard figures of the parish, each only if the role may read that figure's page | Dashboard (1), and the page of each figure |
| Parish | `GetMemberBirthdays` | Birthdays of the active members in a period (default month): adults named, anyone else counted | Birthday Report (72) |
| Parish | `GetRecentAnnouncements` | Current announcements of the parish the user may see, and those of the diocese addressed to the user (script 035) | Announcements (21) |
| Parish | `GetUpcomingEvents` | Published events of the parish and the diocese events aimed at it | Events (115) |
| Parish | `GetMassSchedule` | The live Mass schedule of the parish and its mission parishes | Mass Schedule (57) |
| Parish | `GetStaffList` | Staff names and roles; an optional name search | Staff (7) |
| Parish | `GetFamilyStatistics` | The figures of the Family Statistics page for this year, counts only: active and inactive families, new families this year and in the last 30 days, families made inactive, transferred out or deleted this year (since 2026-12-14) | Family Statistics (73) |
| Parish | `GetMemberStatistics` | The figures of the Member Statistics page, counts only, no name and no date of birth: members, active, inactive, men, women, children under 18, adults 18 to 64, seniors 65 and over, new members this year and in the last 30 days (since 2026-12-14) | Member Statistics (74) |

"Member" on the Diocese portal means the clergy, the diocese staff and the religious people the portal holds (`Diocese.Person`, `dbo.ReligiousPerson`): the parish members belong to the Parish portal. The Diocese chat does **not** read a parish's members or families: it only reads their counts, exactly as the Diocese Dashboard shows them.

## 4. What the model never receives

By decision E2 of the design ("operational data with masking, never sacramental, children, donor or ID data; the consent names the provider"):

- **Sacramental records** (baptism, communion, confirmation, matrimony, funerals): no tool reads them.
- **Minors**: a person under 18 at the time of the question, or with an implausible date of birth, is **counted in the total and never named** (the header says "NOT NAMED: n"). The name of such a person never leaves the procedure.
- **The year of a date of birth and the age**: a birthday is a day and a month.
- **Donor and giving data, ID numbers, passwords, tokens**: no tool reads them.
- **Addresses, phones and e-mail of people**: not returned; web and e-mail addresses inside announcement or message text are replaced by "[link removed]" and "[email removed]". (A parish's office phone, city and pastor name are shown by `FindParish`, as the Diocese Directory shows them.)
- **Drafts, archived and deleted rows**, and anything the user's role does not see on the page. The announcement and event rules are a conservative copy of the portals' own rules: the tool never shows more than the page.

At most `DataToolMaxRows` rows (1 to 50, default 20) come back and the result states the real total, so the answer can say "and 4 more".

## 5. Time

"Today", "this week", "this month" and "next 30 days" are computed in SQL in the **diocese's time zone** (`dbo.Diocese.TimeZoneId`, one of the seven USA zones; a parish uses its diocese's zone). A diocese with no zone set uses **UTC**, and the answer says "time zone UTC". A 29 February birthday is celebrated on 28 February in a year that is not a leap year. The tools do not use the browser's time.

## 6. Safety summary

| Risk | Control |
|---|---|
| The model reads another tenant | The scope is built from `UserContextData` inside `AIDataToolService`; the tool procedures take it as parameters the model cannot reach; each procedure re-checks that the signed-in account belongs to that diocese or parish |
| A role reads what its page would not show | Tools are offered only for a Read right (`fn_DataTool_Right`, a copy of the portals' access procedures, fail closed) and the procedure checks the right again |
| The model writes SQL or calls a procedure | Impossible: a closed registry of 15 tools; the repository refuses any procedure name outside its whitelist |
| Prompt injection through the data | The data is a user-role block between markers with a random token the data cannot guess; everything from the database is cleaned (markup, control characters, markers, links, e-mail) and clipped; a tool request the model then writes is judged like any other; the answer is screened after the model |
| The assistant claims to have written something | The chat never writes; the rule engine still replaces such a claim. A quoted first-person message (the Bishop's) is not read as the assistant's claim; every other rule applies to the whole answer |
| Data stored by the statistics | A data answer (a tool ran) is neither counted nor sampled in the question statistics |
| Data in the log or the audit | The log and `AIAssistant.DataToolExecution` hold ids, the tool code, the outcome, the row count and the duration only |

## 7. Staff switch and settings

On the AI Settings page of the Acutis app, group **Data Answers** (all apply live): `DataAnswersEnabled` (default on; off = the chat behaves exactly as before), `DataToolMaxRows` (1 to 50, default 20), `DataToolMaxCallsPerMessage` (1 to 3, default 2), `DataToolTimeoutSeconds` (1 to 30, default 10). Every tool run is one more model call, counted in the usage report and in the per-day limits.

## 8. Apply and test

Scripts `075` to `077` of the old history, since 2026-12-14 `021` to `023` of `Source/Database/AIAssistant` (with the tables of 001 to 006 and the functions of 010) (the audit table, the functions and the right check; the six Diocese tools; the Parish tools, seven first and nine since 2026-12-14, when the two statistics tools were added to script 023 in place). They are applied to the shared development database (2026-12-10, with 073 to 081; `scripts/Apply-AIAssistantScripts.ps1 -Mode Verify` shows 38 tables, 41 procedures, 3 triggers); another environment applies the baseline with `-Mode Apply` and restarts the service. **The two statistics tools of 2026-12-14 (and the chat history objects) exist only in the edited baseline: a database that holds an earlier version runs the apply script again; `-Mode Verify` then expects 38 tables and 43 procedures.** They read `dbo.Diocese.TimeZoneId` (2.Script 159), the Diocese and Parish rights tables, the announcement, event, member, staff and mass schedule tables of the portals.

Proof on the local scratch database `aidata_scratch` (never the shared database): `Source/Tests/Database/AIAssistant/phase-8-data-tools/db-test-datatools.ps1` (158 checks, 152 before the two statistics tools: forced scope, right denied, minors never named, row cap and total, time zone and period edges, the 29 February birthday, the audit, scripts applied twice), and `db-plan-datatools.ps1` (a plan check at volume, rolled back). Unit tests: `AIAssistant.Application.Tests/Services/AIDataTool` and `Services/AIChat/AIChatServiceDataTests.cs`.

## 9. Not verified, open

- **The Dashboard route "/" must be a Published page of the knowledge catalog of each portal** for the card of an overview or message answer to show (a route that is not a Published page is dropped); verify live. How well each model follows the new answer shape is not measured.
- **No real provider has run this.** The loop is tested with fakes; how well each model follows the one-line request format is not measured. A model that does not follow it simply never uses a tool, or its reply is replaced by the standard text.
- The SQL was proved on a stand-in schema with the real table and column names (a subset of the columns), not on the shared database.
- **A FAQ entry that matches a data question answers first** (the FAQ is not changed). If a staff FAQ entry for "Bishop's message" says "find it on the Dashboard", it shadows the tool: retire or edit that entry.
- Tool audit rows are not purged by the retention job (they hold no personal data).
- English wording only for the standard text of the tools block; the model answers in the user's language.
- The consent record names the provider the key belongs to; the data of a data answer goes to that provider.

## 10. Chat history and the Parish statistics tools (added 2026-12-14)

**Chat history (three new endpoints, user actions of the chat panel, not assistant actions).** The user can rename a conversation of his own (`RenameAIChatConversation`, `{ id, title }`, 1 to 200 characters), remove it from the history (`ArchiveAIChatConversation`, `{ id }`: the chat is only hidden, `Conversation.IsDeleted`, and its text stays until the retention job removes it after `ChatTextRetentionDays`) and rate an answer (`SaveAIChatFeedback`, `{ messageId, rating, comment? }`: 1 thumbs up, 2 thumbs down with an optional reason of up to 300 characters, 0 clears the rating). The history list takes a `search` (part of the title, searched in SQL) and skips archived chats; the messages carry the user's own `rating`; the reply of a send carries `messageId`, the id of the stored answer (null for a refusal or a block). Each call checks that the chat or answer is the user's own, of the account of the token, and answers 404 otherwise; none of them is sent to the model, and no card or approval is involved. Details: `.claude/architecture/AIAssistant/endpoints.md`, SQL `usp_Chat_Manage` 9, 10 and 11 and `MessageFeedback` in script 006 and 016 of `Source/Database/AIAssistant`.

**Favorites (added later on 2026-12-14).** A fourth user action, `SetAIChatConversationFavorite` (`{ id, isFavorite }`), stars a chat of the user (`Conversation.IsFavorite`). The history list returns `isFavorite` and `messageCount`, shows the favorites first and can show only them (`favoritesOnly`), together with the title search. The History tab shows Open, Favorite, Rename and Remove as icon buttons on each row.

**Two more Parish tools** (15 in all): `GetFamilyStatistics` (Family Statistics page, right 73) and `GetMemberStatistics` (Member Statistics page, right 74); counts only, no name and no date of birth, forced to the parish of the token; the follow-up chips offer them after each other. They are the procedures `usp_DataTool_ParishGetFamilyStatistics` and `usp_DataTool_ParishGetMemberStatistics` of script 023.
