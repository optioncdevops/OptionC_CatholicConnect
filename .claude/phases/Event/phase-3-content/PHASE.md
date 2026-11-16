# Phase 3 - Event Content

State: **Testing** (2026-11-13: scripts 085 to 087, 3 controllers and 21 endpoints, `e2e-phase3.ps1` 80 / 80 direct and through the gateway on the scratch database; modules `speakers`, `sponsors`, `photo-gallery` in the `event` app, `npm run check` passes); open: scripts on `optionccom_parish`, the owner click-through, owner decisions P3-1 to P3-15 (recommended defaults in force) | Depends on: 2 (`dbo.Event`, `Event.EventSetting` with the Speakers / Sponsors / Photo Gallery switches, `Event.fn_EventIsCompleted`, the phase-2 file pattern of `EventFileController`) | Scope: speakers, sponsors, photo gallery | Items: 18 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number) | New objects: 3 scripts (085 to 087), 3 tables, 3 procedures, 3 controllers (21 actions), 3 page groups (frontend agent)

Started on 2026-11-13 by the owner's instruction while phases 0 and 2 are Testing (waiver logged in `PHASES.md`, "Plan changes"). Decisions in force (`Doc/Migration/Event/README.md`): EV1 tenant is the parish, EV9 users of the parish replace volunteers, EV12 files under the service `Doc_BasePath`, EV13 no legacy data copied; phase 2: P2-11 (no anonymous endpoint, the public portal is phase 5), P2-12 (secure upload, no thumbnails). The legacy procedure bodies are not available (no `.sql` in the legacy repository; the 13 files that name `[EMS].[SpeakersDetails]`, `[EMS].[GetExistingSpeakers]`, `[EMS].[SponsorsDetails]`, `[EMS].[Event_PhotoGallery]` and `[EMS].[Event_GetPhotoGallery]` are callers only): every rule below is re-specified from the callers (`EMS_SpeakersController`, `EMS_SponsorsController`, `EMS_PhotoGalleryController`, `PhotoGalleryController`, `speakers.js`, `sponsor.js`, `photogallery.js`, the cshtml pages) and the inventory `Inventory/B_event_support_modules.md` sections 2.1, 2.2 and 2.9; a rule the callers do not state is a decision P3-n of section 2.6.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | New | State |
|---|---|---|---|---|
| E-B.1 | MVC page Speakers `/speakers`: card list with add/edit modal, logo upload, existing-user toggle. | Build | page `/speakers` (frontend agent) on `Speaker/*` | Analyzed (page: frontend agent) |
| E-B.4 | MVC `UploadFiles` speaker logo upload to `EMSSpeakers` (and public `SaveUniqueFile` helper). | Build (the public helper action is not reproduced) | `Speaker/UploadSpeakerLogo`, `GetSpeakerLogo`, `DeleteSpeakerLogo` | Tested (API) |
| E-B.5 | API `get-speakers-details` (anonymous) `[EMS].[SpeakersDetails]` 1. | Build (staff, paged; anonymous list deferred to phase 5, P3-11) | `Speaker/GetSpeakers` | Tested (API) |
| E-B.6 | API `get-speakers-by-id` `SpeakersDetails` 5. | Build | `Speaker/GetSpeakerById` | Tested (API) |
| E-B.7 | API `get-existing-speakers` `[EMS].[GetExistingSpeakers]`. | Build (paged, P3-15) | `Speaker/GetExistingUsers` | Tested (API) |
| E-B.8 | API `save-speakers` (GET) `SpeakersDetails` 2, new or existing-user variant. | Build (POST / PUT, both variants, P3-2) | `Speaker/SaveSpeaker`, `UpdateSpeaker` | Tested (API) |
| E-B.9 | API `delete-speakers` `SpeakersDetails` 3. | Build (soft delete, P3-8) | `Speaker/DeleteSpeaker` | Tested (API) |
| E-B.10 | MVC page Sponsors `/sponsor-list`: logo cards, add/edit modal, amount or in-kind. | Build | page `/sponsors` (frontend agent) on `Sponsor/*` | Analyzed (page: frontend agent) |
| E-B.12 | MVC `UploadFiles` sponsor logo upload to `EMSSponsors` (and `SaveUniqueFile`). | Build | `Sponsor/UploadSponsorLogo`, `GetSponsorLogo`, `DeleteSponsorLogo` | Tested (API) |
| E-B.13 | API `get-sponsors-details` (anonymous) `[EMS].[SponsorsDetails]` 1. | Build (staff, paged; anonymous list deferred to phase 5, P3-11) | `Sponsor/GetSponsors` | Tested (API) |
| E-B.14 | API `get-sponsors-by-id` 5. | Build | `Sponsor/GetSponsorById` | Tested (API) |
| E-B.15 | API `save-sponsors` (GET) 2. | Build (POST / PUT, P3-4) | `Sponsor/SaveSponsor`, `UpdateSponsor` | Tested (API) |
| E-B.16 | API `delete-sponsors` 3. | Build (soft delete) | `Sponsor/DeleteSponsor` | Tested (API) |
| E-B.83 | MVC page Photo Gallery `/view-photo-gallery`: thumbnails, lightbox, delete. | Build (no thumbnails, P3-7) | page `/photo-gallery` (frontend agent) on `PhotoGallery/*` | Analyzed (page: frontend agent) |
| E-B.84 | MVC page Upload `/add-gallery` (Dropzone). | Build | the upload part of the gallery page (frontend agent) on `PhotoGallery/UploadPhotos` | Analyzed (page: frontend agent) |
| E-B.85 | MVC `SaveUniqueFile` `/EMS/PhotoGallery/SaveUniqueFile` upload, thumbnail, `[EMS].[Event_PhotoGallery]`. | Build (secure upload, P3-6) | `PhotoGallery/UploadPhotos` | Tested (API) |
| E-B.86 | API `get-photo-gallery` (anonymous) `[EMS].[Event_GetPhotoGallery]` 1. | Build (staff; anonymous view deferred to phase 5, P3-11) | `PhotoGallery/GetPhotos`, `GetPhoto` | Tested (API) |
| E-B.87 | API `delete-photo-gallery` 2. | Build (row and file, P3-8) | `PhotoGallery/DeletePhoto` | Tested (API) |

Not in scope (already Dropped in `MAPPING.md`): E-B.2 `/add-speaker` and E-B.11 `/add-sponsor` static mocks, E-B.3 the `GetSpeakers` stub.

## 2. Design

### 2.1 Tables (schema `Event`, rule 0.25: only the Event service uses them)

- **`Event.Speaker`** (script `085_Event_Speaker.sql`): Id int IDENTITY PK; EventId int NOT NULL FK `dbo.Event`; UserId int NULL FK `dbo.UserDetails` (an "existing user" speaker); FirstName, LastName nvarchar(100) NOT NULL; Email nvarchar(255) NOT NULL; JobTitle nvarchar(250) NULL; Organization nvarchar(100) NULL; Profile nvarchar(500) NULL; LogoFileName nvarchar(255) NULL (server-chosen); IsDeleted bit default 0; CreatedBy, CreatedAt, UpdatedBy, UpdatedAt (datetime2(3), UTC). Indexes (filtered `WHERE IsDeleted = 0`, script run with `sqlcmd -I`): `IX_Speaker_EventId_LastName_FirstName (EventId, LastName, FirstName, Id) INCLUDE (UserId, Email, JobTitle, Organization, Profile, LogoFileName)` (the list, its default sort and the name search, covering); `UX_Speaker_EventId_Email (EventId, Email)` (the duplicate rule, the e-mail sort and the narrowest index for the count); `UX_Speaker_EventId_UserId (EventId, UserId) WHERE IsDeleted = 0 AND UserId IS NOT NULL` (a user once per event); `IX_Speaker_UserId` (the foreign key).
- **`Event.Sponsor`** (script `086_Event_Sponsor.sql`): Id; EventId FK; Name nvarchar(100) NOT NULL; SponsorshipType tinyint NOT NULL (`CK` 1 Title Sponsor, 2 Associate Sponsor); DonationType tinyint NOT NULL; Amount decimal(18,2) NULL; ItemName nvarchar(150) NULL; ItemCount int NULL; `CK_Sponsor_Donation`: type 1 has an Amount > 0 and no item, type 2 has an item name and a count > 0 and no amount; LogoFileName; IsDeleted; audit columns. Indexes: `IX_Sponsor_EventId_Name (EventId, Name, Id)` and `IX_Sponsor_EventId_SponsorshipType (EventId, SponsorshipType, Name, Id)`, both filtered and covering the list columns.
- **`Event.EventPhoto`** (script `087_Event_EventPhoto.sql`): Id; EventId FK; FileName nvarchar(255) NOT NULL (server-chosen); CreatedBy, CreatedAt. Hard delete (the row and the file, P3-8). Index `IX_EventPhoto_EventId (EventId, Id) INCLUDE (FileName, CreatedAt)`.

No legacy data is copied (EV13). The legacy columns `WebSite` and `SocialLink` of the speaker (always sent empty) are not created.

### 2.2 Procedures and result codes

One `Event.usp_{Feature}_Manage` per feature, `@ActionId` first, in ascending order with no gap (a `DefaultNumber` member in the repository); `@ParishId` and `@UserId` always from the token. Every write first locks the event row (`UPDLOCK`) and checks, in this order: the event is of the parish and not deleted (0), it is not Completed (`Event.fn_EventIsCompleted`, -6), its module switch is on (`Event.EventSetting`, a missing row counts as on, -9). A read of an event of another parish answers no row (the service: 404). Every write procedure returns exactly one result set, one row `(Result, FileName)` (the phase 2 defect of an empty first result set is not repeated; checked by the hand tests and the end-to-end run).

| Procedure | ActionIds | Codes |
|---|---|---|
| `Event.usp_Speaker_Manage` | 1 insert (new id), 2 update, 3 delete (soft), 4 get by id, 5 list (three result sets: the event header `EventName, IsCompleted, IsModuleEnabled`, one page, the total count), 6 existing users (page of the active users of the parish with `IsSpeaker`, then the count), 7 set logo (`@FileName`, NULL removes it; returns the previous FileName), 8 get logo FileName | 0, -1 the e-mail or user is already a live speaker of the event (also 2601 / 2627), -3 the user is not an active user of the parish, -6, -9 |
| `Event.usp_Sponsor_Manage` | 1 insert, 2 update, 3 delete (soft), 4 get by id, 5 list (header, page, count), 6 set logo, 7 get logo FileName | 0, -6, -9 |
| `Event.usp_EventPhoto_Manage` | 1 add a photo, 2 delete a photo (returns its FileName), 3 get the FileName, 4 list (header, page, count). No update, so the numbering follows `Event.usp_EventImage_Manage` of phase 2 | 0, -6, -8 the event already has 200 photos, -9 |

Lists (backend 0.28): paged, sorted and searched in SQL, total count in the same call, one statement per sort and direction so each reads its index in order (`OPTION (RECOMPILE)`). Speakers: sort `name` (last name, first name, id; default) or `email` (the e-mail is unique among the live speakers of an event, so it is its own tie-breaker), prefix search on the first or last name. Sponsors: sort `name` (default) or `sponsorshipType` (then name, id), prefix search on the name. Photos: newest first; `sortBy=createdAt&sortDescending=false` gives oldest first. An unknown sort falls back to the default. The plan check on 100,000 rolled-back rows per table is in the script headers and `TEST.md` section 4.

### 2.3 Backend (Event service)

| Controller (feature, rule) | Actions | DTO in -> Result out |
|---|---|---|
| `SpeakerController` (`EventFeature.Speakers` 8) | `GET GetSpeakers`, `GET GetSpeakerById?eventId&id`, `GET GetExistingUsers`, `GET GetSpeakerLogo?eventId&id`, `POST SaveSpeaker?eventId`, `POST UploadSpeakerLogo?eventId&id` (multipart `file`), `PUT UpdateSpeaker?eventId&id`, `DELETE DeleteSpeaker?eventId&id`, `DELETE DeleteSpeakerLogo?eventId&id` | `EventContentQueryDTO : PagedQueryDTO` (EventId) -> `EventContentPage<SpeakerResult> : PagedResult<T>` (adds `EventName`, `IsCompleted`, `IsModuleEnabled`); `SpeakerDTO` (UserId?, FirstName, LastName, Email, JobTitle, Organization, Profile); `SpeakerResult : ContentLogoResult` (Id, LogoFileName); `SpeakerUserResult : CoordinatorResult` (adds IsSpeaker); `EventLogoDTO` of phase 2 |
| `SponsorController` (`Sponsors` 9) | the same eight actions without `GetExistingUsers` | `SponsorDTO` (Name, SponsorshipType, DonationType, Amount?, ItemName?, ItemCount?) -> `SponsorResult : ContentLogoResult` |
| `PhotoGalleryController` (`PhotoGallery` 10) | `GET GetPhotos`, `GET GetPhoto?eventId&id`, `POST UploadPhotos?eventId` (multipart `files`), `DELETE DeletePhoto?eventId&id` | `EventPhotosDTO` (Files) -> `EventContentPage<EventPhotoResult>` (Id, FileName, CreatedAt) |

Every controller `[Authorize]` and `[FeatureAccess]` (GET needs Read Only or Read/Write, any other verb Read/Write), one return line, ids in the query string, Swagger text in `EventSwaggerOperationDocs.{Speaker,Sponsor,PhotoGallery}`, action names in `ApiActionName.Event` (+21). Services own the only try/catch, `ResultArgs`, `AppLogger`; the outcome codes are the shared `ContentSaveStatus` (numbers aligned with `EventSaveStatus`) mapped to: 0 -> 404 "No Record Found.", -1 -> 409 "A Speaker With This Email Or User Already Exists For This Event.", -3 -> 422 "The Selected User Is Not Valid.", -6 -> 409 "This Event Is Completed And Cannot Be Changed." (phase 2 text), -8 -> 422 "An Event Can Have At Most 200 Photos.", -9 -> 409 "The Speakers / Sponsors / Photo Gallery Module Is Switched Off For This Event."; success "Saved Successfully." (201 for an add, 200 for a logo), "Updated Successfully.", "Deleted Successfully.". Validators (authoritative, limits in `SpeakerLimits`, `SponsorLimits`, `PhotoGalleryLimits` of `EventLimits.cs`): `EventContentQueryDTOValidator` (event > 0 and `PagedQueryDTOValidator`), `SpeakerDTOValidator`, `SponsorDTOValidator`, `EventPhotosDTOValidator`; the speaker and sponsor logos reuse `EventLogoDTOValidator` of phase 2. `Params.Common` now also holds `FileName` (moved from `Params.EventFile`, three controllers use it); new `Params.Speaker`, `Params.Sponsor`, an empty `Params.PhotoGallery`. `StoredProcedure.SpeakerManage`, `SponsorManage`, `EventPhotoManage`. `EventFilePaths.SpeakerLogoFolder` (`Events/Speakers`), `SponsorLogoFolder` (`Events/Sponsors`), `GalleryFolder` (`Events/Gallery`). The user and the parish come from `UserContextData`; no DTO carries a parish, an event of the body, or an audit field.

### 2.4 Files (P3-5, P3-6)

As phase 2 (rule 0.18): every file under the Event service `ApplicationFilePath:Doc_BasePath`, a server-chosen name `{Guid:N}{extension}` (the client name is never used: the legacy kept it, with path traversal and overwrite), the type checked by extension and by the first bytes (PNG `89 50 4E 47`, JPEG `FF D8 FF`), the row written first and the file second (a failed save removes the row or restores the previous logo), a delete removes the row first and the file second (a failed file delete is logged, not shown), files read only through the authenticated Get actions (the app loads them as blobs). The legacy accepted `.gif` for logos: not accepted (as P2-12).

### 2.5 Frontend (built by the frontend agent from `API-CONTRACT.md`)

Three pages in the `event` app, each scoped to one event (an event picker with server search when the URL has no `?eventId=`, as `/event-settings`): Speakers (cards: logo, name, job title, e-mail, profile; Add / Edit form with the "New" / "Existing User" choice, the user picker on `GetExistingUsers`, the logo field), Sponsors (logo cards; form with Type Of Sponsorship and Type Of Donation, Amount or Item Name and Item Count), Photo Gallery (grid newest first, lightbox, Upload, Delete). Write controls hidden for a Read Only role, for a Completed event (`isCompleted`) and when the module is off (`isModuleEnabled`); the server refuses anyway. Toasts show the page title and the API message unchanged.

### 2.6 Decisions of this phase (defaults, owner to confirm)

| Id | Decision | Why |
|---|---|---|
| P3-1 | Three tables in schema `Event` (`Speaker`, `Sponsor`, `EventPhoto`), each row owned by one event of the token's parish; nothing in `dbo` | rule 0.25: only the Event service uses them (the dashboards of phase 10 read them in the Event service) |
| P3-2 | A speaker is "new" (typed names and e-mail) or an "existing user" (an active, not deleted `dbo.UserDetails` of the same parish); the user's first name, last name and e-mail are copied at each save and update; the legacy user image (`UserImages\<OrgId>`, a bug) is not reproduced, an existing-user speaker may carry an uploaded logo like any other. An e-mail, and a user, is a live speaker of an event at most once (-1; the legacy "already exists" rule was in the procedure, its key unknown) | the legacy page could not save the existing-user variant (inventory defect 12); a copy keeps the list on one indexed table |
| P3-3 | Speaker limits: names 100 and e-mail 255 (the column sizes of `dbo.UserDetails`, so a copied user always fits; the legacy form had 50), job title 250 and profile 500 (legacy), organization 100 (legacy box never sent: now stored; the length is an assumption); names hold letters, spaces, apostrophes, hyphens and periods (legacy: letters only); `WebSite` and `SocialLink` dropped (always sent empty) | parity of the form, no field that never saves |
| P3-4 | A sponsor has a type of sponsorship (1 Title Sponsor, 2 Associate Sponsor: the legacy fixed list) and a type of donation (1 Amount: decimal(18,2) above 0 and at most 9,999,999.99, the 10-character legacy field; 2 In Kind Gifts: item name 150 and count 1 to 99,999,999, the 8-digit legacy field); the fields of the other type are stored empty; the name is 100 characters without `<` `>` (legacy letters-only keydown would refuse "Domino's 2"); no duplicate rule (the legacy had none; a sponsor may give money and goods as two rows) | legacy rules kept, defects not (success toast on a failed save, `ItemCount` as text) |
| P3-5 | Speaker and sponsor logos follow the organizer logo of phase 2: PNG or JPEG by extension and signature, at most 1 MB, declared name at most 100; uploaded after the row is saved; a new logo replaces and removes the old file; `DeleteSpeakerLogo` / `DeleteSponsorLogo` remove it (the legacy "Remove" link) | one rule for every logo of the repository; the legacy "2 MB, 200x200" note was never enforced |
| P3-6 | Gallery photos: PNG or JPEG, at most 5 MB each, 1 to 10 files per request and at most 9 MB per request (the gateway accepts a body of at most 10 MB), at most 200 photos per event (-8); server names in `Events/Gallery`; the client name is not stored; newest first | the legacy had no limit at all (inventory defects 4, 5, 20); camera photos are larger than the 2 MB cover limit |
| P3-7 | No thumbnails (same as phase 2 question 3: no imaging package in the repository); the grid loads the photos through `GetPhoto` | the legacy `System.Drawing` thumbnail failed silently and the grid showed the full image anyway |
| P3-8 | Speakers and sponsors are soft deleted (`IsDeleted`; the logo file stays, as the files of a soft-deleted event, P2-6); a photo is hard deleted, the row first and the file second | the legacy deleted rows and left every file; a deleted photo has no reason to be kept |
| P3-9 | A Completed event locks every write of the three features (-6, 409, the phase 2 message); reads stay allowed; reopening the event (phase 2 `UpdateEventStatus`) unlocks them | the legacy disabled the pages at status 3 in the browser only (inventory "Disabled when status = 3"); the instruction of the phase. Photos taken at the event are uploaded before it is set Completed, or after a reopen |
| P3-10 | The module switches of the event settings are enforced on the server: a write when `SpeakersEnabled`, `SponsorsEnabled` or `PhotoGalleryEnabled` is off answers -9 (409); reads stay allowed and every list returns `isModuleEnabled` | the legacy only hid the menu entry (inventory defect 33, phase 2 note 2.6) |
| P3-11 | No anonymous endpoint: the legacy anonymous `get-speakers-details`, `get-sponsors-details` and `get-photo-gallery` (used by the participant pages) become staff endpoints here; the public read-only lists belong to the participant portal of phase 5 (its `PublicEventController`: published events only, no e-mail of a speaker, a rate limit) | P2-11; the legacy anonymous reads accepted any event id |
| P3-12 | Rights: `SpeakerController` on `EventFeature.Speakers` (8), `SponsorController` on `Sponsors` (9), `PhotoGalleryController` on `PhotoGallery` (10); GET with Read Only or Read/Write, any other verb Read/Write | the menu pages of phase 0 |
| P3-13 | Speakers, sponsors and photos do not block deleting an event (they are its own content; the soft delete keeps them with the event); `Event.usp_Event_Manage` is not changed | the "in use" rule of P2-6 is for records that refer to the event from outside (tickets sold, bookings, donations) |
| P3-14 | An in-kind sponsor is not copied into the in-kind gift items; the link (legacy `SponsorsId` of `DonationInKindItems`) is for phase 8 to decide | inventory open question 6; the donation tables are built by Donor phase 2 |
| P3-15 | `GetExistingUsers` lists the active users of the parish (the coordinator rule of P2-9), paged with a prefix search, each row flagged `isSpeaker` for the event | the legacy returned every user of the organisation unpaged |

## 3. Optimisations (legacy -> new) and legacy defects fixed

| Legacy | New |
|---|---|
| `GetSpeakersDetails` / `GetSponsorsDetails` / `GetPhotoGallery` returned every row of an event as a JSON string, anonymous, any event id | paged, sorted and searched in SQL with the total count and the event header in one call, covering filtered indexes, plan checked on 100,000 rows; authenticated and scoped to the token's parish |
| Save and delete as HTTP GET with the whole record in the URL; `OrgId`, `EventId`, `UserId` from the browser | `POST` / `PUT` / `DELETE` with a body; parish and user from the token; the event in the query string checked against the parish |
| Uploads anonymous (MVC), client file names, no type, size or count check, files in the static folder (stored XSS), the gallery folder chosen by the client's `orgid` / `eventid` | authenticated, validated by extension and signature, server-named, under the service `Doc_BasePath`, served only through authenticated actions |
| Gallery delete passed the photo id in `EventID` and left the files on disk | `DeletePhoto?eventId&id` removes the row and the file |
| The existing-user speaker could not be saved (the Save button hidden in that mode) | both variants saved by one endpoint |
| Sponsor save showed success even when it failed; modal closed before the answer | an explicit status and message on every outcome |
| Completed lock and module switches in the browser only | enforced by the procedures (-6, -9) |
| Thumbnail by `System.Drawing` that failed silently | no thumbnail (P3-7) |

Not reproduced and listed as Dropped in the log: the public `SaveUniqueFile` helper actions of the Speakers and Sponsors MVC controllers, the `/add-speaker` and `/add-sponsor` mocks and the `GetSpeakers` stub (already Dropped in `MAPPING.md`), the speaker `WebSite` and `SocialLink` fields (always empty), the speaker `UserImages\<OrgId>` picture rule.

## 4. Work breakdown

- [x] Design written (this file); owner confirmation of P3-1 to P3-15 open
- [x] Database: scripts 085 to 087 applied twice to the scratch database `CcEventScratch` (exit 0 each time); every ActionId hand-tested; plan check on 100,000 rolled-back rows per table (headers of the scripts and `TEST.md`)
- [x] Backend: limits, messages (30 `EventMessages`, 21 `EventLogMessages`), `EventFilePaths`, `ApiActionName.Event` (+21), `StoredProcedure` (+3), `Params` (`Common.FileName`, `Speaker`, `Sponsor`, `PhotoGallery`), DTOs and Results with inheritance, 3 repositories, 3 services, 4 validators, 3 controllers, DI, Swagger text
- [x] Tests in the mirrored folders: Event API.Tests 349 -> 567, Application.Tests 174 -> 319; build 0 / 0; style greps clean
- [x] End to end: `e2e-phase3.ps1` 80 / 80 direct and 80 / 80 through the gateway; regression `e2e-phase2.ps1` 154 / 154, `e2e-phase1.ps1` 86 / 86, `e2e-phase0.ps1` 36 / 36 direct
- [x] `API-CONTRACT.md` for the frontend agent
- [x] Frontend: the three pages in the `event` app, `npm run check` (frontend agent; verified by the session 2026-11-13)
- [x] Notes in both places (Event and Platform backend and database notes, `Source/Database/2.Script/README.md`), `MAPPING.md` API rows, `LOG.md`, `TEST.md`
- [x] `SUMMARY.md`, `PHASES.md` (the lead)
- [ ] Scripts 085 to 087 on `optionccom_parish` (not reachable from the session) and the end-to-end run there; owner click-through

## 5. Definition of done

The gates of skill section 6 for every item above: every row of section 1 Tested (API) and the pages built and checked by `npm run check`; scripts 085 to 087 applied twice to `optionccom_parish` with the plan figures of the headers confirmed there; build 0 / 0 and every test passing; `e2e-phase3.ps1` passing against the development database through the gateway; the server-side Completed lock and module switches proven (cases E3-90 to E3-96); no anonymous endpoint; no secret in a file; the owner's click-through stays `Not Run` until the owner runs it.
