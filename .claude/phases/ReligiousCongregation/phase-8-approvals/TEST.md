# Phase RC8 - tests

Results 2026-11-20 and 2026-11-23, worktree `wt-rc8`, development database `optionccom_parish`. Nothing was blocked by the database shutdown of 2026-11-21 00:00: every database step was done before it, and the RC7-contract scripts 375 to 378 were applied on 2026-11-23 when the server was back.

## 1. Cases

| Id | Case | How | Result |
|---|---|---|---|
| T1 | Scripts 370 to 378 apply twice without error | sqlcmd -C -I -b, twice each (376 to 378: the first attempt failed before creating anything, CREATE PROCEDURE from the live text; fixed to CREATE OR ALTER, then twice) | Pass |
| T2 | Every ActionId of `dbo.usp_CongregationApproval_Manage`: list filters, search, paging, default order, scope by diocese and type, get, approve / decline (note, not pending, not found, unknown kind), pending counts; the declined row ends and frees the Entrusted index; `usp_CongregationPresence_PortalManaged` per item kind, province, Local Superior, inactive account; portal `PendingApprovalCount` (Provincial, province, Local Superior) and approved-only `ParishCount`; unknown ActionId | `db-test-370-congregation-approval.sql` (one rolled-back transaction) | Pass, 45 / 45 asserted + 17 printed lists checked (L1 to L15, E5, E6), 0 rows left |
| T3 | Plan at 100,000 items (5 presences, 2,000 members, 100,000 approval rows, 100,000 other assignments, 200 links) | `db-plan-370-congregation-approval.sql` (rolled back) | Pass after v3 (section 2) |
| T4 | Build | `dotnet build CatholicConnect.slnx --no-incremental` | Pass, 0 warnings, 0 errors |
| T5 | Unit tests (DPCommon approval service, guard, validators, 409 in the 5 guarded services; Diocese controllers, query validators, security with the real `FeatureAccessFilter` and MVC discovery) | `dotnet test CatholicConnect.slnx` | Pass, 17,322 (17,196 before: 126 new) |
| T6 | `diocese` app | `npm ci`, `npm run check` | Pass (the "chunks larger than 700 kB" line is the existing Vite notice) |
| T7 | Inbox end to end: Pending list, tab of one congregation, search, the other type sees nothing (404), invalid filter 400, pending counts, get | `e2e-rc8.ps1` T0 to T3 (Diocese API :5103) | Pass |
| T8 | Approve (note, by, at; again 409), Read Only 403, anonymous 401; Decline without a note 400, with a note 200 (row kept, ended); the Diocese Parishes and Assignments lists show the approval | `e2e-rc8.ps1` T4a to T6 | Pass |
| T9 | Read-only switch: off without a portal user; an active Provincial: add / delete house and delete assignment 409 with the message, reads 200; a parish link still saved; deactivated: writes again; the other type 404 | `e2e-rc8.ps1` T7a to T7e | Pass |
| T10 | Regression | `e2e-rc1.ps1` 44 / 44, `e2e-rc2.ps1` 26 / 26 (2026-11-20), `e2e-rc4.ps1` 29 / 29 on :5103 | Pass |
| T11 | Portal dashboard `pendingApprovalCount` through the API | db-test P3 to P5 (procedure); the RC6 `PortalDashboard` maps the column already | Pass (procedure level) |
| T12 | Owner click-through of the Approvals tabs, the decision dialog, the Pending column and the read-only switch | owner | Open (owner review) |

`e2e-rc8.ps1`: 17 / 17, 0 rows left (16 / 16 on 2026-11-20 before T5b was added).

## 2. Plan check (db-plan-370, 100,000 approval items in one diocese; elapsed time of the procedure, from STATISTICS TIME)

| Call | v2 (373) | v3 (374) |
|---|---|---|
| 1 list, default (pending first), page 1 | about 2.4 s, 212,821 reads (200,400 on the presences joined per row) | about 1.5 s (0.94 s insert, 0.28 s compile), 9,660 reads |
| 1 list, Pending | about 0.4 s, 24,685 reads | about 0.35 s, 6,382 reads |
| 1 list, one congregation, Pending | about 0.2 s | about 0.25 s, 4,733 reads |
| 1 list, search + sort place | about 4.9 s, 605,920 reads | about 1.75 s, 8,677 reads |
| 2 get / 3 approve / 5 counts | 0.16 s / 2 ms / 0.1 s | same |
| switch by assignment | 1 ms, 14 reads | same |
| portal dashboard | 0.42 s, 6,080 reads (the RC6 counts) | same |

100,000 decided items in one diocese is far above the expected volume (proposals are a few per congregation per year); the inbox opens filtered to Pending.
