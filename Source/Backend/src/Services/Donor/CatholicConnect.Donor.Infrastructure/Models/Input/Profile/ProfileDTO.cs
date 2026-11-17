namespace CatholicConnect.Donor.Infrastructure.Models.Input.Profile
{
    /// <summary>
    /// Input DTO of the donor profile: every editable field of My Profile, and the base of the Admin's Add Donor (DonorCreateDTO) and donor
    /// edit (DonorUpdateDTO). The e-mail is not editable here; phone, home and work numbers are digits only; states and countries are the ids
    /// of the look-up lists.
    /// </summary>
    public class ProfileDTO
    {
        /// <summary>
        /// Gets or sets the first name (required, at most 50 characters).
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name (required, at most 50 characters).
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gender: 1 Male, 2 Female, 3 Others, or null for none.
        /// </summary>
        public int? Gender { get; set; }

        /// <summary>
        /// Gets or sets the phone number (required, 10 digits).
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the home number (10 digits), or null.
        /// </summary>
        public string? HomeNumber { get; set; }

        /// <summary>
        /// Gets or sets the work number (10 digits), or null.
        /// </summary>
        public string? WorkNumber { get; set; }

        /// <summary>
        /// Gets or sets the date of birth (in the past), or null.
        /// </summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Gets or sets the first line of the physical address (at most 100 characters).
        /// </summary>
        public string? PhysicalAddress1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the physical address (at most 100 characters).
        /// </summary>
        public string? PhysicalAddress2 { get; set; }

        /// <summary>
        /// Gets or sets the physical city (at most 50 characters).
        /// </summary>
        public string? PhysicalCity { get; set; }

        /// <summary>
        /// Gets or sets the physical state (an id of GetStates), or null.
        /// </summary>
        public int? PhysicalState { get; set; }

        /// <summary>
        /// Gets or sets the physical zip code (5 digits or zip+4), or null.
        /// </summary>
        public string? PhysicalZipCode { get; set; }

        /// <summary>
        /// Gets or sets the physical country (an id of GetCountries), or null.
        /// </summary>
        public int? PhysicalCountry { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the mailing address is the physical address (the mailing fields are then ignored).
        /// </summary>
        public bool SameAsPhysicalAddress { get; set; }

        /// <summary>
        /// Gets or sets the first line of the mailing address (at most 100 characters).
        /// </summary>
        public string? MailingAddress1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the mailing address (at most 100 characters).
        /// </summary>
        public string? MailingAddress2 { get; set; }

        /// <summary>
        /// Gets or sets the mailing city (at most 50 characters).
        /// </summary>
        public string? MailingCity { get; set; }

        /// <summary>
        /// Gets or sets the mailing state (an id of GetStates), or null.
        /// </summary>
        public int? MailingState { get; set; }

        /// <summary>
        /// Gets or sets the mailing zip code (5 digits or zip+4), or null.
        /// </summary>
        public string? MailingZipCode { get; set; }

        /// <summary>
        /// Gets or sets the mailing country (an id of GetCountries), or null.
        /// </summary>
        public int? MailingCountry { get; set; }

        /// <summary>
        /// Gets or sets the education level (at most 200 characters).
        /// </summary>
        public string? EducationLevel { get; set; }

        /// <summary>
        /// Gets or sets the college attended (at most 200 characters).
        /// </summary>
        public string? CollegeAttended { get; set; }

        /// <summary>
        /// Gets or sets the high school attended (at most 100 characters).
        /// </summary>
        public string? HighSchoolAttended { get; set; }

        /// <summary>
        /// Gets or sets the occupation (at most 200 characters).
        /// </summary>
        public string? Occupation { get; set; }

        /// <summary>
        /// Gets or sets the interests (at most 200 characters).
        /// </summary>
        public string? Interests { get; set; }
    }

    /// <summary>
    /// Input DTO of an image upload (multipart form field "file"): a PNG, JPEG or GIF of at most 1 MB whose content matches its extension.
    /// The base of the donor photo and organisation logo uploads; My Profile's photo upload uses it as it is.
    /// </summary>
    public class ImageUploadDTO
    {
        /// <summary>
        /// Gets or sets the uploaded image.
        /// </summary>
        public IFormFile? File { get; set; }
    }
}
