# Phase JP2 - Who can see a job (the main rule)

State: **In Progress** (started 2026-12-04; built, reviewed and tested, owner click-through open) | Depends on: JP1a, JP1b | Legacy pages: none (new module) | New objects: 2 tables, 2 functions (`fn_VisibleJob`; `fn_AudiencePlaceAllowed` from the review, 697), 1 procedure (and `usp_Job_Manage` re-created), 3 endpoints, the Who Can See It step

Design: `Doc/Migration/JobPortal/README.md` JP-D2, JP-D3, JP-D4, JP-D6, JP-D12, section 4.2 (the visibility rule), `JobAudience` in table 4.1; owner memory "job visibility is the main rule: the poster picks who sees each job, checked on the server". The seeker pages that use the rule come in JP4; this phase builds the audience, the rule and its proof.

## 1. Scope (items)

| Id | Item | New page | New API | New DB | State |
|---|---|---|---|---|---|
| JP2-1 | The audience of a job: Everyone, or chosen dioceses, deaneries (vicariates) and parishes | Add / Edit Job, step Who Can See It | `Job/GetJobAudience`, `Job/SaveJobAudience` | `JobAudience`; `usp_JobAudience_Manage` 1, 2 | Tested |
| JP2-2 | Which places a poster may choose (JP-D3, JP-D4, PHASES JP2 row) | the place picker | `Job/GetAudiencePlaces` | `usp_JobAudience_Manage` 3 | Tested |
| JP2-3 | "Also open to people who want to work here" (JP-D12, off by default) | Who Can See It | `Job/SaveJobAudience` | `Job.OpenToMovers` (exists since 691) | Tested |
| JP2-4 | A job cannot be published or reopened without an audience; new jobs start with the poster's own place | Publish / Reopen | `Job/PublishJob`, `ReopenJob`, `SaveJob` (unchanged API) | `usp_Job_Manage` 1, 6, 8 re-created | Tested |
| JP2-5 | Change the audience while Open, logged | Who Can See It, Job Details | `Job/SaveJobAudience` | `JobAudienceHistory` | Tested |
| JP2-6 | Duplicate copies the audience and the flag | My Jobs | `Job/DuplicateJob` | `usp_Job_Manage` 9 re-created | Tested |
| JP2-7 | The rule: `fn_VisibleJob` (JP-D6) and the visibility matrix test | - | - (used from JP4) | `JobPortal.fn_VisibleJob` | Tested (DB) |
| JP2-8 | Job Details and Preview show who can see the job | Job Details, Preview | `Job/GetJobAudience` | - | Tested |

## 2. Design

- **Audience rows** (`JobPortal.JobAudience`): `JobId`, `PlaceKind` tinyint (0 Everyone, 1 Diocese, 2 Vicariate, 3 Parish; `AudienceKind` enum), `PlaceId` int NOT NULL (0 for Everyone; otherwise `dbo.Diocese`, `dbo.Vicariate`, `dbo.Parish` id), primary key (`JobId`, `PlaceKind`, `PlaceId`), index (`PlaceKind`, `PlaceId`) INCLUDE (`JobId`) for the visibility lookup. "Everyone" means everyone inside the ecosystem (JP-D2). Everyone is exclusive: with an Everyone row there is no other row. At most 50 places per job (`AudienceLimits`).
- **Who may choose what** (checked in SQL from the poster's unit, `fn_PosterUnit`, never from the request):
  - Parish Poster (portal role 3): Everyone, the own parish, its vicariate, its diocese. Nothing else.
  - Diocese Poster (role 2) and Organization Poster (role 4): Everyone and any live diocese, vicariate or parish (JP-D3, JP-D4).
  - Every place must exist and not be deleted. A place the poster may not choose, or that does not exist, answers -6 (422, `AudienceInvalid`).
- **Default:** a new job (`usp_Job_Manage` 1) starts with the own place of a diocese or parish poster (the diocese, the parish). An organization has no place, so its new job starts with no audience. Existing jobs without audience rows get the same default in the script (development data only).
- **Publish and reopen** (6, 8) refuse a job with no audience: -9 (`AudienceMissing`, 422). The Preview / Publish dialog shows the API message.
- **Saving the audience:** allowed while Draft, Scheduled or Open, not Closed (-4, 409); other unit's job -1 (404). It replaces the set and sets `OpenToMovers`. When the job is Scheduled or Open and the set or the flag changes, one row goes to `JobAudienceHistory` (`JobId`, `ChangedBy`, `ChangedAt`, `OldPlaces` and `NewPlaces` as JSON text, `OldOpenToMovers`, `NewOpenToMovers`), append-only; a Draft is not logged.
- **Duplicate** (9) copies the audience rows and `OpenToMovers` into the new Draft in the same transaction.
- **The rule** `JobPortal.fn_VisibleJob(@AccountId)` (inline table-valued, set-based): the Open jobs (`Status` 2, `PublishAt` <= now, `ClosingDate` >= today, the same "today" as the state computation: UTC minus 12 hours, not deleted) with an audience row that is Everyone, or the account's diocese, vicariate or parish. The account's places come from `JobPortal.fn_AccountCurrent(@AccountId)` (re-read every request, JP0), never from the request. An account with no place (an organization user) sees Everyone jobs only. The movers part (JP-D12: a seeker's "Places I would work") is added in JP3, when `PreferencePlace` exists; the function header says so. JP4 joins every seeker query to it, and a hidden job answers "not found".
- **Place picker:** `GetAudiencePlaces` lists the places a poster may choose, paged on the server: kind (1, 2, 3), name prefix search, optional diocese filter for vicariates and parishes, each row `{ placeKind, placeId, name, parentName }` (parentName: the diocese of a vicariate, "vicariate, diocese" of a parish). For a Parish Poster it returns only the own three places.
- **Result codes:** `JobManageStatus` gains -9 `AudienceMissing`; -6 is reused for an invalid place. HTTP: -1 404, -2 403, -4 409, -6 422, -9 422.
- **As built after the reviews (script 697):** one rule, `JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, @PlaceKind, @PlaceId)`, used by save (2), publish (6), reopen (8) and duplicate (9). A place is live when its diocese is not deleted, a vicariate is in a live diocese, and a parish is a main parish (`MainParishId IS NULL`) in a live diocese (a Parish Poster's own mission parish is allowed). A Parish Poster may choose only while its own parish is live (else -2); the own places are compared as (kind, id) pairs, so a parish without a vicariate cannot open other places (security review, High). Publish and reopen answer **-10 `AudienceNotAllowed`** (422) when a stored place is no longer allowed or live; duplicate copies only the places that still pass. An **empty** place list is a valid save (no audience: the normal start of an organization job); publish then answers -9. The JSON length is refused in its own `IF` before any `ISJSON` / OPENJSON.

## 3. API contract (JSON names, camelCase)

```
Place          { placeKind: 0..3, placeId: number }                       (Everyone = { placeKind: 0, placeId: 0 })
PlaceView      { placeKind, placeId, name, parentName: string|null }

GET  Job/GetJobAudience?id=      -> { jobId, openToMovers: boolean, anyPlace: boolean, places: PlaceView[] }
                                     (anyPlace: true for a Diocese or Organization Poster, false for a Parish Poster)
PUT  Job/SaveJobAudience         <- { jobId, openToMovers: boolean, places: Place[] }      -> 200 "Updated successfully."
GET  Job/GetAudiencePlaces?placeKind=1..3&search=&dioceseId=&pageNumber=&pageSize=
                                  -> PagedResult<PlaceView>   (sorted by name, then id)
```

All `[Authorize][PosterAccess]` on `JobController`. `SaveJobAudience` carries `[RequestSizeLimit]` like the form saves.

## 4. Work breakdown

- [x] Database: `696_JobPortal_JobAudience.sql` (tables, default audience for existing jobs, `fn_VisibleJob`, `usp_JobAudience_Manage` 1 to 3, `usp_Job_Manage` re-created from the 694 text with 1, 6, 8, 9 changed); applied twice; `db-test-696-audience.sql` with the **visibility matrix** (poster kinds x seeker places x Everyone / place rows x states, the flag has no effect until JP3); plan check of `fn_VisibleJob` and of the place picker on realistic volume
- [x] Backend: enums, limits, DTOs and results, Params, StoredProcedure, repository, service, validators, the three actions on `JobController`, swagger text, `ApiActionName`, DI; build 0 / 0
- [x] Backend tests and the full suite
- [x] End to end: `e2e-phase2.ps1` directly and through the gateway; JP1b, JP1a, JP0 scripts again
- [x ] Frontend: Who Can See It step (Everyone or places; a Parish Poster picks from the own three; others search dioceses, vicariates, parishes; Also Open To People Who Want To Work Here), audience shown in Job Details and Preview; Publish shows the API message when the audience is missing; `npm run check` (exit 0 after the review fixes, 2026-12-04)
- [x] Standards and security review (findings fixed in `697_JobPortal_JobAudience_ReviewFixes.sql`, -10 `AudienceNotAllowed`, the known-deviations entry for `usp_JobAudience_Manage`; LOG 14:45 to 14:55)
- [x] Notes: JobPortal and Platform notes, script README, `Doc/`
- [ ] Owner click-through
- [ ] SUMMARY.md, close

## 5. Definition of done

As JP1a and JP1b: the gates of `.claude/skills/legacy-migration/references/gates.md`.
