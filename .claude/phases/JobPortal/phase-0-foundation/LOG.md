# Phase JP0 - work log

Append-only. `YYYY-MM-DD HH:MM  [area]  what  ->  result / evidence`.

2026-12-03 15:00  [plan]      Owner asked to "proceed with phase 1"; JP1 needs the posters' scope from a Job Portal token, so JP0 is built first (PHASES.md build order)  ->  JP0 started
2026-12-03 15:05  [analysis]  Read dbo.UserDetails, Parish.Member, Parish.Family, dbo.Parish / Vicariate in optionccom_parish and dbo.UserDetails / Organizations / Roles in optionccom_ed  ->  organization Admin = DMSRoleId 2; ed e-mail is varchar(50); Parish.Member has no e-mail index (3 rows in development)
2026-12-03 15:10  [database]  674_JobPortal_Account.sql written; 672 and 674 applied twice to optionccom_parish  ->  exit 0 four times; PosterRole holds 4 seed rows
2026-12-03 15:15  [database]  db-test-674-account.sql: first run failed (table variable declared in a comma list; a wrong column name in the test)  ->  test fixed, 11 / 11 PASS, rolled back
2026-12-03 15:30  [backend]   Authentication feature (4 endpoints), JwtTokenGenerator, IEdDapperHandler, AddDPCfrLaunchSetup, settings EdConnString / CfrSync / audience CatholicConnect.JobPortal  ->  dotnet build --no-incremental 0 warnings 0 errors
2026-12-03 15:40  [tests]     API 29, Application 16  ->  pass; full suite pass (0 failed in every project)
2026-12-03 15:50  [e2e]       e2e-phase0.ps1: first run failed in the script (Windows PowerShell refuses a GET with a body)  ->  script fixed; 11 / 11 direct (http profile)
2026-12-03 15:55  [e2e]       Through the gateway with the API on the http profile the gateway could not reach https://localhost:5090 (known: the gateway's Development upstream is https)  ->  API on the https profile: 11 / 11 through the gateway
2026-12-03 16:00  [frontend]  Frontend of JP0 handed to a helper agent with the API contract (job-portal only, no F-15 shared file to change)  ->  running
2026-12-03 16:05  [notes]     JobPortal backend / database notes, Platform service-index, schema-index, backend (token issuing settled, own audience), 2.Script README  ->  updated
2026-12-03 16:15  [plan]      PHASES.md JP0 row In Progress, phase folder written (PHASE, LOG, TEST); Platform backend no longer calls JobPortal a skeleton; EmploymentType moved to JP1  ->  done
2026-12-03 16:20  [review]    Standards and security reviews of the JP0 backend and database diff started  ->  running
2026-12-03 16:35  [frontend]  Helper agent finished: sign-in module (launch, Choose Your Account, No Access, sign-in notice), dashboard, Switch Account button; no shared file changed; F-15 compare shows only three older differences (Card, RadioGroup, bound) not from this work  ->  npm run check exit 0 (re-run by the lead: exit 0, module greps clean)
2026-12-03 16:40  [review]    Security review: 2 fails (source state not re-checked after the launch; ChooseAccount as an endless refresh) and 6 checks; standards review: 2 medium, 2 rule-versus-pattern conflicts, 4 low  ->  fixes below; owner points in PHASES open items 5 and 6
2026-12-03 16:50  [database]  675_JobPortal_AccountSourceCheck.sql (fn_AccountCurrent, procedure re-created, ActionId 4 removed, session start in ActionId 1) applied twice  ->  exit 0 twice
2026-12-03 16:55  [database]  db-test-675-account-source.sql: first run failed in the test (a THROW case dooms the transaction under XACT_ABORT before later writes)  ->  THROW cases moved last; 16 / 16 PASS, rolled back
2026-12-03 17:10  [backend]   token: no source role or place claims, ends with the session, null when ended; service: non-ASCII e-mail refused, no separate sign-in stamp, 401 SessionEnded; rate limit on AuthenticateLaunch; ConversionHelper.ToUtc (with tests); QueryText SARGable; named nvarchar(max) size; XML comments on test helpers  ->  build 0 warnings 0 errors; dotnet test 0 failed (JobPortal API 32, Application 19)
2026-12-03 17:20  [e2e]       e2e-phase0.ps1 with E0-12 (locked source) and E0-13 (session ended)  ->  13 / 13 direct, 13 / 13 through the gateway
2026-12-03 17:30  [notes]     JobPortal backend / database, Platform backend (tests, open item 22), service-index, schema-index, 2.Script README (675, next 676), known-deviations, Doc/Migration/JobPortal (JP-Q4, JP-Q5, sign-in flow), PHASES  ->  updated
