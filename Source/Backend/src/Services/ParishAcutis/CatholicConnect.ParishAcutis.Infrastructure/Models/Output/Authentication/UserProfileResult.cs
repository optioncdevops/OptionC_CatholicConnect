namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// The profile of the signed-in Acutis user (ParishAcutis.usp_Authentication_GetProfile, the answer of AuthenticationController.GetProfile): the names, the gender, the e-mail,
    /// the role, the phones, the address and whether a photo is stored. The profile columns are null until the user form has saved them. The name of the photo file is read
    /// by the service to serve the photo but is never part of the answer; no password, hash or audit column is read.
    /// </summary>
    public class UserProfileResult
    {
        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the middle name, or null.
        /// </summary>
        public string? MiddleName { get; set; }

        /// <summary>
        /// Gets or sets the last name (empty when none).
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gender: 0 male, 1 female, or null when not saved.
        /// </summary>
        public byte? Gender { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the role of the user.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the home phone, or null.
        /// </summary>
        public string? HomePhone { get; set; }

        /// <summary>
        /// Gets or sets the cell (mobile) phone, or null.
        /// </summary>
        public string? CellPhone { get; set; }

        /// <summary>
        /// Gets or sets the office (work) phone, or null.
        /// </summary>
        public string? OfficePhone { get; set; }

        /// <summary>
        /// Gets or sets the first address line, or null.
        /// </summary>
        public string? Address1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? Address2 { get; set; }

        /// <summary>
        /// Gets or sets the city, or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the name of the state, or null.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets the name of the country, or null.
        /// </summary>
        public string? CountryName { get; set; }

        /// <summary>
        /// Gets or sets the zip code, or null.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the name of the stored photo file, or null when the user has no photo. Never sent to the client.
        /// </summary>
        [JsonIgnore]
        public string? PhotoFileName { get; set; }

        /// <summary>
        /// Gets a value indicating whether a photo is stored for the user.
        /// </summary>
        public bool HasPhoto => PhotoFileName is not null;
    }
}
