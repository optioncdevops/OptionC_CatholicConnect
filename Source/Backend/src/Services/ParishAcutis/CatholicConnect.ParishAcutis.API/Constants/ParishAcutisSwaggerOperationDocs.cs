namespace CatholicConnect.ParishAcutis.API.Constants
{
    /// <summary>
    /// Swagger text of the ParishAcutis microservice. The controller description is used in
    /// <c>[SwaggerTag(ParishAcutisSwaggerOperationDocs.ParishAcutisControllerDescription)]</c> on the controller; the operation summary and description are used in
    /// <c>[SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.GetXxxSummary, Description = ParishAcutisSwaggerOperationDocs.GetXxxDescription)]</c> on every action.
    /// Operation constants come in pairs per endpoint, named after the action: <c>{Action}Summary</c> (a few words) and <c>{Action}Description</c>
    /// (one sentence). The service has grown beyond one feature, so each further feature has a nested class.
    /// </summary>
    public static class ParishAcutisSwaggerOperationDocs
    {
        /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
        public const string ParishAcutisControllerDescription = "Endpoints for ParishAcutis operations.";

        /// <summary>
        /// Swagger text of AuthenticationController.
        /// </summary>
        public static class Authentication
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Sign-in of Acutis users: access token, session, password change and the forgot / reset password flow.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Checks the e-mail and password of an Acutis user and returns the access token, the user, the role and the menu.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Get session";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in user, the role and the menu of the role, read fresh from the database.";

            /// <summary>Summary of GetProfile.</summary>
            public const string GetProfileSummary = "Get own profile";

            /// <summary>Description of GetProfile.</summary>
            public const string GetProfileDescription = "Returns the profile of the signed-in user (names, gender, e-mail, role, phones, address and whether a photo exists); any signed-in Acutis user may read it and only his own.";

            /// <summary>Summary of GetMyPhoto.</summary>
            public const string GetMyPhotoSummary = "Get own photo";

            /// <summary>Description of GetMyPhoto.</summary>
            public const string GetMyPhotoDescription = "Returns the photo of the signed-in user as an image file, or 404 when the user has none; no User Details right is needed.";

            /// <summary>Summary of ChangePassword.</summary>
            public const string ChangePasswordSummary = "Change password";

            /// <summary>Description of ChangePassword.</summary>
            public const string ChangePasswordDescription = "Changes the signed-in user's password after checking the current one; the new password must differ from the current one.";

            /// <summary>Summary of ForgotPassword.</summary>
            public const string ForgotPasswordSummary = "Forgot password";

            /// <summary>Description of ForgotPassword.</summary>
            public const string ForgotPasswordDescription = "Mails a one-time reset link when the e-mail belongs to an account that may sign in; the answer is the same neutral message either way, and the link is never part of the answer.";

            /// <summary>Summary of ValidateResetToken.</summary>
            public const string ValidateResetTokenSummary = "Check reset link";

            /// <summary>Description of ValidateResetToken.</summary>
            public const string ValidateResetTokenDescription = "Tells whether the token of a reset link is still usable (not used, not expired); one message for every kind of failure.";

            /// <summary>Summary of ResetPassword.</summary>
            public const string ResetPasswordSummary = "Reset password";

            /// <summary>Description of ResetPassword.</summary>
            public const string ResetPasswordDescription = "Sets a new password with the token of a reset link; the token works once and expires after 30 minutes.";
        }

        /// <summary>
        /// Swagger text of UserController.
        /// </summary>
        public static class User
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Administration of the Acutis portal users: list, add, edit, delete, roles and photo.";

            /// <summary>Summary of GetUsers.</summary>
            public const string GetUsersSummary = "Get users";

            /// <summary>Description of GetUsers.</summary>
            public const string GetUsersDescription = "Returns one page of the Acutis users, searched by the start of the name or e-mail and sorted by name, email, role or status.";

            /// <summary>Summary of GetUser.</summary>
            public const string GetUserSummary = "Get user";

            /// <summary>Description of GetUser.</summary>
            public const string GetUserDescription = "Returns one Acutis user with the contact and address, without any password.";

            /// <summary>Summary of SaveUser.</summary>
            public const string SaveUserSummary = "Add user";

            /// <summary>Description of SaveUser.</summary>
            public const string SaveUserDescription = "Adds an Acutis user from a multipart form with an optional PNG or JPEG photo of at most 1 MB.";

            /// <summary>Summary of UpdateUser.</summary>
            public const string UpdateUserSummary = "Update user";

            /// <summary>Description of UpdateUser.</summary>
            public const string UpdateUserDescription = "Updates the editable columns of an Acutis user from a multipart form; the password is not changed.";

            /// <summary>Summary of UpdateUserStatus.</summary>
            public const string UpdateUserStatusSummary = "Activate or deactivate user";

            /// <summary>Description of UpdateUserStatus.</summary>
            public const string UpdateUserStatusDescription = "Activates or deactivates an Acutis user, except the signed-in user and the last active Acutis Admin; an Acutis Admin account can be changed only by an Acutis Admin.";

            /// <summary>Summary of ResetUserPassword.</summary>
            public const string ResetUserPasswordSummary = "Change user password";

            /// <summary>Description of ResetUserPassword.</summary>
            public const string ResetUserPasswordDescription = "Sets a new password (typed twice) of another Acutis user; the password is encrypted in SQL Server and never returned. The own password is changed on the profile page.";

            /// <summary>Summary of DeleteUser.</summary>
            public const string DeleteUserSummary = "Delete user";

            /// <summary>Description of DeleteUser.</summary>
            public const string DeleteUserDescription = "Deletes an Acutis user, except the signed-in user and the last active Acutis Admin.";

            /// <summary>Summary of GetRoles.</summary>
            public const string GetRolesSummary = "Get roles";

            /// <summary>Description of GetRoles.</summary>
            public const string GetRolesDescription = "Returns the roles an Acutis user can have.";

            /// <summary>Summary of GetPhoto.</summary>
            public const string GetPhotoSummary = "Get photo";

            /// <summary>Description of GetPhoto.</summary>
            public const string GetPhotoDescription = "Returns the photo of an Acutis user as an image file.";
        }

        /// <summary>
        /// Swagger text of DashboardController.
        /// </summary>
        public static class Dashboard
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The dashboard of the Acutis portal: how many dioceses and parishes there are, by Customers Type.";

            /// <summary>Summary of GetDashboardSummary.</summary>
            public const string GetDashboardSummarySummary = "Get dashboard counts";

            /// <summary>Description of GetDashboardSummary.</summary>
            public const string GetDashboardSummaryDescription = "Returns the number of dioceses and of parishes, in total and in each Customers Type.";
        }

        /// <summary>
        /// Swagger text of LookupController.
        /// </summary>
        public static class Lookup
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Country and state lists for the address forms of the Acutis portal.";

            /// <summary>Summary of GetCountries.</summary>
            public const string GetCountriesSummary = "Get countries";

            /// <summary>Description of GetCountries.</summary>
            public const string GetCountriesDescription = "Returns the active countries, each with a flag that says whether the country has states.";

            /// <summary>Summary of GetStates.</summary>
            public const string GetStatesSummary = "Get states";

            /// <summary>Description of GetStates.</summary>
            public const string GetStatesDescription = "Returns the active states of a country.";
        }

        /// <summary>
        /// Swagger text of RoleController.
        /// </summary>
        public static class Role
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Role Details of the Acutis portal: the roles that the User Details and User Rights pages use, with add, rename and delete.";

            /// <summary>Summary of GetRoleList.</summary>
            public const string GetRoleListSummary = "Get roles";

            /// <summary>Description of GetRoleList.</summary>
            public const string GetRoleListDescription = "Returns one page of the Acutis roles, searched in the name, type and users columns, sorted by name, type or users, with the system flag and the number of users of each role.";

            /// <summary>Summary of GetRoleById.</summary>
            public const string GetRoleByIdSummary = "Get role";

            /// <summary>Description of GetRoleById.</summary>
            public const string GetRoleByIdDescription = "Returns one Acutis role for the edit form.";

            /// <summary>Summary of SaveRole.</summary>
            public const string SaveRoleSummary = "Add role";

            /// <summary>Description of SaveRole.</summary>
            public const string SaveRoleDescription = "Adds an Acutis role; the name must be new. The menu and access rights of the role are then given on the User Rights page.";

            /// <summary>Summary of UpdateRole.</summary>
            public const string UpdateRoleSummary = "Update role";

            /// <summary>Description of UpdateRole.</summary>
            public const string UpdateRoleDescription = "Renames an Acutis role; a system role is refused.";

            /// <summary>Summary of DeleteRole.</summary>
            public const string DeleteRoleSummary = "Delete role";

            /// <summary>Description of DeleteRole.</summary>
            public const string DeleteRoleDescription = "Deletes an Acutis role with its menu rights unless it is a system role or users have it.";
        }
        /// <summary>
        /// Swagger text of SupportDataController.
        /// </summary>
        public static class SupportData
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Data Acquisition of the Acutis portal: the Diocese Role, Parish Role, Country and State lists with add, rename and delete.";

            /// <summary>Summary of GetSupportData.</summary>
            public const string GetSupportDataSummary = "Get support data";

            /// <summary>Description of GetSupportData.</summary>
            public const string GetSupportDataDescription = "Returns one page of the Diocese Role, Parish Role, Country or State list, searched by the start of the name, sorted by name (or country for states), with the read-only and in-use flags of each row.";

            /// <summary>Summary of GetSupportDataById.</summary>
            public const string GetSupportDataByIdSummary = "Get support data row";

            /// <summary>Description of GetSupportDataById.</summary>
            public const string GetSupportDataByIdDescription = "Returns one row of the Diocese Role, Parish Role, Country or State list for the edit modal.";

            /// <summary>Summary of GetCountryOptions.</summary>
            public const string GetCountryOptionsSummary = "Get country options";

            /// <summary>Description of GetCountryOptions.</summary>
            public const string GetCountryOptionsDescription = "Returns the active countries for the country select of the State modal.";

            /// <summary>Summary of SaveSupportData.</summary>
            public const string SaveSupportDataSummary = "Add support data row";

            /// <summary>Description of SaveSupportData.</summary>
            public const string SaveSupportDataDescription = "Adds a diocese role, parish role, country or state; the name must be new in the list and a state needs a country.";

            /// <summary>Summary of UpdateSupportData.</summary>
            public const string UpdateSupportDataSummary = "Update support data row";

            /// <summary>Description of UpdateSupportData.</summary>
            public const string UpdateSupportDataDescription = "Renames a row of the list; a system role and a role of another role type are refused.";

            /// <summary>Summary of DeleteSupportData.</summary>
            public const string DeleteSupportDataSummary = "Delete support data row";

            /// <summary>Description of DeleteSupportData.</summary>
            public const string DeleteSupportDataDescription = "Deletes a row of the list unless it is a system role, a role of another role type or is in use by other records.";
        }

        /// <summary>
        /// Swagger text of DioceseController.
        /// </summary>
        public static class Diocese
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Administration of the dioceses by the Acutis portal: list, add with the administrator account, edit, delete, users and logo.";

            /// <summary>Summary of GetDioceses.</summary>
            public const string GetDiocesesSummary = "Get dioceses";

            /// <summary>Description of GetDioceses.</summary>
            public const string GetDiocesesDescription = "Returns one page of the dioceses, searched by the start of the code or name, filtered by open or closed and sorted by name, code, start date or establishment date.";

            /// <summary>Summary of GetDiocese.</summary>
            public const string GetDioceseSummary = "Get diocese";

            /// <summary>Description of GetDiocese.</summary>
            public const string GetDioceseDescription = "Returns one diocese with the name, gender and e-mail of its administrator, without any password.";

            /// <summary>Summary of GetDioceseOptions.</summary>
            public const string GetDioceseOptionsSummary = "Get diocese options";

            /// <summary>Description of GetDioceseOptions.</summary>
            public const string GetDioceseOptionsDescription = "Returns the active countries and states for the selects of the diocese form.";

            /// <summary>Summary of SaveDiocese.</summary>
            public const string SaveDioceseSummary = "Add diocese";

            /// <summary>Description of SaveDiocese.</summary>
            public const string SaveDioceseDescription = "Adds a diocese, its administrator account with the Diocese portal access, its settings and its default rights in one transaction, from a multipart form with an optional PNG or JPEG logo of at most 1 MB.";

            /// <summary>Summary of UpdateDiocese.</summary>
            public const string UpdateDioceseSummary = "Update diocese";

            /// <summary>Description of UpdateDiocese.</summary>
            public const string UpdateDioceseDescription = "Updates the editable columns of a diocese and its administrator account from a multipart form; the password changes only when a new one is typed.";

            /// <summary>Summary of DeleteDiocese.</summary>
            public const string DeleteDioceseSummary = "Delete diocese";

            /// <summary>Summary of CreateLoginTransfer (DioceseController).</summary>
            public const string CreateLoginTransferSummary = "Sign in as diocese administrator";

            /// <summary>Description of CreateLoginTransfer (DioceseController).</summary>
            public const string CreateLoginTransferDescription = "Creates a one-time transfer, valid for two minutes, that opens the Diocese portal as the administrator of the diocese; refused for a closed diocese or an administrator who cannot sign in. Read/Write only.";

            /// <summary>Summary of CreateUserLoginTransfer (DioceseController).</summary>
            public const string CreateUserLoginTransferSummary = "Sign in as diocese user";

            /// <summary>Description of CreateUserLoginTransfer (DioceseController).</summary>
            public const string CreateUserLoginTransferDescription = "Creates a one-time transfer, valid for two minutes, that opens the Diocese portal as one user of the diocese (a row of the Diocese Users page); refused for a closed diocese, a user of another diocese or a user who cannot sign in. Read/Write only.";

            /// <summary>Description of DeleteDiocese.</summary>
            public const string DeleteDioceseDescription = "Deletes a diocese and its administrator account, refused while the diocese has parishes, vicariates, mission parishes or other users.";

            /// <summary>Summary of GetDioceseUsers.</summary>
            public const string GetDioceseUsersSummary = "Get diocese users";

            /// <summary>Description of GetDioceseUsers.</summary>
            public const string GetDioceseUsersDescription = "Returns one page of the Diocese portal users of a diocese, searched by the start of the name or e-mail and sorted by name, email, role or status, without any password.";

            /// <summary>Summary of GetLogo.</summary>
            public const string GetLogoSummary = "Get logo";

            /// <summary>Description of GetLogo.</summary>
            public const string GetLogoDescription = "Returns the logo of a diocese as an image file.";
        }

        /// <summary>
        /// Swagger text of ParishController.
        /// </summary>
        public static class Parish
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Administration of the parishes of every diocese by the Acutis portal: list, add with the administrator account, edit, delete, users and logo.";

            /// <summary>Summary of GetParishes.</summary>
            public const string GetParishesSummary = "Get parishes";

            /// <summary>Description of GetParishes.</summary>
            public const string GetParishesDescription = "Returns one page of the main parishes of every diocese with their mission parish count, searched by the start of the code or name, filtered by diocese and sorted by name, code, diocese name, start date or establishment date.";

            /// <summary>Summary of GetParish.</summary>
            public const string GetParishSummary = "Get parish";

            /// <summary>Description of GetParish.</summary>
            public const string GetParishDescription = "Returns one parish with the names of its parish priest and pastors, the number of its associate and assistant pastors, and the name, gender and e-mail of its administrator, without any password.";

            /// <summary>Summary of GetParishOptions.</summary>
            public const string GetParishOptionsSummary = "Get parish options";

            /// <summary>Description of GetParishOptions.</summary>
            public const string GetParishOptionsDescription = "Returns the dioceses, the active countries and states, and the free pastors (for the Parish Priest and Pastors selects) and the clergy of the chosen diocese for the selects of the parish form.";

            /// <summary>Summary of SaveParish.</summary>
            public const string SaveParishSummary = "Add parish";

            /// <summary>Description of SaveParish.</summary>
            public const string SaveParishDescription = "Adds a parish, its administrator account, its parish priest, pastors and clergy in one transaction, from a multipart form with an optional PNG or JPEG logo of at most 1 MB.";

            /// <summary>Summary of UpdateParish.</summary>
            public const string UpdateParishSummary = "Update parish";

            /// <summary>Description of UpdateParish.</summary>
            public const string UpdateParishDescription = "Updates the editable columns of a parish, its state and registration switch included, and its administrator account from a multipart form; the password changes only when a new one is typed.";

            /// <summary>Summary of DeleteParish.</summary>
            public const string DeleteParishSummary = "Delete parish";

            /// <summary>Summary of CreateLoginTransfer (ParishController).</summary>
            public const string CreateLoginTransferSummary = "Sign in as parish administrator";

            /// <summary>Description of CreateLoginTransfer (ParishController).</summary>
            public const string CreateLoginTransferDescription = "Creates a one-time transfer, valid for two minutes, that opens the Parish portal as the administrator of the parish; refused for an administrator who cannot sign in. Read/Write only.";

            /// <summary>Summary of CreateUserLoginTransfer (ParishController).</summary>
            public const string CreateUserLoginTransferSummary = "Sign in as parish user";

            /// <summary>Description of CreateUserLoginTransfer (ParishController).</summary>
            public const string CreateUserLoginTransferDescription = "Creates a one-time transfer, valid for two minutes, that opens the Parish portal as one user of the parish (a row of the Parish Users page); refused for a user of another parish or a user who cannot sign in. Read/Write only.";

            /// <summary>Description of DeleteParish.</summary>
            public const string DeleteParishDescription = "Deletes a parish and its administrator account, refused while the parish has mission parishes, a pastor or clergy, families or members, or other users, or owns or houses an institution of the register.";

            /// <summary>Summary of GetParishUsers.</summary>
            public const string GetParishUsersSummary = "Get parish users";

            /// <summary>Description of GetParishUsers.</summary>
            public const string GetParishUsersDescription = "Returns one page of the accounts of a parish, searched by the start of the name or e-mail and sorted by name, email, role or status, without any password.";

            /// <summary>Summary of GetLogo.</summary>
            public const string GetLogoSummary = "Get logo";

            /// <summary>Description of GetLogo.</summary>
            public const string GetLogoDescription = "Returns the logo of a parish as an image file.";
        }

        /// <summary>
        /// Swagger text of UserRightController.
        /// </summary>
        public static class UserRight
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The menu rights of the Acutis, Diocese and Parish portals: which roles may open which pages, read only or read and write.";

            /// <summary>Summary of GetRightRoles.</summary>
            public const string GetRightRolesSummary = "Get roles of a portal";

            /// <summary>Description of GetRightRoles.</summary>
            public const string GetRightRolesDescription = "Returns the roles whose rights the screen can edit: the Acutis roles for the Acutis portal, and for the Diocese and Parish portals the system roles (roles with no diocese and no parish), which are common to every diocese or parish; the roles a diocese or parish added itself are set in its own portal.";

            /// <summary>Summary of GetRights.</summary>
            public const string GetRightsSummary = "Get rights of a role";

            /// <summary>Description of GetRights.</summary>
            public const string GetRightsDescription = "Returns the menu features of a portal with the effective access of one role (a feature with no stored right is Deny); headers and groups are marked as not grantable. For the Diocese and Parish portals the access every diocese or every parish shares, or null where they differ.";

            /// <summary>Summary of SaveRights.</summary>
            public const string SaveRightsSummary = "Save rights of a role";

            /// <summary>Description of SaveRights.</summary>
            public const string SaveRightsDescription = "Saves the access of one role to the features of a portal in one transaction, with the portal scope always written; refuses a header, a role of another portal and any save that would take away the User Rights access of the signed-in user or of the Acutis Admin role. For the Diocese and Parish portals the rights are written for every diocese and the rights a new diocese gets, or as the default of every parish replacing each parish own value.";
        }

        /// <summary>
        /// Swagger text of LiturgyReadingController.
        /// </summary>
        public static class LiturgyReading
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Liturgy Calendar of the Acutis portal: the daily readings, shown in a calendar and a grid, added, changed and deleted by date.";

            /// <summary>Summary of GetReadings.</summary>
            public const string GetReadingsSummary = "Get a page of readings";

            /// <summary>Description of GetReadings.</summary>
            public const string GetReadingsDescription = "Returns one page of the readings for the grid, searched by the start of the title, optionally limited to a date range and sorted by date or title; the first reading and the gospel are cut for the grid.";

            /// <summary>Summary of GetCalendar.</summary>
            public const string GetCalendarSummary = "Get readings of a window of dates";

            /// <summary>Description of GetCalendar.</summary>
            public const string GetCalendarDescription = "Returns the identifier, the date and the title of the readings from the first to the last date, both included, for the visible dates of the calendar (at most 62 days).";

            /// <summary>Summary of GetReading.</summary>
            public const string GetReadingSummary = "Get a reading";

            /// <summary>Description of GetReading.</summary>
            public const string GetReadingDescription = "Returns one reading with its date, title and all its readings, for the popup and the edit form.";

            /// <summary>Summary of SaveReading.</summary>
            public const string SaveReadingSummary = "Add a reading";

            /// <summary>Description of SaveReading.</summary>
            public const string SaveReadingDescription = "Adds a reading for a date (any date from 1900 to 2100, a future date included); refuses a date that already has a reading.";

            /// <summary>Summary of UpdateReading.</summary>
            public const string UpdateReadingSummary = "Update a reading";

            /// <summary>Description of UpdateReading.</summary>
            public const string UpdateReadingDescription = "Replaces the date, title and readings of a reading; refuses a date that another reading already has.";

            /// <summary>Summary of DeleteReading.</summary>
            public const string DeleteReadingSummary = "Delete a reading";

            /// <summary>Description of DeleteReading.</summary>
            public const string DeleteReadingDescription = "Deletes a reading (a soft delete); its date can be given to a new reading.";

            /// <summary>Summary of GetTemplate.</summary>
            public const string GetTemplateSummary = "Download the import template";

            /// <summary>Description of GetTemplate.</summary>
            public const string GetTemplateDescription = "Returns an empty Excel workbook (.xlsx) with the nine reading columns and an instruction sheet, built in memory for the import of readings.";

            /// <summary>Summary of ImportValidate.</summary>
            public const string ImportValidateSummary = "Validate an import file";

            /// <summary>Description of ImportValidate.</summary>
            public const string ImportValidateDescription = "Reads an uploaded Excel workbook of readings and reports the row count, every row and every error (required cells, dates, lengths, dates repeated in the file or already taken); nothing is saved.";

            /// <summary>Summary of ImportCommit.</summary>
            public const string ImportCommitSummary = "Import readings from a file";

            /// <summary>Description of ImportCommit.</summary>
            public const string ImportCommitDescription = "Checks an uploaded Excel workbook again and saves every reading in one transaction, or none when the file has an error or a date is taken.";
        }

        /// <summary>
        /// Swagger texts of CongregationController.
        /// </summary>
        public static class Congregation
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The global master of the religious congregations of men and women, kept by the Acutis portal: list, add, edit, delete and logo.";

            /// <summary>Summary of GetCongregations.</summary>
            public const string GetCongregationsSummary = "Get congregations";

            /// <summary>Description of GetCongregations.</summary>
            public const string GetCongregationsDescription = "Returns one page of the congregation master, searched by the start of the name or abbreviation, filtered by type, canonical right and active, and sorted by name, abbreviation, type, right or number of dioceses.";

            /// <summary>Summary of GetCongregation.</summary>
            public const string GetCongregationSummary = "Get congregation";

            /// <summary>Description of GetCongregation.</summary>
            public const string GetCongregationDescription = "Returns one congregation with every field of the form, its home diocese, generalate country, logo flag and the number of its dioceses and provinces.";

            /// <summary>Summary of GetCongregationOptions.</summary>
            public const string GetCongregationOptionsSummary = "Get congregation options";

            /// <summary>Description of GetCongregationOptions.</summary>
            public const string GetCongregationOptionsDescription = "Returns the active congregations whose name or abbreviation starts with the search text (at most the page size, optionally of one type) and the live dioceses.";

            /// <summary>Summary of SaveCongregation.</summary>
            public const string SaveCongregationSummary = "Add a congregation";

            /// <summary>Description of SaveCongregation.</summary>
            public const string SaveCongregationDescription = "Adds a congregation to the master; refuses a name already used by a congregation of the same type.";

            /// <summary>Summary of UpdateCongregation.</summary>
            public const string UpdateCongregationSummary = "Update a congregation";

            /// <summary>Description of UpdateCongregation.</summary>
            public const string UpdateCongregationDescription = "Saves the changes to a congregation; refuses a used name and a change of type while the congregation is present in a diocese.";

            /// <summary>Summary of DeleteCongregation.</summary>
            public const string DeleteCongregationSummary = "Delete a congregation";

            /// <summary>Description of DeleteCongregation.</summary>
            public const string DeleteCongregationDescription = "Deletes a congregation (a soft delete) and its logo; refused while a diocese or a province uses it.";

            /// <summary>Summary of GetCongregationLogo.</summary>
            public const string GetCongregationLogoSummary = "Get congregation logo";

            /// <summary>Description of GetCongregationLogo.</summary>
            public const string GetCongregationLogoDescription = "Returns the logo of a congregation as a PNG or JPEG file.";

            /// <summary>Summary of SaveCongregationLogo.</summary>
            public const string SaveCongregationLogoSummary = "Upload congregation logo";

            /// <summary>Description of SaveCongregationLogo.</summary>
            public const string SaveCongregationLogoDescription = "Stores a PNG or JPEG logo of at most 1 MB under a name chosen by the server and replaces the previous logo.";

            /// <summary>Summary of DeleteCongregationLogo.</summary>
            public const string DeleteCongregationLogoSummary = "Remove congregation logo";

            /// <summary>Description of DeleteCongregationLogo.</summary>
            public const string DeleteCongregationLogoDescription = "Removes the logo of a congregation and its file.";
        }

        /// <summary>
        /// Swagger texts of SeminaryController.
        /// </summary>
        public static class Seminary
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The seminaries of every diocese and congregation, overseen by the Acutis portal: list, add with the first Administrator, edit, activate or deactivate and transfer ownership.";

            /// <summary>Summary of GetSeminaries.</summary>
            public const string GetSeminariesSummary = "Get seminaries";

            /// <summary>Description of GetSeminaries.</summary>
            public const string GetSeminariesDescription = "Returns one page of the seminaries of every owner, searched by name, city or owner, filtered by owner type and status, and sorted by name, type, owner type, owner, city, diocese, seminarians or status.";

            /// <summary>Summary of GetSeminary.</summary>
            public const string GetSeminarySummary = "Get seminary";

            /// <summary>Description of GetSeminary.</summary>
            public const string GetSeminaryDescription = "Returns one seminary with every field of the form, its owner, its Administrator, its stages and its ownership transfers, newest first.";

            /// <summary>Summary of GetSeminaryOptions.</summary>
            public const string GetSeminaryOptionsSummary = "Get seminary form options";

            /// <summary>Description of GetSeminaryOptions.</summary>
            public const string GetSeminaryOptionsDescription = "Returns the dioceses, congregations, provinces, states and countries of the Add, Edit and Transfer Ownership forms.";

            /// <summary>Summary of SaveSeminary.</summary>
            public const string SaveSeminarySummary = "Add a seminary";

            /// <summary>Description of SaveSeminary.</summary>
            public const string SaveSeminaryDescription = "Adds a seminary for the diocese or congregation chosen on the form, with its first Administrator; refuses a name or Administrator e-mail already in use and an owner that is not valid.";

            /// <summary>Summary of UpdateSeminary.</summary>
            public const string UpdateSeminarySummary = "Update a seminary";

            /// <summary>Description of UpdateSeminary.</summary>
            public const string UpdateSeminaryDescription = "Changes the details and stages of a seminary; the owner, the Administrator and the status are not changed.";

            /// <summary>Summary of SetSeminaryStatus.</summary>
            public const string SetSeminaryStatusSummary = "Activate or deactivate a seminary";

            /// <summary>Description of SetSeminaryStatus.</summary>
            public const string SetSeminaryStatusDescription = "Activates or deactivates a seminary; a seminary is never deleted.";

            /// <summary>Summary of TransferSeminaryOwnership.</summary>
            public const string TransferSeminaryOwnershipSummary = "Transfer seminary ownership";

            /// <summary>Description of TransferSeminaryOwnership.</summary>
            public const string TransferSeminaryOwnershipDescription = "Moves a seminary to another diocese or congregation and records the reason and the effective date in its ownership history.";
        }

        /// <summary>
        /// Swagger texts of CongregationProvinceController.
        /// </summary>
        public static class CongregationProvince
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The provinces of a congregation of the master: list, add, edit and delete.";

            /// <summary>Summary of GetProvinces.</summary>
            public const string GetProvincesSummary = "Get provinces";

            /// <summary>Description of GetProvinces.</summary>
            public const string GetProvincesDescription = "Returns one page of the provinces of a congregation, searched by the start of the name and sorted by name, city, provincial superior or active.";

            /// <summary>Summary of GetProvince.</summary>
            public const string GetProvinceSummary = "Get province";

            /// <summary>Description of GetProvince.</summary>
            public const string GetProvinceDescription = "Returns one province with its address and contact.";

            /// <summary>Summary of SaveProvince.</summary>
            public const string SaveProvinceSummary = "Add a province";

            /// <summary>Description of SaveProvince.</summary>
            public const string SaveProvinceDescription = "Adds a province to a congregation; refuses a name the congregation already has.";

            /// <summary>Summary of UpdateProvince.</summary>
            public const string UpdateProvinceSummary = "Update a province";

            /// <summary>Description of UpdateProvince.</summary>
            public const string UpdateProvinceDescription = "Saves the changes to a province; refuses a name the congregation already has.";

            /// <summary>Summary of DeleteProvince.</summary>
            public const string DeleteProvinceSummary = "Delete a province";

            /// <summary>Description of DeleteProvince.</summary>
            public const string DeleteProvinceDescription = "Deletes a province (a soft delete); refused while a diocese uses it.";
        }

        /// <summary>
        /// Swagger texts of CongregationRequestController.
        /// </summary>
        public static class CongregationRequest
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The review of the dioceses' requests for a new congregation: list, read with similar congregations, approve as new or linked to an existing one, reject.";

            /// <summary>Summary of GetRequests.</summary>
            public const string GetRequestsSummary = "Get congregation requests";

            /// <summary>Description of GetRequests.</summary>
            public const string GetRequestsDescription = "Returns one page of the requests of every diocese, pending first, filtered by status, type and diocese.";

            /// <summary>Summary of GetRequest.</summary>
            public const string GetRequestSummary = "Get congregation request";

            /// <summary>Description of GetRequest.</summary>
            public const string GetRequestDescription = "Returns one request and up to ten congregations of the same type with the same abbreviation or a similar name.";

            /// <summary>Summary of ApproveRequest.</summary>
            public const string ApproveRequestSummary = "Approve a congregation request";

            /// <summary>Description of ApproveRequest.</summary>
            public const string ApproveRequestDescription = "Approves a pending request in one transaction: creates the congregation (or links an existing one of the same type), adds it to the requesting diocese and marks the request approved.";

            /// <summary>Summary of RejectRequest.</summary>
            public const string RejectRequestSummary = "Reject a congregation request";

            /// <summary>Description of RejectRequest.</summary>
            public const string RejectRequestDescription = "Rejects a pending request with a note the diocese reads.";
        }

        /// <summary>
        /// Operation summaries and descriptions of the CongregationUserController (the Users tab of the congregation form).
        /// </summary>
        public static class CongregationUser
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Congregation portal accounts of a congregation of the master: onboard its Provincials, edit, deactivate and reset the password of its accounts.";

            /// <summary>Summary of GetUsers.</summary>
            public const string GetUsersSummary = "List the portal accounts of a congregation";

            /// <summary>Description of GetUsers.</summary>
            public const string GetUsersDescription = "Returns one page of the Provincials and Local Superiors of a congregation; search by first name, last name or e-mail prefix, sort by name, email, role, province, house, diocese, status or lastSignInAt, optional role and isActive filters.";

            /// <summary>Summary of SaveUser.</summary>
            public const string SaveUserSummary = "Add a Provincial";

            /// <summary>Description of SaveUser.</summary>
            public const string SaveUserDescription = "Creates the Provincial of a congregation, or of one of its provinces (required when the congregation has provinces), with a starting password; the e-mail must not be used by another account.";

            /// <summary>Summary of UpdateUser.</summary>
            public const string UpdateUserSummary = "Update a portal account";

            /// <summary>Description of UpdateUser.</summary>
            public const string UpdateUserDescription = "Updates the names, e-mail, status and (for a Provincial) the province of a portal account of the congregation.";

            /// <summary>Summary of DeactivateUser.</summary>
            public const string DeactivateUserSummary = "Deactivate a portal account";

            /// <summary>Description of DeactivateUser.</summary>
            public const string DeactivateUserDescription = "Deactivates a portal account of the congregation: it can no longer sign in and its open session is refused on the next request.";

            /// <summary>Summary of ResetUserPassword.</summary>
            public const string ResetUserPasswordSummary = "Set a new password of a portal account";

            /// <summary>Description of ResetUserPassword.</summary>
            public const string ResetUserPasswordDescription = "Sets a new password (typed twice, the password rules) of a portal account of the congregation; earlier reset links stop working.";
        }

        /// <summary>
        /// Swagger text of CfrSyncController.
        /// </summary>
        public static class CfrSync
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string DioceseControllerDescription = "Manual sync of the dioceses and their users to CFR with the Diocese identity: overview, list, one bounded batch at a time, retry of one row and the audit history.";

            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ParishControllerDescription = "Manual sync of the parishes, mission parishes and their users to CFR with the Parish identity: overview, list, one bounded batch at a time, retry of one row and the audit history.";

            /// <summary>Summary of GetCfrSyncStatus.</summary>
            public const string GetCfrSyncStatusSummary = "Get CFR sync overview";

            /// <summary>Description of GetCfrSyncStatus.</summary>
            public const string GetCfrSyncStatusDescription = "Returns whether CFR is configured for this page (never the secret), the batch size, the time of the last push and the counts of synced, failed, skipped and not synced entities per type.";

            /// <summary>Summary of GetCfrSyncList.</summary>
            public const string GetCfrSyncListSummary = "List CFR sync rows";

            /// <summary>Description of GetCfrSyncList.</summary>
            public const string GetCfrSyncListDescription = "Returns one page of the entities of this page with the status of their latest push, filtered by type and status, searched by name and sorted on the server.";

            /// <summary>Summary of GetCfrSyncAudit.</summary>
            public const string GetCfrSyncAuditSummary = "Get CFR sync history";

            /// <summary>Description of GetCfrSyncAudit.</summary>
            public const string GetCfrSyncAuditDescription = "Returns the latest audit rows of one entity, newest first; an audit row never holds a password.";

            /// <summary>Summary of GetCfrSyncHistory.</summary>
            public const string GetCfrSyncHistorySummary = "Get CFR sync history page";

            /// <summary>Description of GetCfrSyncHistory.</summary>
            public const string GetCfrSyncHistoryDescription = "Returns one page of every real push of this page to CFR (organizations and users), newest first, filtered by type, status and run, searched by name or reason and sorted on the server; a row never holds a password.";

            /// <summary>Summary of RunCfrSync.</summary>
            public const string RunCfrSyncSummary = "Sync next batch to CFR";

            /// <summary>Description of RunCfrSync.</summary>
            public const string RunCfrSyncDescription = "Pushes one bounded batch of the entities of this page to CFR in the fixed order and returns the counts, the rows and the cursor of the next batch; a dry run only checks and reports what would be sent.";

            /// <summary>Summary of RetryCfrSyncRow.</summary>
            public const string RetryCfrSyncRowSummary = "Retry one CFR sync row";

            /// <summary>Description of RetryCfrSyncRow.</summary>
            public const string RetryCfrSyncRowDescription = "Pushes one entity of this page to CFR again and returns the result of that row.";
        }

        /// <summary>
        /// Swagger text of CfrSyncQueueController (named CfrSyncBacklog because rule CA1711 refuses a type name that ends in Queue).
        /// </summary>
        public static class CfrSyncBacklog
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The queue of the automatic CFR sync: the parishes (with their missions and users) waiting to be sent or given up after repeated failures, queueing one parish or every parish not yet synced, and queueing a failed row again.";

            /// <summary>Summary of GetCfrSyncQueue.</summary>
            public const string GetCfrSyncQueueSummary = "List CFR sync queue";

            /// <summary>Description of GetCfrSyncQueue.</summary>
            public const string GetCfrSyncQueueDescription = "Returns one page of the parishes waiting for the background CFR sync or given up, filtered by status, searched by parish name or id and sorted on the server.";

            /// <summary>Summary of QueueCfrSyncParish.</summary>
            public const string QueueCfrSyncParishSummary = "Queue a parish for CFR sync";

            /// <summary>Description of QueueCfrSyncParish.</summary>
            public const string QueueCfrSyncParishDescription = "Queues one parish, its mission parishes and the users of both for the background CFR sync; a mission parish is queued as its main parish.";

            /// <summary>Summary of QueueCfrSyncPending.</summary>
            public const string QueueCfrSyncPendingSummary = "Queue parishes not yet synced";

            /// <summary>Description of QueueCfrSyncPending.</summary>
            public const string QueueCfrSyncPendingDescription = "Queues every live main parish that was never accepted by CFR and is not already waiting; the answer is the number of parishes queued.";

            /// <summary>Summary of RetryCfrSyncQueueItem.</summary>
            public const string RetryCfrSyncQueueItemSummary = "Retry a given-up queue row";

            /// <summary>Description of RetryCfrSyncQueueItem.</summary>
            public const string RetryCfrSyncQueueItemDescription = "Puts a row that was given up after repeated failures back in the queue so the background worker tries it again.";
        }

        /// <summary>
        /// Swagger texts of OrganizationController.
        /// </summary>
        public static class Organization
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Donor and Event organisations, kept by the Acutis portal since they moved from the Donor SuperAdmin: list, details, add and update.";

            /// <summary>Summary of GetOrganizations.</summary>
            public const string GetOrganizationsSummary = "Get organizations";

            /// <summary>Description of GetOrganizations.</summary>
            public const string GetOrganizationsDescription = "Returns one page of the Donor and Event organisations, searched on every column the list shows and sorted by name, Org ID or end date.";

            /// <summary>Summary of GetOrganization.</summary>
            public const string GetOrganizationSummary = "Get organization";

            /// <summary>Description of GetOrganization.</summary>
            public const string GetOrganizationDescription = "Returns one Donor and Event organisation with its address, contacts, access and Donor licence dates.";

            /// <summary>Summary of GetOrganizationOptions.</summary>
            public const string GetOrganizationOptionsSummary = "Get organization form options";

            /// <summary>Description of GetOrganizationOptions.</summary>
            public const string GetOrganizationOptionsDescription = "Returns the states and countries the organisation form offers, the lists of the Donor and Event database.";

            /// <summary>Summary of SaveOrganization.</summary>
            public const string SaveOrganizationSummary = "Add organization";

            /// <summary>Description of SaveOrganization.</summary>
            public const string SaveOrganizationDescription = "Adds a Donor and Event organisation with its first Admin account, whose sign-in is the organisation e-mail.";

            /// <summary>Summary of UpdateOrganization.</summary>
            public const string UpdateOrganizationSummary = "Update organization";

            /// <summary>Description of UpdateOrganization.</summary>
            public const string UpdateOrganizationDescription = "Updates the details, access and Donor licence dates of a Donor and Event organisation.";

            /// <summary>Summary of GetOrganizationLogo.</summary>
            public const string GetOrganizationLogoSummary = "Get organization logo";

            /// <summary>Description of GetOrganizationLogo.</summary>
            public const string GetOrganizationLogoDescription = "Returns the logo image of an organisation for the organisation form.";

            /// <summary>Summary of SaveOrganizationLogo.</summary>
            public const string SaveOrganizationLogoSummary = "Upload organization logo";

            /// <summary>Description of SaveOrganizationLogo.</summary>
            public const string SaveOrganizationLogoDescription = "Uploads the logo of an organisation (PNG or JPEG, at most 1 MB); it replaces the previous one and is shown by Donor.";

            /// <summary>Summary of DeleteOrganizationLogo.</summary>
            public const string DeleteOrganizationLogoSummary = "Remove organization logo";

            /// <summary>Description of DeleteOrganizationLogo.</summary>
            public const string DeleteOrganizationLogoDescription = "Removes the logo of an organisation uploaded in the Acutis portal.";
        }

        /// <summary>
        /// Swagger texts of OrganizationLogoController.
        /// </summary>
        public static class OrganizationLogo
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The logo images of the Donor and Event organisations, read without a sign-in by Donor's server to show them on its Subscribe page.";

            /// <summary>Summary of GetOrganizationLogoImage.</summary>
            public const string GetOrganizationLogoImageSummary = "Get organization logo image";

            /// <summary>Description of GetOrganizationLogoImage.</summary>
            public const string GetOrganizationLogoImageDescription = "Returns only the logo image of an organisation, or 404 when it has none; no other data.";
        }

        /// <summary>
        /// Swagger texts of OrganizationPaymentController.
        /// </summary>
        public static class OrganizationPayment
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The MattMoney payment settings of a Donor and Event organisation (the Payment Settings tab of Edit Organization): MattMoney's organisation id, the Organization and Application Keys, stored only encrypted and never returned, and the payment methods it accepts.";

            /// <summary>Summary of GetOrganizationPayment.</summary>
            public const string GetOrganizationPaymentSummary = "Get the payment settings of an organization";

            /// <summary>Description of GetOrganizationPayment.</summary>
            public const string GetOrganizationPaymentDescription = "Returns MattMoney's organisation id, whether an Organization Key and an Application Key are stored (never the keys) and the payment methods the organisation accepts.";

            /// <summary>Summary of SaveOrganizationPayment.</summary>
            public const string SaveOrganizationPaymentSummary = "Save the payment settings of an organization";

            /// <summary>Description of SaveOrganizationPayment.</summary>
            public const string SaveOrganizationPaymentDescription = "Saves MattMoney's organisation id, the keys (a new Organization Key is checked with MattMoney first; an empty key keeps the stored one) and the accepted payment methods.";
        }

        /// <summary>
        /// Swagger texts of OrganizationCfrSyncController.
        /// </summary>
        public static class OrganizationCfrSync
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The CFR sync of a Donor and Event organisation (the CFR Sync tab of Edit Organization): the Enable CFR switch, the push of the organisation and its users to CFR, who is already migrated, and the status of each push.";

            /// <summary>Summary of GetCfrSyncStatus.</summary>
            public const string GetCfrSyncStatusSummary = "Get the CFR sync status of an organization";

            /// <summary>Description of GetCfrSyncStatus.</summary>
            public const string GetCfrSyncStatusDescription = "Returns whether CFR is enabled for the organisation, whether it was synced, the primary administrator, the counts of synced, failed and not yet synced rows and the latest result of each push.";

            /// <summary>Summary of GetCfrSyncList.</summary>
            public const string GetCfrSyncListSummary = "List the CFR sync rows of an organization";

            /// <summary>Description of GetCfrSyncList.</summary>
            public const string GetCfrSyncListDescription = "Returns one page of the organisation and its eligible users with the CFR status of each (Success, Failed or Yet To Sync), searched by name or e-mail and sorted on the server.";

            /// <summary>Summary of UpdateCfrEnabled.</summary>
            public const string UpdateCfrEnabledSummary = "Enable or disable CFR for an organization";

            /// <summary>Description of UpdateCfrEnabled.</summary>
            public const string UpdateCfrEnabledDescription = "Turns CFR on or off for the organisation; turning it on needs an Admin account and pushes the organisation and the Admin account to CFR.";

            /// <summary>Summary of RunCfrSync.</summary>
            public const string RunCfrSyncSummary = "Sync the users of an organization with CFR";

            /// <summary>Description of RunCfrSync.</summary>
            public const string RunCfrSyncDescription = "Sends the organisation, when it is not synced, and then the chosen users, or the next batch of users that are not synced yet, to CFR; users that already succeeded are skipped.";
        }

        /// <summary>
        /// Swagger texts of OrganizationAccessRightController.
        /// </summary>
        public static class OrganizationAccessRight
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The Donor and Event access of the organisations whose Donor licence has not ended, kept by the Acutis portal: list and save.";

            /// <summary>Summary of GetOrganizationAccessRights.</summary>
            public const string GetOrganizationAccessRightsSummary = "Get organization access rights";

            /// <summary>Description of GetOrganizationAccessRights.</summary>
            public const string GetOrganizationAccessRightsDescription = "Returns one page of the organisations whose Donor licence has not ended, with their Donor and Event access.";

            /// <summary>Summary of SaveOrganizationAccessRights.</summary>
            public const string SaveOrganizationAccessRightsSummary = "Save organization access rights";

            /// <summary>Description of SaveOrganizationAccessRights.</summary>
            public const string SaveOrganizationAccessRightsDescription = "Saves the Donor and Event access of the organisations of one page.";
        }

        /// <summary>
        /// Swagger texts of InstitutionController.
        /// </summary>
        public static class Institution
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The platform admin's read-only view of the institution register of every diocese: list, details, filter choices and the dashboard figures.";

            /// <summary>Summary of GetInstitutions.</summary>
            public const string GetInstitutionsSummary = "Get institutions of every diocese";

            /// <summary>Description of GetInstitutions.</summary>
            public const string GetInstitutionsDescription = "Returns one page of the institutions of every diocese with the head and the staff count, filtered by diocese, owner kind, type and status, searched by the prefix of the name or the code.";

            /// <summary>Summary of GetInstitution.</summary>
            public const string GetInstitutionSummary = "Get institution";

            /// <summary>Description of GetInstitution.</summary>
            public const string GetInstitutionDescription = "Returns one institution, read only, with its owner, head, counts and supporting parishes; no staff contact data.";

            /// <summary>Summary of GetInstitutionOptions.</summary>
            public const string GetInstitutionOptionsSummary = "Get institution filter options";

            /// <summary>Description of GetInstitutionOptions.</summary>
            public const string GetInstitutionOptionsDescription = "Returns the dioceses, the institution types and the owner kinds of the list filters.";

            /// <summary>Summary of GetInstitutionSummary.</summary>
            public const string GetInstitutionSummarySummary = "Get institution summary";

            /// <summary>Description of GetInstitutionSummary.</summary>
            public const string GetInstitutionSummaryDescription = "Returns the totals of the register of every diocese, the count per owner kind and the dioceses with the most institutions.";
        }
    }
}
