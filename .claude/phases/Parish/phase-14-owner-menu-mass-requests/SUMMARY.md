# Phase 14 - summary

## Result

Phase 14 is the Parish half of the owner instruction of 2026-11-19 (decisions O3, O5, O6, O7 of `Doc/Migration/OptionCDioceseApi/03-implementation-plan.md`): the owner's Parish menu with the role 10 Member defaults (P14-A), Mass Requests and the Mass Request report 75 (P14-B, which reverses P51 / P65 for features 62 and 75 only) and the Parish 360 View (P14-C). All three are built, unit-tested and checked against the development database; the security and standards reviews are done and their fix pack (script 151 and code) is applied and re-tested.

State: `Testing` (2026-11-19). Nothing is Verified: the owner's browser check (`TEST.md` UI-1 to UI-6) is open.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 4 | `148_Parish_ModuleFeature_OwnerMenu.sql` (A), `149_Parish_MassRequest.sql` (B), `150_Parish_Parish360.sql` (C), `151_Parish_Phase14_ReviewFixes.sql` (fix pack); next free number 152 |
| Menu rows | 83 (81 active) | new 111 Parish 360 View, 112 Notifications; 62 Mass Requests and 75 Mass Requests (General Reports) back with their legacy ids; 59 and 64 hidden; role 10 Member 17 default rights |
| Tables | 1 | `Parish.MassRequest` |
| Indexes | 9 | `IX_MassRequest_List`, `_MemberId`, `_FamilyId`, `_ChurchId` (149); `IX_MassRequest_Status`, `_LastName`, `_FirstName`, `_DedicatedTo`, `_Intention` (151) |
| Functions | 1 | `Parish.fn_ParishCounts` (inline; read by the dashboard and the 360 View) |
| Procedures | 2 new, 1 re-created | `Parish.usp_MassRequest_Manage` 1 to 8, `Parish.usp_Parish360_Get`; `Parish.usp_Dashboard_Get` over the function (same rows) |
| Endpoints | 13 in 3 controllers | MassRequest 9, MassRequestReport 3 (`Controllers/Report`), Parish360 1; Parish 553 in all |
| Feature constants | 4 | `ParishFeature` 62, 75, 111, 112 (112 controls the menu entry only); `ParishRoleIds.Member` replaces `MassRequestLimits.MemberRoleId` and `SacramentLimits.MemberRoleId` |
| Unit tests | +114 API, +76 Application | Parish 4,524 + 2,258; the full solution measured 15,825 before the last 5 Application tests (about 15,830) |
| Database tests | 3 row checks, 3 plan checks | `db-test-149` 32 / 32 + 2 THROW, `db-test-150` cases A to E, `db-test-151-rights` 5 / 5; `db-plan-149`, `db-plan-150`, `db-plan-151` |
| E2E | 19 cases in 2 scripts | `e2e-phase14-mass-requests.ps1` 11 / 11, `e2e-phase14-parish-360.ps1` 8 / 8 |
| Frontend | 2 modules, 1 report page | `modules/mass-requests` (`/mass-requests`, `/add-mass-request`, `/edit-mass-request`, the staff and the member view), `modules/parish-360` (`/parish-360`), `/mass-request-report` in `modules/reports`; no shared file changed |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors and 0 warnings after every step and after the fix pack.
- `dotnet test CatholicConnect.slnx`: 15,825 passed in 16 projects, 0 failed (before the security fix); the Parish projects after the fix pack: API 4,524, Application 2,258.
- Scripts 148 to 151 each applied twice to `optionccom_parish` (exit 0); the row checks pass and every plan check is recorded in the script headers and `TEST.md` DB-9 to DB-11.
- `npm run check` in `parish` passes after each step and after the fix pack.
- The two e2e scripts pass against the Parish API on the development database; `e2e-phase13-dashboard.ps1` 8 / 8 again after script 150 and after the fix pack.

## Differences from the plan

- Script 151 was not planned: the review fix pack corrects the rights of 62 and 75 (they follow 6 Members, not 57 / 74 as script 148 copied), the 360 own-family lookup (the parish checked) and the speed of the mass request search and member lookup, and adds five indexes.
- The approval of a mass request is on the Mass Requests list, not on a New Registrations tab (MAPPING 6.3).
- The 360 View has no schools card (the plan put it after D11-A; see "Open items").
- Notifications (112) controls only the menu entry: `NotificationController` keeps no `[FeatureAccess]` so the header bell works for every role.
- Server rules for role 10 beyond the menu rights: `InstitutionMember/SearchPeople`, the mass request decisions and member search are refused; the pastor's mobile (Dashboard, 360 View) and the parish profile `Notes` are blanked.

## Legacy defects fixed / not reproduced

- MR-1: the member view and "only while Requested" were checked in the browser only; now on the server.
- MR-2: every visitor had UserId 0, so two visitors could not ask for the same date; visitors are not compared now, and a rejected request no longer blocks a new one for the same member and date.
- MR-3: the paid date was written on a rejection too; the amount is kept only with an approval.
- MR-4: the decision mail was not detached and not logged; it goes through the shared mail service and a failure is logged.
- The delete had no status check on the server; report 75 ignored `@ParishId` and listed every parish and had no right check.
- The legacy table was a heap with no key or index.

## Not done / deferred

- The schools card of the Parish 360 View.
- The first-control focus of the staff view of the mass request form (the shared `RadioGroup` and `OptionPicker` have no `autoFocus` prop; a change in the six apps).
- A run of the e2e scripts through the gateway (not recorded in `LOG.md`).

## Open items

1. Schools card of the 360 View: the parish's schools come from the legacy OptionC Diocese API, which only the Diocese API forwarder reaches; a Parish caller has no Diocese token. Owner decision needed.
2. `autoFocus` on the shared `RadioGroup` / `OptionPicker` (six apps, rule F-15) for the staff view of the mass request form.
3. The owner's browser check (`TEST.md` UI-1 to UI-6).
4. Existing-pattern conflicts recorded by the standards review, mirrored and not changed (owner decision): the service `#region Helpers` and repository helper methods (rules 0.7, 0.17.2; about 45 Parish repositories) and parameter names redeclared per controller class in `Params.cs`.
5. `/// <inheritdoc/>` in the Donor test fakes (`DonationFakes.cs`, `PledgeFakes.cs` in the Donor API and Application test projects) breaks rule 0.8; for Donor work (`.claude/architecture/Donor/backend.md` section 8).
6. Script 148 copies the rights of 57 / 74 only where a row is missing: run 151 again after any re-run of 148.

## Next phase

No Parish phase 15 is planned. Next: the owner's browser check of phases 0 to 14, the decision on the schools card, then `Verified` and `Closed` per phase (`.claude/phases/Parish/PHASES.md`).
