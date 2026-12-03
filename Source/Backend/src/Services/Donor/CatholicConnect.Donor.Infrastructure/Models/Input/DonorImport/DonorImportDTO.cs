namespace CatholicConnect.Donor.Infrastructure.Models.Input.DonorImport
{
    /// <summary>
    /// Input DTO of the Upload step of Import Donors: the workbook (.xlsx, at most 2 MB). The organisation is the one of the token, never an
    /// input; the file is read in memory and never stored.
    /// </summary>
    public class DonorImportFileDTO
    {
        /// <summary>
        /// Gets or sets the uploaded workbook.
        /// </summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// One row of the import as the preview shows it and the Admin edits it: the 19 columns of the template as text. The service validates the
    /// text again on Commit (a previous validation is never trusted).
    /// </summary>
    public class DonorImportRowDTO
    {
        /// <summary>
        /// Gets or sets the worksheet row the data came from (shown with the errors; 0 lets the server number the rows in order).
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>Gets or sets the first name (required, at most 50 characters).</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the last name (required, at most 50 characters).</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the gender: M / Male / 1, F / Female / 2, O / Other / Others / 3 (required).</summary>
        public string? Gender { get; set; }

        /// <summary>Gets or sets the e-mail (required, at most 50 characters, unique in the file).</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the date of birth, MM/dd/yyyy or yyyy-MM-dd (required, in the past).</summary>
        public string? DateOfBirth { get; set; }

        /// <summary>Gets or sets the phone number (required, 10 digits once reduced to digits).</summary>
        public string? PhoneNumber { get; set; }

        /// <summary>Gets or sets the join date, MM/dd/yyyy or yyyy-MM-dd (optional; today when empty, legacy).</summary>
        public string? JoinDate { get; set; }

        /// <summary>Gets or sets the first physical address line (at most 100 characters).</summary>
        public string? PhysicalAddress1 { get; set; }

        /// <summary>Gets or sets the second physical address line (at most 100 characters).</summary>
        public string? PhysicalAddress2 { get; set; }

        /// <summary>Gets or sets the physical city (at most 50 characters).</summary>
        public string? PhysicalCity { get; set; }

        /// <summary>Gets or sets the physical state abbreviation, for example NY (a known abbreviation or empty).</summary>
        public string? PhysicalState { get; set; }

        /// <summary>Gets or sets the physical zip code (5 digits or zip+4, or empty).</summary>
        public string? PhysicalZipCode { get; set; }

        /// <summary>Gets or sets the physical country: a name (or code) of the Countries sheet of the template, or empty.</summary>
        public string? PhysicalCountry { get; set; }

        /// <summary>Gets or sets the home number (10 digits once reduced to digits, or empty).</summary>
        public string? HomeNumber { get; set; }

        /// <summary>Gets or sets the work number (10 digits once reduced to digits, or empty).</summary>
        public string? WorkNumber { get; set; }

        /// <summary>Gets or sets the education level (at most 200 characters).</summary>
        public string? EducationLevel { get; set; }

        /// <summary>Gets or sets the college attended (at most 200 characters).</summary>
        public string? CollegeAttended { get; set; }

        /// <summary>Gets or sets the high school attended (at most 100 characters).</summary>
        public string? HighSchoolAttended { get; set; }

        /// <summary>Gets or sets the occupation (at most 200 characters).</summary>
        public string? Occupation { get; set; }

        /// <summary>Gets or sets the interests (at most 200 characters).</summary>
        public string? Interests { get; set; }
    }

    /// <summary>
    /// Input DTO of the Save step of Import Donors: the edited preview rows (1 to 2,000). No organisation, creator or role is an input.
    /// </summary>
    public class DonorImportCommitDTO
    {
        /// <summary>
        /// Gets or sets the rows to import.
        /// </summary>
        public List<DonorImportRowDTO> Rows { get; set; } = [];
    }

    /// <summary>
    /// Query DTO of the revert list: paging, search (first name, last name or e-mail prefix) and sortBy name (default) or email.
    /// </summary>
    public class DonorImportQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// One validated, typed row of an import as the repository passes it to Donor.usp_DonorImport_Manage (table type Donor.DonorImportRow).
    /// Built by the service only from a row without errors.
    /// </summary>
    public class DonorImportRecord
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the gender: 1 Male, 2 Female, 3 Others.</summary>
        public int Gender { get; set; }

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateOnly DateOfBirth { get; set; }

        /// <summary>Gets or sets the phone number (10 digits).</summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the join date, or null for today.</summary>
        public DateOnly? JoinDate { get; set; }

        /// <summary>Gets or sets the first physical address line, or null.</summary>
        public string? PhysicalAddress1 { get; set; }

        /// <summary>Gets or sets the second physical address line, or null.</summary>
        public string? PhysicalAddress2 { get; set; }

        /// <summary>Gets or sets the physical city, or null.</summary>
        public string? PhysicalCity { get; set; }

        /// <summary>Gets or sets the state abbreviation (upper case), or null.</summary>
        public string? StateAbbr { get; set; }

        /// <summary>Gets or sets the physical zip code, or null.</summary>
        public string? PhysicalZipCode { get; set; }

        /// <summary>Gets or sets the id of the physical country (dbo.Countries), or null.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets the home number (10 digits), or null.</summary>
        public string? HomeNumber { get; set; }

        /// <summary>Gets or sets the work number (10 digits), or null.</summary>
        public string? WorkNumber { get; set; }

        /// <summary>Gets or sets the education level, or null.</summary>
        public string? EducationLevel { get; set; }

        /// <summary>Gets or sets the college attended, or null.</summary>
        public string? CollegeAttended { get; set; }

        /// <summary>Gets or sets the high school attended, or null.</summary>
        public string? HighSchoolAttended { get; set; }

        /// <summary>Gets or sets the occupation, or null.</summary>
        public string? Occupation { get; set; }

        /// <summary>Gets or sets the interests, or null.</summary>
        public string? Interests { get; set; }
    }
}
