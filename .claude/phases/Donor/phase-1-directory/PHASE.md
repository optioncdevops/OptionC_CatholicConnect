# Phase 1 - Donor Directory

State: Not Started | Depends on: 0 | Scope: donor list, donor profile, groups, organisations, import wizard and revert, subscription, donor rights | Items: 8 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.18 | Donor List (individual / group / OptionC group), filters, detail modal, delete, promote/demote admin, revert last import. | Build | Analyzed |  |
| D-A.19 | Add Donor and donor profile (39 fields, physical/mailing address, photo, phone masks) incl. new-donor password mail. | Build | Analyzed |  |
| D-A.20 | Import Donors wizard: 19-column .xlsx template, header validation, preview/edit/validate, 300-row batches, duplicate-email check, OptionC... | Build | Analyzed |  |
| D-A.34 | Subscription (organisation and group subscribe/unsubscribe, history, inverted flag semantics). | Build | Analyzed |  |
| D-A.35 | Donor Rights (DMS access rights list and save) and donor permission promote/demote. | Build | Analyzed |  |
| D-A.39 | File uploads (donor photo, import workbook) defects: public web-root staging, client file names, delete of client-supplied names, no size... | Build | Analyzed |  |
| D-A.40 | Import contract defects: three different header sets, `$`-joined columns, culture dates, `IsTruncate` misuse, first-row removal, null `dt... | Build | Analyzed |  |
| D-A.44 | No server-side paging/sorting/search anywhere; all grids client-side over full result sets. | Merged | Merged | Server paging applied everywhere (rule 0.28) |
| D-B.29 | Group screens (`group-add`, `group-list`, `org-view`, `organization-add`) and `MailSentForNewMembers` group invitation mail with encrypte... | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase1.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `donor` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

