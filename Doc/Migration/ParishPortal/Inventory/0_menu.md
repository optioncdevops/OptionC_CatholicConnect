# 0. Menu inventory (Parish Portal)

Read-only legacy inventory. The menu of the old parish app is **data**, not code: the sidebar renders `objModuleFeature` from the sign-in answer (`FE\layout\partials\sidebar\index.jsx:66-74`), which comes from `Parish.ModuleFeatures` joined to `Parish.ModuleRights` for the signed-in role and parish. `FE\constant\menuItems.js` and `GetMenuList` of `FE\constant\Common.jsx` are only the fallback when the sign-in answer has no menu.

- **FE** = `D:\Project\CHMS_SRC\Frontend\optionc-parish\src`
- Sources: `Parish.ModuleFeatures` (106 rows) and `Parish.ModuleRights` (18,664 rows) of `optionccom_chms`, read on 2026-11-11 with read-only queries; routes from `FE\appRoutes\AppRouting\AppRouting.jsx`; navigation targets cross-checked with the REA static analysis (`rea-agents analyze-javascript-application`, 661 files parsed, 54 navigation targets).

## 1. How the menu works

| Fact | Detail |
|---|---|
| Feature row | `FeatureID`, `Module` (group or top-level name), `ParentId` (0 = top level), `SubModule` (name of a child), `MenuCode`, `RoutingUrl` (`#` or empty = a group heading), `DisplayOrder`, `HasSubModule` (0 heading, 1 item, 2 child item), `ShowinUserRight` (0 = not offered on the User Rights page), `Icon`, `isDelete` |
| Right row | `FeatureID` x `RoleID` x `ParishId` -> `AccessRight` (1 Read/Write, 2 Read Only, 0 Deny); `UserID` is never used (0 rows with a user) |
| Parishes with rights | 30 distinct `ParishId` values, including `ParishId = 0` (the template copied to a new parish; to be confirmed in inventory A) |
| Roles that hold parish rights | 1 Admin, 6 Pastor, 7 Staff, 8 Religious Men, 9 Religious Women, 10 Member, 11 Associate Pastor, 12 Assistant Pastor |
| Page guard | `PrivateRoutes` (`FE\appRoutes\privateroutes\PrivateRoutes.jsx`) checks the route against the rights kept in `localStorage["parishUserMenuRights"]`, but **only the `dashboard` route is wrapped with a menu name**; every other route only needs a token. Nothing is checked on the server (to be confirmed per controller in the inventories) |

## 2. Features

Access column: the most common `AccessRight` over all parishes for the roles Admin / Pastor / Staff / Religious Men / Religious Women / Member / Associate Pastor / Assistant Pastor (`1` Read/Write, `2` Read Only, `-` no row). "Page" says whether `AppRouting.jsx` has a route for the menu URL.

| Id | Group | Menu / submenu | Route | Page | In User Rights | Access (1,6,7,8,9,10,11,12) | Notes |
|---|---|---|---|---|---|---|---|
| 1 | - | Dashboard | `dashboard` | yes | yes | 1 1 1 1 1 1 1 1 | the only route guarded by name |
| 2 | Administration | (heading) | - | - | yes | 1 1 1 1 1 1 1 1 | |
| 3 | - | New Registrations | `registers` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 4 | People | (group) | `#` | - | yes | 1 1 1 1 1 1 1 1 | |
| 5 | People | Families | `families` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 6 | People | Members | `members` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 36 | People | Religious Men | `religious-brothers` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 37 | People | Religious Women | `religious-sisters` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 7 | People | Staff | `staff` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 86 | People | Archive Users | `archive-users` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 8 | Sacramental Register | (group) | `#` | - | yes | 1 1 1 1 1 1 1 1 | |
| 9 | Sacramental Register | Baptism | `baptism` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 10 | Sacramental Register | Holy Eucharist | `eucharist` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 11 | Sacramental Register | Confirmation | `confirmation` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 12 | Sacramental Register | Matrimony | `matrimony` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 14 | Sacramental Register | Anointing of the Sick | `anointing-sick` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 15 | Sacramental Register | Bereavement and Funerals | `bereavement-funerals` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 16 | - | User Rights | `user-rights` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 17 | Communication | (group) | `#` | - | yes | 1 1 1 1 1 1 1 1 | |
| 18 | Communication | Connect Cards | `connect-cards` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 19 | Communication | Alerts | `alerts` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 20 | Communication | Newsletters | `newsletter` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 21 | Communication | Announcements | `announcement` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 91 | Communication | Pastor Message | `pastor-message` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 109 | Communication | Blogs | `view-blog-details` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 110 | Communication | Forums | `view-forum-details` | yes | yes | 1 1 1 1 1 1 2 2 | |
| 99 | Communication | E-Forms | `formcard` | **no route** | yes | 1 1 1 1 1 1 1 1 | REA and the source both show a navigation to `/formcard`; the route `eforms` hands over to the eForms site |
| 22 | - | Community Impact (Giving) | `donation` | hand-over | yes | 1 1 1 1 1 1 1 1 | `EcoSystemAutoLogin` (EDV site) |
| 23 | - | Event | `event` | hand-over | yes | 1 1 1 1 1 1 1 1 | `EcoSystemAutoLogin` |
| 24 | - | Volunteer | `volunteer` | hand-over | yes | 1 1 1 1 1 1 1 1 | `EcoSystemAutoLogin` |
| 107 | Accounts & Payroll | (group) | `#` | - | yes | - - - - - 1 - - | rights exist for the Member role only |
| 108 | Accounts & Payroll | Budget | `view-budget-details` | yes | yes | 1 1 1 1 1 1 2 2 | |
| 25 | Facility Management | (group) | `#` | - | yes | 1 1 1 1 1 1 1 1 | |
| 26 | Facility Management | Buildings and Rooms | `buildings-and-rooms` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 27 | Facility Management | Assets | `view-asset-details` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 28 | Facility Management | Request Form | `view-request-form` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 29 | Facility Management | Maintenance | `view-maintainance` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 30 | Parish Profile | (heading) | - | - | yes | 1 1 1 1 1 1 1 1 | |
| 31 | - | Diocese | `diocese-details` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 32 | - | Vicariate | `vicariate-details` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 33 | - | Parish | `parish-details` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 34 | - | Mission Parishes | `sub-parish-details` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 101 | - | Our Pastors | `view-our-pastors` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 35 | - | Ordained Priests | `priests` | **no route** | yes | 1 1 1 1 1 1 1 1 | |
| 105 | - | Seminarian | `view-semenarian-details` | yes | yes | 1 1 1 - - 1 - - | |
| 38 | - | Institute | `institute` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 100 | - | Institutions | `institutions` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 39 | Ministries | (heading) | - | - | yes | 1 1 1 1 1 1 1 1 | |
| 40 | - | Council | `council` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 41 | - | Commissions | `commissions` | **no route** | no | 1 1 1 - - 1 - - | `isDelete = 1`; the routes are commented out in `AppRouting.jsx` |
| 42 | - | Associations | `groups-association` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 43 | - | Communities | `communities` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 102 | - | Groups | `minitries-groups` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 44 | - | Base Community | `basic-ecclesial-community` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 106 | - | Programs | `view-program-details` | yes | yes | 1 1 1 1 1 1 2 2 | |
| 98 | - | Activities | `parish-activities` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 45 | Accounting | (heading) | `#` | - | yes | - - - - - 1 - - | the whole Accounting group (45 to 55) has rights for the Member role only, so no staff role sees it |
| 46 | - | Accounts | `accounts` | yes | yes | - - - - - 1 - - | |
| 47 | - | Categories | `categories` | yes | yes | - - - - - 1 - - | |
| 48 | - | Funds | `funds` | yes | yes | - - - - - 1 - - | |
| 49 | - | Register Transaction | `trans-register` | yes | yes | - - - - - 1 - - | |
| 85 | - | Transaction Summary | `transaction-summary` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 50 | - | Revenue | `revenue` | **no route** | yes | - - - - - 1 - - | |
| 51 | - | Expenses | `expenses` | **no route** | yes | - - - - - 1 - - | |
| 52 | - | Budget | `budgets` | **no route** | yes | - - - - - 1 - - | the working budget page is feature 108 |
| 53 | - | Transferring Money | `transferring-money` | **no route** | yes | - - - - - 1 - - | |
| 54 | - | Saved Payees | `saved-payees` | yes | yes | - - - - - 1 - - | |
| 55 | - | Accounting Reports | `accounting-report` | **no route** | yes | - - - - - 1 - - | |
| 56 | Worship & Scheduling | (heading) | `#` | - | yes | 1 1 1 1 1 1 1 1 | |
| 57 | - | Mass Schedule | `mass-schedule` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 58 | - | Liturgy Calendar | `liturgy-calender` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 59 | - | Planning and Setup | `planning-setup` | yes | no | - - - - - 1 - - | |
| 89 | Planning and Setup | Settings/Preferences | `worship-settings` | yes | no | 1 1 1 1 1 1 1 1 | |
| 92 | - | Worship Services | `planning-setup` | yes | no | 1 1 1 1 1 1 1 1 | same route as 59 |
| 93 | Planning and Setup | Templates | `worship-templates` | yes | no | 1 1 1 1 1 1 1 1 | |
| 60 | - | Teams and Roles | `team-and-roles/MA==` | yes | yes | 1 1 1 1 1 1 1 1 | `MA==` is base64 of `0` (no service) |
| 61 | - | Song Library | `song-library` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 62 | - | Mass Requests | `mass-requests` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 63 | - | Daily Reading | `daily-reading` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 64 | General | (heading) | - | - | yes | 1 1 1 1 1 1 1 1 | |
| 65 | - | General Settings | `general-settings` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 66 | - | Data Acquisition | `data-acquisition` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 67 | Church Health | (group) | `#` | - | yes | 1 1 1 1 1 1 1 1 | |
| 87 | Church Health | Survey | `view-survey-details` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 88 | Church Health | Audit Report | `audit-report` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 90 | Church Health | Survey Form | `survey-questions` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 68 | Reports | (heading) | - | - | yes | 1 1 1 1 1 1 1 1 | |
| 69 | General Reports | (group) | `#` | - | yes | 1 1 1 1 1 1 1 1 | |
| 70 | General Reports | Custom Reports | `custom-report-details` | yes | yes | 1 1 1 1 1 1 1 1 | route is spelled `Custom-Report-Details` (matching is case-insensitive) |
| 71 | General Reports | Mailing Labels | `mailing-labels` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 72 | General Reports | Birthday Reports | `birthday-reports` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 73 | General Reports | Family Statistics | `family-statistics` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 74 | General Reports | Member Statistics | `member-statistic` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 75 | General Reports | Mass Requests | `mass-request` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 76 | General Reports | Member Directories | `member-directories` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 77 | General Reports | Member Notes | `notes-report` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 95 | General Reports | Tags | `view-tags` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 78 | Sacramental Reports | (group) | `#` | - | yes | 1 1 1 1 1 1 1 1 | |
| 79 | Sacramental Reports | Baptism | `baptism-report` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 80 | Sacramental Reports | Holy Eucharist | `eucharist-report` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 81 | Sacramental Reports | Confirmation | `confirmation-report` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 82 | Sacramental Reports | Matrimony | `marriage-report` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 83 | Sacramental Reports | Bereavement and Funeral | `burial-report` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 84 | Custom Report | (group) | `#` | - | no | - - - - - 1 - - | |
| 96 | Custom Report | Parish Member | `parish-member-custom-report` | yes | yes | 1 1 1 1 1 1 1 1 | |
| 97 | Custom Report | Parish Ministries | `parish-ministries-custom-report` | yes | yes | 1 1 1 1 1 1 1 1 | |

## 3. Routes that are not menu features

Reached from another page, the header or a link, not from the sidebar (all inside the signed-in layout unless noted): `user-profile`, `change-password`, `notifications`, `news-view`, `saint-of-the-day-View/:saintid`, `pastor-message-view`, `parish-activities-view`, the five `*-request-view` routes, `parish-profile`, `edit-parish-profile/...`, `view-substation-profile`, `add-substation-profile`, `add-sub-station`, `sub-station/...`, `families-bulk-edit`, `import-family-members`, `family-history-details/:familyId`, `add-family-*`, `add-member-details/...`, `add-staff`, `import-staff`, every `add-*` / `edit-*` / `import-*` route of the registers, ministries, facilities, worship and communication pages, `mom-details` (+ add and view), `settings`, `alert-list`, `alert-preference`, `alert-status`, `add-payees`, `add-budget-details`, `survey-Categories`, `active-members`, `inactive-members`, `religious-brothers-details`, `religious-sisters-details`, `pastor-details`, `family-report`, `familymember/:familyId`, `Custom-Report`, `view-Custom-Report-byId/...`, the two `View-Facility-Request-*` routes, `view-mass-schedule/:parishId`, `add-mass-schedule-details/:parishId`, `eforms`. Outside the layout: `/` (sign-in or SSO), `admin-landing-page`, `auto-login`, `chms`, `table-print`, `registeration-form`, `/404`, `signout`.

## 4. Findings

1. Eight menu entries lead nowhere (`priests`, `commissions`, `formcard`, `revenue`, `expenses`, `budgets`, `transferring-money`, `accounting-report`): each falls through to the `*` route (`NoAccess`).
2. Almost every right is Read/Write for every role, the Member role included; the legacy data does not show a designed role model. The new defaults are an owner decision (README decision table).
3. The Accounting group (45 to 55) has rights only for the Member role, while Transaction Summary (85) and Budget (108) are open to all: the accounting menu is effectively hidden from staff in the legacy data.
4. `ShowinUserRight = 0` for 41, 59, 84, 89, 92 and 93: they cannot be granted or denied on the User Rights page.
5. The route guard covers one route; the server side is covered per controller in inventories A to F.
