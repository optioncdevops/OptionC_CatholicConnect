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

            /// <summary>An account (dbo.UserDetails.Id): the account whose own legacy login is read or stored (legacy sync), or the signed-in user whose menu right is read (News, Events).</summary>
            public const string UserId = "@UserId";

            /// <summary>A kind: what a legacy sync queue row asks for (LegacySyncKind, tinyint), or the kind of a news file (NewsFileKind) or an event file (ChurchEventFileKind).</summary>
            public const string Kind = "@Kind";

            /// <summary>The signed-in user (visibility, role match and the audit columns of News and Events).</summary>
            public const string CallerId = "@CallerId";

            /// <summary>1 when the caller's role holds Read/Write on the News or Events feature of the portal (computed by the service from the menu right).</summary>
            public const string CanManage = "@CanManage";

            /// <summary>The role of the signed-in user (the menu right check of News and Events).</summary>
            public const string RoleId = "@RoleId";

            /// <summary>The menu feature whose right is read (Diocese.ModuleFeature or Parish.ModuleFeature id).</summary>
            public const string FeatureId = "@FeatureId";

            /// <summary>The category (a save), or the category filter (a list or the calendar).</summary>
            public const string CategoryId = "@CategoryId";

            /// <summary>The title.</summary>
            public const string Title = "@Title";

            /// <summary>The short description.</summary>
            public const string ShortDescription = "@ShortDescription";

            /// <summary>The sanitized description.</summary>
            public const string Description = "@Description";

            /// <summary>The status (a save), or the status filter (a list).</summary>
            public const string Status = "@Status";

            /// <summary>The publish instant (UTC).</summary>
            public const string PublishAt = "@PublishAt";

            /// <summary>The expiry instant (UTC), or NULL.</summary>
            public const string ExpiresAt = "@ExpiresAt";

            /// <summary>Whether the item is featured (a save), or the featured filter (a list).</summary>
            public const string IsFeatured = "@IsFeatured";

            /// <summary>Whether a diocese item reaches every parish.</summary>
            public const string AllParishes = "@AllParishes";

            /// <summary>The target parishes (dbo.NewsIdListType).</summary>
            public const string ParishIds = "@ParishIds";

            /// <summary>The audience roles (dbo.NewsIdListType).</summary>
            public const string RoleIds = "@RoleIds";

            /// <summary>The file, or NULL for the banner (file info).</summary>
            public const string FileId = "@FileId";

            /// <summary>The original file name.</summary>
            public const string OriginalName = "@OriginalName";

            /// <summary>The server-chosen stored file name, or NULL to remove the banner.</summary>
            public const string StoredName = "@StoredName";

            /// <summary>The content type of a file.</summary>
            public const string ContentType = "@ContentType";

            /// <summary>The size of a file in bytes.</summary>
            public const string SizeBytes = "@SizeBytes";

            /// <summary>The source filter of the Parish portal list (0 all, 1 own parish, 2 diocese).</summary>
            public const string Source = "@Source";

            /// <summary>The issue date (Newsletter, Circulars).</summary>
            public const string IssueDate = "@IssueDate";

            /// <summary>The year of the issue date (the list filter of Newsletter and Circulars).</summary>
            public const string Year = "@Year";
        }

        /// <summary>
        /// Parameters only dbo.usp_News_Manage (script 158) takes; the parameters it shares with dbo.usp_ChurchEvent_Manage (the caller, the right, the menu right check, the
        /// common item columns, the audience, the files and the list filters) are in Common.
        /// </summary>
        public static class News
        {
            /// <summary>The news type (a save), or the type filter (the list).</summary>
            public const string NewsType = "@NewsType";

            /// <summary>The date of the news.</summary>
            public const string NewsDate = "@NewsDate";

            /// <summary>The time of the news, or NULL.</summary>
            public const string NewsTime = "@NewsTime";

            /// <summary>The author, or NULL.</summary>
            public const string Author = "@Author";

            /// <summary>The video link, or NULL.</summary>
            public const string VideoUrl = "@VideoUrl";

            /// <summary>The source link, or NULL.</summary>
            public const string SourceUrl = "@SourceUrl";

            /// <summary>The tags (dbo.NewsTagType).</summary>
            public const string Tags = "@Tags";

            /// <summary>The item a file or banner action works on.</summary>
            public const string NewsId = "@NewsId";
        }

        /// <summary>
        /// Parameters only dbo.usp_ChurchEvent_Manage (script 161, Events) takes; the shared ones are in Common.
        /// </summary>
        public static class ChurchEvent
        {
            /// <summary>The first day.</summary>
            public const string StartDate = "@StartDate";

            /// <summary>The last day.</summary>
            public const string EndDate = "@EndDate";

            /// <summary>Whether the event lasts all day.</summary>
            public const string IsAllDay = "@IsAllDay";

            /// <summary>The start time, or NULL.</summary>
            public const string TimeFrom = "@TimeFrom";

            /// <summary>The end time, or NULL.</summary>
            public const string TimeTo = "@TimeTo";

            /// <summary>The schedule note, or NULL.</summary>
            public const string ScheduleNote = "@ScheduleNote";

            /// <summary>The venue name, or NULL.</summary>
            public const string VenueName = "@VenueName";

            /// <summary>The address, or NULL.</summary>
            public const string Address = "@Address";

            /// <summary>The map link, or NULL.</summary>
            public const string MapUrl = "@MapUrl";

            /// <summary>The online meeting link, or NULL.</summary>
            public const string OnlineMeetingUrl = "@OnlineMeetingUrl";

            /// <summary>The recurrence: 0 none, 1 weekly, 2 monthly.</summary>
            public const string Recurrence = "@Recurrence";

            /// <summary>The last day a repeating event may occur on, or NULL.</summary>
            public const string RecurrenceUntil = "@RecurrenceUntil";

            /// <summary>Whether registration is required.</summary>
            public const string IsRegistrationRequired = "@IsRegistrationRequired";

            /// <summary>The registration link, or NULL.</summary>
            public const string RegistrationUrl = "@RegistrationUrl";

            /// <summary>The registration deadline, or NULL.</summary>
            public const string RegistrationDeadline = "@RegistrationDeadline";

            /// <summary>The cost text, or NULL.</summary>
            public const string CostInfo = "@CostInfo";

            /// <summary>The contact name, or NULL.</summary>
            public const string ContactName = "@ContactName";

            /// <summary>The contact e-mail, or NULL.</summary>
            public const string ContactEmail = "@ContactEmail";

            /// <summary>The contact phone, or NULL.</summary>
            public const string ContactPhone = "@ContactPhone";

            /// <summary>The event a file or banner action works on.</summary>
            public const string EventId = "@EventId";

            /// <summary>The time filter of the list (0 all, 1 upcoming, 2 past).</summary>
            public const string When = "@When";

            /// <summary>The first day of the calendar range.</summary>
            public const string FromDate = "@FromDate";

            /// <summary>The last day of the calendar range.</summary>
            public const string ToDate = "@ToDate";
        }

        /// <summary>
        /// Parameters only dbo.usp_Newsletter_Manage (script 163, Newsletter) takes; the shared ones (the caller, the right, the menu right check, the title, the short
        /// description, the status, the publish window, the audience, the file columns, the source filter and the paging) are in Common.
        /// </summary>
        public static class Newsletter
        {
            /// <summary>The publication (a save), or the publication filter (the list).</summary>
            public const string PublicationId = "@PublicationId";

            /// <summary>The issue period, or NULL.</summary>
            public const string IssuePeriod = "@IssuePeriod";

            /// <summary>The source type: 1 File, 2 External Link.</summary>
            public const string SourceType = "@SourceType";

            /// <summary>The external link, or NULL.</summary>
            public const string ExternalUrl = "@ExternalUrl";

            /// <summary>Whether the newsletter is the current issue (a save or set current), or the current-issue filter (the list).</summary>
            public const string IsCurrent = "@IsCurrent";

            /// <summary>The newsletter a file or cover action works on.</summary>
            public const string NewsletterId = "@NewsletterId";
        }

        /// <summary>
        /// Parameters only dbo.usp_Circular_Manage (script 165, Circulars) takes; the shared ones (the caller, the right, the menu right check, the title, the short description,
        /// the category, the status, the publish window, the audience, the file columns, the issue date, the year, the source filter and the paging) are in Common.
        /// </summary>
        public static class Circular
        {
            /// <summary>The circular number, or NULL for a number the procedure assigns (insert) or keeps (update).</summary>
            public const string CircularNumber = "@CircularNumber";

            /// <summary>The issuer (a save), or the issuer filter (the list).</summary>
            public const string IssuedById = "@IssuedById";

            /// <summary>The language (a save), or the language filter (the list).</summary>
            public const string LanguageId = "@LanguageId";

            /// <summary>The sanitized content (rich text), or NULL.</summary>
            public const string Content = "@Content";

            /// <summary>The effective date, or NULL.</summary>
            public const string EffectiveDate = "@EffectiveDate";

            /// <summary>The read-out instruction, or NULL.</summary>
            public const string ReadOutInstruction = "@ReadOutInstruction";

            /// <summary>Whether every target parish must acknowledge the circular.</summary>
            public const string IsAcknowledgmentRequired = "@IsAcknowledgmentRequired";

            /// <summary>The acknowledgment due date, or NULL.</summary>
            public const string AcknowledgmentDueDate = "@AcknowledgmentDueDate";

            /// <summary>The circular this one supersedes, or NULL.</summary>
            public const string SupersedesId = "@SupersedesId";

            /// <summary>The circular a file, acknowledgment or report action works on.</summary>
            public const string CircularId = "@CircularId";

            /// <summary>The Pending Acknowledgment filter of the Parish portal list.</summary>
            public const string PendingAcknowledgment = "@PendingAcknowledgment";

            /// <summary>The circular being edited, left out of the supersede options.</summary>
            public const string ExcludeId = "@ExcludeId";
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
