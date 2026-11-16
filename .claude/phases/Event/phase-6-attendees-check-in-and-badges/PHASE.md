# Phase 6 - Event Attendees, Check-in and Badges

State: Not Started | Depends on: 5 | Scope: attendees, check-in, import and export, badge templates and printing | Items: 28 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-A.25 | Print badges attendee selection with role filter (`view-event-badges`). | Build | Analyzed |  |
| E-A.26 | Badge template collections (`view-event-badge-templates`, use/delete). | Build | Analyzed |  |
| E-A.27 | Add custom badge: background image + CKEditor text + preview (`add-custom-badge`). | Build | Analyzed |  |
| E-A.28 | Static badge pages one/two/three (`badge-one`, `badge-two`, `badge-three`). | Build | Analyzed |  |
| E-A.29 | Generate and print dynamic badges (`generate-dynamic-event-badges`). | Build | Analyzed |  |
| E-A.30 | Check-in attendees list with filters (`view-checkin-attendees`). | Build | Analyzed |  |
| E-A.31 | Check-in attendee entry page, scan/manual (`check-in-attendees`). | Build | Analyzed |  |
| E-A.32 | Manage attendees list with ticket type filter (`manage-attendees`). | Build | Analyzed |  |
| E-A.33 | Add / view attendee detail form (`add-attendees`, save unwired). | Build | Analyzed |  |
| E-A.34 | Import attendees: template, upload parse, editable review, import (`import-attendees`, `/EMS/Attendees/UploadFiles`). | Build | Analyzed |  |
| E-A.35 | Export blank attendee Excel template (`export-attendees`). | Build | Analyzed |  |
| E-A.79 | `get-attendees-details` check-in list. | Build | Analyzed |  |
| E-A.80 | `get-manage-attendees-details`. | Build | Analyzed |  |
| E-A.81 | `get-attendees-details-by-id`. | Build | Analyzed |  |
| E-A.82 | `delete-attendees`. | Build | Analyzed |  |
| E-A.83 | `set-checkin`. | Build | Analyzed |  |
| E-A.84 | `import-attendees` (API). | Build | Analyzed |  |
| E-A.85 | `save-eventregistration-details` (staff registration, no caller). | Build | Analyzed | Staff registration, no caller: decide in phase |
| E-A.91 | `get-event-badges-details`. | Build | Analyzed |  |
| E-A.92 | `upload-files` (badge image). | Build | Analyzed |  |
| E-A.93 | `save-badges-info`. | Build | Analyzed |  |
| E-A.94 | `customize-template-badges`. | Build | Analyzed |  |
| E-A.95 | `preview-badges`. | Build | Analyzed |  |
| E-A.96 | `update-preview-badges`. | Build | Analyzed |  |
| E-A.97 | `generate-dynamic-badges`. | Build | Analyzed |  |
| E-A.98 | `view-template`. | Build | Analyzed |  |
| E-A.99 | `delete-event-template`. | Build | Analyzed |  |
| E-A.117 | Attendee check-in flow. | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase6.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

