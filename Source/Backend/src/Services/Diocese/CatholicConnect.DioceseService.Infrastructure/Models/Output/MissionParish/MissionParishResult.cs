namespace CatholicConnect.Diocese.Infrastructure.Models.Output.MissionParish
{
    /// <summary>
    /// A mission parish as the list shows it (Diocese.usp_MissionParish_Manage ActionId 5).
    /// </summary>
    public class MissionParishBaseResult
    {
        /// <summary>
        /// Gets or sets the mission parish identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the code (Id on the screens).
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parish the mission parish belongs to.
        /// </summary>
        public int MainParishId { get; set; }

        /// <summary>
        /// Gets or sets the name of that parish.
        /// </summary>
        public string MainParishName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the patron saint.
        /// </summary>
        public string Patron { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;
    }

    /// <summary>
    /// A mission parish with every field of the edit form (Diocese.usp_MissionParish_Manage ActionId 4).
    /// </summary>
    public class MissionParishResult: MissionParishBaseResult
    {
        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public DateTime StartedOn { get; set; }

        /// <summary>
        /// Gets or sets address line 1.
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets address line 2.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state (its own, not the main parish's).
        /// </summary>
        public int StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country (its own, not the main parish's).
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the landline number.
        /// </summary>
        public string? Landline { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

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
    /// The lists of the mission parish form (Diocese.usp_MissionParish_Manage ActionId 6).
    /// </summary>
    public class MissionParishOptionsResult: CodeSettingResult
    {
        /// <summary>
        /// Gets or sets the parishes of the diocese, shown as "Name (City)".
        /// </summary>
        public List<LookupResult> Parishes { get; set; } = [];

        /// <summary>
        /// Gets or sets the countries.
        /// </summary>
        public List<LookupResult> Countries { get; set; } = [];

        /// <summary>
        /// Gets or sets the states with their country.
        /// </summary>
        public List<StateLookupResult> States { get; set; } = [];
    }
}
