# Institutions - phases

Source: new module, not a legacy migration. It replaces two test-data lists (`Parish.Institution` and `dbo.CongregationWork`, no rows moved). Target: the Diocese, Parish and Congregation services (owner pages, through DPCommon), a new ninth service `CatholicConnect.Institution` (portal, phase IN2), ParishAcutis (read-only list); apps `diocese`, `parish`, `congregation`, `parish-acutis` and a new `institution`; register objects in `dbo`, portal objects in schema `Institution` (IN11), database `optionccom_parish`.
Design and decisions IN1 to IN32: `Doc/Migration/Institution/README.md`. Process and gates: `.claude/skills/legacy-migration/SKILL.md` (sections 3, 4, 6, 10, 11 apply; sections 1 and 7 about the legacy source do not).

## Status board

Created 2026-11-27. Status words of the skill (section 3.1).

| Phase | Name | Content | State | Started | Closed | Folder |
|---|---|---|---|---|---|---|
| IN0 | Register and Diocese pages | lookups; `dbo.Institution`, `InstitutionParish`, `InstitutionStaff`, `InstitutionDocument`; schema `Institution` with `JobRole` and its starter lists (IN32); Diocese Institutions menu: list, add / edit, details (Profile, Supporting Parishes, Administrators), close and reopen, similar names (IN26), owner fields (IN22), Institutions import (IN28), menu rights (IN27) | **In Progress** | 2026-11-27 | | [phase-0-register-and-diocese](phase-0-register-and-diocese) |
| IN1 | The switch-over | Parish and Congregation pages read the register (missions IN24, presence rule IN23); assignment kinds 2 and 3 joined into "Institution"; assigned religious as staff rows (IN25); procedures that read `Parish.Institution` / `dbo.CongregationWork` move to the register | **Built** (not applied, not tested on a database) | 2026-12-01 | | [phase-1-switch-over](phase-1-switch-over) |
| IN2 | Institution service and portal foundation | ninth service (port **5089**: 5088 is the Report service, gateway `/institution`), sign-in, Admin invitation from the IN0 Admin row, Choose Your Institution / CFR launch (IN19), My Profile, Change Password (IN20), menu and rights, the `institution` app | **Built** (backend, database and the `institution` app; not applied, not tested on a database) | 2026-12-01 | | [phase-2-portal-foundation](phase-2-portal-foundation) |
| IN3 | Institution portal screens | profile (IN22), Job Roles page, staff with Can Sign In, Import Staff, Access tab (IN9), documents, dashboard; closing switches logins off (IN21) | **Built** (backend, scripts 663 to 669 and the `institution` app screens; not applied, not tested on a database or in a browser; [TEST.md](phase-3-portal-screens/TEST.md)) | 2026-12-02 | | [phase-3-portal-screens](phase-3-portal-screens) |
| IN4 | Reports and dashboards | Diocese, Parish, Congregation, Acutis | **Built** (backend, scripts 670 to 672 and 677 to 679, pages and dashboard cards in `diocese`, `parish`, `congregation`, `parish-acutis`; no script applied, not tested on a database or in a browser; [TEST.md](phase-4-reports-and-dashboards/TEST.md)) | 2026-12-02 | | [phase-4-reports-and-dashboards](phase-4-reports-and-dashboards) |
| IN5 | Staff tracking | safe environment, licences, catechist certification, recognition, exit, Compliance Renewals (IN29, IN30) | **Built** (backend, scripts 682 to 692, the Staff Details tabs, Compliance Renewals and the reminder job in `institution`, the owner's Safe Environment Compliance page in `diocese`, `parish`, `congregation`; no script applied, not tested on a database or in a browser; [TEST.md](phase-5-staff-tracking/TEST.md)) | 2026-12-02 | | [phase-5-staff-tracking](phase-5-staff-tracking) |

A phase folder is created when the phase starts.

## Rules in force

- Owner, 2026-11-27: build with the proposed defaults of the module README section 9; the owner reviews each phase and may change a decision then (recorded in the README and the phase `LOG.md`).
- Owner, 2026-12-01: "proceed with other phases and complete the institution": IN1 built while IN0 waits for its scripts to be applied (gate exception, phase-1 `LOG.md`). The owner reviews IN1 before IN2 starts.
- Owner, 2026-11-27: **no Seminary type** in the register; the Seminary module owns the seminary record (IN18 changed). IN7 type ids renumbered 1 to 14 before anything was built.
- Script numbers: IN0 uses 619 to 626, IN1 635 to 653, IN2 654 to 662 (renumbered 2026-12-02 from 627 to 654, because `origin/dev` now holds its own 627 to 634 (Parish certificate template, Event LegacyED); checked on every remote branch after `git fetch`: the highest elsewhere is 634). IN3 uses 663 to 669, IN4 670 to 672 and 677 to 679, IN5 682 to 692 (2026-12-04); the gaps 673 to 676, 680, 681 and 693 to 695 are closed by renumbering just before the merge to `dev`. Next free **693** (before the renumbering). Check again before each new script.
- Every Diocese procedure takes `@DioceseId` from the token; an institution of another diocese answers "not found".
- Who edits which field (IN22) is enforced in the procedures, not only in the page.

## Open items

1. The first Admin named on the create form is kept in IN0 as a staff row marked as the portal Admin (`dbo.InstitutionStaff.IsPortalAdmin`); its account and invitation are created in IN2, when the Institution service exists. Confirm at the IN0 review.
2. Settled 2026-11-27: the Diocese menu id of the Institutions feature is **73** (script 626, `DioceseFeature.Institutions`).
