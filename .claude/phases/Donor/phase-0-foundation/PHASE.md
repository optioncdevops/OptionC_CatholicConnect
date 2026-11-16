# Phase 0 - Donor Foundation

State: Not Started | Depends on: Event phase 2, the Event phase 0 pattern | Scope: donor-app sign-in, roles, session and scope, password flows, menu rights, access filter, link-share protocol, layout and menu | Items: 10 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.1 | Sign-in page validates the password in the browser against a password returned by the API; universal fallback password in script. Replace... | Build | Analyzed |  |
| D-A.2 | `ecosystem-auth` token bypass via static configured token; hard-coded header literals and GemBox licence in source. Remove; use secrets s... | Build | Analyzed |  |
| D-A.5 | MVC session forgery: anonymous `SetSessionStorage` and `AutoLogin`; no `[Authorize]`, no antiforgery. | Dropped | Dropped | Session forgery action: replaced by token |
| D-A.6 | Anonymous mail relay (`SentPasswordTo*`, `ShareEventsToEmail`) and plain-password emails. | Build | Analyzed | Mail relay removed; mail off until SMTP supplied |
| D-A.7 | `CHMSAutoLogin` SSO: TLS validation disabled, ~30 session values including password and Zoom key/secret. | Deferred | Deferred | CHMS SSO hand-over (integration) |
| D-A.8 | State-changing GET endpoints with secrets in URLs (list in section 4 item 8). | Build | Analyzed |  |
| D-A.9 | No authorisation/ownership checks on any `DMS_*` API (IDOR); JWT only carries Name; no role guard on super-admin actions. | Build | Analyzed |  |
| D-A.10 | Role model: 1 SuperAdmin / 2 Admin / 3 Donor, `RoleId 9 -> 2` remap, `HaveDMSOrgAccess`, `IsOptionCOrgEVDEnable`, per-org EMS/VMS/DMS acc... | Build | Analyzed |  |
| D-A.11 | Dual identity: OptionC external auth plus local non-OptionC users; `UserAuthentication`, `IsNonOptionCUser`, `ValidatePublicUser`, `Valid... | Build | Analyzed |  |
| D-A.13 | Forgot/reset/change password flow (`UserPasswordUpdation` ActionIds 1/3, 24 h token, strength rule: min 8 chars with number, letter, spec... | Build | Analyzed |  |
| D-A.14 | Organisation chooser/landing (`Check-Admin-Access`, `auto-login` redirects, SuperAdmin/Admin/Donor/VMS/EMS/eForms targets). | Build | Analyzed |  |
| D-A.47 | Message catalogue: all user messages are hard-coded in page JS with typos ("Falied", "Stoped", "Anually"); the API returns only Success/F... | Merged | Merged | Message catalogue in each phase |
| D-B.30 | Shared infrastructure: Framework (ConversionHelper, DataValue, ResultArgs, EnumCommand, CommonVariable, MessageCatalog), SQLServerHandler... | Merged | Merged | Shared infrastructure: replaced by existing Catholic Connect shared projects |
| D-B.31 | Authentication: login -> `ecosystem-auth` JWT (HS256, 1 h, name claim only), session keys, DMS/VMS/EMS access flags and role ids, DB-driv... | Build | Analyzed |  |
| D-B.32 | Mail sending: `MailService.SendMail` SMTP (Office 365), `SendMailFlag`, HTML template with "URL" button replacement; callers survey share... | Merged | Merged | Mail: existing shared mail service, off |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase0.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `donor` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

