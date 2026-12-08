# Phase JP0 - Foundation and sign-in

State: **In Progress** (backend and database Tested, frontend built, reviews done and fixed, 2026-12-03; waiting for the owner's click-through and JP-Q5) | Depends on: nothing (JP-Q5 for the real CFR launch) | Legacy pages: none (new module) | New objects: 2 tables, 1 procedure, 1 function, 4 endpoints, 4 pages

Design and decisions: `Doc/Migration/JobPortal/README.md` (JP-D1, JP-D2, JP-D5, JP-D7, JP-D8, JP-D16; questions JP-Q1, JP-Q4, JP-Q5).

## 1. Scope (items)

| Id | Item | New page | New API | New DB | State |
|---|---|---|---|---|---|
| JP0-1 | Schema `JobPortal` applied | - | - | `672` | Tested |
| JP0-2 | Accounts and who may post | - | - | `674`: `JobPortal.Account`, `JobPortal.PosterRole` (JP-Q1 proposal), `JobPortal.usp_Account_Manage`; `675`: `JobPortal.fn_AccountCurrent`, procedure re-created with ActionId 1 to 3 | Tested |
| JP0-3 | CFR launch sign-in, account match of JP-Q4, no access for a CFR login with no account | `/sso/authorization`, No Access | `Authentication/AuthenticateLaunch` (rate limited) | `usp_Account_Manage` 1; `optionccom_ed` read only | Tested (backend; frontend built; the real CFR exchange Blocked on JP-Q5) |
| JP0-4 | Session re-read from the database | app start | `Authentication/GetSession` | `usp_Account_Manage` 2 | Tested (backend; frontend built) |
| JP0-5 | Choose Your Account (one e-mail, several accounts) | Choose Your Account | `Authentication/GetAccounts`, `ChooseAccount` | `usp_Account_Manage` 3 | Tested (backend; frontend built) |
| JP0-6 | Own token audience `CatholicConnect.JobPortal` (JP-D8) | - | settings, `JwtTokenGenerator` | - | Tested |
| JP0-7 | Layout, dashboard (welcome, role and places), Switch Account button | Dashboard | - | - | Migrated (`npm run check` passes; a menu per portal role needs a shared change or a menu from the API: decided in JP1, PHASES open item 7) |

## 2. Design

- **Account match (JP-Q4 proposal):** an active, unlocked `dbo.UserDetails` row with the e-mail (source 1); an active parishioner of `Parish.Member` with no sign-in row, by own e-mail or as head of an active family with that e-mail (source 2); an organization user of `optionccom_ed` with Donor or Event access (source 3, read by the service, passed to the procedure as JSON because it is another database). Each becomes a `JobPortal.Account` row, refreshed at every sign-in; a row whose source is gone is set inactive.
- **Portal role:** a Poster when `JobPortal.PosterRole` holds (source, unit, role): unit 2 parish when the account has a parish, 1 diocese when it has only a diocese, 3 organization for source 3. Otherwise Job Seeker.
- **Adult (JP-D16):** a parishioner is adult only with a date of birth 18 or more years ago; a parish database user unless their parishioner record says under 18; an organization user unless `DOB` says under 18.
- **Token:** UserId = Job Portal account id, names, e-mail and PortalRole only (no source role or place: security review); the account is re-read by id through `fn_AccountCurrent` (ActionId 2) wherever the role or place is used, so an account whose source user is locked, deleted or changed stops at once. The token ends with the session (launch + `AccessTokenMinutes`); ChooseAccount keeps that end, so it is no refresh.
- **Rate limit:** AuthenticateLaunch has `PublicRateLimit.CredentialsPolicy` (20 a minute per client address; Development 1000), as Donor.
- **CFR client:** the DPCommon `ICfrLaunchClient` (`AddDPCfrLaunchSetup`, section `CfrSync`); JobPortal.Application references `DPCommon.Application` for it only.

## 3. Optimisations

Every action reads by a unique key or by e-mail (`UX_UserDetails_Email`, `UX_Family_Email`, `IX_Account_Email`, `UX_Account_SourceKind_SourceId`); the sync is one procedure call and one transaction. `Parish.Member.Email` has no index (Parish schema: asked of its owner).

## 4. Work breakdown

- [x] Database: `672` and `674` written, applied twice to `optionccom_parish`, database test 11 / 11
- [x] Backend: constants, DTOs and results, repository (two handlers), service, validators, controller, token generator, DI, settings (four environments)
- [x] Backend tests: API 29, Application 16; full suite green
- [x] End to end: `e2e-phase0.ps1` 11 / 11 directly and through the gateway
- [x] Frontend: `/sso/authorization`, Choose Your Account, No Access, session refresh, dashboard, Switch Account; `npm run check` (menu by role moved to JP1)
- [x] Notes: JobPortal backend and database, Platform service and schema index, Platform backend (token issuing, audience), script README
- [x] Notes: JobPortal frontend, Platform frontend, api-usage, Doc/Frontend
- [x] Standards and security review of the phase diff; findings fixed (script `675`, token, rate limit, ASCII e-mail, SARGable query, named size, test comments) or recorded for the owner (PHASES open items 5 and 6)
- [ ] Owner click-through in the browser (F0-02), after JP-Q5
- [ ] SUMMARY.md, close

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/references/gates.md` applied to this phase: build 0 / 0, tests green, the database test and the end-to-end script pass, `npm run check` passes in `job-portal`, F-15 shared files unchanged, notes updated in both places, reviews without open findings, TEST.md has no Required case Fail or Not Run except the CFR exchange (Blocked on JP-Q5, recorded).
