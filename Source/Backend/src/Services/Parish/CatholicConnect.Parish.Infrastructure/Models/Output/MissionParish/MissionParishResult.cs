namespace CatholicConnect.Parish.Infrastructure.Models.Output.MissionParish
{
    /// <summary>
    /// One row of the mission parish list (Parish.usp_MissionParish_Manage ActionId 5): the columns of the grid.
    /// </summary>
    public class MissionParishBaseResult
    {
        /// <summary>
        /// Gets or sets the mission parish identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the code; empty for a code the migration generated (ParishPlaceLimits.MigratedCodePrefix), which no user sees.
        /// </summary>
        public string Code
        {
            get;
            set => field = string.IsNullOrEmpty(value) || value.StartsWith(ParishPlaceLimits.MigratedCodePrefix, StringComparison.Ordinal) ? string.Empty : value;
        } = string.Empty;

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the patron.
        /// </summary>
        public string Patron { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;
    }

    /// <summary>
    /// One mission parish for the edit form (Parish.usp_MissionParish_Manage ActionId 4): the grid columns plus the rest of the place fields.
    /// </summary>
    public class MissionParishResult: MissionParishBaseResult
    {
        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public DateTime StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the first address line.
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second address line.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the state identifier.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the state name.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country identifier.
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the country name.
        /// </summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the landline.
        /// </summary>
        public string? Landline { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the website.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the history.
        /// </summary>
        public string? History { get; set; }

        /// <summary>
        /// Gets or sets the notes.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The code setting and the defaults of a new mission parish form (Parish.usp_MissionParish_Manage ActionId 6, third result set).
    /// </summary>
    public class MissionParishSettingResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the diocese generates the codes (the Id field is then hidden on an add).
        /// </summary>
        public bool IsAutoCode { get; set; }

        /// <summary>
        /// Gets or sets the prefix of the generated codes.
        /// </summary>
        public string? Prefix { get; set; }

        /// <summary>
        /// Gets or sets the country of the main parish (the default of a new form).
        /// </summary>
        public int MainParishCountryId { get; set; }

        /// <summary>
        /// Gets or sets the state of the main parish (the default of a new form).
        /// </summary>
        public int? MainParishStateId { get; set; }
    }

    /// <summary>
    /// The answer of MissionParishController.GetOptions: the countries, the states and the setting of the form in one call.
    /// </summary>
    public class MissionParishOptionsResult
    {
        /// <summary>
        /// Gets or sets the active countries with whether they have states.
        /// </summary>
        public List<ProfileCountryOptionResult> Countries { get; set; } = [];

        /// <summary>
        /// Gets or sets the active states with their country.
        /// </summary>
        public List<ProfileStateOptionResult> States { get; set; } = [];

        /// <summary>
        /// Gets or sets the code setting and the defaults.
        /// </summary>
        public MissionParishSettingResult Setting { get; set; } = new();
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_MissionParish_Manage.
    /// </summary>
    public class MissionParishSaveResult
    {
        /// <summary>
        /// Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a MissionParishSaveStatus.
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of Parish.usp_MissionParish_Manage (an add returns the new id when positive).
    /// </summary>
    public enum MissionParishSaveStatus
    {
        /// <summary>The code is used by another parish or mission parish of the diocese.</summary>
        CodeExists = -99,

        /// <summary>The e-mail address is used by another parish or mission parish.</summary>
        EmailExists = -97,

        /// <summary>Live families point at the mission parish.</summary>
        HasFamilies = -9,

        /// <summary>The mission parish owns or houses a live institution of the register (dbo.Institution; script 805).</summary>
        HasInstitutions = -10,

        /// <summary>The country has states and none was chosen.</summary>
        StateRequired = -8,

        /// <summary>The state does not belong to the country.</summary>
        StateNotInCountry = -6,

        /// <summary>The parish of the token is not a main parish.</summary>
        ParishInvalid = -5,

        /// <summary>Users are attached to the mission parish.</summary>
        InUse = -4,

        /// <summary>The diocese does not generate codes and none was typed.</summary>
        CodeRequired = -3,

        /// <summary>The mission parish does not exist in the parish.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
