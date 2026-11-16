# Phase 6 - summary

## Result

Phase 6 (requests, New Registrations, the public registration, notifications) is built and tested against the development database, direct and through the gateway, in two steps on 2026-11-13. State: **Testing**; the owner's browser click-through (`TEST.md` UI-1 to UI-8) and the confirmation of the defaults P34 to P38 (README questions 14 to 22) are open. 6.3 (the Mass and Facility request tabs) is deferred to phases 8 and 10.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 2 | `081_Parish_NotificationRequest.sql`, `082_Parish_Registration.sql` |
| Tables | 4 (+1 column) | `Parish.Notification`, `Parish.SacramentRequest`, `Parish.Registration`, `Parish.RegistrationMember`; `Parish.ParishSetting.RegistrationKey` |
| Table types | 1 | `Parish.RegistrationMemberType` |
| Procedures | 3 | `Parish.usp_Notification_Manage` (1 to 4), `Parish.usp_SacramentRequest_Manage` (1 to 3), `Parish.usp_Registration_Manage` (1 to 8) |
| Endpoints | 22 | Notification 5, SacramentRequest 8, PublicRegistration 3 (anonymous, rate limited), Registration 6; the Parish API now has 228 |
| Unit tests | +167 API, +93 Application | Parish 1,782 + 897; solution 5,158 |
| E2E | 19 cases in 2 scripts | `e2e-phase6-requests.ps1` 9, `e2e-phase6-registration.ps1` 10 |
| Frontend | 3 modules, 1 shared change | `modules/notifications`, `modules/registrations`, `modules/public-registration`; `IconButton` `badge` and `AppLayout` `headerActions` in the six apps |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings.
- `dotnet test CatholicConnect.slnx --no-build`: every project passes, 5,158 tests.
- Scripts 081 and 082 applied twice each (081 twice more before step B), `check_081.sql` 5 PASS, `check_082.sql` 9 PASS, both rolled back; the volume checks in the script headers.
- `e2e-phase6-requests.ps1` 9 / 9 direct and through the gateway; `e2e-phase6-registration.ps1` 10 / 10 direct and through the gateway (twice); `e2e-phase3.ps1` 41 / 41 direct after the family DTO split.
- `npm run check`: parish (82 tests) and the other five apps for the shared change; zero lint warnings.

## Differences from the plan

- `Parish.usp_Notification_Manage` has no insert action: the notifying procedures insert in their own transaction (a nested `INSERT ... EXEC` is not allowed).
- No draft and no access key for the public registration: the form is sent once and nothing is readable back (stricter than P37 as planned; README P37 rewritten).
- A member registration joins a family the approver picks; the approval generates the codes in every parish; refusals commit, never roll back.
- `/sacrament-request` is a page, not a dialog (F-21), because the five register modules may not import one module (F-1); `/register` uses the narrow `AuthShell` card; the registration link is shown on Registrations, not on General Settings.
- The phase 3 family DTOs and validators gained two bases (`FamilyContactDTO`, `FamilyMemberProfileDTO`) so the registration reuses their rules; no behaviour change (phase 3 e2e 41 / 41).

## Legacy defects fixed / not reproduced

- Anonymous staff endpoints that turned public drafts into portal accounts, with the approver from the request: now feature 3 and the token.
- Drafts readable and writable by sequential ids; the pastor's e-mail and mobile on the public card: gone.
- Approval with a cursor and no transaction, member codes from a count, accounts without a role row, random passwords mailed in clear text: one transaction, counter codes, no account and no mail (P35).
- Notifications of any user readable and markable anonymously, HTML content rendered: the token's user only, plain text.
- A register request decision that stored nothing and told nobody: the decider, the time and the note are stored and the requester is notified.
- The registration switch never checked on the server: checked.

## Not done / deferred

- 6.3 Mass and Facility request tabs (phases 8 and 10).
- Mail of decisions (mail is off).
- The diocese and parish chooser of the public page without a link (README question 19).

## Open items

- README questions 14 to 22 (defaults P34 to P38 and the step B choices).
- The first gateway run of `e2e-phase6-registration.ps1` right after the gateway started failed 8 cases whose cause was not captured; two later runs passed 10 / 10.
- The theme drift of event-acutis, event and donor (reported since phase 5) remains.

## Next phase

Phase 7 (ministries, activities, minutes of meeting), from `Doc/Migration/ParishPortal/README.md` section 4 and `MAPPING.md` rows 7.x.
