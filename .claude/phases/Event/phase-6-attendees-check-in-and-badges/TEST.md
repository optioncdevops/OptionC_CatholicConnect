# Phase 6 - Attendees, Check-In and Badges - TEST

This file so far holds the end-to-end run on the legacy database. The unit-test numbers, the scratch-database run and the owner's click-through are written when the phase closes (`PHASE.md` section 3).

## Run on the legacy database optionccom_ed (2026-11-17)

Script: `e2e-phase6-ed.ps1` (this folder; there is no scratch-database `e2e-phase6.ps1`). Run on 2026-11-17 against the Event API (Development) on `optionccom_ed` with script 112 applied (compatibility level 130, mail off, files under `D:\CatholicConnectData\Event`, `Events/Badges`), **direct** `https://localhost:5085`, tag 684916. The same day it was also run through a private gateway (port 15080): 109 Pass, 5 Fail, 3 N/A (see `LOG.md`). After the fixes of the five defects (`LOG.md`, 2026-11-17, script 122 applied) the direct run on a fresh build gave 117 cases, 114 Pass, 0 Fail, 3 N/A; the gateway run was not repeated. The result and defect lists below are the first run. Transport `curl.exe`. Nothing secret printed or written; no DDL; the only UPDATE is the licence end date of the script's own organisation A.

**Fixtures** (random tag, all removed by own ids in `finally`, 0 rows left): organisations "E2E Org P6 <tag> A/B"; accounts <tag>.*@e2e.catholicconnect.local (organiser of A, organiser of B, EMSRoleId 3, EMSRoleId 1 with IsEMSAccess 0, an account deleted during the run); nine events by SQL (A main, B second event of A, C Completed through the Event API, D of B, E import, F capacity 3, G 23 sortable attendees, H 500-row import, X deleted); 14 tickets (one limited to 3, one deleted); a registration form of 3 questions on A and E; two participants with a Confirmed and a Cancelled booking; speakers. The Excel files are built in the script with System.IO.Compression.

**Result (117 cases, one row per id).**

| Run | Cases | Pass | Fail | N/A |
|---|---|---|---|---|
| Direct (5085) | 117 | 109 | 5 | 3 |

All 19 endpoints are called at least once. Result codes reached on the attendee procedure: 0, -6, -14, -15, -16, -17, -18, -19, -21 and the import row failures (-22); on the badge procedure: 0, -23 (title exists) and -24 (system template).

| Area | Ids | Notes |
|---|---|---|
| Setup, blank form, staff add, never trust the client | E6-01 to E6-17 | source 2 staff booking, CreatedBy from the token, code `AT` + 10, ticket numbers, ticket quantity, event capacity |
| Update and delete | E6-18 to E6-27 | participant booking 409, checked-in 409, empty staff booking removed, seat freed |
| Import and template | E6-28 to E6-40 | all or none, 7 row errors, 100 listed, header rules, 500 / 501 rows, 2 MB, capacity, last-seat race |
| Check-in | E6-41 to E6-52 | by code and row, undo, scan-box rules, 3-way race |
| Lists | E6-53 to E6-61 | paging, sort, search, filters on GetAttendees and GetCheckIns |
| Badges | E6-62 to E6-89 | people, templates, images, print, preview |
| Completed lock, tenancy, Deny, tokens, licence, deleted account, files | E6-90 to E6-117 | Deny 57 calls, 5 token variants on every controller, cleanup |

### Defects found (API / contract; all three fixed later on 2026-11-17, see `LOG.md`)

1. **Ids below 1 are 404, the contract says 400** (E6-08, E6-49). `Attendee/GetAttendeeById` with `id=-1` and with `eventId=0`, `CheckIn/CheckInAttendee` and `CheckIn/UndoCheckIn` with `id=0` or `id=-5`: 404 "No Record Found." with an empty `errors` list. API-CONTRACT: "A negative id: 400" and "400 (id below 1)". Either add the rule to the ids (a validator on the query values) or correct the contract.
2. **An attendee of a CANCELLED booking is still reachable** (E6-46, E6-84). It is not listed and not on the badge people list, but `GetAttendeeById` (200), `UpdateAttendee` (200), `CheckInAttendee` (200), `CheckIn` by code (200 "Checked In Successfully.") and `PrintBadges` with its key (200, one badge) all work. No cancel flow exists yet (the state is made by SQL), but the procedure rules (`usp_Attendee_Manage` ActionIds 2, 4, 7 and `usp_Badge_Manage` print data) do not exclude `Booking.Status = 3`. A deleted speaker is correctly 404 on print.
3. **Empty title / blank text carry the framework message** (E6-73). `Badge/SaveBadgeTemplate` with an empty `title` or a blank `bodyText`: 400 "The Title field is required." / "The BodyText field is required." instead of the catalog messages "Template Title Is Required And Must Be At Most 100 Characters." / "Badge Text Is Required And Must Be At Most 500 Characters." (101 and 501 characters do get the catalog messages). Violates "the API writes every user-visible message".

Known and not repeated here: a Deny account that sends an INVALID body gets 400 before the right is checked (phase 7 E7-158); not asserted in this script.

Earlier script errors, all fixed in the script and not API defects: the xlsx template cells are `t="str"` values under an `x:` namespace prefix (the reader of the template texts had to match `x:v`), a search term that also matched an attendee ("sam" matched "Same"), a race that left two seats instead of one.

### N/A rows (3)

| Case | Reason |
|---|---|
| Read Only on Attendees, Check-In, Badges (E6-105 to E6-107) | N/A by design: `optionccom_ed` has Read/Write or Deny only (no `Event.ModuleRight`, AccessRight 2 does not exist). The real Deny cases (E6-100 to E6-104, 57 calls) run instead. The verb rule (a POST such as `PrintBadges` needs Read/Write, a GET such as `PreviewBadge` needs Read) is covered by the controller and `FeatureAccessFilter` unit tests. |

### Not covered

The gateway run after the fixes, Read Only, a camera or scanner device, the unit-test numbers of this phase (see `LOG.md`).
