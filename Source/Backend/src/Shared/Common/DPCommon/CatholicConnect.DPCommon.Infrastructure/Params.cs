namespace CatholicConnect.DPCommon.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the DPCommon library, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of the library can take (ActionId and the paging parameters), and any parameter that two or more
    ///   features of the library use. Use it as Params.Common.ActionId.
    /// - One class per feature of the library, named after the feature, that holds the parameters only that feature's procedures take.
    ///   Add a class when a feature is added.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @ (for example Id, Status, PageNumber).
    /// - A parameter is declared once: in Common when two or more features use it, otherwise in the class of its feature.
    /// - ActionId is the first parameter of every procedure that serves more than one action; its value is always a DefaultNumber
    ///   member (CatholicConnect.Unified.Enums), never a literal number.
    /// </summary>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every feature of the DPCommon library: the action selector and the server-side list parameters
        /// (the fields of PagedQueryDTO).
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
            public const string ActionId = "@ActionId";

            /// <summary>The page to return, starting at 1 (PagedQueryDTO.PageNumber).</summary>
            public const string PageNumber = "@PageNumber";

            /// <summary>The number of rows in a page (PagedQueryDTO.PageSize).</summary>
            public const string PageSize = "@PageSize";

            /// <summary>The search text, or NULL for no search (PagedQueryDTO.Search).</summary>
            public const string Search = "@Search";

            /// <summary>The sort column name, matched against a whitelist in the procedure (PagedQueryDTO.SortBy).</summary>
            public const string SortBy = "@SortBy";

            /// <summary>1 for a descending sort, 0 for ascending (PagedQueryDTO.SortDescending).</summary>
            public const string SortDescending = "@SortDescending";

            /// <summary>The diocese of the signed-in user (the scope of every call).</summary>
            public const string DioceseId = "@DioceseId";

            /// <summary>The parish of the signed-in user for the Parish portal, NULL for the Diocese portal.</summary>
            public const string ParishId = "@ParishId";

            /// <summary>The identifier of the record.</summary>
            public const string Id = "@Id";

            /// <summary>The signed-in user who adds the record.</summary>
            public const string CreatedBy = "@CreatedBy";

            /// <summary>The signed-in user who changes the record.</summary>
            public const string UpdatedBy = "@UpdatedBy";
        }

        /// <summary>
        /// Parameters of dbo.usp_ReligiousPerson_Manage (the religious women, religious men and seminarians shared by the Diocese and Parish portals).
        /// </summary>
        public static class ReligiousPerson
        {
            /// <summary>The type of the page: 8 religious men, 9 religious women, 35 seminarians.</summary>
            public const string PersonType = "@PersonType";

            /// <summary>The parish of the person chosen on the Diocese portal (ignored for the Parish portal).</summary>
            public const string TargetParishId = "@TargetParishId";

            /// <summary>The mission parish of the person, or NULL.</summary>
            public const string MissionParishId = "@MissionParishId";

            /// <summary>The name prefix, or NULL.</summary>
            public const string PrefixId = "@PrefixId";

            /// <summary>The first name.</summary>
            public const string FirstName = "@FirstName";

            /// <summary>The middle name, or NULL.</summary>
            public const string MiddleName = "@MiddleName";

            /// <summary>The last name.</summary>
            public const string LastName = "@LastName";

            /// <summary>The date of birth.</summary>
            public const string DateOfBirth = "@DateOfBirth";

            /// <summary>The blood group, or NULL.</summary>
            public const string BloodGroupId = "@BloodGroupId";

            /// <summary>The designation.</summary>
            public const string DesignationId = "@DesignationId";

            /// <summary>The consecrators, or NULL.</summary>
            public const string Consecrators = "@Consecrators";

            /// <summary>The mobile number.</summary>
            public const string Mobile = "@Mobile";

            /// <summary>The contact e-mail address.</summary>
            public const string Email = "@Email";

            /// <summary>The physical address line 1.</summary>
            public const string AddressLine1 = "@AddressLine1";

            /// <summary>The physical address line 2, or NULL.</summary>
            public const string AddressLine2 = "@AddressLine2";

            /// <summary>The physical city.</summary>
            public const string City = "@City";

            /// <summary>The physical state, or NULL.</summary>
            public const string StateId = "@StateId";

            /// <summary>The physical zip code.</summary>
            public const string ZipCode = "@ZipCode";

            /// <summary>The physical country.</summary>
            public const string CountryId = "@CountryId";

            /// <summary>The physical fax number, or NULL.</summary>
            public const string Fax = "@Fax";

            /// <summary>1 when the mailing address is the physical address.</summary>
            public const string IsMailingSameAsPhysical = "@IsMailingSameAsPhysical";

            /// <summary>The mailing address line 1.</summary>
            public const string MailingAddressLine1 = "@MailingAddressLine1";

            /// <summary>The mailing address line 2.</summary>
            public const string MailingAddressLine2 = "@MailingAddressLine2";

            /// <summary>The mailing city.</summary>
            public const string MailingCity = "@MailingCity";

            /// <summary>The mailing state.</summary>
            public const string MailingStateId = "@MailingStateId";

            /// <summary>The mailing zip code.</summary>
            public const string MailingZipCode = "@MailingZipCode";

            /// <summary>The mailing country.</summary>
            public const string MailingCountryId = "@MailingCountryId";

            /// <summary>The mailing fax number.</summary>
            public const string MailingFax = "@MailingFax";

            /// <summary>The notes, or NULL.</summary>
            public const string Notes = "@Notes";

            /// <summary>1 when the person may sign in.</summary>
            public const string HasPortalAccess = "@HasPortalAccess";

            /// <summary>The sign-in e-mail.</summary>
            public const string LoginEmail = "@LoginEmail";

            /// <summary>The sign-in password as typed (encrypted by the procedure), or NULL to keep the current one.</summary>
            public const string Password = "@Password";

            /// <summary>1 when the sign-in account is active.</summary>
            public const string IsActive = "@IsActive";

            /// <summary>1 when the sign-in account is locked out.</summary>
            public const string IsLocked = "@IsLocked";

            /// <summary>The stored photo file name.</summary>
            public const string PhotoFileName = "@PhotoFileName";

            /// <summary>The education grid (table type dbo.ReligiousEducationType).</summary>
            public const string Educations = "@Educations";

            /// <summary>The formation grid (table type dbo.ReligiousFormationType).</summary>
            public const string Formations = "@Formations";

            /// <summary>The sacrament column BaptismDate, or NULL.</summary>
            public const string BaptismDate = "@BaptismDate";

            /// <summary>The sacrament column BaptismGodfather, or NULL.</summary>
            public const string BaptismGodfather = "@BaptismGodfather";

            /// <summary>The sacrament column BaptismGodmother, or NULL.</summary>
            public const string BaptismGodmother = "@BaptismGodmother";

            /// <summary>The sacrament column BaptismParish, or NULL.</summary>
            public const string BaptismParish = "@BaptismParish";

            /// <summary>The sacrament column BaptismPastor, or NULL.</summary>
            public const string BaptismPastor = "@BaptismPastor";

            /// <summary>The sacrament column BaptismPlace, or NULL.</summary>
            public const string BaptismPlace = "@BaptismPlace";

            /// <summary>The sacrament column EucharistDate, or NULL.</summary>
            public const string EucharistDate = "@EucharistDate";

            /// <summary>The sacrament column ReconciliationDate, or NULL.</summary>
            public const string ReconciliationDate = "@ReconciliationDate";

            /// <summary>The sacrament column EucharistParish, or NULL.</summary>
            public const string EucharistParish = "@EucharistParish";

            /// <summary>The sacrament column EucharistPastor, or NULL.</summary>
            public const string EucharistPastor = "@EucharistPastor";

            /// <summary>The sacrament column EucharistPlace, or NULL.</summary>
            public const string EucharistPlace = "@EucharistPlace";

            /// <summary>The sacrament column ConfirmationDate, or NULL.</summary>
            public const string ConfirmationDate = "@ConfirmationDate";

            /// <summary>The sacrament column ConfirmationParish, or NULL.</summary>
            public const string ConfirmationParish = "@ConfirmationParish";

            /// <summary>The sacrament column ConfirmationPastor, or NULL.</summary>
            public const string ConfirmationPastor = "@ConfirmationPastor";

            /// <summary>The sacrament column ConfirmationPlace, or NULL.</summary>
            public const string ConfirmationPlace = "@ConfirmationPlace";

            /// <summary>The sacrament column OrdinationDate, or NULL.</summary>
            public const string OrdinationDate = "@OrdinationDate";

            /// <summary>The sacrament column OrdinationParish, or NULL.</summary>
            public const string OrdinationParish = "@OrdinationParish";

            /// <summary>The sacrament column OrdinationBishop, or NULL.</summary>
            public const string OrdinationBishop = "@OrdinationBishop";

            /// <summary>The sacrament column OrdinationPlace, or NULL.</summary>
            public const string OrdinationPlace = "@OrdinationPlace";

            /// <summary>The sacrament column OrdinationWitness1, or NULL.</summary>
            public const string OrdinationWitness1 = "@OrdinationWitness1";

            /// <summary>The sacrament column OrdinationWitness2, or NULL.</summary>
            public const string OrdinationWitness2 = "@OrdinationWitness2";

            /// <summary>The sacrament column AnointingDate, or NULL.</summary>
            public const string AnointingDate = "@AnointingDate";

            /// <summary>The sacrament column AnointingPlace, or NULL.</summary>
            public const string AnointingPlace = "@AnointingPlace";

            /// <summary>The sacrament column AnointingParish, or NULL.</summary>
            public const string AnointingParish = "@AnointingParish";

            /// <summary>The sacrament column AnointingPastor, or NULL.</summary>
            public const string AnointingPastor = "@AnointingPastor";

            /// <summary>The sacrament column BurialPlace, or NULL.</summary>
            public const string BurialPlace = "@BurialPlace";

            /// <summary>The sacrament column BurialRites, or NULL.</summary>
            public const string BurialRites = "@BurialRites";
        }

        /// <summary>
        /// Parameters of the legacy sync and its background queue (dbo.usp_LegacySync_* of script 156, dbo.usp_LegacySyncQueue_* of script 157, owner decisions
        /// O16 to O18); the diocese, the parish and the queue row are Common.DioceseId, Common.ParishId and Common.Id.
        /// </summary>
        public static class LegacySync
        {
            /// <summary>The account whose own legacy login is read or stored (dbo.UserDetails.Id).</summary>
            public const string UserId = "@UserId";

            /// <summary>The legacy diocese id (optionccom dbo.Diocese.DioceseID).</summary>
            public const string LegacyDioceseId = "@LegacyDioceseId";

            /// <summary>The legacy login (optionccom Access.SiteLogins.SiteLoginID).</summary>
            public const string LegacySiteLoginId = "@LegacySiteLoginId";

            /// <summary>The legacy user row (optionccom Diocese.Users.ID) of that login; 0 when not known.</summary>
            public const string LegacyUserId = "@LegacyUserId";

            /// <summary>The legacy parish id (optionccom Diocese.ParishList.ID, negative).</summary>
            public const string LegacyParishId = "@LegacyParishId";

            /// <summary>The most rows one read or claim returns.</summary>
            public const string MaxRows = "@MaxRows";

            /// <summary>What a queue row asks for (LegacySyncKind, tinyint).</summary>
            public const string Kind = "@Kind";

            /// <summary>The diocese or parish a queue row is about.</summary>
            public const string EntityId = "@EntityId";

            /// <summary>The version a queue row had when it was claimed.</summary>
            public const string Version = "@Version";

            /// <summary>How long a claim of queue rows lasts, in seconds.</summary>
            public const string LockSeconds = "@LockSeconds";

            /// <summary>The short reason of a failed attempt (LastError).</summary>
            public const string Reason = "@Reason";

            /// <summary>The minutes until the next attempt of a failed queue row.</summary>
            public const string DelayMinutes = "@DelayMinutes";

            /// <summary>Whether a failed queue row is given up.</summary>
            public const string GiveUp = "@GiveUp";
        }
    }
}
