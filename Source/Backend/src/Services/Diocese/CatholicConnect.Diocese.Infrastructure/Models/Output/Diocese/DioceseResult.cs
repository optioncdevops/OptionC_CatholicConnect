namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Diocese
{
    /// <summary>
    /// The signed-in user's diocese as the details form shows it. Mapped by Dapper from Diocese.usp_Diocese_GetProfile.
    /// </summary>
    public class DioceseResult
    {
        /// <summary>
        /// Gets or sets the diocese identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the diocese code (shown, not editable).
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the motto.
        /// </summary>
        public string? Motto { get; set; }

        /// <summary>
        /// Gets or sets the bishop, or null.
        /// </summary>
        public int? BishopId { get; set; }

        /// <summary>
        /// Gets or sets the bishop's secretary, or null.
        /// </summary>
        public int? BishopSecretaryId { get; set; }

        /// <summary>
        /// Gets or sets the vicar general, or null.
        /// </summary>
        public int? VicarGeneralId { get; set; }

        /// <summary>
        /// Gets or sets the administrator, or null.
        /// </summary>
        public int? AdministratorId { get; set; }

        /// <summary>
        /// Gets or sets the start date, or null.
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date, or null.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets address line 1.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets address line 2.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state, or null.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country, or null.
        /// </summary>
        public int? CountryId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string? Mobile { get; set; }

        /// <summary>
        /// Gets or sets the country calling code of the landline number; null for a record saved before the code existed.
        /// </summary>
        public string? LandlineCountryCode { get; set; }

        /// <summary>
        /// Gets or sets the landline number: national digits, or the text as it was saved before the number was normalised.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the fax number.
        /// </summary>
        public string? Fax { get; set; }

        /// <summary>
        /// Gets or sets the website address.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the history text.
        /// </summary>
        public string? History { get; set; }

        /// <summary>
        /// Gets or sets the notes.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The lists of the diocese details form (Diocese.usp_Diocese_GetOptions): people of the diocese by role, countries and states.
    /// </summary>
    public class DioceseOptionsResult
    {
        /// <summary>
        /// Gets or sets the active bishops of the diocese (Bishop and Administrator lists).
        /// </summary>
        public List<LookupResult> Bishops { get; set; } = [];

        /// <summary>
        /// Gets or sets the active pastors of the diocese (Bishop's Secretary and Vicar General lists).
        /// </summary>
        public List<LookupResult> Priests { get; set; } = [];

        /// <summary>
        /// Gets or sets the countries.
        /// </summary>
        public List<LookupResult> Countries { get; set; } = [];

        /// <summary>
        /// Gets or sets the states with their country.
        /// </summary>
        public List<StateLookupResult> States { get; set; } = [];
    }

    /// <summary>
    /// The result codes of Diocese.usp_Diocese_UpdateProfile.
    /// </summary>
    public enum DioceseUpdateStatus
    {
        /// <summary>A joined on date of a changed holder is before the previous holder started or inside another holder's period (leadership history).</summary>
        JoinedOnConflict = -5,

        /// <summary>Another diocese that is not deleted already has this name (UX_Diocese_Name).</summary>
        NameExists = -4,

        /// <summary>The state does not belong to the country.</summary>
        StateNotInCountry = -3,

        /// <summary>A chosen person is not an active member of the diocese with the expected role.</summary>
        InvalidPerson = -2,

        /// <summary>The diocese does not exist or is deleted.</summary>
        NotFound = 0,

        /// <summary>The diocese was updated.</summary>
        Updated = 1
    }
}
