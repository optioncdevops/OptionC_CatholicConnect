# Phase RC6 - tests

## Scope and environment

Database `optionccom_parish` (development); the Diocese API on http://localhost:5093 and the ParishAcutis API on http://localhost:5091 (`ASPNETCORE_URLS` and the connection string set in the run's environment only, so RC5's runs on the default ports were not disturbed); app `parish-acutis`. Test data is fictional, created and removed by the scripts. Run on 2026-11-20 in the worktree `D:\Nelson\Official\wt-rc6`.

## Automated tests (commands, counts)

| Command | Before | After | Status |
|---|---|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors | 0 warnings, 0 errors | Pass |
| `dotnet test CatholicConnect.slnx` | 16,804 passed (RC4) | 16,966 passed, 0 failed (Diocese API 2,527 -> 2,588; Diocese Application 1,145; ParishAcutis API 1,015; ParishAcutis Application 540; Unified 755) | Pass |
| `db-test-350-congregation-portal.sql` | - | 67 / 67 assertions, 4 unknown-ActionId cases, 10 printed lists and 4 house-option sets as expected; 0 rows left | Pass |
| `db-plan-353-congregation-portal.sql` (one congregation in 100 dioceses, 100,000 members, 1,000 houses, 100,000 residences, 20,000 open absences, 2,000 accounts) | - | see T16 | Pass |
| `e2e-rc6.ps1` | - | 58 / 58, 0 rows left | Pass |
| `e2e-rc4.ps1`, `e2e-rc0.ps1`, `e2e-rc0-diocese.ps1` (regression, against :5093 / :5091) | 29, 31, 30 | 29 / 29, 31 / 31, 30 / 30 | Pass |
| `npm ci` + `npm run check` in `parish-acutis` | - | tsc, ESLint 0 warnings, build (Vite chunk-size notice only) | Pass |

## Cases

| Id | Required | Area | Case | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|
| T1 | Yes | DB | Scripts 350 to 355 applied twice | no error | exit 0 on every run | Pass | LOG |
| T2 | Yes | DB | CHECKs: Provincial with a house, Local Superior without | 547 | 547 | Pass | db C1, C2 |
| T3 | Yes | Accounts | Insert Provincial (province required / foreign -3, e-mail used -2, unknown congregation -1, without provinces ok, role 8 / 9, flag only); Local Superior (house of another province or congregation -4, province copied, invite token 7 days) | as designed | as expected | Pass | db U1 to U14; e2e T1 to T4b, T11 to T11c |
| T4 | Yes | Accounts | Update / deactivate / reset in the write scope (another province, a Provincial from the portal, another congregation: 0; e-mail used -2; house outside -4; Acutis province -3) | as designed | as expected | Pass | db W1 to W14, D1 to D4; e2e T12d, T18a to T18c, T20a to T20e |
| T5 | Yes | Auth | Sign-in look-up, case-sensitive password, staff account not found, LastSignInAt, change password | as designed | as expected | Pass | db A1 to A9; e2e T5 to T5c, T12, T17a, T17b |
| T6 | Yes | Reset | Invite token sets the password once; forgot password token / neutral; an earlier token spent; deactivated account refused | as designed | as expected | Pass | db R1 to R6, D3; e2e T13a to T13c; service tests |
| T7 | Yes | Portal | Dashboard counts: congregation, province, Local Superior's house, another congregation | as designed | as expected | Pass | db P1 to P10; e2e T8, T16a |
| T8 | Yes | Portal | Presences: list scope (province, house), sort diocese, status, page size 100 / 101, get detail, another province / congregation 404 | as designed | as expected | Pass | db Q1 to Q10; e2e T9a to T9e, T16b |
| T9 | Yes | Portal | House options: without presence (scope), with presence (parishes by prefix), outside the scope empty, Local Superior own house | as designed | as expected | Pass | db O1 to O4; e2e T10a to T10c, T16c |
| T10 | Yes | Security | The two registered schemes refuse each other's tokens; each accepts its own; claims; start-up without audience refused; only the 5 portal controllers name the scheme | as designed | as expected | Pass | `CongregationPortalSecurityTests` |
| T11 | Yes | Security | Live: congregation token on a staff endpoint (Diocese and ParishAcutis) 401, on the diocese congregation pages 401; staff token on the portal 401; anonymous 401; staff account cannot sign in to the portal and the reverse | 401 | 401 | Pass | e2e T5b, T5c, T6a to T6f |
| T12 | Yes | Security | Local Superior refused on every PortalUser action (403 before validation); a deactivated account's open token refused at once; a token whose province changed refused (sign in again) | as designed | as expected | Pass | e2e T15a to T15c, T19b, T20b; filter and service tests |
| T13 | Yes | Security | Another congregation's rows are not found (presence, user, house, update, deactivate) | 404 / 0 | as expected | Pass | db W5, G3, Q8; e2e T9d, T11b, T20d |
| T14 | Yes | Acutis | Users tab endpoints on feature 10 (list, add, edit, deactivate, reset; weak password 400) | as designed | as expected | Pass | e2e T1 to T4, T20a to T20e; controller / validator / service tests |
| T15 | Yes | Frontend | `npm run check` in `parish-acutis` | pass | pass | Pass | command |
| T16 | Yes | Performance | Plans at 100,000 members | seeks; bounded reads | see below | Pass | db-plan |
| T17 | Yes | Unit | Every new service outcome, validator rule, controller action, filter and generator | covered | Diocese API +61, Unified +4, Diocese Application, ParishAcutis API and Application suites | Pass | test projects |
| T18 | No | Browser | Owner click-through of the Users tab in `parish-acutis` and of the `congregation` app against these endpoints | as designed | - | Not Run | owner |

T16 measured (logical reads, elapsed): sign-in look-up 24 reads; access check 21; user get 13; user list page of 10 among 2,000 accounts about 6,500 reads (UserDetails by PK per account) / 50 ms; presence list page of 100 among 100 presences about 2,600 reads / 0.3 s, page of 10 about 900 / 90 ms; presence get about 250; house options without presence 820 reads, with presence about 220; dashboard of a Local Superior's house 1,100 reads / 35 ms; dashboard of province (50,000 members) about 108,000 reads / 1.3 s and of the whole congregation (100,000 members) about 213,000 reads / 2.2 s, almost all in the in-formation count (one formation seek and one sacrament seek per Active member not perpetually professed). No scan grows with other congregations except the open-absence index (20,000 rows, 206 reads). Accepted for RC6: real provinces have a few thousand members (open item in the notes; the optional formation index of RC3 would cut the count).

## Implemented shapes (for the `congregation` app)

Envelope `{ statusCode, statusMessage, resultData, errors, traceId, timestamp }`; lists answer `{ items, totalCount, pageNumber, pageSize }`; base path `/diocese/api/v1/{Controller}/{Action}`.

- `POST CongregationAuthentication/SignIn` `{ email, password }` -> `{ token, expiresAt, user: { userId, firstName, lastName, email, role, congregationId, congregationName, congregationType, provinceId, provinceName, houseId, houseName } }` (role 1 / 2 number; province / house null when none). 401 wrong e-mail or password, 403 deactivated / locked.
- `POST ForgotPassword` `{ email }` -> 200 neutral; `POST ResetPassword` `{ token, newPassword, confirmPassword }` -> 200 / 422; `GET GetProfile` -> the `user` object; `POST ChangePassword` `{ currentPassword, newPassword, confirmPassword }` -> 200 / 422.
- `GET PortalDashboard/GetDashboard` -> `{ dioceseCount, houseCount, memberCount, inFormationCount, awayNowCount, overdueCount, pendingApprovalCount }`.
- `GET PortalPresence/GetPresences?pageNumber&pageSize(<=100)&search&sortBy(diocese|province|arrivedOn|status|agreementValidTo)&sortDescending&status` -> items `{ id, dioceseId, dioceseName, provinceId, provinceName, arrivedOn, status, agreementValidTo, houseCount, memberCount, awayNowCount }`; `GET GetPresence?id` adds `withdrawnOn, agreementSignedOn, contactName, contactEmail, contactPhone, notes, parishCount` (404 outside the scope).
- `GET PortalHouse/GetHouseOptions?presenceId&search` -> `{ houseTypes: [{ id, name }], houses: [{ id, name, presenceId, dioceseName }], parishes: [{ id, name, city }] }`.
- `GET PortalUser/GetUsers?pageNumber&pageSize&search&sortBy(name|email|role|province|house|diocese|status|lastSignInAt)&sortDescending&role&isActive` -> items `{ id, firstName, lastName, email, role, provinceId, provinceName, houseId, houseName, presenceId, dioceseName, isActive, lastSignInAt }`; `GET GetUser?id` the same object; `POST SaveUser` `{ firstName, lastName, email, houseId }` -> 201 new id (409 e-mail, 422 house); `PUT UpdateUser` `{ id, firstName, lastName, email, houseId }`; `PUT DeactivateUser` `{ id }`; `PUT ResetUserPassword` `{ id }` (row actions only on Local Superiors: a Provincial id answers 404).
