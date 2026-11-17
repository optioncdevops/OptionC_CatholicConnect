# Donor phase 1, slice A - API contract (as built 2026-11-16)

Base: `http://localhost:5086/api/v1/{Controller}/{Action}` direct, `http://localhost:5080/donor/api/v1/{Controller}/{Action}` through the gateway. JSON is camelCase. Every answer is the `ResultArgs` envelope `{ statusCode, statusMessage, resultData, errors, traceId, timestamp, rowUniqueId }`; the toast shows `statusMessage` unchanged. A 400 from validation carries `statusMessage` "Invalid Request." and `errors: [{ field, message }]` (messages below are Title Case). Ids of GET / DELETE travel in the query string. Every endpoint needs `Authorization: Bearer <token>`: no token 401; a role the action does not allow, or a role the database no longer confirms, 403 (`statusMessage` "You Do Not Have Permission To Perform This Action."). The organisation is always the token's (`OrganizationId` claim) and the user the token's; ids of the body never widen the scope. File downloads (`GetLogo`, `GetPhoto`) answer the raw image (`image/png`, `image/jpeg` or `image/gif`, `X-Content-Type-Options: nosniff`) on success and the JSON envelope otherwise.

Paged lists take the query `pageNumber` (default 1, >= 1), `pageSize` (default 10, 1 to 100), `search` (at most 100, prefix match), `sortBy` (letters, digits, underscore; unknown names fall back to the default sort), `sortDescending` (bool) and answer `resultData: { items: [...], totalCount, pageNumber, pageSize }`.

Common messages: "Data Retrieved Successfully." (reads), "Saved Successfully." (201 create), "Updated Successfully.", "Deleted Successfully.", "No Record Found." (404), "Select A Valid State And Country." (422 look-up id or name not in the lists), "Internal Server Error" text of the shared catalog (500).

## Lookup (any signed-in role: SuperAdmin 1, Admin 2, Donor 3)

| Action | Verb | Request | Response `resultData` |
|---|---|---|---|
| `Lookup/GetStates` | GET | - | `[{ id, name, code }]` - `dbo.States_Full` with IsState = 1, by name (66 rows; `code` = abbreviation, e.g. `NY`) |
| `Lookup/GetCountries` | GET | - | `[{ id, name, code }]` - enabled countries, United States (`id` 1) first, then by name |
| `Lookup/GetRelationTypes` | GET | - | `[{ id, name, code }]` - `101` Mother, `102` Father (`code` empty) |

The donor forms send state and country **ids**; the organisation form sends the state **code** (`state: "NY"`) and the country **name** (`country: "United States"`).

## Organization (SuperAdmin only)

| Action | Verb | Request | Response |
|---|---|---|---|
| `Organization/GetList` | GET | paged query; `search` = name prefix or the exact id; `sortBy` `name` (default) / `id` / `endDate` | 200 `{ items: [{ organizationId, organizationName, isDmsAccess, dmsStartDate, dmsEndDate, city, state, hasLogo, activeDonorCount }], totalCount, pageNumber, pageSize }`; 400 |
| `Organization/GetById?organizationId=` | GET | - | 200 `{ organizationId, organizationName, isDmsAccess, dmsStartDate, dmsEndDate, city, state, hasLogo, address, zipCode, country, phoneNumber, fax, email }`; 404 |
| `Organization/Create` | POST | `{ organizationName, address, city, state, zipCode, country, phoneNumber, fax, isDmsAccess, dmsStartDate, dmsEndDate, email, adminPassword }` | 201 "Saved Successfully." `{ outcome: 1, organizationId }`; 400; 409 "This Email Is Already Used By Another Organization."; 422 "Select A Valid State And Country." |
| `Organization/Update` | PUT | `{ organizationId, organizationName, address, city, state, zipCode, country, phoneNumber, fax, isDmsAccess, dmsStartDate, dmsEndDate }` (no e-mail, no password) | 200 "Updated Successfully."; 400; 404; 422 |
| `Organization/UploadLogo` | POST multipart | fields `organizationId`, `file` | 200 "Updated Successfully."; 400 (see files); 404 |
| `Organization/GetLogo?organizationId=` | GET | - | the image; 404 (unknown, no logo, or the file is not in the folder) |
| `Organization/GetAccessRights` | GET | paged query as GetList (only organisations whose licence has not ended) | 200 `{ items: [{ organizationId, organizationName, isDmsAccess, dmsStartDate, dmsEndDate }], ... }` |
| `Organization/SaveAccessRights` | PUT | `{ items: [{ organizationId, isDmsAccess }] }` (1 to 100, no id twice) | 200 "Updated Successfully."; 400 |

Dates are sent as `yyyy-MM-dd` and come back as `yyyy-MM-ddT00:00:00`. Create: the first Admin is "Admin Admin" with the organisation e-mail and `adminPassword` (role 2 when DMS is on); when the e-mail already has an account, that account becomes Admin (membership role 2, only when DMS is on) and keeps its own password. Update with DMS on makes the account with the organisation e-mail Admin there.

Validation (400 messages): "Organization Name Is Required." / "... Must Be At Most 250 Characters.", "Address Is Required." / "Address Must Be At Most 300 Characters.", "City Is Required." / "City Must Be At Most 100 Characters.", "State Is Required." (exactly 2 letters), "Zip Code Is Required." / "Zip Code Must Be 5 Digits Or In The Format Of Zip+4." (`^\d{5}(-\d{4})?$`), "Country Is Required." / "Country Must Be At Most 50 Characters.", "Phone Number Is Required." / "Phone Number Must Be 10 Digits.", "Fax Is Required." / "Fax Must Be 10 Digits." (digits only, the form strips the mask), "Start Date Is Required.", "Start Date Cannot Be Before Today." (create only), "End Date Is Required.", "End Date Cannot Be Less Than Start Date.", "Email Is Required." / "Email Must Be At Most 50 Characters." / "Enter A Valid Email Address.", password rule as below, "Organization Is Required." (id 0), "Select At Least One Row To Save.", "At Most 100 Rows Can Be Saved At Once.", "Each Row Can Be Saved Only Once.".

## Donor (Admin only; members of the token's organisation)

| Action | Verb | Request | Response |
|---|---|---|---|
| `Donor/GetList` | GET | paged query + `dateFrom`, `dateTo` (`yyyy-MM-dd`, on the join date); `search` = prefix of first name, last name, e-mail or phone; `sortBy` `name` (default, last then first) / `email` / `joined` | 200 `{ items: [{ userId, firstName, lastName, gender, email, phoneNumber, hasPhoto, roleId, isDmsRoleChanged, joinedDate }], ... }`; 400 ("End Date Cannot Be Less Than Start Date.") |
| `Donor/GetById?donorId=` | GET | - | 200 `DonorProfileResult` (below); 404 (not a member of the organisation, another organisation's donor included) |
| `Donor/Create` | POST | profile fields (below) + `email`, `password` | 201 "Saved Successfully." `{ outcome: 1, userId }` new account; 200 "The Existing Account Was Added To The Organization." `{ outcome: 5, userId }`; 200 "The Donor Was Restored To The Organization." `{ outcome: 6, userId }`; 409 "This Email Is Already A Member Of The Organization."; 422 "This Account Cannot Be Used, Please Contact Administrator." or "Select A Valid State And Country."; 400 |
| `Donor/Update` | PUT | `donorId` + profile fields (no e-mail, no password) | 200 "Updated Successfully."; 400; 404; 422 |
| `Donor/SetPassword` | PUT | `{ donorId, newPassword }` | 200 "Password Set Successfully."; 400; 404; 422 "Only A Donor's Password Can Be Set Here." (an Admin) |
| `Donor/Delete?donorId=` | DELETE | - | 200 "Deleted Successfully."; 404; 422 "Only Donors Can Be Deleted." |
| `Donor/ChangeRole` | PUT | `{ donorId, roleId }` (2 promote, 3 demote) | 200 "Permission Updated Successfully."; 400 "Role Must Be Admin Or Donor."; 404; 422 "Only A Donor Can Be Promoted." / "Only An Admin Promoted From Donor Can Be Demoted." / "You Cannot Demote Yourself." |
| `Donor/UploadPhoto` | POST multipart | fields `donorId`, `file` | 200 "Updated Successfully."; 400; 404 |
| `Donor/GetPhoto?donorId=` | GET | - | the image; 404 |
| `Donor/GetGroups` | GET | paged query; `search` = group name prefix; `sortBy` `name` (default) / `created` | 200 `{ items: [{ groupId, groupName, isFamilyGroup, createdDate, purpose, activeMemberCount }], ... }` |
| `Donor/GetGroupMembers?groupId=` | GET | - | 200 `[{ name, email, statusName, joinedOn, isGroupAdmin }]` (`name` "Last, First", empty for an invitation of an unknown e-mail; `statusName` Invited / Joined / Rejected / Exited); 404 (not a group of the organisation) |
| `Donor/GetRights` | GET | paged query; `search` name or e-mail prefix; `sortBy` `name` (default) / `email` | 200 `{ items: [{ userId, name, email, isDmsAccess }], ... }` (role-3 members who have signed in once) |
| `Donor/SaveRights` | PUT | `{ items: [{ userId, isDmsAccess }] }` (1 to 100, no id twice; only role-3 members of the organisation are changed, others ignored) | 200 "Updated Successfully."; 400 |

Row actions of the list (legacy rules, enforced by the server): Delete only when `roleId` 3; Promote when `roleId` 3; Demote when `roleId` 2 and `isDmsRoleChanged` true and not the signed-in user. The list shows members with access (`IsDMSAccess` 1), Admins included; a donor switched off in Donor Rights leaves the list until switched on again.

## Profile (Admin, Donor; the signed-in user's own account)

| Action | Verb | Request | Response |
|---|---|---|---|
| `Profile/Get` | GET | - | 200 `DonorProfileResult`; 404 (account deleted) |
| `Profile/Update` | PUT | profile fields (no e-mail; any `userId` or `email` in the body is ignored) | 200 "Updated Successfully."; 400; 404; 422 |
| `Profile/UploadPhoto` | POST multipart | field `file` | 200 "Updated Successfully."; 400; 404 |
| `Profile/GetPhoto` | GET | - | the image; 404 |

## Shared shapes

**Profile fields** (request body of `Donor/Create`, `Donor/Update`, `Profile/Update`): `firstName` (required, 50), `lastName` (required, 50), `gender` (1 Male, 2 Female, 3 Others, or null), `phoneNumber` (required, 10 digits), `homeNumber`, `workNumber` (10 digits or null/empty), `dateOfBirth` (`yyyy-MM-dd`, before today, or null), `physicalAddress1`, `physicalAddress2` (100), `physicalCity` (50), `physicalState` (state id), `physicalZipCode` (`^\d{5}(-\d{4})?$`), `physicalCountry` (country id), `sameAsPhysicalAddress` (bool; true copies the physical address to the mailing address), `mailingAddress1`, `mailingAddress2`, `mailingCity`, `mailingState`, `mailingZipCode`, `mailingCountry`, `educationLevel` (200), `collegeAttended` (200), `highSchoolAttended` (100), `occupation` (200), `interests` (200). Phone numbers are digits only: the form shows `(###) ###-####` and strips it.

**DonorProfileResult**: `userId, firstName, lastName, gender, email, phoneNumber, hasPhoto, homeNumber, workNumber, dateOfBirth, physicalAddress1, physicalAddress2, physicalCity, physicalState, physicalStateName, physicalZipCode, physicalCountry, physicalCountryName, sameAsPhysicalAddress, mailingAddress1, mailingAddress2, mailingCity, mailingState, mailingStateName, mailingZipCode, mailingCountry, mailingCountryName, educationLevel, collegeAttended, highSchoolAttended, occupation, interests, referredBy, referredOn, referredThrough, joinedOn` (My History: `referredBy` "Last, First", "EVD Super Admin" or "-"; `referredThrough` "Facebook", "Twitter", "Email", "Group - {name}", "Organization - {name} ({id})" or "-"; `joinedOn` the first sign-in). No password or file name is ever returned.

**Password rule** (`password`, `adminPassword`, `newPassword`): 8 to 50 characters with an upper-case letter, a lower-case letter, a digit and one of `!@#$%&`; messages "Password Is Required." (create) / "New Password Is Required." (SetPassword), "Password Must Be At Least 8 Characters.", "Password Must Be At Most 50 Characters.", "Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Number And One Of !@#$%&.".

**Profile validation messages**: "First Name Is Required.", "First Name Must Be At Most 50 Characters.", "Last Name Is Required.", "Last Name Must Be At Most 50 Characters.", "Phone Number Is Required.", "Phone Number Must Be 10 Digits.", "Home Number Must Be 10 Digits.", "Work Number Must Be 10 Digits.", "Select A Valid Gender.", "Date Of Birth Must Be In The Past.", "Address Must Be At Most 100 Characters.", "City Must Be At Most 50 Characters.", "Zip Code Must Be 5 Digits Or In The Format Of Zip+4.", "Select A Valid State.", "Select A Valid Country.", "Education Level Must Be At Most 200 Characters.", "College Attended Must Be At Most 200 Characters.", "High School Attended Must Be At Most 100 Characters.", "Occupation Must Be At Most 200 Characters.", "Interests Must Be At Most 200 Characters.", "Email Is Required.", "Enter A Valid Email Address.", "Email Must Be At Most 50 Characters.", "Donor Is Required." (id 0).

**Files** (logo and photos): multipart field `file`; `.png`, `.jpg`, `.jpeg` or `.gif`, at most 1 MB, and the first bytes must match the extension. 400 "Invalid Request." with `errors[].message` "Image Is Required.", "Image Must Be At Most 1 MB." or "Upload A PNG, JPG Or GIF Image.". The server names the file `{id}_{guid}{ext}` under `ApplicationFilePath:Doc_BasePath` (`OrganizationLogo/`, `DonorProfile/`), deletes the replaced file after the new one is recorded, and never returns a path; show an image with `GetLogo` / `GetPhoto` when `hasLogo` / `hasPhoto` is true (a legacy name without a file answers 404).

**Menu** (script 008): SuperAdmin 109 "Organizations" `/organizations` (icon `building`, under Administration); Admin 223 "Donor Rights" `/donor-rights` (icon `shield-check`, under Administration); SuperAdmin 105 "General Settings" removed.


# Donor phase 1, slice B part 1 - API contract (as built 2026-11-16)

Groups, the donor's organisation view and subscriptions. The base, the envelope, the 400 / 401 / 403 answers, the paged query and the common messages are those of slice A above. Every endpoint below is **Donor only** (role 3; an Admin or the SuperAdmin gets 403 "You Do Not Have Permission To Perform This Action."). The caller is always the token's user: no body or query field names a user, an inviter, a creator or an organisation (any such field sent is ignored). A group the caller has no row in answers 404 "No Record Found."; a change by a member who is not a joined group admin answers 403 "Only A Group Admin Can Change This Group.".

## Group

| Action | Verb | Request | Response |
|---|---|---|---|
| `Group/GetCreated` | GET | paged query; `search` = group name prefix; `sortBy` `name` (default) / `created` | 200 `{ items: [GroupSummary], ... }`: the groups the caller created and is still a joined member of |
| `Group/GetReferred` | GET | same | 200 `{ items: [GroupSummary], ... }`: the caller's open invitations (`myStatusId` 1) and the groups he joined but did not create (`myStatusId` 2) |
| `Group/GetById?groupId=` | GET | - | 200 `GroupDetail` (for a caller invited to or joined the group); 404 |
| `Group/GetPendingInvitations?groupId=` | GET | - | 200 `[{ invitationId, email, invitedBy, invitedOn }]` (e-mails without an account whose invitation still waits); 403 not a group admin; 404 |
| `Group/Create` | POST | `{ groupName, purpose, isFamilyGroup }` | 201 "Saved Successfully." `{ outcome: 1, groupId }`; 400. The caller is the creator, joined as admin; the group belongs to the token's organisation |
| `Group/Invite` | POST | `{ groupId, emails: [] }` (1 to 50 distinct valid e-mails, each at most 50) | 200 "Saved Successfully." `{ outcome: 1, invited, pending, alreadyMembers: [] }`; 409 "Group Member Exists Already." (same data) when every e-mail was already invited or joined; 400; 403; 404 |
| `Group/Update` | PUT | `{ groupId, groupName, purpose }` (the type never changes) | 200 "Updated Successfully."; 400; 403; 404 |
| `Group/UpdateMembers` | PUT | `{ groupId, members: [{ memberId, isGroupAdmin, relationType }] }` (1 to 100 distinct rows; `relationType` null, 101 Mother or 102 Father) | 200 "Updated Successfully."; 400; 403; 404; 422 "Select A Valid Relation Type." |
| `Group/Respond` | PUT | `{ groupId, accept }` | 200 "Joined Successfully." / "Rejected Successfully."; 404 (no open invitation of the caller) |
| `Group/Exit` | PUT | `{ groupId }` | 200 "Exited Successfully."; 404; 422 "Only A Joined Member Can Exit The Group." |
| `Group/MarkRead` | PUT | `{ groupId }` | 200 "Updated Successfully."; 404 (no open invitation of the caller) |
| `Group/Delete?groupId=` | DELETE | - | 200 "Deleted Successfully." (soft delete); 403 neither the creator nor a group admin; 404 |
| `Group/RemoveMember?groupId=&memberId=` | DELETE | - | 200 "Deleted Successfully."; 403; 404 (not an invited or joined member with an account); 422 "The Group Creator Cannot Be Removed." / "Use Exit To Leave The Group." |
| `Group/DeletePendingInvitation?groupId=&invitationId=` | DELETE | - | 200 "Deleted Successfully." (the invitation and its placeholder member); 403; 404 |

Rules (legacy kept): an e-mail that has an account becomes an Invited member (a rejected, exited or deleted member is invited again on the same row); an e-mail without an account waits as a pending invitation and is linked to the account when that e-mail signs up (`Registration/SignUp`; the member stays Invited and answers in Referred Groups); no invitation mail is sent (mail is off; the invite link is phase 4). A leaving group admin hands admin to the joined non-admin member invited first. The creator always stays admin and cannot be removed.

**GroupSummary**: `groupId, groupName, isFamilyGroup, purpose, createdDate, activeMemberCount, invitedBy ("Last, First"; empty for Created Groups), myStatusId (1 Invited, 2 Joined), myMemberId, isGroupAdmin, isSubscribed, isRead, isCreator`.

**GroupDetail**: `groupId, groupName, purpose, isFamilyGroup, createdDate, isCreator, isGroupAdmin, myStatusId, myMemberId, members: [{ memberId, donorId, name ("Last, First"), email, phoneNumber, isGroupAdmin, isCreator, relationType (101, 102 or null), relationTypeName, statusId (1 Invited, 2 Joined, 3 Rejected, 4 Exited), statusName, joinedOn, exitDate }]` (members with an account, any status but deleted, the creator first; the edit form shows statuses 1 and 2).

Validation (400 messages): "Group Name Is Required." / "Group Name Must Be At Most 100 Characters.", "Purpose Is Required." / "Purpose Must Be At Most 1000 Characters.", "Group Is Required." (id 0), "Enter At Least One Email Address.", "At Most 50 Email Addresses Can Be Invited At Once.", "Each Email Address Can Be Invited Only Once.", "Email Is Required.", "Email Must Be At Most 50 Characters.", "Enter A Valid Email Address.", "Select At Least One Member To Save.", "At Most 100 Members Can Be Saved At Once.", "Each Member Can Be Saved Only Once.", "Member Is Required.", "Select A Valid Relation Type.".

## Membership (the donor's organisation view)

| Action | Verb | Request | Response |
|---|---|---|---|
| `Membership/GetList` | GET | paged query + `status` (`Referred` or `Invited`, any case; default `Referred`); `search` = organisation name prefix or the exact id; `sortBy` `name` (default) / `id` / `date` | 200 `{ items: [{ membershipId, organizationId, organizationName, principalName, address, city, country, zipCode, phoneNumber, date, referredBy }], ... }`; 400 "Status Must Be Referred Or Invited." |
| `Membership/Respond` | PUT | `{ membershipId, accept }` | 200 "Joined Successfully." / "Rejected Successfully."; 400 "Invitation Is Required."; 404 (not an open invitation of the caller) |

Referred = the home organisation (`membershipId` 0) and the accepted memberships; `date` is when the donor was referred, `referredBy` "Last, First", "EDV Super Admin" (legacy text) or "-". Invited = memberships not accepted, not deleted, not the home organisation, sent by an existing account (legacy); `date` is the invitation date, `referredBy` the inviter. Join sets the membership accepted with the join date; Reject marks it rejected. Organisations that do not exist are never listed.

## Subscription

| Action | Verb | Request | Response |
|---|---|---|---|
| `Subscription/GetList` | GET | - | 200 `{ organizations: [{ organizationId, organizationName, hasLogo, isSubscribed }], groups: [{ groupId, groupName, isFamilyGroup, purpose, isSubscribed }] }` (accepted organisations of the caller, home included; joined groups) |
| `Subscription/GetOrganizationHistory?organizationId=` | GET | - | 200 `{ referredBy, referredOn, joinedOn }`; 404 (not an accepted organisation of the caller) |
| `Subscription/GetGroupHistory?groupId=` | GET | - | 200 `{ referredBy ("-" for the creator), referredOn, joinedOn }`; 404 (no row of the caller in the group) |
| `Subscription/GetLogo?organizationId=` | GET | - | the image (as `Organization/GetLogo`); 404 (not the caller's, no logo, or the file is missing) |
| `Subscription/SetOrganization` | PUT | `{ organizationId, isSubscribed }` (the **new** value; the legacy API inverted it) | 200 "Subscribed Successfully." / "Unsubscribed Successfully."; 400 "Organization Is Required."; 404 |
| `Subscription/SetGroup` | PUT | `{ groupId, isSubscribed }` | 200 as above; 400 "Group Is Required."; 404 (not a joined member) |

The legacy "Paid" amount and the "Donate" link of the cards wait for phases 2 and 3.

## Registration (changed)

`Registration/SignUp` of a **new** account now also links the pending group invitations of its e-mail (the placeholders of `Group/Invite`) to the new account; the answer is unchanged.


# Donor phase 1, slice B part 2 - API contract (as built 2026-11-16)

Import Donors wizard and Revert Last Import. The base, the envelope, the 400 / 401 / 403 answers, the paged query and the common messages are those of slice A above. Every endpoint below is **Admin only** (role 2; a Donor or the SuperAdmin gets 403). The organisation and the user are the token's; no body or query field names an organisation, a creator or a role. The workbook is read in memory and never stored; no mail is sent (imported accounts have no password until an Admin sets one with `Donor/SetPassword` or the donor uses Forgot Password once mail is on).

## DonorImport

| Action | Verb | Request | Response |
|---|---|---|---|
| `DonorImport/GetTemplate` | GET | - | the file `DonorImport.xlsx` (`application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`): one worksheet "Donors" with the 19 headers below in bold, Date of Birth and Join Date formatted `mm/dd/yyyy` |
| `DonorImport/Validate` | POST multipart | field `file` (`.xlsx`, at most 2 MB, at most 2,000 data rows) | 200 "Data Validated Successfully." or "Data Validated With Errors." `{ rows: [ImportRow], validCount, errorCount }`; 400 "Workbook Is Required.", "Workbook Must Be At Most 2 MB.", "Upload An Excel Workbook (.xlsx).", "The Workbook Cannot Be Read.", "The Workbook Does Not Match The Import Template. Download The Template And Try Again.", "The Workbook Has No Donors.", "At Most 2,000 Donors Can Be Imported At Once." |
| `DonorImport/Commit` | POST | `{ rows: [{ rowNumber, ...the 19 fields as text }] }` (1 to 2,000; the edited preview; empty rows skipped) | 200 "Imported Successfully." `{ outcome: 1, createdCount, joinedCount, skippedCount }`; 422 "Correct The Rows With Errors Before Saving." with `resultData` = the same shape as Validate (nothing saved); 400 no row / more than 2,000 |
| `DonorImport/GetRevertList` | GET | paged query; `search` = first name, last name or e-mail prefix; `sortBy` `name` (default, last then first) / `email` | 200 `{ items: [{ userId, name ("Last, First"), email }], totalCount, pageNumber, pageSize }` |
| `DonorImport/Revert` | POST | - | 200 "Reverted Successfully." `{ outcome: 1, revertedCount }`; 404 "No Record Found." (nothing left to revert) |

**The 19 headers** (matched case- and space-insensitively, in this order; columns after the 19th are ignored): `First Name *`, `Last Name *`, `Gender * (M/F/O)`, `Email *`, `Date of Birth * (mm/dd/yyyy)`, `Phone Number * (numbers only)`, `Join Date (mm/dd/yyyy)`, `Physical Address 1`, `Physical Address 2`, `Physical City`, `Physical State (e.g. NY)`, `Physical Zip Code`, `Home Number`, `Work Number`, `Education Level`, `College Attended`, `High School Attended`, `Occupation`, `Interests`.

**ImportRow**: `rowNumber` (the worksheet row), `firstName, lastName, gender, email, dateOfBirth, phoneNumber, joinDate, physicalAddress1, physicalAddress2, physicalCity, physicalState, physicalZipCode, homeNumber, workNumber, educationLevel, collegeAttended, highSchoolAttended, occupation, interests` (text; normalised when readable: dates `MM/dd/yyyy`, gender `M` / `F` / `O`, numbers as 10 digits, state code upper case; as typed otherwise), `emailStatus` (`New` a new account, `Member` already a member: skipped, `Existing` an account that joins, `Deleted` a member deleted in this organisation: restored, `Unavailable` an account deleted in its home organisation; empty when the e-mail itself has an error), `errors: [{ field (camelCase column), message }]`.

**Row rules** (the same on Validate and Commit): required first name, last name (at most 50), gender (M / Male / 1, F / Female / 2, O / Other / Others / 3), e-mail (at most 50, valid, unique in the rows), date of birth (a real Excel date or `MM/dd/yyyy`, `M/d/yyyy`, `yyyy-MM-dd` text, from 1900, before today), phone number (10 digits once the mask is removed); optional join date (same formats), home and work numbers (10 digits), addresses (100), city (50), state (a known abbreviation), zip (5 digits or zip+4), education level (200), college attended (200), high school attended (100), occupation (200), interests (200). Messages: the profile messages of slice A plus "Gender Is Required.", "Gender Must Be M, F Or O.", "Date Of Birth Is Required.", "Enter A Valid Date (MM/DD/YYYY).", "Enter A Valid State Abbreviation (E.g. NY).", "This Email Is Already In Row {n}.", "This Account Cannot Be Used, Please Contact Administrator." (Unavailable).

**Commit effect** (one transaction): New -> an account of the organisation without a password (role Donor, access on, join date = Join Date or today); Existing -> a membership (role Donor, access on, accepted); Deleted -> restored; Member -> skipped. `joinedCount` counts memberships created and restored. The revert list is replaced by the accounts and memberships this import created (when it created any). **Revert** marks those accounts and memberships deleted (accounts with a donation are left out of the list and of the revert, legacy) and clears the list.
