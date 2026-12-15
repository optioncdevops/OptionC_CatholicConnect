# AI customer report, AI feedback and the feedback learning

Two read-only pages for Acutis staff and one change in how the AI chat learns. Built 2026-12-15; the SQL scripts (031, 032 and 033 of `Source/Database/AIAssistant`) are written and tested on local scratch databases only and are applied to the shared development database by the owner.

## What changed in the chat

Before, the thumbs up and down a user gave an answer (`SaveAIChatFeedback`) were stored and read by nobody. Now they also teach the FAQ.

1. The answer is stored with a link: the FAQ entry that answered it (if any), the page route and whether the question was counted in the question statistics.
2. When a rating is saved, the chat reads the question behind the answer and moves two counters: `ThumbsUpCount` and `ThumbsDownCount` of the **question statistic** (the "Top Questions" row) and of the **FAQ entry** that answered. A user counts once per answer: giving the same rating again changes nothing, changing it moves the count from one counter to the other, removing it takes the count back. A counter never goes below 0.
3. The statistic is moved only for a question the chat counted in the first place (statistics on, first message of the conversation, a plain model or FAQ answer, no personal data, no person name, no organization name). For any other question no key is sent and nothing is counted. The statistic row is never created by a rating.
4. A **thumbs down on an answer that came from a FAQ entry** moves an Active entry to **Needs Review** (status 3) and stamps `FeedbackFlaggedAt`, so staff look at it on the AI FAQ page. A rating never retires an entry; an entry that is Draft or Retired only counts.
5. If the counter update fails, the failure is logged as a warning and the rating the user gave is kept.

## When the automatic FAQ learns a question

The job of the AI FAQ page (every `FaqAutoLearnIntervalMinutes`, default 30) takes a question when it is **either**

- asked at least `FaqAutoLearnMinAsks` times (default 3) and its thumbs down are **not more than** its thumbs up, **or**
- has at least `FaqLearnMinThumbsUp` thumbs up (default 2, a value from 1 to 50; a value below 1 gives 2, above 50 gives 50) and more thumbs up than thumbs down, even when it was asked fewer times.

A question with **more thumbs down than thumbs up is never learned automatically**, however often it was asked. Everything else is as before: the same safety screen as a staff-written answer (personal data, rules, every organization name), a question that is already a question or a phrase of any FAQ entry (a Retired one included) is left alone, a dismissed question is left alone, and the entry is made Active at once and staff can edit or retire it. `FaqLearnMinThumbsUp` is a setting of the AI Settings page (group FAQ, "Automatic FAQ Minimum Thumbs Up", applied live); it lives in code like the other FAQ settings, not in SQL. The rule is in one place, `QueryText.AIQuestionAutoLearnCandidates`.

## AI Customer Report (feature 30, route `/ai-customer-report`)

One row for each AI customer (diocese or parish account) with what it used in a date range, so staff can see who uses the assistant and who does not. Read Only is enough, there is no write action.

Filters: `dateFrom` and `dateTo` (both required, whole days, the last day included, at most 400 days), `tenantType` (1 diocese, 2 parish), `isEnabled`, `usage` (1 customers with usage in the range, 2 customers with none), `search` (the start of the customer name), paging, sort (`CustomerName`, `IsEnabled`, `Requests`, `WeightedTokens` highest first by default, `LastUsedAt`). A customer with no request in the range is still listed, with zeros.

A row: customer and diocese name, the kind, whether it is enabled, whether all users are allowed, how many users are allowed and how many were active in the range, the requests, weighted, input and output tokens, how many answers came from the FAQ and the tokens they saved (an estimate), the thumbs up and down of the range, whether a usable key exists, the key limit with its period, the tokens used in the current window and the tokens remaining, and the last request of all time. The `totals` of the response (customers, enabled, disabled, with usage, requests, weighted, input and output tokens, FAQ answers, saved tokens) cover **every matching account**, not only the page.

Speed: checked at 18,000 accounts and 200,000 requests (`Source/Tests/Database/AIAssistant/phase-14-reports/db-plan-reports.sql`): 0.1 to 0.5 seconds for a page.

## AI Feedback (feature 31, route `/ai-feedback`)

Three reads for staff, none of them returns the text of a conversation.

| Call (gateway `/ai-assistant/api/v1/AIFeedback/...`) | What |
|---|---|
| `GetAIFeedbackSummary` | for a date range (required) and optional `tenantType` and `portal`: `totalRatings`, `thumbsUp`, `thumbsDown`, `helpfulRatio` (thumbs up divided by all ratings, 4 decimals, empty when there is no rating), `withCommentCount`, `learnedFromFeedbackCount` (questions with a thumbs up that became a FAQ entry), `flaggedFaqCount` (FAQ entries now waiting for review because of a thumbs down), and `byPortal` (thumbs up and down for the diocese and the parish portal). The last two are the state now, not bound to the range |
| `GetAIFeedbackList` | the ratings of the range, newest first: when, thumbs up or down, the reason the user typed (if any), portal, page route, kind, customer, user name, whether a model or the FAQ answered and which entry. Filters `rating`, `tenantType`, `portal`, `withComment`, `search` (start of the customer name); sort `CreatedAt`, `CustomerName`, `Rating` |
| `GetAIFeedbackQuestionList` | the questions the thumbs touched: portal, page, language, the screened sample question and answer of the statistic, asks, thumbs up, thumbs down, status (1 Learned: a FAQ entry was made from it, 2 Blocked: not learned and more thumbs down than up, 3 Waiting) and when it was last asked. Only rows that hold a thumb; filters `portal`, `status`, `search` (start of the sample question); sort `LastAskedAt`, `ThumbsDownCount`, `ThumbsUpCount`, `AskCount` |

The portal of a rating is the kind of the customer account (a diocese account is the diocese portal, a parish account the parish portal). The date of a rating is the moment it was saved.

## Privacy and retention

- **No chat text in a list.** The ratings list returns the reason the user typed in the thumbs box, never the question or the answer of the conversation. The question list returns the sample question and answer of the question statistic, which are screened for personal data and organization names before they are stored, and cleared by the retention job after a while. The question statistic row itself has no user, account or organization.
- **Nothing is sent anywhere new.** Learning from the thumbs moves counters inside the database; no chat text goes to a provider or another service for it.
- **Retention.** A rating goes with its message when the chat-text retention job deletes old messages. The sample texts of a question statistic are cleared by the same job; the thumbs counters stay. A question asked once, with a thumb, can still be removed by the 365-day purge of single-ask rows (`QuestionStatSingletonPurgeDays`).
- **Staff only.** Both pages need the Acutis staff right of their feature (30 and 31, Read Only is enough). The menu rows 30 and 31 are given to role 1 only by script 033; other roles are given the right on the User Rights page.

## Where it is

| What | Where |
|---|---|
| Scripts | `Source/Database/AIAssistant/031_AIAssistant_Feedback_Learning.sql`, `032_AIAssistant_Report_Procedures.sql`, `033_AIAssistant_Menu_Reports.sql` (the combined file is `Combined/AIAssistant_AllInOne_001-033.sql`) |
| Procedures | `AIAssistant.usp_CustomerReport_Manage` (ActionId 1), `AIAssistant.usp_Feedback_Manage` (ActionIds 1 to 3), `usp_QuestionStat_Manage` ActionId 7 (records one rating), `usp_Chat_Manage` ActionId 13 (the question behind a rated answer) |
| Code | `AICustomerReport` and `AIFeedback` in `CatholicConnect.AIAssistant.{API,Application,Infrastructure}`; the learning in `AIFaqChatService.RecordFeedbackAsync` and `AIChatService.SaveAIChatFeedbackAsync` |
| Tests | xUnit: `Controllers/AICustomerReport`, `Controllers/AIFeedback`, `Validators/AICustomerReport`, `Validators/AIFeedback`, `Services/AICustomerReport`, `Services/AIFeedback`, `Services/AIChat/AIChatServiceFeedbackLearningTests`, `Services/AIFaq/AIFaqAutoLearn*Tests`; SQL: `Source/Tests/Database/AIAssistant/phase-14-reports/db-test-reports.ps1` (130 checks) |
| Notes | `.claude/architecture/AIAssistant/{backend,database,endpoints}.md` |
