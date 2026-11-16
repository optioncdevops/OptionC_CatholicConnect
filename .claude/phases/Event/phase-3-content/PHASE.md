# Phase 3 - Event Content

State: Not Started | Depends on: 2 | Scope: speakers, sponsors, photo gallery | Items: 18 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-B.1 | MVC page Speakers `/speakers`: card list with add/edit modal, logo upload, existing-user toggle. | Build | Analyzed |  |
| E-B.4 | MVC `UploadFiles` speaker logo upload to `EMSSpeakers` (and public `SaveUniqueFile` helper). | Build | Analyzed |  |
| E-B.5 | API `get-speakers-details` (anonymous) `[EMS].[SpeakersDetails]` 1. | Build | Analyzed |  |
| E-B.6 | API `get-speakers-by-id` `SpeakersDetails` 5. | Build | Analyzed |  |
| E-B.7 | API `get-existing-speakers` `[EMS].[GetExistingSpeakers]`. | Build | Analyzed |  |
| E-B.8 | API `save-speakers` (GET) `SpeakersDetails` 2, new or existing-user variant. | Build | Analyzed |  |
| E-B.9 | API `delete-speakers` `SpeakersDetails` 3. | Build | Analyzed |  |
| E-B.10 | MVC page Sponsors `/sponsor-list`: logo cards, add/edit modal, amount or in-kind. | Build | Analyzed |  |
| E-B.12 | MVC `UploadFiles` sponsor logo upload to `EMSSponsors` (and `SaveUniqueFile`). | Build | Analyzed |  |
| E-B.13 | API `get-sponsors-details` (anonymous) `[EMS].[SponsorsDetails]` 1. | Build | Analyzed |  |
| E-B.14 | API `get-sponsors-by-id` 5. | Build | Analyzed |  |
| E-B.15 | API `save-sponsors` (GET) 2. | Build | Analyzed |  |
| E-B.16 | API `delete-sponsors` 3. | Build | Analyzed |  |
| E-B.83 | MVC page Photo Gallery `/view-photo-gallery`: thumbnails, lightbox, delete. | Build | Analyzed |  |
| E-B.84 | MVC page Upload `/add-gallery` (Dropzone). | Build | Analyzed |  |
| E-B.85 | MVC `SaveUniqueFile` `/EMS/PhotoGallery/SaveUniqueFile` upload, thumbnail, `[EMS].[Event_PhotoGallery]`. | Build | Analyzed |  |
| E-B.86 | API `get-photo-gallery` (anonymous) `[EMS].[Event_GetPhotoGallery]` 1. | Build | Analyzed |  |
| E-B.87 | API `delete-photo-gallery` 2. | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase3.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

