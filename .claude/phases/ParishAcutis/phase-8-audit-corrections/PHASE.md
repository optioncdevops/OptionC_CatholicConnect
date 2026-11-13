# Phase 8 - Audit corrections (2026-11-13)

State: Testing (built and tested through the API; frontend built, not run against the live API, not clicked through) | Depends on: phases 0 to 7 | Source of the work: a three-way re-audit of the legacy Acutis portal (`D:\Project\OptionC_CHMS`: frontend `optionc-acutis`, backend `Areas/Acutis` + shared controllers, database objects) against the new system, requested by the owner

## 1. Scope (what the audit found and what was done)

| # | Finding (audit) | Action | State |
|---|---|---|---|
| 1 | User Rights for the Parish portal (MAPPING 5.2, "Blocked" was stale: `Parish.ModuleRight` exists since scripts 054 / 057) | script 068: `usp_UserRight_Manage` version 3 with portal 3, `GetRightParishes`, `parishId` on roles / rights / save; frontend Parish option and selector | Tested |
| 2 | Cross-service regression: parish-added roles (RoleType 2 with `ParishId`) showed in the Acutis Data Acquisition grid and could be renamed or deleted there; in-use checks missed `Parish.*` | script 069 (`usp_SupportData_Manage`) | Tested |
| 3 | Parish delete / in-use ignored `Parish.Family`, `Member`, `MemberSacrament`, other `Parish.*` tables | script 070 (`usp_Parish_Manage` version 4) | Tested |
| 4 | Diocese / parish settings on create (auto-code prefixes) | not changed: the legacy algorithm (`dbo.GetAbbreviation`) is not available; proposed decision D-B6 | Owner decision |
| 5 | Self profile: the legacy profile page showed contact data and the photo; a role without the User Details right could not see its own photo | script 071: `Authentication/GetProfile`, `GetMyPhoto`; frontend profile card, header avatar photo, "Profile" account-menu entry | Tested (API), built (UI) |
| 6 | Country list order (legacy: United States first) | script 072 | Tested |
| 7 | Hygiene: unknown-ActionId `THROW` missing in three Parish procedures (script 073); `UX_Role_RoleType_Name` also covered parish roles, so two parishes could not share a role name (script 074, found by the e2e work); README rows for 063 to 066; go-live README said role 36 | done | Tested |
| 8 | Grid export: legacy exported the whole filtered set; the new CSV exported the current page only | shared `DataTable` `exportAll` + `fetchAllPages` (six apps), wired in the server-bound lists. Excel / PDF / Print stay dropped (owner decision needed) | Built |
| 9 | Page titles, header photo, Profile menu entry | shared `usePageTitle`, `useAccountPhoto`, per-app `profilePath` / `accountPhoto` | Built |
| 10 | Frontend bug found on the way: User Rights treated the Acutis Admin as role 36 (it is role 1 since script 051) | fixed in `modules/user-rights` | Built |

Not changed on purpose (recorded as intentional tightening): diocese motto 50 (legacy 100), codes 20 (legacy 50), landline 20 (legacy 255), parish e-mail NOT NULL (legacy form allowed blank: owner to confirm), a parish update cannot move the parish to another diocese (owner to confirm), search is a prefix match on the main columns (backend rule 0.28) where the legacy filtered by "contains" in the browser, phone / zip masks and letters-only filters (the latter was a defect).

## 2. Definition of done

Skill section 6 for the items above: scripts 068 to 074 applied twice and checked in the live database; build 0 / 0; all test projects pass; `e2e-phase8.ps1` and the extended `e2e-phase2` / `4` / `5` pass; `npm run check` in the six apps.
