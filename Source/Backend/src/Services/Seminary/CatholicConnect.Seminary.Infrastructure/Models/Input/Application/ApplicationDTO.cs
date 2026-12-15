namespace CatholicConnect.Seminary.Infrastructure.Models.Input.Application
{
    /// <summary>
    /// One row of the education history of an applicant (stored as JSON in Seminary.Application.EducationJson).
    /// </summary>
    public class EducationRowDTO
    {
        /// <summary>Gets or sets the school.</summary>
        public string School { get; set; } = string.Empty;

        /// <summary>Gets or sets the program or grade, or null.</summary>
        public string? Program { get; set; }

        /// <summary>Gets or sets the years ("2020-2024"), or null.</summary>
        public string? Years { get; set; }
    }

    /// <summary>
    /// The fields that identify an applicant: name, date of birth and e-mail (the duplicate check compares them).
    /// </summary>
    public class ApplicantIdentityDTO
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the e-mail, or null.</summary>
        public string? Email { get; set; }
    }

    /// <summary>
    /// The Add Paper Application form (Admissions, URD 7.3; Fields and Pages section 2): the applicant, the sponsor, the path and starting stage, the education and, for an applicant
    /// under 18, the parent or guardian.
    /// </summary>
    public class ApplicationDTO: ApplicantIdentityDTO
    {
        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the mobile number, or null.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the address line, or null.</summary>
        public string? AddressLine { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the country (dbo.Country).</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the state (dbo.State), a state of the country.</summary>
        public int StateId { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the home parish, or null.</summary>
        public string? HomeParish { get; set; }

        /// <summary>Gets or sets the sponsor type: 1 Diocese, 2 Congregation.</summary>
        public byte SponsorType { get; set; }

        /// <summary>Gets or sets the sponsoring diocese or congregation.</summary>
        public int SponsorId { get; set; }

        /// <summary>Gets or sets the sponsor's contact person, or null.</summary>
        public string? SponsorContact { get; set; }

        /// <summary>Gets or sets the path: 1 Minor Seminary, 2 College, 3 Pre-Theology.</summary>
        public byte Path { get; set; }

        /// <summary>Gets or sets the intended academic year ("2027-2028").</summary>
        public string StartYear { get; set; } = string.Empty;

        /// <summary>Gets or sets the starting stage, or null for the first stage of the path.</summary>
        public byte? StageId { get; set; }

        /// <summary>Gets or sets why the applicant starts at a later stage (required for a stage after Propaedeutic), or null.</summary>
        public string? StartStageReason { get; set; }

        /// <summary>Gets or sets the prior formation, or null.</summary>
        public string? PriorFormation { get; set; }

        /// <summary>Gets or sets the education history.</summary>
        public List<EducationRowDTO> Education { get; set; } = [];

        /// <summary>Gets or sets the parent or guardian (required under 18), or null.</summary>
        public string? GuardianName { get; set; }

        /// <summary>Gets or sets the e-mail of the parent or guardian, or null.</summary>
        public string? GuardianEmail { get; set; }

        /// <summary>Gets or sets the phone of the parent or guardian, or null.</summary>
        public string? GuardianPhone { get; set; }

        /// <summary>Gets or sets the city of the home parish, or null.</summary>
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

        /// <summary>Gets or sets the country of origin (dbo.Country) of an applicant who is not a United States citizen, or null.</summary>
        public int? OriginCountryId { get; set; }

        /// <summary>Gets or sets the ethnicity, or null.</summary>
        public string? Ethnicity { get; set; }
    }

    /// <summary>
    /// Edit Application: every field of the Add Paper Application form and the application being changed (an open application of the caller's seminary).
    /// </summary>
    public class ApplicationUpdateDTO: ApplicationDTO
    {
        /// <summary>Gets or sets the application.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The list of applications: paging, search, sort and the status filter.
    /// </summary>
    public class ApplicationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the status filter (1 New to 5 Returned), or null for all.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// The duplicate check of the Add Paper Application form (URD 7.3: same name and date of birth, or same e-mail, in any seminary).
    /// </summary>
    public class DuplicateQueryDTO: ApplicantIdentityDTO
    {
    }

    /// <summary>
    /// One checklist row of an application and the expiry date of its paper.
    /// </summary>
    public class ChecklistRowDTO
    {
        /// <summary>Gets or sets the checklist row (Seminary.ApplicationItem).</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the expiry date of the paper, or null.</summary>
        public DateTime? ExpiresOn { get; set; }
    }

    /// <summary>
    /// A change of one checklist row of an application: Missing, Received or Waived, with a note and an expiry date.
    /// </summary>
    public class ChecklistItemDTO: ChecklistRowDTO
    {
        /// <summary>Gets or sets the status: 1 Missing, 2 Received, 3 Waived.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the note (required for a waiver), or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// The upload of a paper for one checklist row (multipart form): PDF, JPG, PNG or WebP.
    /// </summary>
    public class ApplicationDocumentDTO: ChecklistRowDTO
    {
        /// <summary>Gets or sets the uploaded file.</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// What the repository records of a stored paper: the row, the names, the content type found from the file's first bytes and the size.
    /// </summary>
    public class ApplicationDocumentRecordDTO: ChecklistRowDTO
    {
        /// <summary>Gets or sets the stored file name, relative to the application folder under Doc_BasePath (generated by the server).</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name without any folder part.</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type found from the file's first bytes.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public long FileSize { get; set; }
    }

    /// <summary>
    /// Accept: the application, the first day, the starting stage and year level and the Formator (URD 7.3, Formation Decisions group).
    /// </summary>
    public class AcceptApplicationDTO
    {
        /// <summary>Gets or sets the application.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the first day of formation.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the starting stage (1 to 5).</summary>
        public byte StageId { get; set; }

        /// <summary>Gets or sets the year level, or null.</summary>
        public int? YearLevelId { get; set; }

        /// <summary>Gets or sets the Formator (a Seminary.Staff row), or null.</summary>
        public int? FormatorStaffId { get; set; }
    }

    /// <summary>
    /// Return: the application goes back to the sponsor with a reason (Formation Decisions group).
    /// </summary>
    public class ReturnApplicationDTO
    {
        /// <summary>Gets or sets the application.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the reason.</summary>
        public string Reason { get; set; } = string.Empty;
    }
}
