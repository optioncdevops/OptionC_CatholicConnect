# Phase RC8 - Diocese approvals and read-only switch

State: **Closed** 2026-11-23 (the owner click-through T12 is the owner's review) | Depends on: RC0 to RC6 and the RC7 approval columns (scripts 390 and 403 of branch `rc7` in `wt-rc7`, applied to the development database, merged later) | Worktree `D:\Nelson\Official\wt-rc8`, branch `rc8-approvals` (from cc6dca01 = RC0 to RC6 + RC9; script numbers 370 to 389 reserved for RC8, used 370 to 374)

Design reference: `Doc/Migration/ReligiousCongregation/README.md` section 10 (decisions RC14, RC19 approvals, RC20 read-only switch; 10.2 portal contract: `CongregationApproval/GetApprovals`, `GetApproval`, `ApproveItem`, `DeclineItem` on features 71 / 72).

## 1. Scope (items)

| Id | New page | New API | New DB | State |
|---|---|---|---|---|
| RC8.1 | - | - | `dbo.usp_CongregationApproval_Manage` (370; v2 373 from the db test, v3 374 from the plan check), filtered indexes `IX_CongregationAssignment_Approval`, `IX_CongregationParish_Approval` (370) | Built |
| RC8.2 | - | Diocese `Men/WomenCongregationApproval` (RC11 base + 2 sealed, features 71 / 72): `GetApprovals`, `GetApproval`, `GetPendingCounts`, `GetPortalManaged`, `ApproveItem`, `DeclineItem` (12 routes); DPCommon service, repository, DTOs, results, validators, messages | - | Built |
| RC8.3 | `diocese`: Approvals tab on Congregation Details (appended to `DETAIL_TABS`), Approvals tab on the two congregation list pages (Pending first, filtered to Pending, Approve / Decline with a note dialog), Pending Approvals column on the Congregations tab | - | - | Built |
| RC8.4 | `diocese`: the write buttons of Houses, Members, Formation, Assignments, Away & Abroad and Works are hidden, with an info alert, when the congregation manages them in its portal | read-only switch in the DPCommon services of houses, members, assignments, absences, works (409 "This Congregation Manages These Records In Its Portal.") through `ICongregationPortalGuard` | `dbo.usp_CongregationPresence_PortalManaged` (371) | Built |
| RC8.5 | - | portal dashboard `pendingApprovalCount` (RC6 answered 0) | `dbo.usp_CongregationPortal_Manage` v2 (372, from the live v1; RC7 did not change it) | Built |
| RC8.6 | - | tests (DPCommon, Diocese API, security with the real filter), db-test, db-plan, e2e-rc8 | - | Built |

## 2. Design

- **Items.** An inbox item is a row of `dbo.CongregationAssignment` (ItemKind 1; kinds 3, 4, 5 carry a status) or `dbo.CongregationParish` (ItemKind 2) with `ApprovalStatus` not null (RC7 columns). The API identifies it by `itemKind` + `id`. Only Pending rows are decided; Approve sets 2 (note optional), Decline 3 (note required, the row stays and is not current: RC7 rule `ISNULL(ApprovalStatus, 2) = 2`). `ApprovedBy` = the signed-in user, `ApprovedAt` = UTC.
- **Scope (RC3).** `@DioceseId` from the token, `@CongregationType` from the controller; another diocese, the other type or a row without status answers not found (0 -> 404).
- **Procedure actions** (`DefaultNumber` One to Five): 1 list (filters presence, item kind, status, assignment kind; search member / congregation / place prefix; sort kind, congregation, member, place, proposedOn, startDate, status; default Pending first, newest first), 2 get, 3 approve, 4 decline, 5 pending counts per presence. Results of 3 / 4: 1 done, 0 not found, -1 not pending (409), -2 note missing (400).
- **Read-only switch (RC20).** No version of an RC7 procedure: a new `dbo.usp_CongregationPresence_PortalManaged` (`@ItemKind` 1 Presence ... 6 Work, `@Id`) answers the presence of the record and whether an active `dbo.CongregationUser` (not deleted account) of its congregation covers it (province NULL or equal; a Local Superior: a house of the presence). The DPCommon services of houses, members, assignments, absences and works ask `ICongregationPortalGuard` before every insert, update, end, return and delete (an insert asks with the presence or the member it goes under) and answer 409. Presence, agreement, parish links, documents and approvals stay writable. Formation has no Diocese write.
- **Pending count on the list.** `usp_CongregationPresence_Manage` belongs to RC7 (v6), so the count comes from approval action 5 and the page joins it by presence id.

## 3. Work breakdown

- [x] Read brief, PHASES, RC4 / RC5 / RC6 / RC9 folders, design 10, RC7 scripts 390 to 403 (read only; RC7 versions: 393 to 402 portal procedures, 400 Parish view v3, 401 presence v6, 402)
- [x] Scripts 370 to 372 applied twice; db test found the ROLLBACK inside INSERT ... EXEC (3915): 373 applied twice; plan check: 374 applied twice
- [x] db-test 40 / 40 + 15 printed lists, db-plan at 100,000 items (rolled back)
- [x] DPCommon: constants, DTOs, results, repository, service, guard, validators, messages, DI; guard in 5 services
- [x] Diocese API: base + Men / Women controllers, query validators, action names, Swagger text
- [x] Tests (DPCommon service / validators / guard in 5 services; API controllers, query validators; security arrays with the real filter)
- [x] e2e-rc8 16 / 16 on :5103; e2e-rc1, rc2, rc4 regression
- [x] `diocese` app: Approvals tabs, decision dialog, Pending column, read-only switch; `npm ci` + `npm run check`
- [x] Notes, TEST.md, PHASES.md row, commit on `rc8-approvals`
