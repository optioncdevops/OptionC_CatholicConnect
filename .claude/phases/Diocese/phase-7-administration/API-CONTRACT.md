# Phase 7 - API contract: User Rights, Data Acquisition, My Profile, forgot / reset password

Items 5.1, 5.5 (with 5.6), 5.7 and 0.8 of `Doc/Migration/DiocesePortal/MAPPING.md` (decision D17 in `IMPLEMENTATION-BRIEF.md`), written by the backend agent on 2026-11-16 before the long test work so that the frontend agent can align to it. The shapes below are what the code returns; where the code and this file ever differ the code wins and this file is corrected. Base URL of the Diocese API through the gateway: `http://localhost:5080/diocese/api/v1/` (direct: `http://localhost:5083/api/v1/`). Routes are `{Controller}/{Action}`; ids and filters are in the **query string**; bodies are JSON (camelCase) except the photo upload (multipart form). The envelope is the usual one: `statusCode`, `statusMessage`, `resultData`, `errors[]` (`{ field, message }`), `traceId`, `timestamp`. Toast rule F-11: show `statusMessage` unchanged, titled with the page title. A 400 is "Invalid Request." with `errors[]`; a 401 is a missing or invalid token (the only status that signs the user out); a 403 is "You Do Not Have Permission To Perform This Action."; a 500 is "An Internal Server Error Occurred.".

Rights: `UserRight` needs the menu right on **feature 3 (User Rights)** and `SupportData` on **feature 36 (Data Acquisition)**: any right (Read/Write or Read Only) reads, Read/Write only changes (POST, PUT, DELETE). `Profile` needs a token only (every signed-in user owns a profile, no feature). `ForgotPassword` and `ResetPassword` are anonymous. The diocese, the user and the audit columns always come from the token, never from a request.

## 1. User Rights (`UserRightController`, feature 3)

The rights of the roles of the signed-in user's own diocese, stored in `Diocese.ModuleRight` (the same table the Acutis administrator's User Rights page writes, with the same rules). A missing row means Deny. Access values: **0 Deny, 1 Read/Write, 2 Read Only**.

### `GET UserRight/GetRightRoles`

- **200** "Data Retrieved Successfully." `resultData` = `[ { "id": 4, "name": "Bishop" } ]`: the roles the diocese can give rights to, by name: the global roles (types 0 and 1) and the roles the diocese added itself (Data Acquisition, node User Role). Every role is listed (Pastor and Member too). A bounded list returned whole.

### `GET UserRight/GetRights?roleId=7`

- **200** `resultData` = `{ "roleId": 7, "roleName": "Staff", "features": [ { "featureId": 3, "parentId": null, "title": "User Rights", "kind": 1, "canGrant": true, "accessRight": 1 } ] }`. `features` is the whole active menu in menu order (`kind` 0 section header, 1 top item or group, 2 child). `canGrant` is true only for a page (a feature with a route); headers and groups cannot take a right and show no selector. `accessRight` is the effective access of the role in this diocese (0 when no right is stored).
- **400** `errors[{ field: "RoleId", message: "Role Is Required." }]` for `roleId` <= 0.
- **422** "The Selected Role Is Not Available In This Diocese." for an unknown or deleted role, a role of another diocese, or a parish or ministry role.

### `PUT UserRight/SaveRights`  body `{ "roleId": 7, "rights": [ { "featureId": 5, "accessRight": 2 } ] }`

Send the features that changed (or all of them: re-saving the same values changes nothing); a feature that is not listed keeps its right. At most 200 entries.

- **200** "Updated Successfully." `resultData` = the number of rights inserted or updated (0 when nothing changed). One transaction: all or nothing.
- **400** `errors[]`: `RoleId` "Role Is Required."; `Rights` "At Least One Right Is Required.", "A Save Can Carry At Most 200 Rights.", "A Feature Can Appear Only Once.", "Every Right Needs A Feature And An Access Right."; `Rights[n].FeatureId` "Feature Is Required."; `Rights[n].AccessRight` "Access Right Must Be Deny, Read/Write Or Read Only." (not 0, 1 or 2).
- **403** no right on feature 3, or Read Only.
- **409** nothing is saved: "You Cannot Remove Your Own Access To User Rights." (the save would give User Rights something other than Read/Write to a role the signed-in user holds) or "The Admin Role Must Keep Read/Write Access To User Rights." (the Admin role is role 1). Warn, keep the form.
- **422** nothing is saved: "The Selected Role Is Not Available In This Diocese." or "One Or More Features Are Not Valid For The Diocese Menu." (a feature that does not exist, is inactive, or is a header or group).

## 2. Data Acquisition (`SupportDataController`, feature 36)

One controller for the five nodes of the page. `supportDataId`: **1 User Role, 2 Designation, 3 Education Level, 4 Program, 5 Ministries Role**. Only node 1 is editable; nodes 2 to 5 are global lookups shared by every diocese and by the Parish portal (a change would change every diocese), so they are **read only**: no Add button, no row actions. Making them editable per diocese is an open question for the owner (it needs a `DioceseId` column and a change to every picker).

Row shape (every read): `{ "id": 12, "name": "Chancellor", "educationLevelId": null, "educationLevelName": null, "isSystem": false, "isDefault": false, "inUse": false }`. `isSystem` is true for a global role (shown with the diocese's roles, read only: no Edit, no Delete); for nodes 2 to 5 it is always true. `isDefault` always carries the same value as `isSystem` (a default every diocese shares), so a page may use either. `inUse` is true for a role that a live account holds (Delete is refused). `educationLevelId` / `educationLevelName` are filled for node 4 only (a Program column "Education Level").

### `GET SupportData/GetSupportData?supportDataId=1&pageNumber=1&pageSize=20&search=&sortBy=&sortDescending=false`

- **200** `resultData` = `{ "items": [ row ], "totalCount": 11, "pageNumber": 1, "pageSize": 20 }`. Paged, sorted and searched on the server: `search` is a prefix of the name; `sortBy` is `name` (default) or, for node 4 only, `educationLevel`; a different value sorts by name. Node 1 lists the global roles (types 0 and 1) and the diocese's own roles together by name; nodes 2 to 5 list the active rows.
- **400** `errors[]`: `SupportDataId` "Support Data Type Is Invalid." (not 1 to 5) and the paging rules of every list (page >= 1, page size 1 to the maximum, search and sort length).

### `GET SupportData/GetSupportDataById?supportDataId=1&id=12`

- **200** one row. **404** "No Record Found." (unknown id, a deleted role, or a role of another diocese). **400** `SupportDataId` "Support Data Type Is Invalid.", `Id` "Id Is Required.".

### `POST SupportData/SaveSupportData`  body `{ "supportDataId": 1, "name": "Chancellor" }`

- **201** "Saved Successfully." `resultData` = the new id. The new role has no right until User Rights is saved for it.
- **400** `SupportDataId` "Support Data Type Is Invalid."; `Name` "Name Is Required.", "Name Is Too Long." (more than 50 characters).
- **403** no right on feature 36, Read Only, or `supportDataId` 2 to 5: "This List Is Shared By Every Diocese And Is Read Only.".
- **409** "A Role With This Name Already Exists." (among the diocese's live roles or the global roles; compared without case, after trimming).

### `PUT SupportData/UpdateSupportData`  body `{ "supportDataId": 1, "id": 12, "name": "Chancellor General" }`

- **200** "Updated Successfully.". **400** as above plus `Id` "Id Is Required.". **404** "No Record Found." (unknown, deleted, or a role of another diocese). **409** "A Role With This Name Already Exists.".
- **403** no right, Read Only, a node 2 to 5 ("This List Is Shared By Every Diocese And Is Read Only."), or a global role ("A System Role Is Read Only And Cannot Be Renamed Or Deleted.").

### `DELETE SupportData/DeleteSupportData?supportDataId=1&id=12`

- **200** "Deleted Successfully." (a soft delete; the diocese's rights of that role are removed with it). **404** "No Record Found.". **400** as for GetSupportDataById.
- **403** no right, Read Only, a node 2 to 5, or a global role (the same two texts as the update).
- **409** "This Role Is In Use And Cannot Be Deleted." while any live account holds the role (as its primary role or as an added role).

## 3. My Profile (`ProfileController`, token only)

The signed-in user's own contact details and photo. The contact data lives in `Diocese.Person` (the same row the Pastors and Staff forms edit); an account with no row yet (for example the diocese administrator) gets a minimal one on its first save. The contact columns are the only ones this page changes. The password change is the existing `POST Authentication/ChangePassword`.

### `GET Profile/GetProfile`

- **200** `resultData` = `{ "userId": 7, "firstName": "Mary", "lastName": "Jones", "email": "mary@example.org", "roleName": "Admin", "dioceseName": "Diocese Of X", "mobile": "(555) 123-4567", "addressLine1": "1 Main St", "addressLine2": null, "city": "Austin", "stateId": 44, "stateName": "Texas", "zipCode": "78701", "countryId": 1, "countryName": "United States", "mailingSameAsAddress": true, "mailingAddressLine1": null, "mailingAddressLine2": null, "mailingCity": null, "mailingStateId": null, "mailingStateName": null, "mailingZipCode": null, "mailingCountryId": null, "mailingCountryName": null, "hasPhoto": false }`. The contact fields are null and `mailingSameAsAddress` is true until something is saved. The name, e-mail, role and diocese are read only on the page; the stored photo file name never leaves the server.
- **404** "No Record Found." (the account no longer exists).

### `GET Profile/GetProfileOptions`

- **200** `resultData` = `{ "countries": [ { "countryId": 1, "countryName": "United States", "hasStates": true } ], "states": [ { "stateId": 44, "countryId": 1, "stateName": "Texas" } ] }`: the active countries and states for the Contact Details dialog (the state select follows the country; it is required when the country `hasStates`).

### `GET Profile/GetPhoto`

- **200** the image bytes (`image/png` or `image/jpeg`, not the envelope): fetch with the token and show as an object URL (`<img>` cannot send the token). **404** (envelope "No Record Found.") when the user has no photo or the file is missing.

### `POST Profile/UploadPhoto`  multipart form, one file field named **`image`**

- **200** "Updated Successfully." (the previous file is replaced and removed). The photo is the same one the Pastors page (roles Bishop, Pastor, Associate Pastor, Assistant Pastor) or the Staff page shows for that account.
- **400** `errors[]`: "An Image Is Required.", "An Image Must Be A PNG Or JPEG Image." (checked by the file signature and the extension), "A Photo Must Be 1 MB Or Smaller.". The server chooses the stored file name; the browser never sends or receives a path.

### `PUT Profile/UpdateContact`  body

`{ "mobile": "(555) 123-4567", "addressLine1": "1 Main St", "addressLine2": null, "city": "Austin", "stateId": 44, "zipCode": "78701", "countryId": 1, "mailingSameAsAddress": true, "mailingAddressLine1": null, "mailingAddressLine2": null, "mailingCity": null, "mailingStateId": null, "mailingZipCode": null, "mailingCountryId": null }`

The address is the main (physical) address; when `mailingSameAsAddress` is true the mailing fields are ignored (stored empty), otherwise they are required like the address.

- **200** "Updated Successfully.".
- **400** `errors[]`: `Mobile` "Mobile Number Is Required.", "Please Enter Minimum 10 Digits." (the format `(999) 999-9999`, the same as the Pastors and Staff forms); `AddressLine1` "Address Line 1 Is Required.", "Address Is Too Long."; `AddressLine2` "Address Is Too Long."; `City` "City Is Required.", "City Is Too Long."; `CountryId` "Country Is Required."; `StateId` "State Is Required." when sent as 0 or less; `ZipCode` "Zip Code Is Required.", "Enter A Valid Zip Code." (`12345` or `12345-6789`); and the same rules for the mailing fields (`MailingAddressLine1` "Mailing Address Line 1 Is Required.", `MailingCity` "Mailing City Is Required.", `MailingStateId`, `MailingCountryId`, `MailingZipCode`) only when `mailingSameAsAddress` is false.
- **404** "No Record Found." (the account no longer exists).
- **422** nothing saved: "The Selected Country Is Not Valid.", "The Selected State Does Not Belong To The Selected Country.", "State Is Required." (the country has states and none was sent), for the address or the mailing address.

### `DELETE Profile/RemovePhoto`

- **200** "Deleted Successfully." (the file is removed). **404** "No Record Found." when there is no photo.

## 4. Forgot password and reset password (`AuthenticationController`, anonymous)

The two actions are **anonymous**: the user cannot sign in. Mail is switched off by default (`SMTPMailConfig:SendMailFlag = 0`): no mail leaves the system until the owner sets the SMTP values and the flag; with the flag off a reset request still creates its token row, only the mail is not sent (it is logged). The token is **never** part of an answer; the only place that carries it is the link in the mail: `{PasswordReset:ResetUrl}?token={token}` (a 64-character lower-case hexadecimal text). `PasswordReset:ResetUrl` is the address of the page `/reset-password` of the Diocese app (`http://localhost:5183/reset-password` in Development; `<set-at-deployment>` in Pilot, Staging and Live). Only an account with Diocese portal access, active, not locked, not deleted and in a diocese that is not deleted can reset. There is no "check the link" call (the Diocese page does not need one: the 422 of the reset tells an expired link).

### `POST Authentication/ForgotPassword`  body `{ "email": "user@example.org" }`

- **200**, always, the same answer whether or not the e-mail belongs to an account that may reset: `statusMessage` = **"If The E-Mail Belongs To An Account, A Reset Link Has Been Sent."**, no `resultData`. Show the message unchanged (the legacy answered "Email does not exist": user enumeration, not reproduced).
- **400** `errors[{ field: "Email", message }]`: "Email Is Required.", "Email Is Too Long." (more than 255), "Enter A Valid Email Address.".
- **500** the same 500 for every e-mail.
- Rate limit (server side, invisible to the page): at most 3 tokens per account within 15 minutes; a 4th request creates no token and answers the same 200. A new request marks the earlier unused tokens of the account as used (only the newest link works). The token is valid for 30 minutes.

### `POST Authentication/ResetPassword`  body `{ "token": "<64 hex characters from the link>", "newPassword": "...", "confirmPassword": "..." }`

- **200** "Password Reset Successfully." (no data). The token is spent, every other unused token of the account is spent, the old password stops working and the new one signs in. The user is **not** signed in by the reset: send them to the sign-in page.
- **422** "The Reset Link Is Invalid Or Has Expired." for an unknown, used, expired or malformed token and for an account that was deactivated, locked or deleted since the request (one message for every reason; also when two requests use one token at the same moment: exactly one wins).
- **400** `errors[]` (the same password rules as `Authentication/ChangePassword`): `Token` "Reset Token Is Required.", "Reset Token Is Too Long." (more than 256); `NewPassword` "Password Is Required.", "New Password Must Be At Least 8 Characters.", "Password Is Too Long." (more than 40), "New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character."; `ConfirmPassword` "New Password And Confirm Password Do Not Match.". A 400 does **not** consume the token.
- The new password may equal the old one (the reset does not know it).

## 5. Not in the answers, never

No token, token hash, password, encrypted password, stored photo file name or path appears in any answer. The legacy anonymous `Profile/ChangeUserPasswordById` (any user's password resettable without proof) and the anonymous `UserRole` controller are not reproduced. The User Role page (5.2) is Dropped as a duplicate of Data Acquisition > User Role, as in the Parish portal.

## 6. Menu and routes for the frontend

`Diocese.ModuleFeature` already holds feature 3 (User Rights, `/user-rights`) and 36 (Data Acquisition, `/data-acquisition`) with their routes, so the sign-in menu needs no change. `/profile` has no feature: reach it from the account menu. `/forgot-password` and `/reset-password` are public routes (the login page already has `forgotPasswordRoute`).
