# Phase 7 - Event Operations

State: Not Started | Depends on: 2 | Scope: budgets and expenses, checklist, contact directory, live streaming | Items: 39 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-B.17 | MVC page View Budgets `/view-budgets`: summary cards, grid, multi delete. | Build | Analyzed |  |
| E-B.18 | MVC page Add/Edit Budget `/add-budget` with expense (payment) grid and modal, attachment. | Build | Analyzed |  |
| E-B.22 | MVC `UploadFiles` payment attachment upload to `EMSPaymentAttachment` (and `SaveUniqueFile`). | Build | Analyzed |  |
| E-B.23 | API `get-budget-details` `[EMS].[BudgetDetails]` 1. | Build | Analyzed |  |
| E-B.24 | API `get-budget-detail-by-id` 5. | Build | Analyzed |  |
| E-B.25 | API `save-budget` 2 (returns new id). | Build | Analyzed |  |
| E-B.26 | API `get-budget` 4 (all budgets, dropdown). | Build | Analyzed |  |
| E-B.27 | API `delete-budget` 3 (csv ids). | Build | Analyzed |  |
| E-B.28 | API `save-payment` `[EMS].[SavePayementDetails]` 2 (over-balance rule -1). | Build | Analyzed |  |
| E-B.29 | API `get-payment-details` 1. | Build | Analyzed |  |
| E-B.30 | API `get-payment-details-by-id` 5. | Build | Analyzed |  |
| E-B.31 | API `delete-payment` 3. | Build | Analyzed |  |
| E-B.32 | MVC page Checklist `/view-checklist`: pending/completed lists, drag order, side panel, quick add. | Build | Analyzed |  |
| E-B.36 | API `get-check-list-details` `[EMS].[CheckListDetails]` 1 (DataSet). | Build | Analyzed |  |
| E-B.37 | API `get-check-list-by-id` 5. | Build | Analyzed |  |
| E-B.38 | API `save-check-list` 2 (return -1 / -99 / N volunteers). | Build | Analyzed |  |
| E-B.39 | API `delete-check-list` 3. | Build | Analyzed |  |
| E-B.40 | API `set-priority-check-list` 6. | Build | Analyzed |  |
| E-B.41 | API `setas-completed` 7 / 8. | Build | Analyzed |  |
| E-B.42 | API `save-sort-order` `[EMS].[SaveSortOrder]`. | Build | Analyzed |  |
| E-B.43 | API `get-checklist-by-filter` (dashboard widget) `[EMS].[GetDashboardEventsData]` 2. | Build | Analyzed |  |
| E-B.44 | MVC page Contact Directory `/contact-directory`: grid with search, favourites, volunteers merged. | Build | Analyzed |  |
| E-B.45 | MVC page Add/Edit Contact `/add-contact-directory`. | Build | Analyzed |  |
| E-B.47 | API `get-directory-details` `[EMS].[ContactDirectoryDetails]` 1 / 5 (DataSet). | Build | Analyzed |  |
| E-B.48 | API `save-contact-directory` (POST) 2. | Build | Analyzed |  |
| E-B.49 | API `get-category-details-contact` `[EMS].[SaveCategory]` 1. | Build | Analyzed |  |
| E-B.50 | API `delete-contact` (DELETE) 3. | Build | Analyzed |  |
| E-B.51 | API `set-priority-contact-list` (PUT) 6. | Build | Analyzed |  |
| E-B.52 | API `set-priority-volunteer-contact-list` (PUT) 6. | Build | Analyzed |  |
| E-B.68 | MVC page View Live Streaming `/view-live-stream`: grid and add/edit modal, join. | Build | Analyzed | Live stream: link-only model, Zoom API deferred |
| E-B.69 | MVC `ZoomIndex` Web SDK join page (client-side signature with key and secret). | Build | Analyzed | Live stream: link-only model, Zoom API deferred |
| E-B.70 | MVC `ZoomMeeting` SDK meeting page (uses VMS CDN files). | Build | Analyzed | Live stream: link-only model, Zoom API deferred |
| E-B.71 | MVC `CreateZoom` `/add-live-stream` legacy server-side meeting creation (hard-coded credentials). | Build | Analyzed | Live stream: link-only model, Zoom API deferred |
| E-B.72 | MVC `NewLiveStreaming` `/create-live-stream` legacy full-page form (volunteer layout). | Build | Analyzed | Live stream: link-only model, Zoom API deferred |
| E-B.73 | MVC `DeleteZoom` `/delete-live-stream` legacy delete. | Build | Analyzed | Live stream: link-only model, Zoom API deferred |
| E-B.74 | API `get-ems-live-streaming` `[EMS].[ZoomDetails_CRUD]` 1. | Build | Analyzed | Live stream: link-only model, Zoom API deferred |
| E-B.75 | API `savezoom-live-stream` creates Zoom meeting (api.zoom.us) then row, 2. | Build | Analyzed | Live stream: link-only model, Zoom API deferred |
| E-B.76 | API `delete-zoom-meetings` 4. | Build | Analyzed | Live stream: link-only model, Zoom API deferred |
| E-B.77 | API `get-zoommeeting-by-id` 3. | Build | Analyzed | Live stream: link-only model, Zoom API deferred |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase7.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

