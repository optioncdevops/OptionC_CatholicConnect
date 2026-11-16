# Phase 9 - test plan and results

## 1. Scope and environment

- Items 9.7 to 9.11 of `PHASE.md` (pastor message, announcements, newsletters, connect cards, blogs and forums). The alerts (9.1 to 9.6) are Blocked until the provider decision (P55) and have no case.
- Database `optionccom_parish` on the development server; the connection string from the Parish API user-secrets (`ConnectionStrings:ConnString`), never written to a file. Scripts 092 to 095, each applied twice with `sqlcmd -C -I -b`.
- Parish API on 5084 (`http` profile for direct runs, `https` profile behind the gateway), gateway on 5080 (`/parish`). Every API and gateway process was stopped after the runs (no listener left on 5084, 5080, 7084).
- Files (newsletters, connect card images, blog images) under `ApplicationFilePath:Doc_BasePath` (`Newsletters`, `ConnectCards`, `Posts`); each script removes the files it created (0 left after every run).
- Frontend: the `parish` app for the modules; all six apps for the shared change of step A (`intToText` in `valueConvert.ts` and the first `valueConvert.test.ts`); `npm run check` from an upper-case `D:\` working directory, never in parallel with a .NET build.

## 2. Automated tests

| Command | Result (2026-11-13) |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings (after each step) |
| `dotnet test CatholicConnect.slnx --no-build` | every project passes; 8,333 tests (Parish API 3,985, Parish Application 1,869; the phase added 692 API and 374 Application tests to the 3,293 / 1,495 of phase 8: step A +127 / +63, steps B to D +565 / +311) |
| `npm run check` in `parish` (after step D) | tsc, ESLint with zero warnings, Vitest 22 files / 91 tests, build: pass |
| `npm run check` in `parish-acutis`, `event-acutis`, `event`, `donor` (17 files / 58 tests each) and `diocese` (22 / 106), step A shared change | pass in each; `valueConvert.ts` and `valueConvert.test.ts` byte-identical in the six apps |

New test classes: `Controllers/{PastorMessage,Announcement,Newsletter,ConnectCard,Post}/*` with their fakes; `Validators/{PastorMessage,Announcement,Newsletter,ConnectCard,Post}/*`; `Security/{Announcement,Newsletter,ConnectCard,Post}AccessTests.cs`; `Services/{PastorMessage,Announcement,Newsletter,ConnectCard,Post}/*` with their fakes (a recording `IDapperHandler` checks the parish, user, role and kind sent to the procedures).

## 3. Cases

### Database (row checks in the scratchpad check files, each inside a rolled-back transaction; nothing left after each)

| Id | Required | Script | Case | Result | Status |
|---|---|---|---|---|---|
| DB-1 | Yes | 092 | `check_092.sql`: M1 the pastor message saved twice; A1 the audience and title rules (-5, -99); the visibility of a pastor, a staff author, a family head, a plain member and a ministry director (totals 5, 5, 3, 2, 3, printed: actions 4 and 5 answer two result sets); the 2020 range; a member cannot open a staff-only announcement; A5 / A6 the author rule (-7) and the delete | all PASS (the audience order of the names changed once after the e2e run, then re-checked) | Pass |
| DB-2 | Yes | 093 | `check_093.sql`: N1 saves with the name rule and the file replaced or kept on an update; N2 the delete scoped to the parish; the range and the file reads | PASS | Pass |
| DB-3 | Yes | 094 | `check_094.sql`: C2 the type rules (-6), the roles (-5), the name (-99); C3 the author rule (-7) and the replaced background; C4 ten gallery images then -3, not on a Page Card, not by another user; C5 the visibility by role, dates and authorship; C6 the delete | all PASS after one fault (action 1 answered one column on success and two on a refusal; aligned) | Pass |
| DB-4 | Yes | 095 | `check_095.sql`: P1 the title, category, tag and forum-image rules; P2 the update removing the image; P3 the comments (the author edits; the author, the Admin or the Pastor deletes); P4 the reactions; the get, options and tag list | all PASS (the category delete of Data Acquisition rolls back inside the procedure and is checked by the e2e script instead) | Pass |
| DB-5 | Yes | 092 to 095 | volume checks on 100,000 rolled-back rows, figures in each script header: announcements (a member's page 1 1.8 s after the audience branch was restructured from 3.1 s), newsletters page 1 3 + 30 + 656, cards (a member's page 1 1.6 s, the visible set for the count), posts page 1 3 + 30 + 986 | within the budget; the two visibility lists record their cost and why a parish never reaches it | Pass |
| DB-6 | Yes | 092 to 095 | static checks: no `SELECT *`, cursor, `NOLOCK` or dynamic SQL; every object in `Parish` except the shared `dbo.Announcement`, `dbo.AnnouncementAudience`, `dbo.AnnouncementAudienceType` (P54, common to the Diocese and Parish services); every multi-table write in a transaction | none found | Pass |

### API (each script run direct on 5084 and through the gateway on 5080)

| Script | Cases | Covers | Direct | Gateway |
|---|---|---|---|---|
| `e2e-phase9-announcements.ps1` | 8 | rights, the pastor message, the audiences and save rules, the visibility by role and authorship with the previous range, the author rule, the Pastor rule (E9A-07, P66, added 2026-11-14), cleanup | 8 / 8 (2026-11-14) | 8 / 8 (2026-11-14) |
| `e2e-phase9-newsletters.ps1` | 7 | rights, the name and file rules (bytes, size, required), the list with a range, the download, the edit with and without a file, the delete, cleanup of rows and files | 7 / 7 | 7 / 7 |
| `e2e-phase9-connect-cards.ps1` | 8 | rights, the type rules, roles, name and image bytes, the visibility by role, dates and authorship, the background and gallery through the API, the author rule, the Pastor rule (E9C-07, P68, added 2026-11-14: the gallery, the update, the delete), cleanup of rows and files | 8 / 8 (2026-11-14) | 8 / 8 (2026-11-14) |
| `e2e-phase9-posts.ps1` | 7 | rights by kind, the title, category, tag, link and image rules, the filters and the image, comments and reactions with Read Only and the comment author rule, the update removing the image, the Data Acquisition category refused while in use, cleanup of rows and files | 7 / 7 | 7 / 7 |

### Browser (owner)

| Id | Required | Case | Status |
|---|---|---|---|
| UI-1 | Yes | Pastor Message: save, read back | Not Run |
| UI-2 | Yes | Announcements: add for All and for a role, the list as a member and as the pastor, Previous Announcements, View, Edit and Delete as the author and as the Pastor (P66) | Not Run |
| UI-3 | Yes | Newsletters: add with a PDF and an image, the range, Download, Edit with and without a new file, Delete | Not Run |
| UI-4 | Yes | Connect Cards: each type, Show To, the gallery images, View as a member, Edit and Delete as the author and as the Pastor (P68) | Not Run |
| UI-5 | Yes | Blogs and Forums: add with tags and an image, the filters, View, Like / Dislike, comments as a parishioner, Edit and Delete of a comment | Not Run |

## 4. Coverage check (legacy against the new cases)

| Legacy | New | Case |
|---|---|---|
| `Announcement/GetPastorMessageDetailsAsync`, `SavePastorMessageDetailsAsync` | `PastorMessage/*` (2) | E9A-03, DB-1 M1 |
| `Announcement/*AnnouncementDetails*`, `GetAnnouncementSupportDataAsync` (5) | `Announcement/*` (6) | E9A-02, E9A-04 to E9A-07, DB-1 |
| `Announcement/*NewsLetter*` (3 called) | `Newsletter/*` (6) | E9B-02 to E9B-06, DB-2 |
| `ConnectCard/*` (7 called) | `ConnectCard/*` (10) | E9C-02 to E9C-07, DB-3 |
| `BlogsAndForums/*` (11) | `Blog/*`, `Forum/*`, `BlogInteraction/*`, `ForumInteraction/*` (24) | E9D-02 to E9D-06, DB-4 |
| `AlertMessage/*` (11), the alert executables | not built (P55, Blocked) | - |

Every legacy page of the phase has a `MAPPING.md` row with a final state (Tested or Blocked).

## 5. Defects found

- 092: the audience test ran per announcement (300,000 reads at volume); restructured before the plan was accepted. The audience names came back in id order (Family Head before All); ordered like the options list after the first e2e run.
- 094: action 1 answered one column on success and two on a refusal; aligned.
- Step A backend: the announcement query had no sort whitelist (found by the test agent); added with tests.
- Step D backend: a null tag list would throw in the post validator (found by the test agent); a `NotNull` rule added with a test.
- `e2e-phase9-posts.ps1`: its cleanup failed on an empty image list and left the rows of two runs; the script fixed, the rows removed.

## 6. Result

Every Required automated, database and API case passes. The owner's browser cases UI-1 to UI-5 are Not Run, so the phase is in `Testing`, not `Closed`.