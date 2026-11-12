# Phase 1 - summary (written 2026-11-11, phase in `Testing`)

## Result

The four administration items (User Rights, General Settings, Data Acquisition, My Profile) are built and tested through the API and the database, directly and through the gateway; the `parish` app has their four modules and passes its checks; the owner's browser click-through (`TEST.md` UI-1 to UI-12) is open, so the phase is `Testing`, not `Closed`.

## What exists (counts)

| Kind | Count | Detail |
|---|---|---|
| Scripts | 5 | 056 (`dbo.Role.ParishId`), 057 (`Parish.UserRightType`, `usp_UserRight_Manage`), 058 (six lookup tables, `usp_SupportData_Manage`), 059 (`Parish.ParishSetting`, `Parish.BannerImage`, `usp_ParishSetting_Manage`), 060 (`Parish.UserProfile`, `usp_Profile_Manage`); applied twice to `optionccom_parish` |
| Tables / columns / types | 9 / 1 / 1 | `Parish.SongCategory`, `StudyLevel`, `Program`, `Occupation`, `PostCategory`, `PostTag`, `ParishSetting`, `BannerImage`, `UserProfile`; `dbo.Role.ParishId`; `Parish.UserRightType` |
| Procedures | 4 | `usp_UserRight_Manage` (3 actions), `usp_SupportData_Manage` (6), `usp_ParishSetting_Manage` (5), `usp_Profile_Manage` (6) |
| Endpoints | 20 | `UserRight` 3, `SupportData` 6, `ParishSetting` 5, `Profile` 6 (Parish total 24 with phase 0) |
| Shared code | 2 | `ApiActionName.Parish` (20 more names); the `ImagePreview` component in the six apps |
| Backend tests | 376 new | Parish API 286 (was 32), Parish Application 151 (was 29) |
| End-to-end cases | 85 | `e2e-phase1.ps1`, 85 / 85 direct and 85 / 85 through the gateway |
| Frontend | 4 modules, 1 shared component, 3 app files | `modules/user-rights`, `data-acquisition`, `general-settings`, `profile`; `ui/ImagePreview.tsx`; `routes/index.tsx`, `placeholder/routes.tsx` (68 paths left), `dashboard/pages/DashboardPage.tsx` ("My Profile" button) |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 errors, 0 warnings.
- `dotnet test CatholicConnect.slnx --no-build`: every project passed (counts in `TEST.md`).
- `sqlcmd -C -I -b` on 056 to 060: exit 0 twice each.
- Plan check (`TEST.md` DB-4): the Data Acquisition list on 100,000 rolled-back rows seeks the unique index (3 and 38 logical reads).
- `e2e-phase1.ps1`: 85 / 85 on `http://localhost:5084`; 85 / 85 on `http://localhost:5080/parish`; the banner and photo folders are empty afterwards.
- `npm run check`: parish 68 tests, diocese 90, parish-acutis 42, event-acutis 42, event 42, donor 42; all pass with zero warnings.

## Differences from the plan

- `MAPPING.md` planned `Parish.BlogCategory` / `BlogTag` and `ParishSetting/SaveBanner` / `DeleteBanner` only: built as `Parish.PostCategory` / `PostTag` (the blog and forum posts of phase 9 share them) and with a `GetBanner` file endpoint (the browser never receives a file path). My Profile has `GetProfileOptions` and `RemovePhoto` in addition to the planned four, and `UpdateContact` in place of `UpdateProfile` (the name and e-mail stay with the administrator).
- The public registration link text (legacy `{CHMSBaseURL}/registeration-form?parish={encrypted id}`) is composed by the public registration of phase 6; the switch is saved now.
- The per-user `Parish.DashboardSettings` switches of the legacy General Settings controlled nothing and are dropped (recorded in `MAPPING.md` 1.2).
- The legacy 100 x 50 pixel minimum of a banner is not reproduced (type and size are checked); a pixel rule, if wanted, belongs in the shared `FileUpload`.
- The legacy hid Pastor (6) and role 35 from the User Rights role list and roles 8, 9, 35 from the Data Acquisition role list; the new screens list every global role read only (`README.md` question 3, open).
- The date of birth of the legacy profile page comes with the member record of phase 3; the Donation / Event / Award figures were constants and are dropped.

## Legacy defects and holes not reproduced

The anonymous settings controller and the parish id from the browser everywhere; the rights save that could only update existing rows and showed a missing row as Read/Write; the self lock-out and the Admin role lowered below User Rights; the Data Acquisition procedures built by string concatenation, the delete without the parish, the role deleted while users hold it and the "never referred" custom role; the Program list with the study levels of every parish; files in the public `wwwroot` under the client's file name without a type or size check; any user's profile readable and writable with a token; a state accepted for any country; the inverted `IsManual`.

## Not done / deferred

- The owner's browser click-through (`TEST.md` UI-1 to UI-12).
- The registration link text (phase 6), the date of birth on the profile (phase 3), the Data Acquisition export (phase 13 with the other exports), the photo in the shared header avatar (shared code).
- The prototype `modules/parishes` of the `parish` app stays until phase 2 replaces it.

## Open items

- Decisions P1 to P11 and the questions of `Doc/Migration/ParishPortal/README.md` section 6 are unconfirmed; question 3 (the hidden roles) and risk 2 (parish roles in `dbo.Role`) were taken by default in this phase.
- `dotnet format` findings in other in-flight work (`PHASES.md` open item 4).
