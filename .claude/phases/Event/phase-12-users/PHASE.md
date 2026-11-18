# Phase 12 - Users (staff of the organisation)

State: Built, pending owner click-through (2026-11-18) | Depends on: 0 (sign-in, rights, tenant slot) | Scope: an Event Manager adds, edits, sets the password of and deletes the staff who work on the events of the organisation | Items: 0 rows in `Doc/Migration/Event/MAPPING.md` (a new feature, see section 1)

Added by owner request on 2026-11-18: the Event app had no page where an Event Manager adds the staff of the organisation. Built in one go (database, backend, tests, frontend, end-to-end script, notes).

## 1. Scope

**This feature has no legacy page.** The legacy EMS created its users in the CHMS / EcoSystem portals (`dbo.RegisterUser`, `dbo.SaveOrganizations`); the Event portal only signed in accounts that existed (`dbo.UserAuthentication`, `EMS.GetEMSRoleAndAccess`). There is therefore no row in `MAPPING.md` and no legacy behaviour to reproduce; the rules below are the owner's facts plus what the existing sign-in (script 104) already defines.

Legacy rules that were read and kept (`OBJECT_DEFINITION` in `optionccom_ed`): the insert columns of `dbo.RegisterUser` (`OrgId`, `MasterUserId` 0, names, `Email`, `PhoneNumber`, creation and join dates, `CreatedBy`, `SharedBy` 0, the role and access columns, `IsOptionCUser` 0), soft delete by `IsDeleted` = 1, who may use the Event portal (`IsEMSAccess` 1 and `EMSRoleId` 2, script 104), the encrypted password (`dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`, column `PasswordEncrypted`). Not carried over: the empty legacy `Password` column (the Donor inserts leave it NULL too), the universal default password, any other portal's roles.

## 2. Design (decisions P12-1 to P12-12; defaults in force, the owner is asked in section 4)

| Id | Decision |
|---|---|
| P12-1 | An Event staff member is a `dbo.UserDetails` row with `IsEMSAccess` 1 and `EMSRoleId` 2 whose `OrgId` is the organisation (the home organisation), not deleted. The organisation is the tenant slot `ParishId` of the token (`UserContextData.ParishId`) and the caller is `UserContextData.UserId`; neither is a request value. A user of another organisation is "not found" (404). |
| P12-2 | One procedure `Event.usp_User_Manage` (script 130), ActionIds 1 insert, 2 update, 3 delete, 4 by id, 5 list, 6 set password; list paged, sorted by a CASE whitelist (firstName, lastName default, email, phone, createdDate), prefix search on first name, last name or e-mail, total count in the same call. |
| P12-3 | As the sign-in of 104 does, the list also shows the accounts that belong to the organisation through `dbo.Ref_EventManagerDetails` (`IsEMSAccess` 1, `EMSRoleId` 2), with `isHomeOrganization` false. They are read only (update, set password and delete answer 403): their account belongs to another organisation. No code creates, changes or deletes a `Ref_EventManagerDetails` row. |
| P12-4 | Add takes a NEW e-mail only. Any existing account with the e-mail (any organisation, any letter case, not deleted) answers 409 "An Account With This Email Already Exists." and is never taken over; an e-mail of a deleted account answers 409 "A Removed Account Uses This Email. Contact Support To Restore It." The new row: `OrgId` of the caller, `IsEMSAccess` 1, `EMSRoleId` 2, `IsDMSAccess` 0, `DMSRoleId` 0, `IsVMSAccess` 0, `VMSRoleId` 0, `CreatedBy` the caller (not the new user as in the legacy self-registration). |
| P12-5 | The first password is part of the add form (an account without a password cannot sign in); a later change is the Set Password dialog. Rule: 8 to 40 characters with a lower-case letter, an upper-case letter, a digit and a special character (the rule of the Event change-password form and the Donor form). It is encrypted in SQL Server; no procedure, result, log line or message returns or holds a password (checked by the end-to-end log scan). The confirmation field is a form check only (the server has one password field). |
| P12-6 | Update changes the first name, last name and phone only; the e-mail (the sign-in name) never changes; the table has no `UpdatedBy`, so `ModifiedDate` is stamped. |
| P12-7 | Delete is soft (`IsDeleted` = 1, as the legacy): the sign-in of 104 no longer finds the account. The caller cannot delete himself (409) and the last Event Manager of an organisation cannot be deleted (409; through the API this cannot be reached because the caller is always one, so it is proved in the database test). |
| P12-8 | Limits equal the legacy columns: first name, last name and e-mail 50 (`dbo.UserDetails` columns are varchar(50)), phone 20 as typed and 10 to 15 digits, optional. Names allow letters, spaces, apostrophes, hyphens and dots. Because the columns are varchar, a character outside their code page is refused (-6, 422) instead of being stored as a question mark. |
| P12-9 | An id below 1 answers 400 "User Is Invalid." (service); a body that breaks a rule answers 400 with the rule message (FluentValidation, before the action). |
| P12-10 | Menu: the page 41 Users (`/users`, icon `UsersRound`) under the Settings section after Contact Directory (Reports and Event Evaluations move down by one). No per-role right rows: on `optionccom_ed` every active page is Read/Write for the organiser, and the API checks it with `Event.usp_ModuleRight_GetAccess` (`[FeatureAccess(EventFeature.Users)]`). |
| P12-11 | Frontend: module `users` in the `event` app (list with server-bound table, search, paging, sort and Export; add / edit form page with the unsaved-changes guard; Set Password dialog; Delete with `ConfirmDialog`; write actions hidden without the Write right; the signed-in user has no Delete; a member of another organisation only View). No shared file (`src/app`) was changed, so no other app is touched. |
| P12-12 | No sign-in account was created for the owner to use: the end-to-end script removes every row it creates (0 rows left). |

## 3. Work breakdown

- [x] Design written (this file); defaults in force until the owner answers section 4
- [x] Database: script 130 applied twice to `optionccom_ed`; every ActionId tested by hand in a rolled-back transaction (25 checks); plan check at 100,000 staff on a tempdb copy
- [x] Backend, tests (83 new: 18 controller, 26 validator, 39 service), build 0 warnings and 0 errors
- [x] End to end: `e2e-phase12-ed.ps1` 34 Pass, 0 Fail, 0 rows left (own API instance on port 5195)
- [x] Frontend: `modules/users` in `event`, `npm run check` zero warnings
- [x] Notes in both places, `PHASES.md`, `MAPPING.md` note, `LOG.md`, `TEST.md`
- [ ] Owner click-through (not walked in a browser) and the answers of section 4
- [ ] Through the gateway: not run (the Development gateway proxies to https upstreams)

## 4. Open decisions for the owner

1. **Deleting an account that also works in other systems.** 96 of the 98 organiser accounts of `optionccom_ed` also have Donor (DMS) access and 94 have VMS access. Soft delete (`IsDeleted` = 1, as the legacy and as you asked) switches the whole account off, not only the Event access, and Set Password changes the one password all systems share. Alternative: delete only removes the Event access (`IsEMSAccess` 0, `EMSRoleId` 0) and leaves the account.
2. **A removed account's e-mail** cannot be added again here (409, "Contact Support To Restore It"); restoring (revive the row) is not built.
3. **Phone** is optional (10 to 15 digits when typed); the Contact form requires it.
4. **Members through `Ref_EventManagerDetails`** are listed read only; there is no way here to add or remove such a membership (nothing creates those rows).
5. **No e-mail is sent** to the new user (mail is off); the Manager tells the user the password.
6. **Licence:** an organisation whose licence has ended cannot sign in at all (script 104), so its Managers cannot reach the page; nothing extra is checked here.
7. **Re-running 104, 106 or 109** writes the menu order back (Reports and Event Evaluations move up again); re-run 130 after them.
