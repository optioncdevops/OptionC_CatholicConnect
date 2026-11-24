namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the diocese congregation forms (Doc/Migration/ReligiousCongregation/README.md sections 5.3 and 6.2). The lengths equal the columns of
    /// dbo.CongregationRequest (script 142) and the parameters of dbo.usp_CongregationRequest_Manage and dbo.usp_CongregationPresence_Manage (scripts 144, 147);
    /// the validators and the parameter sizes both use them, and the frontend schemas mirror them.
    /// </summary>
    public static class CongregationLimits
    {
        /// <summary>The longest congregation name of a request (dbo.CongregationRequest.Name nvarchar(250)).</summary>
        public const int NameMaxLength = 250;

        /// <summary>The longest abbreviation of a request, the postnominal letters such as SJ (nvarchar(20)).</summary>
        public const int AbbreviationMaxLength = 20;

        /// <summary>The longest province name of a request (nvarchar(150)).</summary>
        public const int ProvinceNameMaxLength = 150;

        /// <summary>The longest website address of a request (nvarchar(255)).</summary>
        public const int WebsiteMaxLength = 255;

        /// <summary>The longest notes of a request (nvarchar(1000)).</summary>
        public const int RequestNotesMaxLength = 1000;

        /// <summary>The most congregations the master search of the Add Congregation dialog returns (the TOP of ActionId 7 of the presence procedure).</summary>
        public const int MasterOptionsMaxRows = 20;

        /// <summary>The largest UTC offset of a time zone in hours: a date is "in the future" only when it is after today in every time zone.</summary>
        public const int LatestUtcOffsetHours = 14;

        /// <summary>The longest contact name of a presence (dbo.CongregationPresence.ContactName nvarchar(150)).</summary>
        public const int ContactNameMaxLength = 150;

        /// <summary>The longest e-mail address of a presence contact or a house (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest phone number of a presence contact or a house (nvarchar(20)).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The characters a phone number of a presence contact, a house, a work or an absence may hold: digits, spaces, +, (, ), - and dots.</summary>
        public const string PhonePattern = @"^[0-9+()\-.\s]+$";

        /// <summary>The longest notes of a presence accepted by the form (the column is nvarchar(max); plain text, capped like the other DPCommon notes).</summary>
        public const int PresenceNotesMaxLength = 4000;

        /// <summary>The longest house name (dbo.CongregationHouse.Name nvarchar(200)).</summary>
        public const int HouseNameMaxLength = 200;

        /// <summary>The longest address line of a house (nvarchar(255)).</summary>
        public const int AddressMaxLength = 255;

        /// <summary>The longest city of a house (nvarchar(100)).</summary>
        public const int CityMaxLength = 100;

        /// <summary>The longest zip code of a house (nvarchar(10), as the provinces).</summary>
        public const int ZipMaxLength = 10;

        /// <summary>The longest notes of a house or a parish link (nvarchar(1000)).</summary>
        public const int NotesMaxLength = 1000;

        /// <summary>The most parishes one parish search returns (the TOP of ActionId 6 of dbo.usp_CongregationParish_Manage).</summary>
        public const int ParishOptionsMaxRows = 20;

        /// <summary>The longest document title (dbo.CongregationDocument.Title nvarchar(200)).</summary>
        public const int DocumentTitleMaxLength = 200;

        /// <summary>The longest client file name of a document (dbo.CongregationDocument.OriginalFileName nvarchar(255)).</summary>
        public const int DocumentFileNameMaxLength = 255;

        /// <summary>The longest content type of a document (dbo.CongregationDocument.ContentType nvarchar(100)).</summary>
        public const int ContentTypeMaxLength = 100;

        /// <summary>The largest document file in bytes: 5 MB (README 5.3).</summary>
        public const int DocumentMaxBytes = 5 * 1024 * 1024;

        /// <summary>The longest notes of a member (dbo.CongregationMember.Notes nvarchar(2000)).</summary>
        public const int MemberNotesMaxLength = 2000;

        /// <summary>The most persons one person search of the Add Member dialog returns (the TOP of ActionId 6 of dbo.usp_CongregationMember_Manage).</summary>
        public const int PersonOptionsMaxRows = 20;

        /// <summary>The longest place name of an assignment of kind 5 or 6 (dbo.CongregationAssignment.PlaceName nvarchar(200)).</summary>
        public const int PlaceNameMaxLength = 200;

        /// <summary>The longest note of an assignment role (dbo.CongregationAssignment.RoleNote nvarchar(100)).</summary>
        public const int RoleNoteMaxLength = 100;

        /// <summary>The most targets one search of the assignment dialog returns for the parish institutions and the parishes (the TOP of ActionId 7 of dbo.usp_CongregationAssignment_Manage).</summary>
        public const int TargetOptionsMaxRows = 20;

        /// <summary>The role Other (dbo.CongregationRole.Id 19): an assignment with it needs a RoleNote.</summary>
        public const int RoleOtherId = 19;

        /// <summary>The longest work name (dbo.CongregationWork.Name nvarchar(200)).</summary>
        public const int WorkNameMaxLength = 200;

        /// <summary>The most works one search of the work options returns (the TOP of ActionId 6 of dbo.usp_CongregationWork_Manage).</summary>
        public const int WorkOptionsMaxRows = 20;

        /// <summary>The longest host institution of an absence (dbo.CongregationAbsence.HostInstitution nvarchar(200)).</summary>
        public const int HostInstitutionMaxLength = 200;

        /// <summary>The number of first bytes read to recognise a document file by its signature.</summary>
        public const int SignatureLength = 8;

        /// <summary>The extension of a PDF document.</summary>
        public const string PdfExtension = ".pdf";

        /// <summary>The extension of a PNG document.</summary>
        public const string PngExtension = ".png";

        /// <summary>The short extension of a JPEG document.</summary>
        public const string JpgExtension = ".jpg";

        /// <summary>The long extension of a JPEG document.</summary>
        public const string JpegExtension = ".jpeg";

        /// <summary>The content type of a PDF document.</summary>
        public const string PdfContentType = "application/pdf";

        /// <summary>The content type of a PNG document.</summary>
        public const string PngContentType = "image/png";

        /// <summary>The content type of a JPEG document.</summary>
        public const string JpegContentType = "image/jpeg";

        /// <summary>Gets the first bytes of every PDF file: %PDF-.</summary>
        public static ReadOnlySpan<byte> PdfSignature => "%PDF-"u8;

        /// <summary>Gets the first bytes of every PNG file.</summary>
        public static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>Gets the first bytes of every JPEG file.</summary>
        public static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

        /// <summary>
        /// Returns the content type of an uploaded document when its extension and its first bytes agree on PDF, PNG or JPEG, otherwise null. The server stores and serves
        /// this content type; the type the browser sent is never trusted.
        /// </summary>
        /// <param name="fileName">The client's file name (only its extension is read).</param>
        /// <param name="header">The first bytes of the file.</param>
        /// <returns>The content type, or null for any other file.</returns>
        public static string? DocumentContentType(string fileName, ReadOnlySpan<byte> header)
        {
            string extension = Path.GetExtension(fileName);
            if (string.Equals(extension, PdfExtension, StringComparison.OrdinalIgnoreCase) && header.StartsWith(PdfSignature))
            {
                return PdfContentType;
            }

            if (string.Equals(extension, PngExtension, StringComparison.OrdinalIgnoreCase) && header.StartsWith(PngSignature))
            {
                return PngContentType;
            }

            bool isJpegName = string.Equals(extension, JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, JpegExtension, StringComparison.OrdinalIgnoreCase);
            return isJpegName && header.StartsWith(JpegSignature) ? JpegContentType : null;
        }
    }

    /// <summary>
    /// The kind of a congregation (dbo.Congregation.CongregationType, the values of Diocese.Institute.ManageBy): the menu of each controller pair passes its type to
    /// the shared services. The values are stored and never change.
    /// </summary>
    public enum CongregationType
    {
        /// <summary>A congregation of men (priests and brothers): the Religious Men Congregations menu (Diocese feature 71).</summary>
        Men = 1,

        /// <summary>A congregation of women (sisters): the Religious Women Congregations menu (Diocese feature 72).</summary>
        Women = 2
    }

    /// <summary>
    /// The canonical right of a congregation (dbo.Congregation.CanonicalRight, dbo.CongregationRequest.CanonicalRight of script 483): stated by the diocese in its
    /// request and used by Approve As New. The values are stored and never change.
    /// </summary>
    public enum CongregationCanonicalRight
    {
        /// <summary>Of pontifical right.</summary>
        Pontifical = 1,

        /// <summary>Of diocesan right: on approval the requesting diocese becomes the home diocese of the master.</summary>
        Diocesan = 2
    }

    /// <summary>
    /// The form of a congregation (dbo.Congregation.InstituteForm, dbo.CongregationRequest.InstituteForm of script 483). The values are stored and never change.
    /// </summary>
    public enum CongregationInstituteForm
    {
        /// <summary>A religious institute (public vows).</summary>
        ReligiousInstitute = 1,

        /// <summary>A society of apostolic life (no public vows).</summary>
        SocietyOfApostolicLife = 2
    }

    /// <summary>
    /// The state of a congregation in a diocese (dbo.CongregationPresence.Status). The values are stored and never change.
    /// </summary>
    public enum CongregationPresenceStatus
    {
        /// <summary>The congregation serves in the diocese.</summary>
        Active = 1,

        /// <summary>The congregation has left the diocese (the withdrawal date is required).</summary>
        Withdrawn = 2
    }

    /// <summary>
    /// The state of a diocese's request for a new congregation (dbo.CongregationRequest.Status). The values are stored and never change.
    /// </summary>
    public enum CongregationRequestStatus
    {
        /// <summary>Waiting for the Acutis review.</summary>
        Pending = 1,

        /// <summary>Approved as a new congregation or linked to an existing one.</summary>
        Approved = 2,

        /// <summary>Rejected with a note.</summary>
        Rejected = 3,

        /// <summary>Withdrawn by the diocese.</summary>
        Withdrawn = 4
    }

    /// <summary>
    /// The outcomes of the writes of dbo.usp_CongregationPresence_Manage (the Result column of ActionIds 1 to 3; a positive insert result is the new identifier).
    /// </summary>
    public enum CongregationPresenceOutcome
    {
        /// <summary>The congregation is already present in the diocese (-99).</summary>
        AlreadyPresent = -99,

        /// <summary>A withdrawn presence has no withdrawal date (-7).</summary>
        WithdrawnOnRequired = -7,

        /// <summary>The province is not a live province of the congregation (-6).</summary>
        ProvinceInvalid = -6,

        /// <summary>The presence has live houses, members, parish links, documents or works and cannot be deleted (-4, versions 2, 3 and 5 of the procedure, scripts 151, 155, 332).</summary>
        InUse = -4,

        /// <summary>The master is not live, not active or of the other type (-5).</summary>
        CongregationInvalid = -5,

        /// <summary>No presence of the diocese and type has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The update or delete was done (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The outcomes of the diocese writes of dbo.usp_CongregationRequest_Manage (the Result column of ActionIds 1 and 2; a positive insert result is the new
    /// identifier).
    /// </summary>
    public enum CongregationRequestOutcome
    {
        /// <summary>A pending request of the diocese, type and name exists (-99).</summary>
        AlreadyPending = -99,

        /// <summary>A congregation of the type and name is already present in the diocese (-98).</summary>
        AlreadyPresent = -98,

        /// <summary>The request is no longer pending (-97).</summary>
        NotPending = -97,

        /// <summary>Clerical Or Lay was given for a women's request (-93, version 4 of the procedure, script 484).</summary>
        ClericalNotForWomen = -93,

        /// <summary>No request of the diocese and type has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The withdrawal was done (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The kind of a link between a congregation's presence and a parish (dbo.CongregationParish.LinkKind, decision RC13). The values are stored and never change.
    /// </summary>
    public enum CongregationLinkKind
    {
        /// <summary>The congregation serves in the parish (men and women).</summary>
        ServesIn = 1,

        /// <summary>The parish is entrusted to the congregation (canon 520; men only, one congregation per parish at a time).</summary>
        Entrusted = 2
    }

    /// <summary>
    /// The filter of the Parishes tab: the current links or the ended ones (the Status parameter of ActionId 5 of dbo.usp_CongregationParish_Manage).
    /// </summary>
    public enum CongregationParishStatus
    {
        /// <summary>Links without an end date.</summary>
        Current = 1,

        /// <summary>Links with an end date.</summary>
        Ended = 2
    }

    /// <summary>
    /// The outcomes of the writes of dbo.usp_CongregationHouse_Manage (the Result column of ActionIds 1 to 3; a positive insert result is the new identifier).
    /// </summary>
    public enum CongregationHouseOutcome
    {
        /// <summary>A live house of the presence has the name (-99).</summary>
        NameExists = -99,

        /// <summary>ClosedOn is before EstablishedOn (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The house type is not an active type (-6).</summary>
        HouseTypeInvalid = -6,

        /// <summary>The parish is not a live parish of the diocese (-5).</summary>
        ParishInvalid = -5,

        /// <summary>The house has current residents and cannot be deleted (-4, version 2 of the procedure, script 304).</summary>
        InUse = -4,

        /// <summary>No house or presence of the diocese and type has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The update or delete was done (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The outcomes of the writes of dbo.usp_CongregationParish_Manage (the Result column of ActionIds 1 to 4; a positive insert result is the new identifier).
    /// </summary>
    public enum CongregationParishOutcome
    {
        /// <summary>The presence already has an open link to the parish (-99).</summary>
        AlreadyLinked = -99,

        /// <summary>The parish is already entrusted to a congregation (-98).</summary>
        AlreadyEntrusted = -98,

        /// <summary>The link has already ended (-97).</summary>
        AlreadyEnded = -97,

        /// <summary>Entrusted on a women's congregation (-8).</summary>
        EntrustedMenOnly = -8,

        /// <summary>A date is before StartedOn, or an agreement date is on a Serves In link (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The parish is not a live parish of the diocese (-5).</summary>
        ParishInvalid = -5,

        /// <summary>No link or presence of the diocese and type has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The update, end or delete was done (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The outcomes of the writes of dbo.usp_CongregationDocument_Manage (the Result column of ActionIds 1 and 2; a positive insert result is the new identifier).
    /// </summary>
    public enum CongregationDocumentOutcome
    {
        /// <summary>ValidTo is before DocumentDate (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The document type is not an active type (-6).</summary>
        DocumentTypeInvalid = -6,

        /// <summary>The house is not a live house of the presence (-5).</summary>
        HouseInvalid = -5,

        /// <summary>No document or presence of the diocese and type has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The delete was done (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The status of a member of a congregation (dbo.CongregationMember.MemberStatus, README 5.1). The values are stored and never change.
    /// </summary>
    public enum CongregationMemberStatus
    {
        /// <summary>An active member.</summary>
        Active = 1,

        /// <summary>A member in formation.</summary>
        InFormation = 2,

        /// <summary>A retired member.</summary>
        Retired = 3,

        /// <summary>An infirm member.</summary>
        Infirm = 4,

        /// <summary>An exclaustrated member.</summary>
        Exclaustrated = 5,

        /// <summary>A member who left the congregation (the person lists then show "Diocesan").</summary>
        LeftTheCongregation = 6,

        /// <summary>A deceased member.</summary>
        Deceased = 7
    }

    /// <summary>
    /// The kind of a member, derived on read by dbo.usp_CongregationMember_Manage (never stored): a pastor or an ordained religious man is a priest.
    /// </summary>
    public enum CongregationMemberKind
    {
        /// <summary>A pastor, or a religious man with an ordination date.</summary>
        Priest = 1,

        /// <summary>A religious man without an ordination date.</summary>
        Brother = 2,

        /// <summary>A seminarian (dbo.ReligiousPerson.RoleId 35).</summary>
        Seminarian = 3,

        /// <summary>A religious woman (dbo.ReligiousPerson.RoleId 9).</summary>
        Sister = 4
    }

    /// <summary>
    /// The outcomes of the writes of dbo.usp_CongregationMember_Manage (the Result column of ActionIds 1 to 3; a positive insert result is the new identifier).
    /// </summary>
    public enum CongregationMemberOutcome
    {
        /// <summary>The person is already a live member of a congregation (-99).</summary>
        AlreadyMember = -99,

        /// <summary>The entry, first profession and perpetual profession dates are not in order (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The person is not of the menu's type: a sister on a men's congregation, a man or a pastor on a women's one (-6).</summary>
        PersonTypeInvalid = -6,

        /// <summary>The person is not a live person or pastor of the diocese, or both or neither identifier was given (-5).</summary>
        PersonInvalid = -5,

        /// <summary>No member or presence of the diocese and type has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The update or delete was done (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The outcomes of the writes of dbo.usp_CongregationWork_Manage (the Result column of ActionIds 1 to 3; a positive insert result is the new identifier).
    /// </summary>
    public enum CongregationWorkOutcome
    {
        /// <summary>A live work of the presence has the name (-99).</summary>
        NameExists = -99,

        /// <summary>EndedOn is before StartedOn (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The work type is not an active type (-6).</summary>
        WorkTypeInvalid = -6,

        /// <summary>The parish or the parish institution is not a live one of the diocese, or the institution is not of the given parish (-5).</summary>
        ParishInvalid = -5,

        /// <summary>The work has current assignments and cannot be deleted (-4).</summary>
        InUse = -4,

        /// <summary>No work or presence of the diocese and type has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The update or delete was done (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The kinds of an assignment (dbo.CongregationAssignment.AssignmentKind, decision RC7).
    /// </summary>
    public enum CongregationAssignmentKind
    {
        /// <summary>A house of the member's own presence (HouseId); House roles.</summary>
        Residence = 1,

        /// <summary>A work of any congregation in the diocese (WorkId, dbo.CongregationWork); Ministry roles.</summary>
        CongregationWork = 2,

        /// <summary>An institution of a parish of the diocese (ParishInstitutionId).</summary>
        ParishInstitution = 3,

        /// <summary>A parish of the diocese (ParishId).</summary>
        ParishMinistry = 4,

        /// <summary>A diocesan institution or office, free text (PlaceName, optional PlaceCity; owner answer Q1).</summary>
        DiocesanInstitutionOrOffice = 5,

        /// <summary>Any other place (PlaceName, optional PlaceCity and PlaceCountryId).</summary>
        OtherExternal = 6
    }

    /// <summary>
    /// The status of an assignment, derived on read against the server date (AssignmentStatus of the list), and the status filter of the Assignments tab.
    /// </summary>
    public enum CongregationAssignmentStatus
    {
        /// <summary>Not ended (filter: every not-ended assignment).</summary>
        Current = 1,

        /// <summary>Not ended, the expected end within 30 days.</summary>
        EndingSoon = 2,

        /// <summary>Temporary, not ended, the expected end passed.</summary>
        Overdue = 3,

        /// <summary>Ended.</summary>
        Ended = 4
    }

    /// <summary>
    /// The outcomes of the writes of dbo.usp_CongregationAssignment_Manage (the Result column of ActionIds 1 to 4; a positive insert result is the new identifier).
    /// </summary>
    public enum CongregationAssignmentOutcome
    {
        /// <summary>The member already has a current residence (-98).</summary>
        ResidenceExists = -98,

        /// <summary>The assignment has already ended (-97).</summary>
        AlreadyEnded = -97,

        /// <summary>The dates are not in order (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The role is not a role of the kind, or the role Other has no note (-6).</summary>
        RoleInvalid = -6,

        /// <summary>The target is not valid for the kind or not in the diocese (-5).</summary>
        TargetInvalid = -5,

        /// <summary>No assignment or member of the diocese and type has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The update, end or delete was done (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The status of an absence, derived on read against the server date (AbsenceStatus of the list), and the status filter of the Away And Abroad tab (2 Away Now
    /// matches Away and Overdue).
    /// </summary>
    public enum CongregationAbsenceStatus
    {
        /// <summary>Starts after today.</summary>
        Planned = 1,

        /// <summary>Started, not returned (filter: Away Now, which also matches Overdue).</summary>
        Away = 2,

        /// <summary>Not returned, the expected return passed.</summary>
        Overdue = 3,

        /// <summary>Returned.</summary>
        Returned = 4
    }

    /// <summary>
    /// The outcomes of the writes of dbo.usp_CongregationAbsence_Manage (the Result column of ActionIds 1 to 4; a positive insert result is the new identifier).
    /// </summary>
    public enum CongregationAbsenceOutcome
    {
        /// <summary>The absence overlaps another absence of the member (-98).</summary>
        Overlaps = -98,

        /// <summary>The return has already been recorded (-97).</summary>
        AlreadyReturned = -97,

        /// <summary>A return date is before the start (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The purpose is not an active purpose (-6).</summary>
        PurposeInvalid = -6,

        /// <summary>The country is not an active country (-5).</summary>
        CountryInvalid = -5,

        /// <summary>No absence or member of the diocese and type has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The update, return or delete was done (1).</summary>
        Done = 1
    }
}
