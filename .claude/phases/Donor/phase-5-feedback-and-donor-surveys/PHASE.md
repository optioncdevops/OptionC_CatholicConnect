# Phase 5 - Donor Feedback and Donor Surveys

State: Not Started | Depends on: 0, Event phase 9 | Scope: donor feedback with admin replies, donor side of surveys on the survey engine built in Event phase 9 | Items: 9 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-B.10 | Feedback add screen (`feedback-add`): org, event, type, 500-char description, own feedback list; APIs `savefeedback-donor`, `getfeedback-... | Build | Analyzed |  |
| D-B.11 | Admin feedback replies screen (`feedback-reply`): filters donor/event/type/dates, reply 500 chars; APIs `getfeedback-donoradmin`, `savefe... | Build | Analyzed |  |
| D-B.13 | Survey list (`survey`): event and default survey tabs, delete only when no answers (UI rule), edit/view links; API `fetch-survey-details`... | Build | Analyzed |  |
| D-B.14 | Survey create/edit (`admin-survey`): title (100), event, image, 3 question types, option rules, duplicate title check, XML payload to `Do... | Build | Analyzed |  |
| D-B.15 | Default survey editor and report (`default-survey`, `default-survey-report`): super admin only by layout, OrgId 0/EventId 0, own image fo... | Build | Analyzed |  |
| D-B.16 | Donor survey list and answer/view screens (`donor-survey-details`, `donor-survey`): positional option answers, EventId not stored, API `f... | Build | Analyzed |  |
| D-B.17 | Survey answered details (`survey-question-details`) and survey report (`survey-report`, option filter via `fetch-options-values`): comma-... | Build | Analyzed |  |
| D-B.18 | Survey settings (`survey-setting`): enable default and/or event survey per organization, exactly one rule, GET on page load creates row; ... | Build | Analyzed |  |
| D-B.19 | Survey share by e-mail (`share-survey`): UI unreachable, template text, injected Url/SurveyName, unencrypted link; `Donor.FetchShareSurve... | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase5.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `donor` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

