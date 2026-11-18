# Donor Service - Backend

> **Scope:** How the Donor microservice (CatholicConnect.Donor, port 5086, gateway prefix /donor) is built today - projects, namespaces, feature skeleton, registrations, settings, endpoints, tests, how to run it and its open items. Read it before adding or changing anything in the Donor API; update it in the same change.

The notes of **this one service**. How the whole backend works (gateway, shared projects, request flow, `ResultArgs`, JWT, logging, settings) is `.claude/architecture/Platform/backend.md`; the coding rules are `.claude/skills/backend-api-standards/SKILL.md`; the SQL side of this service is `database.md` next to this file; the frontend side is `frontend.md`.

## 1. Identity

| Item | Value |
|---|---|
| Service `{S}` | `Donor` (display name "Donor") |
| Port | **5086** (`http://localhost:5086`; `http` and `https` launch profiles on the same number plus IIS Express) |
| Gateway prefix | `/donor` -> `http://localhost:5080/donor/api/v1/{Controller}/{Action}` (the prefix is stripped before forwarding) |
| Swagger document / `SwaggerModuleDoc` | `Donor` (`GET http://localhost:5086/swagger/docs.json` returns `["Donor"]`) |
| Log name / `LogName` | `Donor` -> `serilogs/Donor_.log` and the audit tables in `AuditLogDB` (see `database.md`) |
| Action names | `ApiActionName.Donor` in `CatholicConnect.Unified/ApiActionName.cs` (phase 0: SignIn, SelectOrganization, SwitchRole, GetSession, ChangePassword, ForgotPassword, ResetPassword, GetOrganizations, CheckEmail, SignUp; phase 1: GetStates, GetCountries, GetRelationTypes, GetList, GetById, Create, Update, Delete, UploadLogo, GetLogo, GetAccessRights, SaveAccessRights, SetPassword, ChangeRole, UploadPhoto, GetPhoto, GetGroups, GetGroupMembers, GetRights, SaveRights, Get; phase 1 slice B: GetCreated, GetReferred, Invite, UpdateMembers, Respond, Exit, MarkRead, RemoveMember, GetPendingInvitations, DeletePendingInvitation, GetOrganizationHistory, GetGroupHistory, SetOrganization, SetGroup; slice B part 2: GetTemplate, Validate, Commit, GetRevertList, Revert; phase 2 slice A: UploadImage, DeleteImage, GetImage, GetPicker; phase 2 slice B: GetFormData, GetEventItems, GetOnline, GetOnlineHistory, GetInHand, GetCheques, SetChequeStatus, GetDonorDonations, GetGroupDonations (GetGroupMembers shared with Donor); phase 2 slice C: GetMine, GetEventPicker, GetPledgeForm, SavePledges, DeleteMine, GetStatus, GetConfirmation, Confirm (GetList shared); phase 3 slice A: GetDonationForm, SaveDonation, Callback; a name is shared by the controllers that use it) |
| SQL schema | `Donor`, in the database **`optionccom_ed`** (see `database.md`) |
| Own file folder | `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\Donor\` in Development; empty in Pilot, Staging and Live until the real folder is provided |

## 2. Projects and namespaces

```
Source/Backend/src/Services/Donor/
  CatholicConnect.Donor.API/             host        namespace CatholicConnect.Donor.API
  CatholicConnect.Donor.Application/     business    namespace CatholicConnect.Donor.Application
  CatholicConnect.Donor.Infrastructure/  data layer  namespace CatholicConnect.Donor.Infrastructure
Source/Backend/tests/Services/Donor/
  CatholicConnect.Donor.API.Tests/            namespace CatholicConnect.Donor.API.Tests
  CatholicConnect.Donor.Application.Tests/    namespace CatholicConnect.Donor.Application.Tests
```

References: API -> Application, `CatholicConnect.Core`; Application -> Infrastructure, `CatholicConnect.Unified`; Infrastructure -> `CatholicConnect.Persistence`; Application -> `CatholicConnect.EDCommon.Application` (the group library shared with Event, `src/Shared/Common/EDCommon/`, no API of its own). Never a reference to another service's project.

## 3. What exists

**Moved to `features.md` next to this file (same text, 2026-11-17, so that this note stays short): what the service has built so far, feature by feature, with the phase and date each arrived. Open it when you need to know how an existing feature works or where it lives; a change of that kind is made there.**

## 4. Endpoints

**The endpoint table of this service is in `endpoints.md` next to this file (same text, moved out on 2026-11-17 so that this note stays short). Open it when you add, change or look for an endpoint; every endpoint change is made there.**

## 5. Settings

`appsettings.json` (`Environment`, `Logging`, `AllowedHosts`; never published) and `appsettings.{Development,Pilot,Staging,Live}.json` (`ConnectionStrings` `ConnString` and `AuditLogDB`, `JWTSetting`, `SMTPMailConfig`, `PasswordReset:ResetUrl` (Development `http://localhost:5186/reset-password`, the others `<set-at-deployment>`), `ApplicationFilePath`). `PaymentGateway` (phase 3: `Provider` `Stub`; `Stub:Ready` true in Development, false in Pilot, Staging and Live; `Stub:Outcome` `Funded` (`Rejected` makes every payment rejected: the e2e runs a second instance with `PaymentGateway__Stub__Outcome=Rejected`); `CallbackSecret` empty in every committed file, so every callback is refused there). **User secrets** (`UserSecretsId` in the API project, as Parish): `ConnectionStrings:ConnString` (SQL login, database `optionccom_ed`), `PaymentGateway:CallbackSecret` (a generated random 64-hex value, development only; the environment provides it elsewhere), `Database:DbMasterKeyPassword` and `Database:DefaultUserPassword` (the values scripts `001` and `002` of `Source/Database/Optionccom_ed` were applied with; the owner moves them to the vault), and the key of the rewritten `001` and of `018` (2026-11-17; on this machine the same value as `optionccom_parish`, kept in the Diocese API user-secrets as `Database:PasswordEncryptionKey`; after `018` the master key password is no longer needed). `JWTSetting:AccessTokenMinutes` is not set, so the default (1440) applies, as in Parish. Mail is off (`SendMailFlag` 0): `ForgotPassword` logs that it would send, and **in Development only** it writes the reset link to the log. No `Cors` section (any origin, no credentials). Details: `.claude/architecture/Platform/backend.md` section 3.
## 6. Tests

**Moved to `tests.md` next to this file (same text, 2026-11-17, so that this note stays short): the test inventory: counts and files per feature, and how the tests are laid out. Open it when you add or change tests, or need the test layout; a change of that kind is made there.**

## 7. Run

```powershell
# from Source/Backend
dotnet run --project src/Services/Donor/CatholicConnect.Donor.API --launch-profile http   # http://localhost:5086 (start page: /swagger or /scalar)
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http                    # then http://localhost:5080/donor/swagger/docs.json
```

## 8. Open items

- Token issuing: **settled** (phase 0, 2026-11-14): the Donor service issues the tokens of donor-app users (`Security/JwtTokenGenerator.cs`, shared `JWTSetting`), with the shared claim `SessionField.OrganizationId` (`UserContextData.OrganizationId`), written only by Donor.
- Phase 1 decisions taken in slice A (2026-11-16): the donor list keeps the legacy filter `IsDMSAccess = 1` (a donor switched off in Donor Rights leaves the list); Set Password is for role-3 members only; an Admin's Add Donor of an existing account adds an accepted membership with `JoinedOn` now; a deleted account whose home is another organisation is refused (422) instead of getting a membership; the file folders `DonorProfile/` and `OrganizationLogo/` are created on the first upload.
- Phase 1 slice B part 1 decisions (2026-11-16, `PHASE.md` 1.1): the group, organisation view and subscription endpoints are Donor (role 3) only, as the menu; a group the caller has no row in answers 404 and a member who is not a joined admin 403; `Group/MarkRead` and `Subscription/GetLogo` were added (legacy `UpdateReadInvitation` and the logo on the subscription card); the invitation takes e-mails only (admin flag and relation type through `UpdateMembers`).
- Phase 1 slice B part 2 decisions (2026-11-16, `PHASE.md` 1.1): the import validates in memory (no staging table); one rule set for Validate and Commit; a file problem (type, size, unreadable, header set, no row, more than 2,000) is a 400 with its own message; rows with errors are a 200 on Validate and a 422 on Commit (nothing saved); an account deleted in another home organisation is a row error (as Add Donor); a deleted member is restored and not added to the revert list (legacy); the revert list is replaced only when the import created something (legacy) and is read without deleting rows (accounts with a donation are filtered out).
- When the owner's Donor API (5086) or gateway (5080) runs from Visual Studio, their `bin\Debug` folders are locked: build the solution with `--artifacts-path <folder>` and run a second instance from that folder on a spare port for e2e.
- Phase 2 slice A decisions (2026-11-16, `PHASE.md` 1.1): `Event` and `Category` are Admin only; an event or category of another organisation answers 404 as an unknown one; the global category (OrgId -1) is read-only (404 on update and delete); the event images are PNG / JPEG only (the EMS editor's `.jpg .jpeg .png`), at most 5, 201 on upload; an image add, a refused add and an image delete never leave a file the database does not record.
- Dapper caches a row read (`QueryFirstOrDefaultAsync<T>`) and the first grid read (`QueryMultipleAsync` then `ReadAsync<T>`) of the same procedure and type under one key; the grid's entry has no parameter reader, so a row read after a list call of the same procedure sends **no parameters** (SQL error 201, "expects parameter '@ActionId'"). Found by the e2e of `Category/GetById`; a get by id of a procedure whose list reads the same result type goes through `QueryMultipleAsync` and `ReadFirstOrDefaultAsync` (as `EventRepository.GetByIdAsync`, `CategoryRepository.GetByIdAsync`).
- **Settled (phase 2 slice B, 2026-11-16):** the legacy `HaveDMSOrgAccess` gate of the Admin menu entry "In Hand Cash/Gift/Check" was the organisation's `IsDMSAccess`; `DonorRoleAccessFilter` already refuses an Admin whose organisation has no active licence on every call, so the gate is always open for a caller who can reach the page and needs no extra check.
- Phase 2 slice B decisions (2026-11-16, `PHASE.md` 1.1): `InHand` and `Donation` are Admin only; a donor, group, event, category or cheque of another organisation answers 404; a new-donor e-mail of an account answers 200 with its message (201 otherwise); an account deleted in another home organisation is refused 422 as Add Donor; the donation lists take one donor type at a time (default Individual, legacy); the totals are computed in SQL over the whole filter.
- Phase 2 slice C decisions (2026-11-16, `PHASE.md` 1.1): `Commitment` is Donor only and `Pledge` Admin only; the donor's events are those of his home organisation and accepted memberships (not only the token's organisation, PHASE.md 2.1 "one of the caller's organisations"); his groups are any joined group (legacy); a group not joined and another donor's pledge answer 404, items 422; the save is a PUT answering 200 "Saved Successfully." (legacy toast), the confirm a POST answering 200 "Saved Successfully."; `Pledge/GetList` takes one donor type at a time (default Individual, as the Donation List); the procedure numbers its actions 1 to 9 without a gap (PHASE.md 2.1 had listed 1, 3, 5 to 10).
- Phase 3 slice A decisions (2026-11-17, `PHASE.md` 1.1 / 2.1): `Giving` is Donor only; the event or organisation must be one of the caller's (404 otherwise), the group one of his joined groups (404); the save is a POST (legacy GET); a one-time donation is saved Pending then charged through `IPaymentGateway` in the same request, a schedule creates its instalments Pending and nothing charges them until the MattMoney step; a rejected payment answers 422 with the donation in the data; the provider set-up stays on the server (`[JsonIgnore]`); `PaymentController` is the only anonymous business endpoint, guarded by the HMAC signature (the secret never committed); a callback is idempotent per reference and status (`Donor.PaymentCallback`), forward transitions only; the event images are not on the form (`Event/GetImage` is Admin only; open). Gateway e2e run open (direct run only).
- `CheckEmail` tells an anonymous caller whether an e-mail has an account (the legacy `validate-publicuser-email` did the same; owner rule "follow the legacy").
- The sign-up password follows the strength rule, so an existing account with an older weak legacy password changes it before it can join another organisation through `SignUp`.

## 9. Keep this note current

Change it in the same change as the code: a new or changed endpoint (`endpoints.md`), registration, setting, port, route, dependency, test, or an open item that is settled or new. **Also update the Platform note**: `../Platform/backend.md` section 3.1 (endpoint count) for an endpoint or test, sections 0, 1.2 and 1.4 for a port or route, sections 1.2 and 2.8 for a setting or registration, and `Doc/Backend/README.md` and the port tables when a port or prefix changes (the full table is "Updating together" in `README.md`). If the code and this note disagree, the code wins: fix the note.

- **Donor API start profile (2026-11-18):** the Development gateway sends `/donor` to `https://localhost:5086`, so the Donor API must run on its `https` profile; its `launchSettings.json` now lists `https` first, so a plain `dotnet run` binds https (before, the first profile was `http` and the app showed "Could not reach the server"). The Development connection of the Donor API comes from its user-secrets (`ConnectionStrings:ConnString`, `ConnectionStrings:AuditLogDB`, database `optionccom_ed`), never from a committed file. Dev Super Admin for the Donor app: the legacy `superadmin@gmail.com` (role 1).

**Event Access (2026-11-18, script `023_Donor_OrganizationEventAccess.sql`):** the Organization add and edit take `isEventAccess` (bool, default false) and the list, `GetById` and `GetAccessRights` return it. On add with it true the organisation row gets `IsEMSAccess = 1` and the first Admin `IsEMSAccess = 1`, `EMSRoleId = 2` (the Donor admin values stay), so that Admin can sign in to the Event app (script 104 lets in IsEMSAccess 1 + EMSRoleId 2 while the organisation has `IsEMSAccess = 1` and current licence dates; an e-mail that already has an account gets a `dbo.Ref_EventManagerDetails` row). On edit, switching it ON also makes the organisation's Admin accounts (home OrgId, DMSRoleId 2, not deleted) Event Managers; switching it OFF clears only the organisation flag, never a user's flags. `SaveAccessRights` items are `{ organizationId, isDmsAccess, isEventAccess }` (new table type `Donor.OrganizationAccessRightList`; the old `Donor.OrganizationAccessList` stays unused). The edit sends the flag from the form, so a client that omits it switches Event Access off. Tests: `OrganizationParameterTests`, validator and service tests, `Source/Tests/Database/Donor/phase-1-directory/db-test-organization-event-access.sql`.
