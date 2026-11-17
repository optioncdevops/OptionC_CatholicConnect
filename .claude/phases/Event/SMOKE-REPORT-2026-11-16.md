# Smoke report: every page of the Event staff app and the participant portal, on optionccom_ed (2026-11-16)

Script: `Source/Tests/E2E/Event/smoke-all-pages-ed.ps1` (run 3 of 3 is the one counted here; run time 14:57 to 14:58). Event API direct `https://localhost:5085` and through the gateway `http://localhost:5080/event`, same call twice, same token.

## Result in one paragraph

222 HTTP calls (111 distinct load calls, each direct and through the gateway), 70 page entries (55 staff, 15 portal), 12 distinct failing calls (24 with the gateway twin). **Every failure is an HTTP 500 "Could not find stored procedure" and every one is a survey procedure that is missing on optionccom_ed.** The direct and gateway results are identical for every call: the gateway is not a cause. No call failed with 401, 403 or a wrong route/query name. The four procedures `Event.usp_Budget_Manage`, `Event.usp_Checklist_Manage`, `Event.usp_Contact_Manage`, `Event.usp_LiveStream_Manage` were created on the database at 14:52:34 today (sys.objects.create_date), before this run; with them in place Checklist, Budgets, Contact Directory, Live Streaming and the participant My Live Streams all pass. Two procedures are still missing: `dbo.usp_Survey_Manage` and `Event.usp_EventSurvey_Manage` (neither exists in sys.objects now).

## What fails (real defects, first)

Evidence: API log `serilogs/Event_20261116.log` lines at 14:55:32 to 14:55:40 of the first run (same text in runs 2 and 3): `Microsoft.Data.SqlClient.SqlException ... Could not find stored procedure 'dbo.usp_Survey_Manage'.` for the staff calls and `... 'Event.usp_EventSurvey_Manage'.` for the portal calls. Evaluations use the survey engine too (`SurveyRepository.GetEvaluationFormAsync` in the stack trace of the evaluation errors).

| App | Page | Route | Calls made (query) | Result | Root cause | What fixes it |
|---|---|---|---|---|---|---|
| Staff | Surveys | `/surveys` | `Survey/GetSurveys` (eventScope 1,2 x audience 1,3, page 1/10) | 500 (all 4 tab combinations) | `dbo.usp_Survey_Manage` missing | apply the survey script (the one that creates `dbo.usp_Survey_Manage` for the ED database) |
| Staff | Surveys, add/edit form | `/add-survey`, `/edit-survey` | `Survey/GetSurveyById` | 500 | same | same |
| Staff | Survey results | `/survey-results` | `Survey/GetSurveyResults`, `Survey/GetSurveyRespondents` | 500 | same | same |
| Staff | Event Evaluations | `/event-evaluations` | `Evaluation/GetEvaluations` | 500 | same (`Error while reading the evaluations`) | same |
| Staff | Evaluate Event form | `/evaluate-event` | `Evaluation/GetEvaluationForm` (eventId) | 500 | same | same |
| Staff | Event Evaluation results | `/event-evaluation-results` | `Evaluation/GetEventEvaluation` (eventId) | 500 | same | same |
| Portal | My Surveys | `/my-surveys` | `ParticipantSurvey/GetMySurveys` (bookingId) | 500 | `Event.usp_EventSurvey_Manage` missing | apply the script that creates `Event.usp_EventSurvey_Manage` (and `dbo.usp_Survey_Manage` it builds on) |
| Portal | Answer Survey | `/answer-survey` | `ParticipantSurvey/GetMySurvey` (bookingId, surveyId) | 500 | same | same |

Not exercised because the page does not load on its own: the survey share dialog (its attendee picker `Attendee/GetAttendees` passes), the survey image download and the text-answers call (`GetSurveyTextAnswers`, a click-through action on the results page). They use the same missing procedure.

## Pages that depend on the six procedures the lead listed (confirmed, not assumed)

| Procedure | Exists now | Pages that depend on it | Smoke result |
|---|---|---|---|
| `dbo.usp_Survey_Manage` | no | Surveys (list, form, results), Event Evaluations (list, form, results) | 500 |
| `Event.usp_EventSurvey_Manage` | no | portal My Surveys, Answer Survey (also the staff survey share action) | 500 |
| `Event.usp_Budget_Manage` | yes (created 14:52:34) | Budgets list, form, expenses | 200 |
| `Event.usp_Checklist_Manage` | yes (14:52:34) | Checklist list and task by id | 200 |
| `Event.usp_Contact_Manage` | yes (14:52:34) | Contact Directory list, parish users, contact by id | 200 |
| `Event.usp_LiveStream_Manage` | yes (14:52:34) | Live Streaming list and form, portal My Live Streams | 200 |

Before 14:52:34 those four were missing too (the lead's finding); my first run was after the creation. If the owner saw them failing earlier, that is the explanation; they do not fail now. Note: the first run used id 1 probes for the by-id calls and got 404 "No Record Found." (correct for a missing row, not a defect); runs 2 and 3 create a real row through the API and the by-id calls return 200.

## Pass list, staff app (all 200 or 204, direct and gateway)

Dashboard `/` (static page, no API call), Events list (4 tabs), Event add/edit form (`GetEventOptions`, `GetCoordinators`), Event view/edit (`GetEventById`, `GetEventSetting`), Event Settings, Registration Form, Tickets (list, ticket types, by id), Discounts (list, tickets, by id, price preview), Speakers (list, by id, existing users), Sponsors (list, by id), Photo Gallery, Checklist (list, by id), Budgets (list, by id, expenses), Contact Directory (contacts, parish users, by id), Live Streaming (list, by id), the eight support-data lists (Locations, Categories, Event Types, Statuses, Offer Types, Payment Types, Task Categories, Ticket Types) and a support-data by id, Countries, States, Organization Profile (profile and options), Attendees (list, by id, import template), Check-In, Badges (people, templates, preview HTML), Orders, Marketing (share links, invitations), Send Invitations (share links).

## Pass list, participant portal (all 200 or 204, direct and gateway)

Find Events, Event Landing (event, tickets, price preview), Sign Up (countries, states), Sign In (public list; the page itself only posts), Checkout (tickets, registration form, price preview, profile), Booking Confirmation, My Events, Edit My Details, Verify Email and Change Password (profile), Notifications (list and the header bell summary), My Live Streams. Staff sign-in, participant sign-up and sign-in worked directly and through the gateway.

## Menu versus frontend routes

- The sign-in answer carries 32 menu paths, equal to the 32 active page rows (Kind 1 and 2) of `Event.ModuleFeature` (40 rows; the 8 Kind 0 rows, ids 31 to 38, are group headers with no route: Dashboard, Events, Event Operations, Data Acquisition, Settings, Reports, Registrations, During & After Event).
- Every menu path has a frontend route. No menu row leads to Not Found.
- Coming Soon by design (`modules/placeholder/routes.tsx`, `PENDING_PATHS`): `/events-calendar` (row 2), `/donations` (row 13), `/in-kind-gifts` (row 14). They make no API call.
- Frontend routes with no menu row (reached from buttons, not from the menu): `/marketing`, `/send-invitations`, `/badge-templates`, `/add-badge-template`, `/events/new`, `/events/:id`, `/events/:id/edit`, all `add-*` and `edit-*` form routes, `/import-attendees`, `/survey-results`, `/evaluate-event`, `/event-evaluation-results`, and `/components` (showcase). `/marketing` and `/send-invitations` are not in the menu data at all (no Kind 1 row), so the staff cannot open them from the menu.
- Group header rows (Kind 0) were not rendered in a browser; only the API side was tested.
- Every action name the frontend services call (staff and portal) exists in the API controllers (checked by name for all service files): no "route the API does not have", no wrong query parameter name (all list calls used the real client query: `pageNumber`, `pageSize`, `tab`, `eventId`, `role`, `eventScope`, `audience`, and so on).

## Not covered by this smoke test

Writes (save, update, delete, upload, print), image/logo/photo downloads (`GetEventImage`, `GetPhoto`, `GetSpeakerLogo`, `GetSponsorLogo`, `GetOrganizerLogo`, `GetBadgeTemplateImage`, `GetSurveyImage`, `GetMySurveyImage`, public `GetEventFile`), payment start, and what the browser renders (JavaScript errors, CORS, layout). The test proves the backend answers each page's load calls; it does not open the pages.

## Cleanup

Each run inserts one organisation (`SMOKE Org <tag>`, current licence), one organiser, two events, one participant with one free booking, plus tickets, a discount, a speaker, a sponsor, and (runs 2 and 3) one task, budget, contact and live stream. It deletes by its own ids in `finally`. Run 2 left the new-module rows behind because the script did not yet delete `Event.Budget`, `Event.ChecklistTask`, `Event.LiveStream`, `Event.Contact` (FK errors on `dbo.Event`); I removed them by that run's own ids (org 1322, events 264 and 265, user 2378, participant 62) and added those deletes to the script. Run 3 reported 0 rows left, and a separate sqlcmd check after it found 0 organisations named `SMOKE Org %`, 0 events named `SMOKE%`, 0 users and 0 participants on `@smoke.catholicconnect.local`, 0 `SMOKE %` support-data rows, and 0 budget/task/live stream/contact/booking rows for the run's events and organisation. `dbo.UserDetails` was only INSERTed and DELETEd; no DDL, no script applied, no build, API and gateway untouched.
