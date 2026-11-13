# Phase 2 - Event Event Core

State: Not Started | Depends on: 1 | Scope: events (create, edit, view, list, delete, status lifecycle), greetings, cover image and logo, event settings, organisation profile; creates dbo.Event | Items: 22 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-A.2 | Events list with tabs All/Ongoing/Upcoming/Past, search, server paging 10 (`view-events`). | Build | Analyzed |  |
| E-A.3 | Event create/edit/view form (`event-basic-info`, 25 fields, save-event, get-event-detail-by-id, delete-event). | Build | Analyzed |  |
| E-A.4 | Event settings module toggles (`event-settings`, save/get-event-settings in Settings API). | Build | Analyzed | Event settings |
| E-A.10 | Cover image upload (`/EMS/Event/UploadFiles`, thumbnail 150x150). | Build | Analyzed |  |
| E-A.11 | Organizer logo upload (`/EMS/Event/UploadLogo`). | Build | Analyzed |  |
| E-A.49 | `save-event` create/update event. | Build | Analyzed |  |
| E-A.50 | `view-events` paged event list by status (anonymous). | Build | Analyzed |  |
| E-A.51 | `get-all-event-data` coordinators, categories, statuses. | Build | Analyzed |  |
| E-A.52 | `get-coordinators-data` event co-ordinators. | Build | Analyzed |  |
| E-A.53 | `get-event-detail-by-id` (anonymous). | Build | Analyzed |  |
| E-A.54 | `delete-event`. | Build | Analyzed |  |
| E-A.55 | `get-volunteer-detail-by-id`. | Build | Analyzed |  |
| E-A.56 | `update-greetings`. | Build | Analyzed |  |
| E-A.57 | `update-event-status`. | Build | Analyzed |  |
| E-A.58 | `get-event-by-id` (anonymous, DataTable or JSON string). | Build | Analyzed |  |
| E-A.114 | Event lifecycle, status and menu gating. | Build | Analyzed |  |
| E-B.78 | MVC page Add/Edit Organization Profile `/add-organization-profile`. | Build | Analyzed |  |
| E-B.81 | API `get-organization-add-data` `[EMS].[OrganizationProfileDetails]` 1 (4 lookups). | Build | Analyzed |  |
| E-B.82 | API `save-organization-profile` 2. | Build | Analyzed |  |
| E-B.142 | MVC Event Settings page `/event-settings` (feature toggles, part-A controller). | Build | Analyzed |  |
| E-B.147 | API `save-event-settings` `[EMS].[SaveEventSettings]` 2. | Build | Analyzed |  |
| E-B.148 | API `get-event-settings` 1. | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase2.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

