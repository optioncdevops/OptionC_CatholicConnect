# Event Service - Backend

> **Scope:** How the Event microservice (CatholicConnect.Event, port 5085, gateway prefix /event) is built today - projects, namespaces, feature skeleton, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the Event API; update it in the same change.

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database.md` next to this file; the frontend side is `frontend.md`.

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `Event` (display name "Event") |
| Port | **5085** (`http://localhost:5085`; `http` and `https` launch profiles on the same number plus IIS Express) |
| Gateway prefix | `/event` -> `http://localhost:5080/event/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding) |
| Swagger document / `SwaggerModuleDoc` | `Event` (`GET http://localhost:5085/swagger/docs.json` returns `["Event"]`) |
| Log name / `LogName` | `Event` -> `serilogs/Event_.log` and the audit tables in `AuditLogDB` (see `database.md`) |
| Action names | `ApiActionName.Event` in `CatholicConnect.Unified/ApiActionName.cs` (`SignIn`, `SwitchRole`, `GetSession`, `ChangePassword`, `GetSupportData`, `GetSupportDataById`, `SaveSupportData`, `UpdateSupportData`, `DeleteSupportData`, `GetCountries`, `GetStates`, the 19 actions of phase 2, the 21 of phase 3: `GetSpeakers` ... `DeletePhoto`, the 21 of phase 4: `GetTickets` ... `SendInvitation`, the 23 of phase 5: `GetEvents` ... `GetOrders`, the 19 of phase 6: `GetAttendees` ... `DeleteBadgeTemplate`, the 35 of phase 7: `GetBudgets` ... `GetMyLiveStreams`, and the 21 of phase 9: `GetSurveys` ... `SaveMySurvey`) |
| SQL schema | `Event` |
| Development database | **`optionccom_ed`** on the team server (`ConnectionStrings:ConnString` in `appsettings.Development.json`, `AuditLogDB` = `audits`; owner decision 2026-11-16). It is the legacy Event/Donor database: only script 104 is applied, so sign-in, session, role switch and password change work and every other Event endpoint fails until its tables exist there. On it the tenant slot (`ParishId` claim, `UserContextData.ParishId`) carries the legacy organisation id and `DioceseId` is 0; the C# code is unchanged (`database.md`, sections 1 and 5). Visual Studio runs the `https` profile (`https://localhost:5085`) |
| Own file folder | `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\Event\` in Development; empty in Pilot, Staging and Live until the real folder is provided |

## 2. Projects and namespaces

```
Source/Backend/src/Services/Event/
  CatholicConnect.Event.API/             host        namespace CatholicConnect.Event.API
  CatholicConnect.Event.Application/     business    namespace CatholicConnect.Event.Application
  CatholicConnect.Event.Infrastructure/  data layer  namespace CatholicConnect.Event.Infrastructure
Source/Backend/tests/Services/Event/
  CatholicConnect.Event.API.Tests/            namespace CatholicConnect.Event.API.Tests
  CatholicConnect.Event.Application.Tests/    namespace CatholicConnect.Event.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`; Application -> `CatholicConnect.EDCommon.Application` (the group library shared with Donor, `src/Shared/Common/EDCommon/`, no API of its own). Never a reference to another service's project.

## 3. What exists (the foundation of phase 0 and the empty feature skeleton)

**Moved to `features.md` next to this file (same text, 2026-11-17, so that this note stays short): what the service has built so far, feature by feature, with the phase and date each arrived. Open it when you need to know how an existing feature works or where it lives; a change of that kind is made there.**

## 4. Endpoints

**The endpoint table of this service is in `endpoints.md` next to this file (same text, moved out on 2026-11-17 so that this note stays short). Open it when you add, change or look for an endpoint; every endpoint change is made there.**

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `ApplicationFilePath`, `EventPortal` (`PublicBaseUrl`: `http://localhost:5187/` in Development (the event-portal app; it was 5185 until phase 5), empty in Pilot, Staging and Live until the public address is known; not a secret; `RequireVerifiedEmail`: `false` in every file, set it to `true` together with mail)). `JWTSetting:Audience` must not be empty: the Event API stops at start-up without it (the participant audience is `{Audience}.Participant`). The JWT section is the same in every service: copy it from another service, never invent a key. Pilot, Staging and Live hold `<set-from-environment>` until the values are supplied from the environment or user secrets. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend.md` section 3.

## 6. Tests

**Moved to `tests.md` next to this file (same text, 2026-11-17, so that this note stays short): the test inventory: counts and files per feature, and how the tests are laid out. Open it when you add or change tests, or need the test layout; a change of that kind is made there.**

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/Event/CatholicConnect.Event.API --launch-profile http   # http://localhost:5085 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                    # then http://localhost:5080/event/swagger/docs.json
```

## 8. Open items

- The features and endpoints of this service are the phases of `.claude/phases/Event/PHASES.md` (checklist `Doc/Migration/Event/MAPPING.md`, decisions `Doc/Migration/Event/README.md`).
- Token issuing (settled by decision EV2): the Event service issues the tokens of Event portal staff (`JwtTokenGenerator`, same claims as Parish; who may sign in: `dbo.UserDetails.HasEventPortalAccess = 1` or the administrator of the parish). Participants of an event are a separate identity (decision EV3), built in phase 5: the Event service issues their tokens too (`ParticipantTokenGenerator`, the `Participant` scheme and audience, section 3); donors are not built yet (phase 8). The gateway route `/event` was run through the phase 1 end-to-end script on 2026-11-13 (86 of 86 cases).
- The scripts 077 to 101 are applied to a local scratch database only; the development database `optionccom_parish` still needs them (092 to 101 wait for the owner, like 088 to 091). Phase 7 open items (decisions P7-1 to P7-13 run on their defaults until the owner answers): the backend is built and unit-tested only (no `e2e-phase7.ps1` run, no frontend modules yet); the expense list of a budget that is not of the event answers an empty page, not 404; the "Fund Raised" card waits for the donations of phase 8; the dashboard checklist widget is phase 10 (P7-13). Phase 6 open items (decisions P6-1 to P6-12 run on their defaults until the owner answers): no `e2e-phase6.ps1` run yet and no frontend modules yet (the backend is built and unit-tested only); the default rights of features 28 to 30 follow script 078, not "Admin only" as P6-1 says; no camera scanning (keyboard-wedge scanner only, P6-6); no attendee cancel flow (an attendee of a participant booking cannot be deleted, P6-5). Phase 5 open items (decisions P5-1 to P5-17 run on their defaults until the owner answers): no payment provider (EV6: `StartPayment` answers 409 and a paid booking stays Pending Payment); e-mail verification is built but not required while mail is off (EV8, `EventPortal:RequireVerifiedEmail`); sign-in has no lockout (open item 6 of `PHASES.md`); no cancel action (status Cancelled is reserved); the join links of a Confirmed booking are served by phase 7 (`ParticipantBooking/GetMyLiveStreams`; the `event-portal` button is still to be built); no `API.Tests` for the five controllers yet and no `e2e-phase5.ps1` (the procedures were hand-tested on the scratch database, `LOG.md`); no browser test of the participant portal. Phase 4 open items (defaults until the owner answers, P4-1 to P4-22 of `.claude/phases/Event/phase-4-ticketing-and-registration-setup/PHASE.md`): one ticket per ticket type per event; the ticket code is a text (no barcode image); unlimited quantities are not counted in the capacity; 1 to 100 tickets per order; the price preview counts ticket numbers from 1 (settled by phase 5: the preview and the booking number the order after the highest number sold and the usage limit counts the tickets already discounted, script 094); discount offer types are a fixed list (the Offer Types lookup is descriptive); invitation mail stays off and the recipients are stored Not Sent (no resend); the share and invitation links point to `EventPortal:PublicBaseUrl` pages that phase 5 builds; the anonymous public variants and the pages the links point to are built by phase 5 (`PublicEvent/*`, the `event-portal` app). Phase 3 open items (defaults until the owner answers, P3-1 to P3-15 of `.claude/phases/Event/phase-3-content/PHASE.md`): a speaker is typed or an existing user of the parish whose names and e-mail are copied at each save; logos follow the 1 MB organizer-logo rule (no gif); photos 5 MB each, 10 and 9 MB per request (the gateway body limit is 10 MB), 200 per event, no thumbnails; speakers and sponsors are soft deleted (their logo files stay), photos hard deleted with their file; the public lists are phase 5; an in-kind sponsor is not copied to the in-kind gifts (phase 8). Note: the phase 2 `UploadEventImages` allows 10 images of 2 MB in one request, which can exceed the gateway body limit of 10 MB. Phase 2 open items (defaults until the owner answers): thumbnails are not built (no imaging library in the repository, P2-12); an event may have a Category and an Event Type (P2-7); any active user of the parish can be coordinator (P2-9); UpdateEvent and the other id actions take the id from the query string and do not validate it (an id that is not positive is answered 404 by the procedure); GetEventOptions returns at most 500 rows per lookup; the Ongoing tab reads the whole past of the parish at worst (known limit,  83 header); the organizer logo is returned as a file name, the image bytes come from GetOrganizerLogo.
- Support data: the default sets (decision P1-3), the name rule (P1-2) and the read-only countries and states (P1-1) are defaults the owner confirms; a later phase that refers to `Event.SupportData (Id)` must check node and parish in its save procedure (P1-4). `UpdateSupportData` takes the identifier from the query string and does not validate it (an id that is not positive is answered 404 by the procedure).
- Sign-in has no lockout or rate limit (same open item as the other portals).

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (`endpoints.md`), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../Platform/backend.md` section 3.1 (endpoint count) for an endpoint or test, sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `README.md`). If the code and this note disagree, the code wins: fix the note.
