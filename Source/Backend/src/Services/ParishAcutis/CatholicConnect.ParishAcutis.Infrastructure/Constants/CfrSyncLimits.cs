namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the CFR data sync (script 158): the batch size of one run, the sizes of the columns of ParishAcutis.CfrSyncAudit, the limits the CFR DataSync API puts on each
    /// field it receives (CFR.Common DioceseFieldPolicy, ParishFieldPolicy and UserProfileFieldPolicy; CFR answers 400 VALIDATION_FAILED for a longer value, so this side cuts or
    /// refuses first) and the fixed CFR role of an administrator. The validator of each request is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class CfrSyncLimits
    {
        /// <summary>The most source rows one RunCfrSync call processes (the page calls again with the cursor for the next batch).</summary>
        public const int RowsPerBatch = 25;

        /// <summary>The most audit rows GetCfrSyncAudit returns for one entity, newest first (a bounded list, not paged).</summary>
        public const int AuditHistoryMaxRows = 50;

        /// <summary>The longest cursor text ("{stage}:{orgId}:{entityId}", for example "5:150000:1200342").</summary>
        public const int CursorMaxLength = 21;

        /// <summary>The shape of a cursor: a stage from 1 to 5, the id of the diocese or parish of the last row and the id of its entity, separated by colons.</summary>
        public const string CursorPattern = "^[1-5]:[0-9]{1,9}:[0-9]{1,9}$";

        /// <summary>The longest text kept of the answer of CFR for a refused request (the start of its body).</summary>
        public const int ErrorBodyMaxLength = 300;

        /// <summary>The seconds one request to CFR may take.</summary>
        public const int TimeoutSeconds = 60;

        /// <summary>The seconds one batch may spend calling CFR (the batch holds at most RowsPerBatch rows, each call may take up to TimeoutSeconds); a row not started when the deadline passes is skipped and the next call continues.</summary>
        public const int BatchDeadlineSeconds = 120;

        /// <summary>Size of ParishAcutis.CfrSyncAudit.Identifier.</summary>
        public const int IdentifierMaxLength = 50;

        /// <summary>Size of ParishAcutis.CfrSyncAudit.DisplayName.</summary>
        public const int DisplayNameMaxLength = 255;

        /// <summary>Size of ParishAcutis.CfrSyncAudit.Outcome.</summary>
        public const int OutcomeMaxLength = 20;

        /// <summary>Size of ParishAcutis.CfrSyncAudit.ErrorCode.</summary>
        public const int ErrorCodeMaxLength = 50;

        /// <summary>Size of ParishAcutis.CfrSyncAudit.ErrorMessage.</summary>
        public const int ErrorMessageMaxLength = 1000;

        /// <summary>The CFR role every administrator is sent with: the role the Donor and Event syncs send for the administrator of an organisation (CFR role 9).</summary>
        public const int AdministratorRoleId = 9;

        /// <summary>CFR limit of a diocese or parish name (DioceseFieldPolicy and ParishFieldPolicy MaxNameLength).</summary>
        public const int CfrNameMaxLength = 255;

        /// <summary>CFR limit of a diocese code (DioceseFieldPolicy.MaxCodeLength).</summary>
        public const int CfrCodeMaxLength = 20;

        /// <summary>CFR limit of the address of a diocese (DioceseFieldPolicy: the name length, 255).</summary>
        public const int CfrDioceseAddressMaxLength = 255;

        /// <summary>CFR limit of the address of a parish (ParishFieldPolicy.MaxLongTextLength).</summary>
        public const int CfrParishAddressMaxLength = 500;

        /// <summary>CFR limit of a city, a state, a country and a vicariate name (MaxShortTextLength).</summary>
        public const int CfrShortTextMaxLength = 100;

        /// <summary>CFR limit of a zip code (MaxZipLength).</summary>
        public const int CfrZipMaxLength = 20;

        /// <summary>CFR limit of a contact e-mail and a contact person (the name length, 255).</summary>
        public const int CfrContactMaxLength = 255;

        /// <summary>CFR limit of a contact phone (MaxPhoneLength).</summary>
        public const int CfrPhoneMaxLength = 50;

        /// <summary>CFR limit of a website (DioceseFieldPolicy and ParishFieldPolicy: 500).</summary>
        public const int CfrWebsiteMaxLength = 500;

        /// <summary>CFR limit of a first name and a last name (UserProfileFieldPolicy.MaxNameLength).</summary>
        public const int CfrPersonNameMaxLength = 100;

        /// <summary>CFR limit of an e-mail address (UserProfileFieldPolicy.MaxEmailLength).</summary>
        public const int CfrEmailMaxLength = 254;

        /// <summary>CFR limit of a password (the length CFR checks, 50).</summary>
        public const int CfrPasswordMaxLength = 50;

        /// <summary>The text written between the two address lines of an address sent to CFR.</summary>
        public const string AddressSeparator = ", ";

        /// <summary>The text written between the first and the last name of a contact person.</summary>
        public const string NameSeparator = " ";
    }
}
