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
            public const string ControllerDescription = "Sign-in of Acutis users: access token, session and password change.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Checks the e-mail and password of an Acutis user and returns the access token, the user, the role and the menu.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Get session";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in user, the role and the menu of the role, read fresh from the database.";

            /// <summary>Summary of ChangePassword.</summary>
            public const string ChangePasswordSummary = "Change password";

            /// <summary>Description of ChangePassword.</summary>
            public const string ChangePasswordDescription = "Changes the signed-in user's password after checking the current one; the new password must differ from the current one.";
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
            public const string GetParishDescription = "Returns one parish with the name, gender and e-mail of its administrator, without any password.";

            /// <summary>Summary of GetParishOptions.</summary>
            public const string GetParishOptionsSummary = "Get parish options";

            /// <summary>Description of GetParishOptions.</summary>
            public const string GetParishOptionsDescription = "Returns the dioceses, the active countries and states, and the pastors and clergy of the chosen diocese for the selects of the parish form.";

            /// <summary>Summary of SaveParish.</summary>
            public const string SaveParishSummary = "Add parish";

            /// <summary>Description of SaveParish.</summary>
            public const string SaveParishDescription = "Adds a parish, its administrator account and its clergy in one transaction, from a multipart form with an optional PNG or JPEG logo of at most 1 MB.";

            /// <summary>Summary of UpdateParish.</summary>
            public const string UpdateParishSummary = "Update parish";

            /// <summary>Description of UpdateParish.</summary>
            public const string UpdateParishDescription = "Updates the editable columns of a parish, its state and registration switch included, and its administrator account from a multipart form; the password changes only when a new one is typed.";

            /// <summary>Summary of DeleteParish.</summary>
            public const string DeleteParishSummary = "Delete parish";

            /// <summary>Description of DeleteParish.</summary>
            public const string DeleteParishDescription = "Deletes a parish and its administrator account, refused while the parish has mission parishes, a pastor or clergy, or other users.";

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
            public const string ControllerDescription = "The menu rights of the Acutis and Diocese portals: which roles may open which pages, read only or read and write.";

            /// <summary>Summary of GetRightRoles.</summary>
            public const string GetRightRolesSummary = "Get roles of a portal";

            /// <summary>Description of GetRightRoles.</summary>
            public const string GetRightRolesDescription = "Returns the roles whose rights the screen can edit: the Acutis roles for the Acutis portal, the global roles plus the roles a diocese added for the Diocese portal.";

            /// <summary>Summary of GetRightDioceses.</summary>
            public const string GetRightDiocesesSummary = "Get dioceses for the rights screen";

            /// <summary>Description of GetRightDioceses.</summary>
            public const string GetRightDiocesesDescription = "Returns one page of the dioceses that are not deleted, searched by the start of the name and sorted by name, for the diocese selector of the Diocese portal.";

            /// <summary>Summary of GetRights.</summary>
            public const string GetRightsSummary = "Get rights of a role";

            /// <summary>Description of GetRights.</summary>
            public const string GetRightsDescription = "Returns the menu features of a portal with the effective access of one role (a feature with no stored right is Deny); headers and groups are marked as not grantable.";

            /// <summary>Summary of SaveRights.</summary>
            public const string SaveRightsSummary = "Save rights of a role";

            /// <summary>Description of SaveRights.</summary>
            public const string SaveRightsDescription = "Saves the access of one role to the features of a portal in one transaction, with the portal scope always written; refuses a header, a role of another portal and any save that would take away the User Rights access of the signed-in user or of the Acutis Admin role.";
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
        }
    }
}
