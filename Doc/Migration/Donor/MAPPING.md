# Donor migration - MAPPING (checklist)

Generated from the item lists of the inventories in `Inventory/` (one row per legacy item). Volunteer (VMS) is excluded. State words: skill section 3.1; every row starts as `Analyzed` (or `Dropped` / `Deferred` / `Merged` with the reason). Phase numbers are those of `.claude/phases/Donor/PHASES.md` (each service numbers its phases from 0). A row changes state in the same change as the code.

| Item | Legacy item | Phase | Disposition | State | Reason / note |
|---|---|---|---|---|---|
| D-A.1 | Sign-in page validates the password in the browser against a password returned by the API; universal fallback password in script. Replace... | 0 | Build | Tested |  |
| D-A.2 | `ecosystem-auth` token bypass via static configured token; hard-coded header literals and GemBox licence in source. Remove; use secrets s... | 0 | Build | Tested |  |
| D-A.3 | Payment return handled by `Make_Donation` GET query string; `UpdatePaymentInfo` trusted. Need signed gateway callback and server-side ver... | 3 | Build | Tested | Slice A: signed callback (POST Payment/Callback, HMAC) and the gateway result applied on the server (019) |
| D-A.4 | `api/UpdatePaymentStatus` and `api/MattMoneySettings` anonymous POST endpoints (ACH settlement and MM org settings). Need signed webhook ... | 3 | Build | Tested | Slice A: the settlement callback is signed and idempotent (019); MattMoneySettings comes with the MattMoney step |
| D-A.5 | MVC session forgery: anonymous `SetSessionStorage` and `AutoLogin`; no `[Authorize]`, no antiforgery. | 0 | Dropped | Dropped | Session forgery action: replaced by token |
| D-A.6 | Anonymous mail relay (`SentPasswordTo*`, `ShareEventsToEmail`) and plain-password emails. | 0 | Build | Tested | Mail relay removed; mail off until SMTP supplied |
| D-A.7 | `CHMSAutoLogin` SSO: TLS validation disabled, ~30 session values including password and Zoom key/secret. | 0 | Dropped | Dropped | CHMS SSO: no CHMS link (owner 2026-11-14); `dbo.GetUserDetailsbyTransferId` does not exist, the route was already broken |
| D-A.8 | State-changing GET endpoints with secrets in URLs (list in section 4 item 8). | 0 | Build | Tested |  |
| D-A.9 | No authorisation/ownership checks on any `DMS_*` API (IDOR); JWT only carries Name; no role guard on super-admin actions. | 0 | Build | Tested |  |
| D-A.10 | Role model: 1 SuperAdmin / 2 Admin / 3 Donor, `RoleId 9 -> 2` remap, `HaveDMSOrgAccess`, `IsOptionCOrgEVDEnable`, per-org EMS/VMS/DMS acc... | 0 | Build | Tested |  |
| D-A.11 | Dual identity: OptionC external auth plus local non-OptionC users; `UserAuthentication`, `IsNonOptionCUser`, `ValidatePublicUser`, `Valid... | 0 | Build | Tested |  |
| D-A.12 | Share/invite link protocol (encrypted Sharedthrough/SharedBy/SharedOn/SharedEventId/SharedOrgId/IsDMSAccess) and referral tree (`SaveEven... | 4 | Build | Tested | slice B: share links, Resolve, Accept with the join, referral (026) |
| D-A.13 | Forgot/reset/change password flow (`UserPasswordUpdation` ActionIds 1/3, 24 h token, strength rule: min 8 chars with number, letter, spec... | 0 | Build | Tested |  |
| D-A.14 | Organisation chooser/landing (`Check-Admin-Access`, `auto-login` redirects, SuperAdmin/Admin/Donor/VMS/EMS/eForms targets). | 0 | Build | Tested |  |
| D-A.15 | Donor dashboard: funds given YTD/overall, commitment count, active event count, recent commitments, recent donations, group and event inv... | 7 | Build | Analyzed |  |
| D-A.16 | Admin dashboard: upcoming events, top donors, donor counts, event counts, immediate event, exceed donations, donor retention, chart, fund... | 7 | Build | Analyzed |  |
| D-A.17 | Super admin dashboard and organisation management (OptionC vs non-OptionC, EVD access dates and flags, MM registration at create, chat-de... | 1 | Build | Tested | SuperAdmin creates organisations and their first Admin, as in the legacy (owner 2026-11-14) |
| D-A.18 | Donor List (individual / group / OptionC group), filters, detail modal, delete, promote/demote admin, revert last import. | 1 | Build | Tested |  |
| D-A.19 | Add Donor and donor profile (39 fields, physical/mailing address, photo, phone masks) incl. new-donor password mail. | 1 | Build | Tested |  |
| D-A.20 | Import Donors wizard: 19-column .xlsx template, header validation, preview/edit/validate, 300-row batches, duplicate-email check, OptionC... | 1 | Build | Tested |  |
| D-A.21 | Top Donor List. | 6 | Build | Analyzed |  |
| D-A.22 | Donation List (online, gift, cheque, history), filters by event status/donor type/group/event/date, cheque approve/reject with reason. | 2 | Build | Tested |  |
| D-A.23 | In-hand donation entry (cash, gift, cheque; existing or new donor; event or charitable-organisation category; in-kind items with estimate... | 2 | Build | Tested |  |
| D-A.24 | Pledges admin: commitments list, pledge status per gift, confirmation of received quantity and estimate (`GetCommittmentsForConfirmation`... | 2 | Build | Tested |  |
| D-A.25 | Charitable organisation donation categories (list incl. deleted, add, edit, delete, duplicate-name rule). | 2 | Build | Tested |  |
| D-A.26 | Single donor donations view. | 2 | Build | Tested |  |
| D-A.27 | Make Donation: online money donation with 5 frequencies (immediate, scheduled, weekly with days, monthly with day, annual), authorised-un... | 3 | Build | Tested | Slice A: Make Donation for new donations (019, 020 ActionIds 1, 4); slice B: edit in place and stop (021 ActionIds 2, 3, 5); e2e phase 3 |
| D-A.28 | In-kind commitment (pledge) by donor: per-gift quantity and date, individual or group. | 2 | Build | Tested |  |
| D-A.29 | MattMoney integration: access-token redirect, return handler, auto-payment per wishlist item, failed-transaction recording, ACH status ca... | 3 | Deferred | Deferred | MattMoney gateway: interface built, provider integration deferred |
| D-A.30 | Wishlist (add, remove, edit amount, pay selected, payment summary) and Add-to-Cart mock. | 3 | Build | Tested | Slice C: My Wishlist (023, WishlistController, /wishlist); Add to Cart mock dropped (PHASE.md 1.1); e2e phase 3 |
| D-A.31 | My Giving: donations, active/inactive recurring, in-hand, filters (online yes/no, type cash/gift/check/CC/eCheck, status processing/funde... | 3 | Build | Tested | Slice B: My Giving single and recurring lists, Stop Recurring, Failed Donations (021 ActionIds 3, 6 to 8); e2e phase 3 |
| D-A.32 | My Commitments: list, delete in-kind or money pledge, edit amount detail load. | 2 | Build | Tested |  |
| D-A.33 | Failed donations (online and cheque) with print/Excel/Word client export. | 6 | Build | Analyzed |  |
| D-A.34 | Subscription (organisation and group subscribe/unsubscribe, history, inverted flag semantics). | 1 | Build | Tested |  |
| D-A.35 | Donor Rights (DMS access rights list and save) and donor permission promote/demote. | 1 | Build | Tested |  |
| D-A.36 | Event list/share/explore (share via email, group, social; encrypted link; add to wishlist; donate). | 4 | Build | Tested | slices A and B: cards, details, Interested, Donate, Share (024, 026) |
| D-A.37 | Invited Tree (event and donor selectors, 5-level tree builder with defects). | 4 | Build | Tested | slice C: Invited Tree (027) |
| D-A.38 | Account Settings, MattMoney set-up, Organization details and Sample screens are static mock-ups; decide to drop or rebuild. | - | Dropped | Dropped | Static mock-ups (decision D-A.38 in README) |
| D-A.39 | File uploads (donor photo, import workbook) defects: public web-root staging, client file names, delete of client-supplied names, no size... | 1 | Build | Tested |  |
| D-A.40 | Import contract defects: three different header sets, `$`-joined columns, culture dates, `IsTruncate` misuse, first-row removal, null `dt... | 1 | Build | Tested |  |
| D-A.41 | Wishlist payment parsing defects (comma/dollar delimited query, float money, mismatched param names, synchronous MM loop). | 3 | Build | Tested | Slice C: typed Pay rows, decimal amounts checked on the server, each row its own donation id and gateway answer (defects 15, 17); e2e phase 3 |
| D-A.42 | Mis-named or multi-purpose stored procedures (`GetPledges` delete, `UserPasswordUpdation` email check, `GetCommittmentsForConfirmation` d... | - | Merged | Analyzed | Design inputs: procedure catalogue / DDL not available; handled in each phase design |
| D-A.43 | All 71 stored procedure bodies and the tables behind them not found (no `.sql`); required before data model design. | - | Merged | Analyzed | Design inputs: procedure catalogue / DDL not available; handled in each phase design |
| D-A.44 | No server-side paging/sorting/search anywhere; all grids client-side over full result sets. | 1 | Merged | Analyzed | Server paging applied everywhere (rule 0.28) |
| D-A.45 | Receipts, tax statements, PDF output: not found in this slice; need requirements from other sources. | 6 | Deferred | Deferred | Receipts and tax statements: not in legacy code, owner to specify |
| D-A.46 | Exports are client-side only (print, Excel, Word via HTML); only server export is the donor import template download. | 6 | Merged | Analyzed | Server export built in the reports phase |
| D-A.47 | Message catalogue: all user messages are hard-coded in page JS with typos ("Falied", "Stoped", "Anually"); the API returns only Success/F... | 0 | Merged | Merged | Message catalogue in each phase |
| D-A.48 | Sample, scaffold and diagnostic actions to drop: `Testfordata`, `UpdatePaymentStatus` GET/PUT/DELETE stubs, demo repositories, `Exception... | - | Dropped | Dropped | Samples / scaffolds / diagnostics |
| D-B.1 | Event list admin screen (`event-list`): status, start/end filter, 9-column client grid, links to `event-info`; API `GetEventListByAdmin` ... | 4 | Build | Tested | slice A: /events Admin list extras (025) |
| D-B.2 | Upcoming events screen (`upcoming-events`): 5-column grid, API `get-upcoming-event-details` -> `Donor.GetUpComingEventDetails`; double-ca... | 4 | Build | Tested | slice A: /upcoming-events (024) |
| D-B.3 | Event settings (`eventsetting`): per-event Show raised amount and Event or Default survey switches, API `GetAllevents` + `SaveEventFundst... | 4 | Build | Tested | slice A: /event-settings (024) |
| D-B.4 | Event share/invite page (`event-share`): unfinished prototype, Invite not wired. | 4 | Build | Tested | slice B: Invite Donors on the Admin list (026) |
| D-B.5 | Legacy event add/edit/delete/image upload (`event-add`, `SaveEventDetails`, `DeleteEventDetails`, `UploadFiles`): view missing, hard-code... | 2 | Build | Tested | Rebuilt as Donor's own events (owner 2026-11-14) |
| D-B.6 | Event cards and exploring (events.js, explore-event.js): APIs `GetEventInformation`, `GetExploreEventDetails`, `AddWishList`; events are ... | 4 | Build | Tested | slice A: event cards and details, donor images (024) |
| D-B.7 | Event sharing via groups (`GetGroupsByEvent`, `SaveSharedEventsViaGroup` share one proc) and via e-mail/social (EndUser actions, other sl... | 4 | Build | Tested | slice B: group and e-mail / social sharing, Shared Events tab (026) |
| D-B.8 | Event donation API: `get-event-info`, `get-donation-info`, `save-donation-details` (frequencies 1 to 5, schedule rules, gateway token), `... | 3 | Build | Tested | Slice A: form and save (020 ActionIds 1, 4); slice B: get-donation-info / Update-donation-details as GetSchedule / UpdateSchedule (021 ActionIds 2, 5); e2e phase 3 |
| D-B.9 | In-kind commitments API `save-committment` -> `Donor.SaveCommittments` (CSV lists, donor from DonatedDonorId). | 3 | Build | Tested | Built and tested in phase 2 (017 ActionId 1, CommitmentController SavePledges; e2e phase 2) |
| D-B.10 | Feedback add screen (`feedback-add`): org, event, type, 500-char description, own feedback list; APIs `savefeedback-donor`, `getfeedback-... | 5 | Build | Analyzed |  |
| D-B.11 | Admin feedback replies screen (`feedback-reply`): filters donor/event/type/dates, reply 500 chars; APIs `getfeedback-donoradmin`, `savefe... | 5 | Build | Analyzed |  |
| D-B.12 | Static prototype pages: `feedback-list`, `faq`, `end-user-survey-details`, `end-user-survey-question-details`, `ShareSurvey-Details`, Eve... | - | Dropped | Dropped | Static prototypes |
| D-B.13 | Survey list (`survey`): event and default survey tabs, delete only when no answers (UI rule), edit/view links; API `fetch-survey-details`... | 5 | Build | Analyzed |  |
| D-B.14 | Survey create/edit (`admin-survey`): title (100), event, image, 3 question types, option rules, duplicate title check, XML payload to `Do... | 5 | Build | Analyzed |  |
| D-B.15 | Default survey editor and report (`default-survey`, `default-survey-report`): super admin only by layout, OrgId 0/EventId 0, own image fo... | 5 | Build | Analyzed |  |
| D-B.16 | Donor survey list and answer/view screens (`donor-survey-details`, `donor-survey`): positional option answers, EventId not stored, API `f... | 5 | Build | Analyzed |  |
| D-B.17 | Survey answered details (`survey-question-details`) and survey report (`survey-report`, option filter via `fetch-options-values`): comma-... | 5 | Build | Analyzed |  |
| D-B.18 | Survey settings (`survey-setting`): enable default and/or event survey per organization, exactly one rule, GET on page load creates row; ... | 5 | Build | Analyzed |  |
| D-B.19 | Survey share by e-mail (`share-survey`): UI unreachable, template text, injected Url/SurveyName, unencrypted link; `Donor.FetchShareSurve... | 5 | Build | Analyzed |  |
| D-B.20 | Dead or broken survey APIs: `save-custom-survey` (empty proc), `get-surveyshared-donors` (wrong method), `fetch-default-survey`, `get-sur... | - | Dropped | Dropped | Dead / broken survey APIs |
| D-B.21 | Donor List report (`donor-report`): 6 dynamic filters, 13 columns, API `getdonor-report` -> `Donor.ReportDonorList` (+ unused `report-ind... | 6 | Build | Analyzed |  |
| D-B.22 | Event Based Donation report (`event-donation-summary`): cash/gift tabs, 4 filters, per-event tables and group accordions; `Donor.ReportEv... | 6 | Build | Analyzed |  |
| D-B.23 | Organization Based Donation report (`org-donation-summary`): category, donor type, dates; `Donor.ReportOrgDonationSummary`. | 6 | Build | Analyzed |  |
| D-B.24 | Family and Individual donation reports (`family-donation-report`, `individual-donation-report`): cash/gift tabs; `Donor.ReportFamilyDonat... | 6 | Build | Analyzed |  |
| D-B.25 | Failed donations report (`failed-donation`): online and check tabs, org-donation highlighting, grand total; `Donor.FailedOnlineDonations`... | 6 | Build | Analyzed |  |
| D-B.26 | Giving tree and new tree view (`the-giving-tree`, `new-tree-view`): referral tree up to 5 levels, string-built JSON, only last event; `Do... | 4 | Build | Tested | slice C: /giving-tree (027); the-giving-tree dropped |
| D-B.27 | Group details report (`group-details-report`): family vs friends groups, active/inactive members; `Donor.GetGroupReport`. | 6 | Build | Analyzed |  |
| D-B.28 | Client-side export (print, Excel HTML, Word HTML) shared by all reports; no server export, no PDF, no paging. | 6 | Build | Analyzed |  |
| D-B.29 | Group screens (`group-add`, `group-list`, `org-view`, `organization-add`) and `MailSentForNewMembers` group invitation mail with encrypte... | 1 | Build | Tested |  |
| D-B.30 | Shared infrastructure: Framework (ConversionHelper, DataValue, ResultArgs, EnumCommand, CommonVariable, MessageCatalog), SQLServerHandler... | 0 | Merged | Merged | Shared infrastructure: replaced by existing Catholic Connect shared projects |
| D-B.31 | Authentication: login -> `ecosystem-auth` JWT (HS256, 1 h, name claim only), session keys, DMS/VMS/EMS access flags and role ids, DB-driv... | 0 | Build | Tested |  |
| D-B.32 | Mail sending: `MailService.SendMail` SMTP (Office 365), `SendMailFlag`, HTML template with "URL" button replacement; callers survey share... | 0 | Merged | Merged | Mail: existing shared mail service, off |
| D-B.33 | File upload folders: Donor/EventImages, EcoSystem/Survey/{org}, EcoSystem/DefaultSurvey, EMSCoverImage, NonOptionCOrganizationLogo; no va... | 3 | Merged | Merged | File folders: ApplicationFilePath per service |
| D-B.34 | Payment gateway Matt Money (MM/ACH/Fuze): MMAccessToken and MMAutoPayment REST calls, local settings procs, public callback endpoints `ap... | 3 | Deferred | Deferred | MattMoney integration |
| D-B.35 | Configuration keys (appsettings and ConfigurationSettings.json sections and key names), plaintext secrets in static-served wwwroot (value... | - | Merged | Analyzed | Config keys: not copied |
| D-B.36 | Shared database objects: `dbo.Users_Base`, organization master, roles/access rights, countries/states, `Donor.Donations`, `Donor.MyWishli... | - | Merged | Analyzed | Shared objects: design input |
| D-B.37 | Area verdicts: eForms and ParentAlerts = school/communication product, none of Event/Donor (out of scope); SuperAdmin = shared tenant/lic... | - | Merged | Analyzed | Area verdicts (README) |
| D-B.38 | Critical security defects to fix by design in the new system: open ErrorLog file read/delete, SetSessionStorage bypass, unauthenticated p... | 8 | Merged | Analyzed | Security defects: fixed by design; verified in the close-out phase (8) |
| D-B.39 | Missing views / dead actions: EventAdd, Events, EventDetailsView, DonationListReport, OrganizationDetailsReport, GroupListView, Organizat... | - | Dropped | Dropped | Missing views / dead actions |
| D-B.40 | Open questions: procedure bodies unavailable, status/frequency code tables, password storage, MM callback path, report usage, answer enco... | - | Merged | Analyzed | Open questions (README) |

