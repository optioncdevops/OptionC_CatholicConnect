# Phase 6 - test plan and results

## 1. Scope and environment

- Items 6.1, 6.2, 6.4 and 6.5 of `PHASE.md` (register requests, the approval of online registrations, the public registration, notifications); 6.3 (the Mass and Facility request tabs) is deferred to phases 8 and 10.
- Database `optionccom_parish` on the development server; the connection string from the Parish API user-secrets (`ConnectionStrings:ConnString`), never written to a file. Scripts 081 and 082, each applied twice with `sqlcmd -C -I -b` (081 again twice on 2026-11-13 before step B).
- Parish API on 5084 (`http` profile for direct runs, `https` profile behind the gateway), gateway on 5080 (`/parish`). Every API and gateway process was stopped after the runs.
- Frontend: the six apps for the shared change of step A (`IconButton` `badge`, `AppLayout` `headerActions`), the `parish` app for the modules; `npm run check` from an upper-case `D:\` working directory.

## 2. Automated tests

| Command | Result (2026-11-13) |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings |
| `dotnet test CatholicConnect.slnx --no-build` | every project passes; 5,158 tests (Parish API 1,782, Parish Application 897; the phase added 167 API and 93 Application tests to the 1,615 / 804 of phase 5) |
| `npm run check` in `parish` (after step B) | tsc, ESLint with zero warnings, Vitest 20 files / 82 tests, build: pass |
| `npm run check` in `parish-acutis`, `diocese`, `event-acutis`, `event`, `donor` (step A shared change) | pass in each (49, 97, 49, 49, 49 tests); `IconButton.tsx` and `AppLayout.tsx` byte-identical in parish, parish-acutis and diocese, the same edits in the drifted copies of the other three; `IconButton.test.tsx` identical in the six |

New test classes: `Controllers/{Notification,SacramentRequest,Registration}/*ControllerTests` (with `RequestFakes`, `RegistrationFakes`), `Validators/{Notification,SacramentRequest,Registration}/*ValidatorTests`, `Security/RequestAccessTests` (the notifications for any signed-in user, feature 3, each register with Read Only enough), `Security/RegistrationAccessTests` (feature 3 by right, the public actions anonymous with no check), `Security/PublicRateLimitTests`, `Services/{Notification,SacramentRequest,Registration}/*ServiceTests` (with every refusal map), and `IconButton.test.tsx` in the six apps.

## 3. Cases

### Database (row checks in the scratchpad check files, each inside a rolled-back transaction; 0 rows left after each)

| Id | Required | Script | Case | Result | Status |
|---|---|---|---|---|---|
| DB-1 | Yes | 081 | `check_081.sql`: R1 a parishioner's request (the pastor notified), again -97, another family 0; R2 another parish 0, reject with a note 1, again -98, the requester notified; R3 a new request after the decision, a staff request, the lists; N1 mark read and delete only the own rows; N2 mark all, the requester's list | 5 PASS, rolled back (re-run 2026-11-13) | Pass |
| DB-2 | Yes | 082 | `check_082.sql`: G1 the link (setting row created, same key again); S1 closed -2, unknown key 0; G2 the public card and the lists, an unknown key; S2 a family of two with the head and the pastor's notification, the e-mail of a waiting registration and of a live family -97; S3 -15, -6, -8, -10; S4 a member, two rows -10, again -97; A1 approve (another parish 0, a generated code already typed -99 then the next number, the family, its head, no account, sacrament rows, again -98); A2 a member into a family of another parish -1, an inactive family -9, the live family; R1 reject 0 / 1 / -98 / approve after -98; the lists, the detail, the family search | 9 PASS, the printed lists read as expected, rolled back | Pass |
| DB-3 | Yes | 081, 082 | volume: 100,000 notifications of one user and 100,000 requests of one parish (081); 100,000 registrations with 200,000 people of one parish (082); figures in each script header (the registration list scans 1,157 pages in 151 to 652 ms; the duplicate check of a submission 3 + 3 reads) | as stated | Pass |
| DB-4 | Yes | 081, 082 | static checks: no `SELECT *`, cursor, `NOLOCK` or dynamic SQL; every object in `Parish` (the only hit is the word "cursor" in the 082 header describing the legacy) | none in code | Pass |

### API (each script run direct on 5084 and through the gateway on 5080)

| Script | Cases | Covers | Direct | Gateway |
|---|---|---|---|---|
| `e2e-phase6-requests.ps1` | 10 (E6A-01 to E6A-09, E6A-99; E6A-09 My Requests added 2026-11-14 by rework R2, P60: the parishioner's own list with the decision, the corrected entry and EntryChanged, no token, a register 6, the pastor's own list, the decision link `/my-requests`) | no token, no right on the register, an invalid body; the parishioner's request with Read Only, again while open, another family, a missing entry, another parish; the pastor's bell; the list by right with its filters and search; approve and reject by right with the decision rules; the requester's notification read, read again, deleted, refused to another parish and user; mark all; My Requests; cleanup | 10 / 10 (2026-11-14) | 10 / 10 (2026-11-14) |
| `e2e-phase6-registration.ps1` | 11 (E6B-01 to E6B-10, E6B-99; E6B-10 added 2026-11-14 by reworks R3 / R4: the form lists, the member address and the four fields, the one-person family, -16 / 422 without an address; E6B-08 now refuses a family of parish two and a family id 0) | the link by right (401, the key created, the same key, another parish another key); the public page of a key (unknown, empty, the card without contact details, the lists); closed, no member, a foreign state, a member without an e-mail, a closed parish; the submissions (created with no data, the same e-mail 409, the pastor's bell with the link); the lists and the detail by right and parish; the family approval (Read Only 403, another parish 404, approved with the family id, again 409, the family and members without an account, the head, sacrament rows, the codes); the member approval (no family, another parish's family, the new family); the rejection (no reason 400, with a reason, again 409, approve after 409); the rate limit (429 with the catalog message; a staff call not limited); cleanup | 11 / 11 (2026-11-14) | 11 / 11 (2026-11-14); earlier 10 / 10 (two runs, each after a full rate window; the first run right after the gateway started passed 2 / 10 and its cause was not captured, LOG) |
| `phase-3-people/e2e-phase3.ps1` (regression of the family DTO split) | 41 | the families and members of phase 3 | 41 / 41 | not run |

### Browser (owner)

| Id | Required | Case | Status |
|---|---|---|---|
| UI-1 | Yes | The bell: the unread count on the corner, the menu with the newest unread, open one (marked read, goes to Registrations), View All Notifications | Not Run |
| UI-2 | Yes | `/notifications`: Unread Only, Mark All As Read, Open, Mark As Read, Delete | Not Run |
| UI-3 | Yes | A parishioner on a register list: the Request item, `/sacrament-request`, Send Request, the toast, back to the list | Not Run |
| UI-4 | Yes | `/registrations` Sacramental Requests: filters, search, Approve with a note, Reject with a reason (Read/Write only) | Not Run |
| UI-4b | Yes | The parishioner: the decision notification opens `/my-requests`; the filters, the Entry Corrected badge, View with the decision and the corrected entry (P60, rework R2) | Not Run |
| UI-5 | Yes | `/registrations` Registration Link card: the address, Open / Closed | Not Run |
| UI-6 | Yes | `/register?key=` without signing in: the card, the closed notice, the Family Registration with members and the head, the Member Registration, the success state, Register Another | Not Run |
| UI-7 | Yes | Family Requests and Member Requests: the Status filter, View, Approve (the family picker for a member), Reject, the new family on Families | Not Run |
| UI-8 | No | The bell in the other five apps shows nothing (they pass no `headerActions`) and their headers are unchanged | Not Run |

## 4. Coverage check (legacy against the new cases)

| Legacy | New | Case |
|---|---|---|
| Request modal of five register lists, `SaveSacrementRequestAsync` | `Request{Register}Entry`, `/sacrament-request` | E6A-02, E6A-03, UI-3 |
| Sacramental Register Request tab, `GetSacramentalRequestsAsync`, `UpdateSacramentRequestStatus` | `GetSacramentRequests`, `ApproveSacramentRequest`, `RejectSacramentRequest` | E6A-05, E6A-06, UI-4 |
| Header bell and `notifications`, `GetParishNotification`, `UpdateParishNotification` | `Notification/*`, the bell, `/notifications` | E6A-04, E6A-07, E6A-08, UI-1, UI-2 |
| Family Request and Member Request tabs, `GetFamilyAndMemberAllStatus`, `GetFamilyMemberDetailsbyFamilyId`, `GetRegisterMemberDetails`, `AprroveFamilyRegistered` | `Registration/*`, the tabs and the View dialog | E6B-06 to E6B-08, UI-7 |
| `registeration-form` (+ `?parish=`), `GetRegistrationData`, `GetParishDetails`, `RegisterFamily`, `RegisterMember`, `GetRegisteredMember`, `GetRegisteredMemberById`, `SubmitRegistration` | `PublicRegistration/*`, `/register?key=` (the draft reads are not needed: sent once) | E6B-03 to E6B-05, E6B-09, UI-6 |
| `GetParishListByDiocese` (the chooser without a link) | not offered (README question 19) | - |
| General Settings registration link | the Registration Link card on Registrations | E6B-02, UI-5 |
| Mass Request and Facility Request tabs | phases 8 and 10 (6.3 Deferred) | - |

## 5. Defects found

- Script 082 first draft: an approval refusal used `ROLLBACK`, which would also undo a caller's own transaction; changed to commit-and-refuse before any run (LOG).
- Backend tests: one expectation assumed every failing person of a family is reported; the Stop cascade reports the first only (as the family form of phase 3). Test corrected; no code change.

## 6. Result

Every Required automated, database and API case passes. The browser cases UI-1 to UI-8 are the owner's (Not Run). Phase 6 is in `Testing`.
