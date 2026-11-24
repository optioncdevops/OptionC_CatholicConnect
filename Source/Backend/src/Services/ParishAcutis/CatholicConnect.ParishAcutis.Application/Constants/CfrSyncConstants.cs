namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// Paths, names, statuses and error codes of the CFR data sync of the ParishAcutis service (the CFR DataSync API is the CFR.DataSync microservice).
    /// </summary>
    public static class CfrSyncConstants
    {
        /// <summary>The name of the HttpClient of the CFR calls.</summary>
        public const string HttpClientName = "CfrDataSync";

        /// <summary>CFR DataSync sign-in path (body: clientId, clientSecret).</summary>
        public const string LoginPath = "/api/v1/Auth/Login";

        /// <summary>CFR DataSync path that creates or updates a diocese.</summary>
        public const string UpsertDiocesePath = "/api/v1/Dioceses/UpsertDiocese";

        /// <summary>CFR DataSync path that creates or updates a parish or a mission parish.</summary>
        public const string UpsertParishPath = "/api/v1/Parishes/UpsertParish";

        /// <summary>CFR DataSync path that creates a user, or answers Updated / NoChange for a user that already has the membership (it is idempotent).</summary>
        public const string UpsertUserPath = "/api/v1/Users/CreateUser";

        /// <summary>The entityType number of CreateUser for the administrator of a diocese (core.OrgEntityType 2; CFR reads a missing value as 1, organization).</summary>
        public const string DioceseEntity = "2";

        /// <summary>The entityType number of CreateUser for the administrator of a parish or a mission parish (core.OrgEntityType 3).</summary>
        public const string ParishEntity = "3";

        /// <summary>The field name of the error entry that carries a CFR error code.</summary>
        public const string ErrorCodeField = "code";

        /// <summary>The CFR error code of a parish sent before its diocese was onboarded.</summary>
        public const string DioceseNotOnboarded = "DIOCESE_NOT_ONBOARDED";

        /// <summary>The error code of a payload refused on this side, before any call (a value CFR would answer 400 VALIDATION_FAILED for).</summary>
        public const string ValidationFailed = "VALIDATION_FAILED";

        /// <summary>The error code of a request that could not be made (CFR not reachable, sign-in failed).</summary>
        public const string RequestFailed = "REQUEST_FAILED";

        /// <summary>The error code of a refusal by CFR that carries no code of its own.</summary>
        public const string HttpFailed = "CFR_HTTP_ERROR";

        /// <summary>Row status: CFR accepted the push.</summary>
        public const string StatusSynced = "Synced";

        /// <summary>Row status: CFR refused the push, or it could not be made.</summary>
        public const string StatusFailed = "Failed";

        /// <summary>Row status: the push was not made on purpose.</summary>
        public const string StatusSkipped = "Skipped";

        /// <summary>Row status of a dry run: the payload is valid and would be sent.</summary>
        public const string StatusWouldSend = "Would Send";

        /// <summary>The outcome written to the audit for a skipped row.</summary>
        public const string OutcomeSkipped = "Skipped";

        /// <summary>The text that replaces a password found in the answer of CFR.</summary>
        public const string Redacted = "***";

        /// <summary>The separator of a cursor: the stage, then the organisation id.</summary>
        public const char CursorSeparator = ':';

        /// <summary>Field label of the diocese or parish name in a row note.</summary>
        public const string FieldName = "Name";

        /// <summary>Field label of the diocese code in a row note.</summary>
        public const string FieldCode = "Code";

        /// <summary>Field label of the address in a row note.</summary>
        public const string FieldAddress = "Address";

        /// <summary>Field label of the city in a row note.</summary>
        public const string FieldCity = "City";

        /// <summary>Field label of the state in a row note.</summary>
        public const string FieldState = "State";

        /// <summary>Field label of the zip code in a row note.</summary>
        public const string FieldZip = "Zip";

        /// <summary>Field label of the country in a row note.</summary>
        public const string FieldCountry = "Country";

        /// <summary>Field label of the contact e-mail in a row note.</summary>
        public const string FieldContactEmail = "Contact Email";

        /// <summary>Field label of the contact person in a row note.</summary>
        public const string FieldContactPerson = "Contact Person";

        /// <summary>Field label of the contact phone in a row note.</summary>
        public const string FieldContactPhone = "Contact Phone";

        /// <summary>Field label of the website in a row note.</summary>
        public const string FieldWebsite = "Website";

        /// <summary>Field label of the vicariate name in a row note.</summary>
        public const string FieldVicariate = "Vicariate";

        /// <summary>Field label of the first name in a row note.</summary>
        public const string FieldFirstName = "First Name";

        /// <summary>Field label of the last name in a row note.</summary>
        public const string FieldLastName = "Last Name";
    }
}
