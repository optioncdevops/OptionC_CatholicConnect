# Phase 9 - Event Surveys and Feedback (Event side)

State: Not Started | Depends on: 2 | Scope: the shared survey engine (reused by Donor phase 5), event and default surveys, post-event evaluation and feedback | Items: 17 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-A.8 | Add event evaluation (`add-event-summary`, event dropdown + free-text answers). | Build | Analyzed |  |
| E-A.9 | View events evaluation (`view-events-summary`). | Build | Analyzed |  |
| E-A.59 | `get-event-feedback-by-id`. | Build | Analyzed |  |
| E-A.60 | `get-event-feedback`. | Build | Analyzed |  |
| E-A.61 | `save-event-feedback` (POST). | Build | Analyzed |  |
| E-B.88 | MVC page Post Event Survey list `/event-survey` (event and default tabs, share modal). | Build | Analyzed |  |
| E-B.89 | MVC page Survey builder `/admin-event-survey`. | Build | Analyzed |  |
| E-B.90 | MVC page Survey answers `/event-survey-question-details` (data from Donor API). | Build | Analyzed |  |
| E-B.91 | MVC public page `/participant-survey`. | Build | Analyzed |  |
| E-B.92 | MVC `/add-post-evaluation` static mock (orphan). | Build | Analyzed |  |
| E-B.93 | MVC `SurveyImageUpload` survey picture upload to `EventSurvey\<org>` (and `SaveSuveyImageFile`). | Build | Analyzed |  |
| E-B.94 | API `save-admin-event-survey` (POST) `[EMS].[SaveEventSurveyDetails]` 2. | Build | Analyzed |  |
| E-B.95 | API `fetch-event-survey` 1 (DataSet). | Build | Analyzed |  |
| E-B.96 | API `delete-event-survey` (DELETE) 3 (survey or question). | Build | Analyzed |  |
| E-B.97 | API `fetch-admin-event-survey` (POST, anonymous) `[EMS].[FetchEventSurvey]`. | Build | Analyzed |  |
| E-B.98 | API `share-event-survey` sends email per recipient. | Build | Analyzed |  |
| E-B.99 | API `save-participant-survey` (POST, anonymous) `[EMS].[SaveParticipantSurvey]`. | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase9.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

