# Phase JP0 - tests

## Scope and environment

Development database `optionccom_parish` (and `optionccom_ed`, read only) on the team server; JobPortal API on `http://localhost:5090` (http profile) and behind the gateway `http://localhost:5080/job-portal` (API on the https profile). Connection strings given to the API as environment variables, never written to a file. Test data: fictional accounts at `example.invalid`, removed by each script.

## Automated tests (commands, counts)

| Command | Result (2026-12-03) |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx` | every project passes (0 failed); JobPortal API 32, Application 19 (after the review fixes) |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-0-foundation/db-test-674-account.sql` | 11 / 11 PASS, rolled back (before 675; it matches the procedure of 674 only) |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-0-foundation/db-test-675-account-source.sql` | 16 / 16 PASS, rolled back (after 675 was applied twice) |
| `Source/Tests/E2E/JobPortal/phase-0-foundation/e2e-phase0.ps1` | 13 / 13 direct; 13 / 13 `-BaseUrl http://localhost:5080/job-portal` (after the review fixes) |
| `npm run check` (job-portal) | exit 0: tsc, eslint 0 warnings, vite build |

## Cases

| Id | Required | Area | Case | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|
| D0-C1 | Yes | DB | parish Admin signs in | Parish Poster with parish, vicariate, diocese, adult | as expected | Pass | db-test C1 |
| D0-C2 | Yes | DB | diocese Admin | Diocese Poster, no parish | as expected | Pass | C2 |
| D0-C3 | Yes | DB | parish Staff (role not in PosterRole) | Job Seeker | as expected | Pass | C3 |
| D0-C4 | Yes | DB | one e-mail, parish user and organization Admin | two accounts, Organization Poster first | as expected | Pass | C4 |
| D0-C5 | Yes | DB | organization Donor under 18 | Job Seeker, not adult | as expected | Pass | C5 |
| D0-C6 | Yes | DB | ActionId 3 and 2 | both accounts of the e-mail; one by id | as expected | Pass | C6 |
| D0-C7 | Yes | DB | second sign-in after the sources are gone | no duplicate rows, accounts inactive, ActionId 2 returns nothing | as expected | Pass | C7 |
| D0-C8 | Yes | DB | family head with no sign-in row, 10 years old | parishioner Job Seeker, not adult, parish place | as expected | Pass | C8 |
| D0-C9 | Yes | DB | unknown e-mail | no account | as expected | Pass | C9 |
| D0-C10 | Yes | DB | ActionId 4 | 1 for an active account, 0 for inactive or unknown | as expected | Pass | C10 |
| D0-C11 | Yes | DB | unknown ActionId | THROW 50001 | as expected | Pass | C11 |
| D0-C12 | Yes | DB | ActionId 4 after 675 | THROW 50001 (removed) | as expected | Pass | db-test-675 C12 |
| D0-C13 | Yes | Security | source user locked after the launch | ActionId 2 and 3 return nothing until unlocked, no new launch needed | as expected | Pass | C13 |
| D0-C14 | Yes | Security | source role changed (Admin to Staff) | the Poster account stops; a new launch makes it a Job Seeker | as expected | Pass | C14 |
| D0-C15 | Yes | Security | parishioner archived | ActionId 2 returns nothing | as expected | Pass | C15 |
| D0-C16 | Yes | Security | family e-mail changed | the head member is no longer reachable by the old e-mail | as expected | Pass | C16 |
| E0-01 | Yes | Security | GetSession without a token | 401 | 401 | Pass | e2e |
| E0-02 | Yes | API | AuthenticateLaunch with no code | 400 "Launch code is required." | as expected | Pass | e2e |
| E0-03 | Yes | Security | token with audience CatholicConnect.Clients | 401 | 401 | Pass | e2e |
| E0-04 | Yes | API | GetSession | the token's account, re-read | 200, Organization Poster | Pass | e2e |
| E0-05 | Yes | API | GetAccounts | both accounts of the e-mail, no other | 200, 2 | Pass | e2e |
| E0-06 | Yes | API | ChooseAccount to the other account | 200, token for it (Parish Poster) | as expected | Pass | e2e |
| E0-07 | Yes | Security | ChooseAccount to another person's account | 404, no token | 404 "Account not found." | Pass | e2e |
| E0-08 | Yes | API | ChooseAccount with account 0 | 400 | 400 | Pass | e2e |
| E0-09 | Yes | Security | token of an account made inactive | 401 "Your account is no longer active..." | as expected | Pass | e2e |
| E0-10 | Yes | API | AuthenticateLaunch with a code CFR cannot exchange | refused | 500 (CfrSync not configured, logged) | Pass | e2e |
| E0-12 | Yes | Security | GetSession after the source user was locked | 401 without a new launch | 401 "Your account is no longer active..." | Pass | e2e |
| E0-13 | Yes | Security | ChooseAccount after the launch's session ended | 401, no token (no endless refresh) | 401 "Your Job Portal session has ended..." | Pass | e2e |
| U0-01 | Yes | Security | non-ASCII e-mail from CFR; a session that cannot start; token claims and end | 403 before any lookup; 401; only id, names, e-mail, PortalRole; expires with the session | as expected | Pass | `AuthenticationServiceTests`, `JwtTokenGeneratorTests` |
| U0-02 | No | Security | 21st launch call in a minute from one address | 429 with the catalog message | - | Not Run | the Development limit is 1000; the same limiter code as Donor's |
| E0-11 | Yes | API | AuthenticateLaunch with a real CFR code: one account / several / none | 200 / 200 with RequiresChoice / 403 | - | Blocked | JP-Q5: no Job Portal product in CFR; the same paths are covered by the service tests with a fake CFR client |
| F0-01 | Yes | Frontend | `npm run check` in job-portal | exit 0, 0 warnings | exit 0 | Pass | 2026-12-03, run by the helper agent and again by the lead; module greps clean; no F-15 shared file changed |
| F0-02 | Yes | Frontend | owner: open Job Portal from CFR, land on the dashboard; with two accounts, Choose Your Account; with no account, No Access | as described | - | Not Run | needs JP-Q5 and the owner |

## Coverage check

Every endpoint of `AuthenticationController` has a controller test, a service test per outcome and an end-to-end case; every ActionId of `usp_Account_Manage` has a database case.

## Defects found

None in the product. Two defects of the test scripts themselves, fixed before the recorded runs (LOG.md 15:15 and 15:50).

## Result

Backend and database: Pass (after the review fixes). Frontend: build checks Pass, browser click-through Not Run (owner, after JP-Q5). Real CFR launch: Blocked (JP-Q5).
