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

            /// <summary>An event (dbo.ChurchEvent.Id): the event a file or banner action works on (Events), or the event converted into a news item (News).</summary>
            public const string EventId = "@EventId";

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

            /// <summary>The server-chosen stored file name (a congregation document, a user signature).</summary>
            public const string FileName = "@FileName";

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

            /// <summary>The notes, or NULL (religious person, congregation request).</summary>
            public const string Notes = "@Notes";

            /// <summary>The type of a congregation menu: 1 Men, 2 Women (congregation presence and congregation request).</summary>
            public const string CongregationType = "@CongregationType";

            /// <summary>The e-mail address (religious person, congregation house).</summary>
            public const string Email = "@Email";

            /// <summary>The address line 1 (religious person, congregation house).</summary>
            public const string AddressLine1 = "@AddressLine1";

            /// <summary>The address line 2, or NULL (religious person, congregation house).</summary>
            public const string AddressLine2 = "@AddressLine2";

            /// <summary>The city (religious person, congregation house).</summary>
            public const string City = "@City";

            /// <summary>The state, or NULL (religious person, congregation house).</summary>
            public const string StateId = "@StateId";

            /// <summary>The zip code (religious person, congregation house).</summary>
            public const string ZipCode = "@ZipCode";

            /// <summary>The country (religious person, congregation house).</summary>
            public const string CountryId = "@CountryId";

            /// <summary>The name of the record (congregation request, congregation house).</summary>
            public const string Name = "@Name";

            /// <summary>The presence of a congregation in the diocese (congregation house, parish link, document, member).</summary>
            public const string PresenceId = "@PresenceId";

            /// <summary>The last day of an agreement, or NULL (congregation presence, parish link).</summary>
            public const string AgreementValidTo = "@AgreementValidTo";

            /// <summary>A contact e-mail address, or NULL (congregation presence, absence).</summary>
            public const string ContactEmail = "@ContactEmail";

            /// <summary>A contact phone number, or NULL (congregation presence, absence).</summary>
            public const string ContactPhone = "@ContactPhone";

            /// <summary>A house of the presence, or NULL (document, assignment target of kind 1, the House filter of the member list).</summary>
            public const string HouseId = "@HouseId";

            /// <summary>A member of a congregation (dbo.CongregationMember.Id): the member of an assignment or an absence, or the member filter of their lists.</summary>
            public const string MemberId = "@MemberId";

            /// <summary>The start date (assignment, absence).</summary>
            public const string StartDate = "@StartDate";

            /// <summary>A phone number, or NULL (congregation house, congregation work).</summary>
            public const string Phone = "@Phone";

            /// <summary>The active flag, or NULL for no filter on a list (congregation house, congregation work).</summary>
            public const string IsActive = "@IsActive";

            /// <summary>A website, or NULL (congregation request, congregation work).</summary>
            public const string Website = "@Website";

            /// <summary>A start date, or NULL (parish link, congregation work).</summary>
            public const string StartedOn = "@StartedOn";

            /// <summary>An end date, or NULL (parish link, congregation work).</summary>
            public const string EndedOn = "@EndedOn";

            /// <summary>The congregation of the master (congregation presence; the scope of a Congregation portal token in the congregation report).</summary>
            public const string CongregationId = "@CongregationId";

            /// <summary>The province of the congregation, or NULL (congregation presence; the scope of a Congregation portal token in the congregation report).</summary>
            public const string ProvinceId = "@ProvinceId";

            /// <summary>The institution type (dbo.InstitutionType.Id); NULL for no filter on a list (institution register, institution report, compliance report).</summary>
            public const string InstitutionTypeId = "@InstitutionTypeId";

            /// <summary>The owner kind (1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic); NULL for no filter on a list (institution register, institution report, compliance report).</summary>
            public const string SponsorKind = "@SponsorKind";

            /// <summary>The parish the institution is located in; NULL for no filter on the institution report (institution register, institution report).</summary>
            public const string LocatedInParishId = "@LocatedInParishId";

            /// <summary>The Parish portal list tab: 1 owned, 2 located in, 3 supported; NULL for all the parish reads (institution register script 796, institution report script 831).</summary>
            public const string ParishRelation = "@ParishRelation";
        }

        /// <summary>
        /// Parameters of dbo.usp_CongregationReport_Get (the congregation reports of the Diocese CongregationReport and the Congregation Report controllers, RC9; in
        /// DPCommon since RC10 because two services call it) that no other feature uses.
        /// </summary>
        public static class CongregationReport
        {
            /// <summary>The abroad filter of the away members report (1 abroad, 0 in the diocese's country, NULL both).</summary>
            public const string IsAbroad = "@IsAbroad";

            /// <summary>The window of the assignments ending report, in days from today.</summary>
            public const string Days = "@Days";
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

            /// <summary>The news items whose reach is read (dbo.NewsIdListType).</summary>
            public const string NewsIds = "@NewsIds";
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

            /// <summary>The recurrence: 0 none, 1 weekly, 2 monthly on the day of the month, 3 monthly on the weekday (the first Friday).</summary>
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
        /// Parameters of dbo.usp_CongregationPresence_Manage (the congregations present in a diocese, Religious Men and Women Congregations menus).
        /// </summary>
        public static class CongregationPresence
        {
            /// <summary>The arrival date in the diocese, or NULL.</summary>
            public const string ArrivedOn = "@ArrivedOn";

            /// <summary>The withdrawal date, or NULL.</summary>
            public const string WithdrawnOn = "@WithdrawnOn";

            /// <summary>The date the agreement was signed, or NULL.</summary>
            public const string AgreementSignedOn = "@AgreementSignedOn";

            /// <summary>The diocese's contact for the congregation, or NULL.</summary>
            public const string ContactName = "@ContactName";

        }

        /// <summary>
        /// Parameters of dbo.usp_CongregationRequest_Manage taken by the diocese actions (insert, withdraw, list).
        /// </summary>
        public static class CongregationRequest
        {
            /// <summary>The abbreviation, or NULL.</summary>
            public const string Abbreviation = "@Abbreviation";

            /// <summary>The province name, or NULL.</summary>
            public const string ProvinceName = "@ProvinceName";

            /// <summary>The canonical right the diocese states: 1 Pontifical, 2 Diocesan (version 4 of the procedure, script 484).</summary>
            public const string CanonicalRight = "@CanonicalRight";

            /// <summary>The form the diocese states: 1 Religious Institute, 2 Society Of Apostolic Life (script 484).</summary>
            public const string InstituteForm = "@InstituteForm";

            /// <summary>Clerical (1) or Lay (0) for a men's request, NULL for a women's request (script 484).</summary>
            public const string IsClerical = "@IsClerical";
        }

        /// <summary>
        /// Parameters of dbo.usp_CongregationHouse_Manage (the houses of a congregation present in a diocese).
        /// </summary>
        public static class CongregationHouse
        {
            /// <summary>The house type.</summary>
            public const string HouseTypeId = "@HouseTypeId";

            /// <summary>The date of the bishop's consent, or NULL.</summary>
            public const string BishopConsentOn = "@BishopConsentOn";

            /// <summary>The establishment date, or NULL.</summary>
            public const string EstablishedOn = "@EstablishedOn";

            /// <summary>The closing date, or NULL.</summary>
            public const string ClosedOn = "@ClosedOn";
        }

        /// <summary>
        /// Parameters of dbo.usp_CongregationParish_Manage (the links of a congregation present in a diocese to its parishes, decision RC13).
        /// </summary>
        public static class CongregationParish
        {
            /// <summary>The link kind: 1 Serves In, 2 Entrusted (NULL for no filter on the list).</summary>
            public const string LinkKind = "@LinkKind";
        }

        /// <summary>
        /// Parameters of dbo.usp_CongregationDocument_Manage (the documents of a congregation present in a diocese).
        /// </summary>
        public static class CongregationDocument
        {
            /// <summary>The document type (NULL for no filter on the list).</summary>
            public const string DocumentTypeId = "@DocumentTypeId";

            /// <summary>The title.</summary>
            public const string Title = "@Title";

            /// <summary>The date of the document, or NULL.</summary>
            public const string DocumentDate = "@DocumentDate";

            /// <summary>The last valid day, or NULL.</summary>
            public const string ValidTo = "@ValidTo";

            /// <summary>The client's file name.</summary>
            public const string OriginalFileName = "@OriginalFileName";

            /// <summary>The checked content type.</summary>
            public const string ContentType = "@ContentType";

            /// <summary>The size in bytes.</summary>
            public const string SizeBytes = "@SizeBytes";
        }

        /// <summary>
        /// Parameters of dbo.usp_CongregationMember_Manage (the members of a congregation present in a diocese).
        /// </summary>
        public static class CongregationMember
        {
            /// <summary>The religious person who is the member (dbo.ReligiousPerson.Id), or NULL for a pastor.</summary>
            public const string ReligiousPersonId = "@ReligiousPersonId";

            /// <summary>The pastor who is the member (dbo.UserDetails.Id), or NULL for a religious person.</summary>
            public const string UserId = "@UserId";

            /// <summary>The entry date, or NULL.</summary>
            public const string EntryDate = "@EntryDate";

            /// <summary>The first profession date, or NULL.</summary>
            public const string FirstProfessionDate = "@FirstProfessionDate";

            /// <summary>The perpetual profession date, or NULL.</summary>
            public const string PerpetualProfessionDate = "@PerpetualProfessionDate";

            /// <summary>The member status 1 to 7 (NULL for no filter on the list).</summary>
            public const string MemberStatus = "@MemberStatus";

            /// <summary>The date of the status, or NULL.</summary>
            public const string StatusDate = "@StatusDate";
        }

        /// <summary>
        /// Parameters of dbo.usp_CongregationFormation_Manage (the formation of the members of a congregation present in a diocese).
        /// </summary>
        public static class CongregationFormation
        {
            /// <summary>The current-stage filter of the formation list (dbo.FormationStage.Id), or NULL for every stage.</summary>
            public const string FormationStageId = "@FormationStageId";
        }

        /// <summary>
        /// Parameters of dbo.usp_CongregationAssignment_Manage (the assignments of the members of a congregation present in a diocese, RC7).
        /// </summary>
        public static class CongregationAssignment
        {
            /// <summary>The assignment kind 1 to 6 (NULL for no filter on the list).</summary>
            public const string AssignmentKind = "@AssignmentKind";

            /// <summary>The institution of the register (dbo.Institution.Id) of a kind 2 assignment, or of the job role options (IN1-4).</summary>
            public const string InstitutionId = "@InstitutionId";

            /// <summary>The job role of that institution (Institution.JobRole.Id) of a kind 2 assignment (IN32).</summary>
            public const string InstitutionJobRoleId = "@InstitutionJobRoleId";

            /// <summary>The place name of a kind 5 or 6 assignment.</summary>
            public const string PlaceName = "@PlaceName";

            /// <summary>The city of a kind 5 or 6 assignment, or NULL.</summary>
            public const string PlaceCity = "@PlaceCity";

            /// <summary>The country of a kind 6 assignment, or NULL.</summary>
            public const string PlaceCountryId = "@PlaceCountryId";

            /// <summary>The role (dbo.CongregationRole.Id).</summary>
            public const string RoleId = "@RoleId";

            /// <summary>The note of the role (required for the role Other), or NULL.</summary>
            public const string RoleNote = "@RoleNote";

            /// <summary>1 for a temporary assignment.</summary>
            public const string IsTemporary = "@IsTemporary";

            /// <summary>The expected end of a temporary assignment, or NULL.</summary>
            public const string ExpectedEndDate = "@ExpectedEndDate";

            /// <summary>The end date of the End Assignment action.</summary>
            public const string EndDate = "@EndDate";
        }

        /// <summary>
        /// Parameters of dbo.usp_CongregationAbsence_Manage (the absences of the members of a congregation present in a diocese, RC8).
        /// </summary>
        public static class CongregationAbsence
        {
            /// <summary>The purpose (dbo.AbsencePurpose.Id).</summary>
            public const string AbsencePurposeId = "@AbsencePurposeId";

            /// <summary>The host institution, or NULL.</summary>
            public const string HostInstitution = "@HostInstitution";

            /// <summary>The address while away, or NULL.</summary>
            public const string AddressAbroad = "@AddressAbroad";

            /// <summary>The expected return date, or NULL.</summary>
            public const string ExpectedReturnDate = "@ExpectedReturnDate";

            /// <summary>The return date, or NULL.</summary>
            public const string ReturnDate = "@ReturnDate";
        }

        /// <summary>
        /// Parameters of dbo.usp_CongregationApproval_Manage and dbo.usp_CongregationPresence_PortalManaged (the Diocese Approvals inbox and the read-only switch, phase RC8).
        /// The assignment kind filter is Params.CongregationAssignment.AssignmentKind.
        /// </summary>
        public static class CongregationApproval
        {
            /// <summary>The item kind: 1 Assignment, 2 Parish Link (inbox); 1 Presence to 6 Work (read-only switch).</summary>
            public const string ItemKind = "@ItemKind";

            /// <summary>The approval status filter (1 Pending, 2 Approved, 3 Declined), or NULL.</summary>
            public const string ApprovalStatus = "@ApprovalStatus";

            /// <summary>The note of the decision (optional to approve, required to decline).</summary>
            public const string ApprovalNote = "@ApprovalNote";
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

        /// <summary>
        /// Parameters of Seminary.usp_OwnerSeminary_Manage (the Seminaries page of the Diocese and Congregation portals) that no other procedure of the library takes.
        /// </summary>
        public static class OwnerSeminary
        {
            /// <summary>The owner type of the caller: 1 Diocese, 2 Congregation (from the token).</summary>
            public const string OwnerType = "@OwnerType";

            /// <summary>The diocese of a diocese caller (from the token).</summary>
            public const string OwnerDioceseId = "@OwnerDioceseId";

            /// <summary>The congregation of a congregation caller (from the token).</summary>
            public const string OwnerCongregationId = "@OwnerCongregationId";

            /// <summary>The province of a congregation caller, or NULL (from the token).</summary>
            public const string OwnerProvinceId = "@OwnerProvinceId";

            /// <summary>The seminary abbreviation.</summary>
            public const string Abbreviation = "@Abbreviation";

            /// <summary>The seminary type: 1 Minor, 2 Major, 3 Religious.</summary>
            public const string SeminaryType = "@SeminaryType";

            /// <summary>The stages offered, comma separated ("1,2,3").</summary>
            public const string StageIds = "@StageIds";

            /// <summary>The diocese where the seminary stands.</summary>
            public const string LocatedInDioceseId = "@LocatedInDioceseId";

            /// <summary>The date the seminary was established.</summary>
            public const string EstablishedOn = "@EstablishedOn";

            /// <summary>The county of the seminary.</summary>
            public const string County = "@County";

            /// <summary>The first name of the first Administrator.</summary>
            public const string AdminFirstName = "@AdminFirstName";

            /// <summary>The last name of the first Administrator.</summary>
            public const string AdminLastName = "@AdminLastName";

            /// <summary>The sign-in e-mail of the first Administrator.</summary>
            public const string AdminEmail = "@AdminEmail";

            /// <summary>The mobile number of the first Administrator.</summary>
            public const string AdminMobile = "@AdminMobile";

            /// <summary>The fax number of the seminary, or NULL.</summary>
            public const string Fax = "@Fax";

            /// <summary>The first password of the Administrator; encrypted in SQL Server, never returned.</summary>
            public const string AdminPassword = "@AdminPassword";
        }

        /// <summary>
        /// Parameters of dbo.usp_Institution_Manage (the institution register, phase IN0, script 623).
        /// </summary>
        public static class Institution
        {
            /// <summary>The diocese's own code of the institution.</summary>
            public const string Code = "@Code";

            /// <summary>The owner parish of kind 2 (the signed-in parish or one of its missions).</summary>
            public const string SponsorParishId = "@SponsorParishId";

            /// <summary>The owner presence of kind 3 (an active presence of the signed-in congregation); for the list (action 5) the owning presence filter.</summary>
            public const string SponsorPresenceId = "@SponsorPresenceId";

            /// <summary>The date the diocese recognised an Independent Catholic institution.</summary>
            public const string CatholicRecognitionOn = "@CatholicRecognitionOn";

            /// <summary>The date the institution was established.</summary>
            public const string EstablishedOn = "@EstablishedOn";

            /// <summary>The date the institution closed.</summary>
            public const string ClosedOn = "@ClosedOn";

            /// <summary>The reason of the closing.</summary>
            public const string ClosedReason = "@ClosedReason";

            /// <summary>The first name of the first Admin.</summary>
            public const string AdminFirstName = "@AdminFirstName";

            /// <summary>The last name of the first Admin.</summary>
            public const string AdminLastName = "@AdminLastName";

            /// <summary>The e-mail of the first Admin.</summary>
            public const string AdminEmail = "@AdminEmail";
        }

        /// <summary>
        /// Parameters of dbo.usp_InstitutionCompliance_Get (the Safe Environment Compliance report of the owner portals, script 847, phase IN5).
        /// </summary>
        public static class InstitutionCompliance
        {
            /// <summary>The compliance filter of the Safe Environment Compliance report: 1 every person compliant, 2 some due soon, 3 some expired or not cleared.</summary>
            public const string ComplianceStatus = "@ComplianceStatus";
        }

        /// <summary>
        /// Parameters of dbo.usp_InstitutionParish_Manage (the supporting parishes of an institution, scripts 624 and 797).
        /// </summary>
        public static class InstitutionParish
        {
            /// <summary>The institution (dbo.Institution.Id).</summary>
            public const string InstitutionId = "@InstitutionId";

            /// <summary>The parish of the signed-in Parish portal user (the scope, from the token; Common.ParishId is the supporting parish here).</summary>
            public const string UserParishId = "@UserParishId";
        }

        /// <summary>
        /// Parameters of dbo.usp_InstitutionImport_Manage (the Institutions import, script 625).
        /// </summary>
        public static class InstitutionImport
        {
            /// <summary>The rows of the file as one JSON array.</summary>
            public const string Rows = "@Rows";
        }

        /// <summary>
        /// Parameters of Institution.usp_Invitation_Manage (the account and access of an institution's Admin or staff member, Institutions phase IN2, script 822).
        /// </summary>
        public static class InstitutionInvitation
        {
            /// <summary>The institution (dbo.Institution.Id), taken from the insert that created it, never from the request.</summary>
            public const string InstitutionId = "@InstitutionId";

            /// <summary>The staff row to invite, or NULL for the institution's portal Admin (phase IN3 passes it for Can Sign In).</summary>
            public const string StaffId = "@StaffId";

            /// <summary>The random password a new account starts with (nobody knows it; encrypted in SQL Server, never logged).</summary>
            public const string Password = "@Password";

            /// <summary>The SHA-256 hash (64 lower-case hexadecimal characters) of the invitation token; the token itself never reaches the database.</summary>
            public const string TokenHash = "@TokenHash";

            /// <summary>The minutes the invitation link stays valid.</summary>
            public const string ExpiryMinutes = "@ExpiryMinutes";

            /// <summary>The first name of the new Admin (action 3, replace the Admin).</summary>
            public const string AdminFirstName = "@AdminFirstName";

            /// <summary>The last name of the new Admin (action 3, replace the Admin).</summary>
            public const string AdminLastName = "@AdminLastName";

            /// <summary>The e-mail of the new Admin (action 3, replace the Admin).</summary>
            public const string AdminEmail = "@AdminEmail";
        }
    }
}
