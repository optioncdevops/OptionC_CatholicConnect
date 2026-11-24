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

            /// <summary>The notes, or NULL (religious person, congregation request).</summary>
            public const string Notes = "@Notes";

            /// <summary>The type of a congregation menu: 1 Men, 2 Women (congregation presence and congregation request).</summary>
            public const string CongregationType = "@CongregationType";

            /// <summary>The status of the record, or NULL for no filter on a list (congregation presence, congregation request).</summary>
            public const string Status = "@Status";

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

            /// <summary>A parish institution (Parish.Institution.Id), or NULL (assignment target of kind 3, congregation work).</summary>
            public const string ParishInstitutionId = "@ParishInstitutionId";

            /// <summary>A start date, or NULL (parish link, congregation work).</summary>
            public const string StartedOn = "@StartedOn";

            /// <summary>An end date, or NULL (parish link, congregation work).</summary>
            public const string EndedOn = "@EndedOn";

            /// <summary>The congregation of the master (congregation presence; the scope of a Congregation portal token in the congregation report).</summary>
            public const string CongregationId = "@CongregationId";

            /// <summary>The province of the congregation, or NULL (congregation presence; the scope of a Congregation portal token in the congregation report).</summary>
            public const string ProvinceId = "@ProvinceId";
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

            /// <summary>The server-chosen stored file name.</summary>
            public const string FileName = "@FileName";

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

            /// <summary>The congregation work (dbo.CongregationWork.Id) of a kind 2 assignment.</summary>
            public const string WorkId = "@WorkId";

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
        /// Parameters of dbo.usp_CongregationWork_Manage (the works of a congregation present in a diocese, phase RC5).
        /// </summary>
        public static class CongregationWork
        {
            /// <summary>The work type (dbo.CongregationWorkType.Id); NULL for no filter on the list.</summary>
            public const string WorkTypeId = "@WorkTypeId";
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