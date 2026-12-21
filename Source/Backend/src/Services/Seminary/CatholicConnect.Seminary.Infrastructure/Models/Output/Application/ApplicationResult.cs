namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Application
{
    /// <summary>
    /// The columns an application shows in the list and in its detail: number, source, sponsor, path, start year and status.
    /// </summary>
    public class ApplicationBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the number (APP-2026-00001).</summary>
        public string ApplicationNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the source: 1 Sent From Sponsor, 2 Paper Application.</summary>
        public byte Source { get; set; }

        /// <summary>Gets or sets the sponsor type: 1 Diocese, 2 Congregation.</summary>
        public byte SponsorType { get; set; }

        /// <summary>Gets or sets the sponsor's name.</summary>
        public string? SponsorName { get; set; }

        /// <summary>Gets or sets the path: 1 Minor Seminary, 2 College, 3 Pre-Theology.</summary>
        public byte Path { get; set; }

        /// <summary>Gets or sets the intended academic year.</summary>
        public string StartYear { get; set; } = string.Empty;

        /// <summary>Gets or sets the status: 1 New, 2 Missing Items, 3 Ready, 4 Accepted, 5 Returned.</summary>
        public byte Status { get; set; }
    }

    /// <summary>
    /// One row of the list of applications.
    /// </summary>
    public class ApplicationListResult: ApplicationBaseResult
    {
        /// <summary>Gets or sets the applicant's name.</summary>
        public string Applicant { get; set; } = string.Empty;

        /// <summary>Gets or sets the date the application was received.</summary>
        public DateTime ReceivedOn { get; set; }

        /// <summary>Gets or sets the number of required checklist rows still missing.</summary>
        public int MissingCount { get; set; }
    }

    /// <summary>
    /// The number of applications of the seminary, in all and by status: the counts beside the tabs of the Admissions list.
    /// </summary>
    public class ApplicationCountsResult
    {
        /// <summary>Gets or sets the number of applications (every status).</summary>
        public int AllCount { get; set; }

        /// <summary>Gets or sets the number of applications in status 1 New.</summary>
        public int NewCount { get; set; }

        /// <summary>Gets or sets the number of applications in status 2 Missing Items.</summary>
        public int MissingItemsCount { get; set; }

        /// <summary>Gets or sets the number of applications in status 3 Ready.</summary>
        public int ReadyCount { get; set; }

        /// <summary>Gets or sets the number of applications in status 4 Accepted.</summary>
        public int AcceptedCount { get; set; }

        /// <summary>Gets or sets the number of applications in status 5 Returned.</summary>
        public int ReturnedCount { get; set; }
    }

    /// <summary>
    /// One application with every field, the age and what the caller may do.
    /// </summary>
    public class ApplicationResult: ApplicationBaseResult
    {
        /// <summary>Gets or sets who sent it (a sponsor-sent application), or null.</summary>
        public string? SentByName { get; set; }

        /// <summary>Gets or sets when it was sent, or null.</summary>
        public DateTime? SentOn { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the e-mail, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number, or null.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the address line, or null.</summary>
        public string? AddressLine { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state name, or null (the chosen state's name since script 645, typed text before it).</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the state (dbo.State), or null for an application saved before script 645.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the country (dbo.Country), or null for an application saved before script 645.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets the country name, or null.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets the zip code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the home parish, or null.</summary>
        public string? HomeParish { get; set; }

        /// <summary>Gets or sets the sponsoring diocese or congregation.</summary>
        public int SponsorId { get; set; }

        /// <summary>Gets or sets the sponsor's contact person, or null.</summary>
        public string? SponsorContact { get; set; }

        /// <summary>Gets or sets the intended starting stage.</summary>
        public byte? IntendedStageId { get; set; }

        /// <summary>Gets or sets why the applicant starts at a later stage, or null.</summary>
        public string? StartStageReason { get; set; }

        /// <summary>Gets or sets the prior formation, or null.</summary>
        public string? PriorFormation { get; set; }

        /// <summary>Gets or sets the education rows as JSON (read by the repository into Education; not sent to the client).</summary>
        [JsonIgnore]
        public string? EducationJson { get; set; }

        /// <summary>Gets or sets the education history.</summary>
        public List<EducationRowDTO> Education { get; set; } = [];

        /// <summary>Gets or sets the parent or guardian, or null.</summary>
        public string? GuardianName { get; set; }

        /// <summary>Gets or sets the e-mail of the parent or guardian, or null.</summary>
        public string? GuardianEmail { get; set; }

        /// <summary>Gets or sets the phone of the parent or guardian, or null.</summary>
        public string? GuardianPhone { get; set; }

        /// <summary>Gets or sets the date the application was received.</summary>
        public DateTime ApplicationDate { get; set; }

        /// <summary>Gets or sets the reason of a return, or null.</summary>
        public string? ReturnReason { get; set; }

        /// <summary>Gets or sets the seminarian created by Accept, or null.</summary>
        public int? SeminarianId { get; set; }

        /// <summary>Gets or sets the city of the home parish, or null (script 866).</summary>
        public string? ParishCity { get; set; }

        /// <summary>Gets or sets the pastor of the home parish, or null.</summary>
        public string? ParishPastor { get; set; }

        /// <summary>Gets or sets the phone of the home parish, or null.</summary>
        public string? ParishPhone { get; set; }

        /// <summary>Gets or sets the father's name, or null.</summary>
        public string? FatherName { get; set; }

        /// <summary>Gets or sets the father's occupation, or null.</summary>
        public string? FatherOccupation { get; set; }

        /// <summary>Gets or sets the father's phone, or null.</summary>
        public string? FatherPhone { get; set; }

        /// <summary>Gets or sets the father's e-mail, or null.</summary>
        public string? FatherEmail { get; set; }

        /// <summary>Gets or sets the mother's name, or null.</summary>
        public string? MotherName { get; set; }

        /// <summary>Gets or sets the mother's occupation, or null.</summary>
        public string? MotherOccupation { get; set; }

        /// <summary>Gets or sets the mother's phone, or null.</summary>
        public string? MotherPhone { get; set; }

        /// <summary>Gets or sets the mother's e-mail, or null.</summary>
        public string? MotherEmail { get; set; }

        /// <summary>Gets or sets whether the applicant is a United States citizen, or null when not answered.</summary>
        public bool? IsUsCitizen { get; set; }

        /// <summary>Gets or sets the country of origin, or null.</summary>
        public int? OriginCountryId { get; set; }

        /// <summary>Gets or sets the name of the country of origin, or null.</summary>
        public string? OriginCountryName { get; set; }

        /// <summary>Gets or sets the ethnicity, or null.</summary>
        public string? Ethnicity { get; set; }

        /// <summary>Gets or sets the age today.</summary>
        public int Age { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may Accept or Return (an Admin with Formation Decisions).</summary>
        public bool CanDecide { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller holds the Confidential Documents right.</summary>
        public bool CanSeeRestricted { get; set; }
    }

    /// <summary>
    /// One checklist row of an application.
    /// </summary>
    public class ApplicationItemResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the checklist item (Seminary.MasterValue).</summary>
        public int ChecklistItemId { get; set; }

        /// <summary>Gets or sets the label.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the code of an item the system recognises (CONSENT ...), or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets a value indicating whether the item is required.</summary>
        public bool IsRequired { get; set; }

        /// <summary>Gets or sets a value indicating whether the item needs the Confidential Documents right.</summary>
        public bool IsConfidential { get; set; }

        /// <summary>Gets or sets a value indicating whether the item has an expiry date.</summary>
        public bool HasExpiry { get; set; }

        /// <summary>Gets or sets the status: 1 Missing, 2 Received, 3 Waived.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the date it was received, or null.</summary>
        public DateTime? ReceivedOn { get; set; }

        /// <summary>Gets or sets the expiry date, or null.</summary>
        public DateTime? ExpiresOn { get; set; }

        /// <summary>Gets or sets the latest paper, or null.</summary>
        public int? DocumentId { get; set; }

        /// <summary>Gets or sets the file name of the latest paper, or null.</summary>
        public string? FileName { get; set; }

        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// One entry of the activity of an application (its audit rows, newest first).
    /// </summary>
    public class ApplicationActivityResult
    {
        /// <summary>Gets or sets when it happened (UTC).</summary>
        public DateTime At { get; set; }

        /// <summary>Gets or sets who did it.</summary>
        public string? By { get; set; }

        /// <summary>Gets or sets what happened.</summary>
        public string? Text { get; set; }
    }

    /// <summary>
    /// The application page: the application, its checklist and its activity.
    /// </summary>
    public class ApplicationDetailResult
    {
        /// <summary>Gets or sets the application.</summary>
        public ApplicationResult Application { get; set; } = new();

        /// <summary>Gets or sets the checklist.</summary>
        public List<ApplicationItemResult> Items { get; set; } = [];

        /// <summary>Gets or sets the activity.</summary>
        public List<ApplicationActivityResult> Activity { get; set; } = [];
    }

    /// <summary>
    /// An option of a list: identifier and name.
    /// </summary>
    public class AdmissionOptionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A sponsor that may be chosen: a diocese or a men's congregation, with the default sponsor contact and whether it owns the caller's seminary (script 646).
    /// </summary>
    public class SponsorOptionResult: AdmissionOptionResult
    {
        /// <summary>Gets or sets the sponsor type: 1 Diocese, 2 Congregation.</summary>
        public byte SponsorType { get; set; }

        /// <summary>Gets or sets a value indicating whether this sponsor owns the caller's seminary; Add Application chooses it by default.</summary>
        public bool IsOwner { get; set; }

        /// <summary>Gets or sets the default sponsor contact (a diocese's phone and e-mail, the owner province's Provincial Superior, phone and e-mail), or null.</summary>
        public string? Contact { get; set; }
    }

    /// <summary>
    /// A year level that may be chosen.
    /// </summary>
    public class YearLevelOptionResult: AdmissionOptionResult
    {
        /// <summary>Gets or sets the stage of the year level.</summary>
        public byte StageId { get; set; }
    }

    /// <summary>
    /// One active state of the address dropdown, with the country it belongs to.
    /// </summary>
    public class AdmissionStateOptionResult: AdmissionOptionResult
    {
        /// <summary>Gets or sets the country of the state.</summary>
        public int CountryId { get; set; }
    }

    /// <summary>
    /// The lists of the Admissions forms: sponsors, Formators, year levels, the current academic year, the countries and the states.
    /// </summary>
    public class ApplicationLookupsResult
    {
        /// <summary>Gets or sets the sponsors.</summary>
        public List<SponsorOptionResult> Sponsors { get; set; } = [];

        /// <summary>Gets or sets the Formators whose access has not ended.</summary>
        public List<AdmissionOptionResult> Formators { get; set; } = [];

        /// <summary>Gets or sets the active year levels.</summary>
        public List<YearLevelOptionResult> YearLevels { get; set; } = [];

        /// <summary>Gets or sets the current academic year, or null.</summary>
        public string? CurrentAcademicYear { get; set; }

        /// <summary>Gets or sets the active countries.</summary>
        public List<AdmissionOptionResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the active states, each with its country.</summary>
        public List<AdmissionStateOptionResult> States { get; set; } = [];

        /// <summary>Gets or sets the active ethnicities (dbo.Ethnicity, script 943).</summary>
        public List<AdmissionOptionResult> Ethnicities { get; set; } = [];
    }

    /// <summary>
    /// A possible duplicate of an applicant: a seminarian or an application of any seminary.
    /// </summary>
    public class DuplicateResult: AdmissionOptionResult
    {
        /// <summary>Gets or sets the kind: 1 Seminarian, 2 Application.</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the e-mail, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the seminary and the number.</summary>
        public string? Detail { get; set; }
    }

    /// <summary>
    /// The stored file of a document asked for a download, and the outcome of the access check.
    /// </summary>
    public class DocumentFileResult
    {
        /// <summary>Gets or sets the stored file name, or null when refused.</summary>
        public string? StoredFileName { get; set; }

        /// <summary>Gets or sets the client's file name, or null when refused.</summary>
        public string? OriginalFileName { get; set; }

        /// <summary>Gets or sets the content type, or null when refused.</summary>
        public string? ContentType { get; set; }

        /// <summary>Gets or sets the outcome: 1 allowed, -6 not found, -9 confidential without the right.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// A signed link to one document (the database answer of the access check plus the link): the browser opens {document base URL}/{RelativePath}?token={Token}.
    /// </summary>
    public class DocumentLinkResult: FileLinkResult
    {
        /// <summary>Gets or sets the client's file name, shown to the user.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type found at upload.</summary>
        public string ContentType { get; set; } = string.Empty;
    }
}
