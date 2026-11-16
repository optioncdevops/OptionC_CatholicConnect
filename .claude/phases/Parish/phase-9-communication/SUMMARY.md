# Phase 9 - summary

## Result

Phase 9 (communication: pastor message, announcements, newsletters, connect cards, blogs and forums) is built and tested against the development database, direct and through the gateway, in four steps (A to D). The alerts (9.1 to 9.6) are Blocked until the owner chooses the e-mail / SMS / voice provider (P55). State: `Testing` (the owner's browser check is open).

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 4 | `092_Parish_PastorMessageAnnouncement.sql`, `093_Parish_Newsletter.sql`, `094_Parish_ConnectCard.sql`, `095_Parish_Post.sql` |
| Tables | 12 | `Parish.PastorMessage`, the shared `dbo.Announcement` and `dbo.AnnouncementAudience` (A); `Parish.Newsletter` (B); `Parish.ConnectCardType`, `ConnectCard`, `ConnectCardAudience`, `ConnectCardImage` (C); `Parish.Post`, `PostTagLink`, `PostComment`, `PostReaction` (D) |
| Table types | 3 | `dbo.AnnouncementAudienceType`, `Parish.ConnectCardAudienceType`, `Parish.PostTagType` |
| Procedures | 7 | `usp_PastorMessage_Manage` (1 to 2), `usp_Announcement_Manage` (1 to 6), `usp_Newsletter_Manage` (1 to 6), `usp_ConnectCard_Manage` (1 to 10), `usp_Post_Manage` (1 to 7), `usp_PostComment_Manage` (1 to 3), `usp_PostReaction_Manage` (1 to 2) |
| Endpoints | 48 | PastorMessage 2, Announcement 6 (A); Newsletter 6 (B); ConnectCard 10 (C); Blog 7, Forum 7, BlogInteraction 5, ForumInteraction 5 (D); 36 action names |
| Unit tests | +692 API, +374 Application | Parish 3,985 + 1,869; solution 8,333 |
| E2E | 28 cases in 4 scripts | announcements 7, newsletters 7, connect cards 7, posts 7 |
| Frontend | 5 modules, 1 shared change | `modules/pastor-message`, `modules/announcements`, `modules/newsletters`, `modules/connect-cards`, `modules/posts`; `intToText` in the six apps; `PENDING_PATHS` from 33 to 27 |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings after every step.
- `dotnet test CatholicConnect.slnx --no-build`: every project passes, 8,333 tests.
- Scripts 092 to 095 applied twice each; `check_092` to `check_095` all PASS (rolled back); the volume checks in the script headers.
- The four e2e scripts pass direct and through the gateway (`TEST.md` section 3).
- `npm run check`: `parish` (91 tests) after step D; the six apps after the shared change of step A; zero lint warnings.

## Differences from the plan

- Each backend was built by an agent against a fixed API contract while the frontend and the e2e script were written against the same contract; the builds ran one at a time.
- The shared `dbo.Announcement` was created by the Parish script (P54) because the Diocese service has not built its announcements; the parish list already reads the diocese announcements addressed to the parish level.
- Blogs and forums are one table and one module with a kind; the comments and reactions have their own thin controllers per kind so that `ReadIsEnough` lets a Read Only parishioner use them (P59).
- The legacy connect card tiles are shown in the shared grid; the view page shows the background and gallery.
- The Data Acquisition category and tag lists (phase 1) are the post lists; their delete now answers "in use" through the foreign keys of script 095.

## Legacy defects fixed / not reproduced

- Anonymous controllers and the parish, user and role taken from the browser: every action needs the menu right, the caller is the token's.
- The announcement and connect card audiences stored as CSV (and again in an xref) and, for the cards, never applied with the dates: one audience table each, applied on the server.
- Dates kept or sorted as text, non-SARGable `FORMAT` predicates: `date` columns and SARGable ranges.
- Files in the public `wwwroot/Attachments` under the client's file name, deletes building the path from the query string: files under `Doc_BasePath` with server-chosen names, the type checked on the bytes, authenticated downloads.
- Heaps without keys, tags stored twice, WHILE loops, no transactions, counts over every parish, an upsert that could change every like of a user: keys, table-valued parameters, transactions, parish-scoped counts, one reaction per user and post.
- The newsletter dialog titled "Edit" that only inserted: an edit added. The author of an announcement overwritten by the last editor: kept.

## Not done / deferred

- The alerts (P55): pages, sending jobs, settings and preferences wait for the provider decision.
- The dashboard views of the pastor message and the announcements come with phase 13.

## Open items

- README questions 38 to 43 (defaults P54 to P59) and question 39 on the alert provider.
- The owner's browser click-through (`TEST.md` UI-1 to UI-5).

## Next phase

Phase 12 (Church Health: surveys, the survey form, the audit report) and phase 13 (reports and the dashboard), from Inventory E section 8, Inventory F and `MAPPING.md`; the alerts once the provider is chosen.