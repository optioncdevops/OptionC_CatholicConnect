# Donor migration - owner click-through (all phases)

Collected in phase 8 (2026-11-19). One row per `Tested` row of `Doc/Migration/Donor/MAPPING.md` (66 rows). Each was checked through the API by the phase's `e2e-phase{N}.ps1` and in a headless browser (phases 0 to 6: the owner delegated the click-through, 2026-11-16; phase 7: `TEST.md` UI7-01 to UI7-09). Only the owner moves a row to `Verified` in `MAPPING.md` (skill `legacy-migration`, section 3.1).

## How to run

- Start the Donor API and the gateway (`CLAUDE.md`, Commands) and the `donor` app (`npm run dev` in `Source/Frontend/donor`, port 5186). The app calls `VITE_API_BASE_URL` of `.env.development`; start the gateway on that scheme, or set `VITE_API_BASE_URL` in a git-ignored `.env.local`.
- Accounts: the development sign-in accounts of `Source/Tests/E2E/Donor/dev-accounts.ps1` (prints a new password once; `-Remove` deletes them), or your own accounts of `optionccom_ed`. Roles: SuperAdmin (1), Admin (2), Donor (3).
- Compare with the legacy EcoSystem screens where you know them. The details of each row are in the phase's `PHASE.md` (decisions) and `Doc/Migration/Donor/Inventory/`.
- Mark each row **Pass** or **Fail** (with a note) in the Owner column. Deferred: the MattMoney payment provider (D-A.29, D-B.34, built after phase 8: online payments run against the stub until then).

## Phase 0 - Foundation

| Item | Legacy behaviour to check | Built as | Owner |
|---|---|---|---|
| D-A.1 | Sign-in page validates the password in the browser against a password returned by the API; universal fallback password in script. Replace... | - |  |
| D-A.2 | `ecosystem-auth` token bypass via static configured token; hard-coded header literals and GemBox licence in source. Remove; use secrets s... | - |  |
| D-A.6 | Anonymous mail relay (`SentPasswordTo*`, `ShareEventsToEmail`) and plain-password emails. | Mail relay removed; mail off until SMTP supplied |  |
| D-A.8 | State-changing GET endpoints with secrets in URLs (list in section 4 item 8). | - |  |
| D-A.9 | No authorisation/ownership checks on any `DMS_*` API (IDOR); JWT only carries Name; no role guard on super-admin actions. | - |  |
| D-A.10 | Role model: 1 SuperAdmin / 2 Admin / 3 Donor, `RoleId 9 -> 2` remap, `HaveDMSOrgAccess`, `IsOptionCOrgEVDEnable`, per-org EMS/VMS/DMS acc... | - |  |
| D-A.11 | Dual identity: OptionC external auth plus local non-OptionC users; `UserAuthentication`, `IsNonOptionCUser`, `ValidatePublicUser`, `Valid... | - |  |
| D-A.13 | Forgot/reset/change password flow (`UserPasswordUpdation` ActionIds 1/3, 24 h token, strength rule: min 8 chars with number, letter, spec... | - |  |
| D-A.14 | Organisation chooser/landing (`Check-Admin-Access`, `auto-login` redirects, SuperAdmin/Admin/Donor/VMS/EMS/eForms targets). | - |  |
| D-B.31 | Authentication: login -> `ecosystem-auth` JWT (HS256, 1 h, name claim only), session keys, DMS/VMS/EMS access flags and role ids, DB-driv... | - |  |

## Phase 1 - Directory

| Item | Legacy behaviour to check | Built as | Owner |
|---|---|---|---|
| D-A.17 | Super admin dashboard and organisation management (OptionC vs non-OptionC, EVD access dates and flags, MM registration at create, chat-de... | SuperAdmin creates organisations and their first Admin, as in the legacy (owner 2026-11-14) |  |
| D-A.18 | Donor List (individual / group / OptionC group), filters, detail modal, delete, promote/demote admin, revert last import. | - |  |
| D-A.19 | Add Donor and donor profile (39 fields, physical/mailing address, photo, phone masks) incl. new-donor password mail. | - |  |
| D-A.20 | Import Donors wizard: 19-column .xlsx template, header validation, preview/edit/validate, 300-row batches, duplicate-email check, OptionC... | - |  |
| D-A.34 | Subscription (organisation and group subscribe/unsubscribe, history, inverted flag semantics). | - |  |
| D-A.35 | Donor Rights (DMS access rights list and save) and donor permission promote/demote. | - |  |
| D-A.39 | File uploads (donor photo, import workbook) defects: public web-root staging, client file names, delete of client-supplied names, no size... | - |  |
| D-A.40 | Import contract defects: three different header sets, `$`-joined columns, culture dates, `IsTruncate` misuse, first-row removal, null `dt... | - |  |
| D-B.29 | Group screens (`group-add`, `group-list`, `org-view`, `organization-add`) and `MailSentForNewMembers` group invitation mail with encrypte... | - |  |

## Phase 2 - Donations Core

| Item | Legacy behaviour to check | Built as | Owner |
|---|---|---|---|
| D-A.22 | Donation List (online, gift, cheque, history), filters by event status/donor type/group/event/date, cheque approve/reject with reason. | - |  |
| D-A.23 | In-hand donation entry (cash, gift, cheque; existing or new donor; event or charitable-organisation category; in-kind items with estimate... | - |  |
| D-A.24 | Pledges admin: commitments list, pledge status per gift, confirmation of received quantity and estimate (`GetCommittmentsForConfirmation`... | - |  |
| D-A.25 | Charitable organisation donation categories (list incl. deleted, add, edit, delete, duplicate-name rule). | - |  |
| D-A.26 | Single donor donations view. | - |  |
| D-A.28 | In-kind commitment (pledge) by donor: per-gift quantity and date, individual or group. | - |  |
| D-A.32 | My Commitments: list, delete in-kind or money pledge, edit amount detail load. | - |  |
| D-B.5 | Legacy event add/edit/delete/image upload (`event-add`, `SaveEventDetails`, `DeleteEventDetails`, `UploadFiles`): view missing, hard-code... | Rebuilt as Donor's own events (owner 2026-11-14) |  |

## Phase 3 - Online Giving and Payments

| Item | Legacy behaviour to check | Built as | Owner |
|---|---|---|---|
| D-A.3 | Payment return handled by `Make_Donation` GET query string; `UpdatePaymentInfo` trusted. Need signed gateway callback and server-side ver... | Slice A: signed callback (POST Payment/Callback, HMAC) and the gateway result applied on the server (019) |  |
| D-A.4 | `api/UpdatePaymentStatus` and `api/MattMoneySettings` anonymous POST endpoints (ACH settlement and MM org settings). Need signed webhook ... | Slice A: the settlement callback is signed and idempotent (019); MattMoneySettings comes with the MattMoney step |  |
| D-A.27 | Make Donation: online money donation with 5 frequencies (immediate, scheduled, weekly with days, monthly with day, annual), authorised-un... | Slice A: Make Donation for new donations (019, 020 ActionIds 1, 4); slice B: edit in place and stop (021 ActionIds 2, 3, 5); e2e phase 3 |  |
| D-A.30 | Wishlist (add, remove, edit amount, pay selected, payment summary) and Add-to-Cart mock. | Slice C: My Wishlist (023, WishlistController, /wishlist); Add to Cart mock dropped (PHASE.md 1.1); e2e phase 3 |  |
| D-A.31 | My Giving: donations, active/inactive recurring, in-hand, filters (online yes/no, type cash/gift/check/CC/eCheck, status processing/funde... | Slice B: My Giving single and recurring lists, Stop Recurring, Failed Donations (021 ActionIds 3, 6 to 8); e2e phase 3 |  |
| D-A.41 | Wishlist payment parsing defects (comma/dollar delimited query, float money, mismatched param names, synchronous MM loop). | Slice C: typed Pay rows, decimal amounts checked on the server, each row its own donation id and gateway answer (defects 15, 17); e2e phase 3 |  |
| D-B.8 | Event donation API: `get-event-info`, `get-donation-info`, `save-donation-details` (frequencies 1 to 5, schedule rules, gateway token), `... | Slice A: form and save (020 ActionIds 1, 4); slice B: get-donation-info / Update-donation-details as GetSchedule / UpdateSchedule (021 ActionIds 2, 5); e2e phase 3 |  |
| D-B.9 | In-kind commitments API `save-committment` -> `Donor.SaveCommittments` (CSV lists, donor from DonatedDonorId). | Built and tested in phase 2 (017 ActionId 1, CommitmentController SavePledges; e2e phase 2) |  |

## Phase 4 - Donor Events

| Item | Legacy behaviour to check | Built as | Owner |
|---|---|---|---|
| D-A.12 | Share/invite link protocol (encrypted Sharedthrough/SharedBy/SharedOn/SharedEventId/SharedOrgId/IsDMSAccess) and referral tree (`SaveEven... | slice B: share links, Resolve, Accept with the join, referral (026) |  |
| D-A.36 | Event list/share/explore (share via email, group, social; encrypted link; add to wishlist; donate). | slices A and B: cards, details, Interested, Donate, Share (024, 026) |  |
| D-A.37 | Invited Tree (event and donor selectors, 5-level tree builder with defects). | slice C: Invited Tree (027) |  |
| D-B.1 | Event list admin screen (`event-list`): status, start/end filter, 9-column client grid, links to `event-info`; API `GetEventListByAdmin` ... | slice A: /events Admin list extras (025) |  |
| D-B.2 | Upcoming events screen (`upcoming-events`): 5-column grid, API `get-upcoming-event-details` -> `Donor.GetUpComingEventDetails`; double-ca... | slice A: /upcoming-events (024) |  |
| D-B.3 | Event settings (`eventsetting`): per-event Show raised amount and Event or Default survey switches, API `GetAllevents` + `SaveEventFundst... | slice A: /event-settings (024) |  |
| D-B.4 | Event share/invite page (`event-share`): unfinished prototype, Invite not wired. | slice B: Invite Donors on the Admin list (026) |  |
| D-B.6 | Event cards and exploring (events.js, explore-event.js): APIs `GetEventInformation`, `GetExploreEventDetails`, `AddWishList`; events are ... | slice A: event cards and details, donor images (024) |  |
| D-B.7 | Event sharing via groups (`GetGroupsByEvent`, `SaveSharedEventsViaGroup` share one proc) and via e-mail/social (EndUser actions, other sl... | slice B: group and e-mail / social sharing, Shared Events tab (026) |  |
| D-B.26 | Giving tree and new tree view (`the-giving-tree`, `new-tree-view`): referral tree up to 5 levels, string-built JSON, only last event; `Do... | slice C: /giving-tree (027); the-giving-tree dropped |  |

## Phase 5 - Feedback and Donor Surveys

| Item | Legacy behaviour to check | Built as | Owner |
|---|---|---|---|
| D-B.10 | Feedback add screen (`feedback-add`): org, event, type, 500-char description, own feedback list; APIs `savefeedback-donor`, `getfeedback-... | slice A: Add Feedback on /feedback (Donor, FeedbackController, 028); e2e phase 5 |  |
| D-B.11 | Admin feedback replies screen (`feedback-reply`): filters donor/event/type/dates, reply 500 chars; APIs `getfeedback-donoradmin`, `savefe... | slice A: Feedback replies on /feedback (Admin, FeedbackController GetDonorSummary / GetList / Reply, one reply per feedback, 028); e2e phase 5 |  |
| D-B.13 | Survey list (`survey`): event and default survey tabs, delete only when no answers (UI rule), edit/view links; API `fetch-survey-details`... | slice B: /surveys Survey Details (Admin; tabs Survey / Default Survey; delete refused on the server when answered; SurveyController, 029); e2e phase 5 |  |
| D-B.14 | Survey create/edit (`admin-survey`): title (100), event, image, 3 question types, option rules, duplicate title check, XML payload to `Do... | slice B: /survey-editor (SurveyController Create / Update / UploadImage; options in Donor.SurveyOption, answered questions versioned; 029); e2e phase 5 |  |
| D-B.15 | Default survey editor and report (`default-survey`, `default-survey-report`): super admin only by layout, OrgId 0/EventId 0, own image fo... | slices B and C: /default-survey (SuperAdmin, Survey/GetDefault, 029) and /default-survey-report (SurveyReportController, 031); e2e phase 5 |  |
| D-B.16 | Donor survey list and answer/view screens (`donor-survey-details`, `donor-survey`): positional option answers, EventId not stored, API `f... | slice B: /surveys (Donor, answered surveys), /survey-response and the post-donation Survey dialog of /donation (SurveyAnswerController; options by id, EventId stored, one response per donor / survey / event; 030); e2e phase 5 |  |
| D-B.17 | Survey answered details (`survey-question-details`) and survey report (`survey-report`, option filter via `fetch-options-values`): comma-... | slice C: /survey-answers and /survey-report (SurveyReportController GetSummary / GetRespondents / Export XLSX; 031); e2e phase 5 |  |
| D-B.18 | Survey settings (`survey-setting`): enable default and/or event survey per organization, exactly one rule, GET on page load creates row; ... | slice B: /survey-settings (Admin menu 224, SurveySettingController, exactly one enabled checked on the server, no row written by a read; 029); e2e phase 5 |  |
| D-B.19 | Survey share by e-mail (`share-survey`): UI unreachable, template text, injected Url/SurveyName, unencrypted link; `Donor.FetchShareSurve... | slice C: Send Survey dialog and public /survey/{token} (SurveyShareController; only the SHA-256 hash of the token stored, mail off; 032); e2e phase 5 |  |

## Phase 6 - Reports

| Item | Legacy behaviour to check | Built as | Owner |
|---|---|---|---|
| D-A.21 | Top Donor List. | slice A: `/top-donor-list` (no menu row, legacy), `DonorReport/GetTopDonors`, `ExportTopDonors` (034) |  |
| D-A.33 | Failed donations (online and cheque) with print/Excel/Word client export. | Donor page built and tested in phase 3 (`/failed-donation`, 315), shown to non-Admins by the phase 6 by-role route (browser UI6-10); legacy rendered no export icon (Inventory H 1.6) |  |
| D-A.46 | Exports are client-side only (print, Excel, Word via HTML); only server export is the donor import template download. | Server XLSX export (`IExcelWorkbookService`, at most 10,000 rows) and Print on every phase 6 report (D-B.28) |  |
| D-B.21 | Donor List report (`donor-report`): 6 dynamic filters, 13 columns, API `getdonor-report` -> `Donor.ReportDonorList` (+ unused `report-ind... | slice A: `/donor-report` (214), `DonorReport/GetFilters`, `GetList`, `Export` (034, 038) |  |
| D-B.22 | Event Based Donation report (`event-donation-summary`): cash/gift tabs, 4 filters, per-event tables and group accordions; `Donor.ReportEv... | slice B: `/event-donation-summary` (218), `DonationReport/GetEventBased`, `ExportEventBased` (035) |  |
| D-B.23 | Organization Based Donation report (`org-donation-summary`): category, donor type, dates; `Donor.ReportOrgDonationSummary`. | slice B: `/organization-donation-summary` (220), `DonationReport/GetOrganizationBased`, `ExportOrganizationBased` (035) |  |
| D-B.24 | Family and Individual donation reports (`family-donation-report`, `individual-donation-report`): cash/gift tabs; `Donor.ReportFamilyDonat... | slice B: `/family-donation-report` (216), `/individual-donation-report` (215), `DonationReport/GetFamily`, `GetIndividual` and their exports (035) |  |
| D-B.25 | Failed donations report (`failed-donation`): online and check tabs, org-donation highlighting, grand total; `Donor.FailedOnlineDonations`... | slice C: `/failed-donation` by role (Admin 219), `FailedDonationReport/GetList`, `Export`; legacy online rule (owner Q2) (036) |  |
| D-B.27 | Group details report (`group-details-report`): family vs friends groups, active/inactive members; `Donor.GetGroupReport`. | slice C: `/group-details-report` (217), `GroupReport/GetGroups`, `GetList`, `Export` (037) |  |
| D-B.28 | Client-side export (print, Excel HTML, Word HTML) shared by all reports; no server export, no PDF, no paging. | every report: server-side paging, Export To Excel (server XLSX), Print (browser); Word dropped |  |

## Phase 7 - Dashboards

| Item | Legacy behaviour to check | Built as | Owner |
|---|---|---|---|
| D-A.15 | Donor dashboard: funds given YTD/overall, commitment count, active event count, recent commitments, recent donations, group and event inv... | `/dashboard` Donor view, `Dashboard/GetDonorDashboard` and the bell `Dashboard/GetNotifications` (`039` ActionIds 1, 4); legacy defects fixed (P7-9 to P7-11); e2e E7-02 to E7-06, UI7-01 to UI7-05 (2026-11-19) |  |
| D-A.16 | Admin dashboard: upcoming events, top donors, donor counts, event counts, immediate event, exceed donations, donor retention, chart, fund... | `/dashboard` Admin view, `Dashboard/GetAdminDashboard` (`039` ActionId 2), licence alert; the Super Admin counters `Dashboard/GetSuperAdminDashboard` (ActionId 3); app switcher dropped (P7-27); e2e E7-07 to E7-13, UI7-06 to UI7-09 (2026-11-19) |  |

## Phase 7 manual cases (from `phase-7-dashboards/TEST.md`)

M7-01 to M7-04: the Donor dashboard and its bell, a commitment edited and deleted from the dashboard, the Admin dashboard with the licence alert, the Super Admin counters.
