namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Parish
{
    /// <summary>
    /// A parish as the list shows it (Diocese.usp_Parish_Manage ActionId 5).
    /// </summary>
    public class ParishBaseResult
    {
        /// <summary>
        /// Gets or sets the parish identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the parish code (Id on the screens).
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parish name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the patron saint.
        /// </summary>
        public string Patron { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vicariate, or null.
        /// </summary>
        public int? VicariateId { get; set; }

        /// <summary>
        /// Gets or sets the vicariate name, or null.
        /// </summary>
        public string? VicariateName { get; set; }

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the parish priest (dbo.Parish.PastorId), or null when the parish has none.
        /// </summary>
        public int? PastorId { get; set; }

        /// <summary>
        /// Gets or sets the parish priest's name, or null.
        /// </summary>
        public string? PastorName { get; set; }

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
        /// Gets or sets the state.
        /// </summary>
        public int StateId { get; set; }

        /// <summary>
        /// Gets or sets the state name.
        /// </summary>
        public string StateName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;
    }

    /// <summary>
    /// A parish with every field of the edit form and the profile (result 1 of Diocese.usp_Parish_Manage ActionId 4).
    /// </summary>
    public class ParishResult: ParishBaseResult
    {
        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public DateTime StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the country.
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the country name.
        /// </summary>
        public string CountryName { get; set; } = string.Empty;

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
        /// Gets or sets the landmark.
        /// </summary>
        public string? Landmark { get; set; }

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
    /// A mission parish as the parish edit page and profile list it (result 2 of Diocese.usp_Parish_Manage ActionId 4).
    /// </summary>
    public class MissionParishLinkResult
    {
        /// <summary>
        /// Gets or sets the mission parish identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the mission parish code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the patron saint.
        /// </summary>
        public string Patron { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;
    }

    /// <summary>
    /// The parish administrator account as the edit form shows it (result 3 of Diocese.usp_Parish_Manage ActionId 4); never a password.
    /// </summary>
    public class ParishAdministratorResult
    {
        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets the gender.
        /// </summary>
        public Gender? Gender { get; set; }

        /// <summary>
        /// Gets or sets the login e-mail.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// A pastor who is not the parish priest (role 6), an associate (role 11) or an assistant (role 12) pastor of the parish (result 4 of Diocese.usp_Parish_Manage ActionId 4).
    /// </summary>
    public class ParishClergyResult
    {
        /// <summary>
        /// Gets or sets the account of the priest.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the priest's name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role in the parish: 6 pastor (not the parish priest), 11 associate pastor, 12 assistant pastor.
        /// </summary>
        public int RoleId { get; set; }
    }

    /// <summary>
    /// Everything the parish edit page and profile show (Diocese.usp_Parish_Manage ActionId 4, four result sets).
    /// </summary>
    public class ParishDetailResult
    {
        /// <summary>
        /// Gets or sets the parish.
        /// </summary>
        public ParishResult Parish { get; set; } = new();

        /// <summary>
        /// Gets or sets the mission parishes of the parish.
        /// </summary>
        public List<MissionParishLinkResult> MissionParishes { get; set; } = [];

        /// <summary>
        /// Gets or sets the parish administrator account, or null when the parish has none.
        /// </summary>
        public ParishAdministratorResult? Administrator { get; set; }

        /// <summary>
        /// Gets or sets the pastors (not the parish priest), the associate and the assistant pastors, ordered by role.
        /// </summary>
        public List<ParishClergyResult> Clergy { get; set; } = [];
    }

    /// <summary>
    /// The lists of the parish form (Diocese.usp_Parish_Manage ActionId 6).
    /// </summary>
    public class ParishOptionsResult: CodeSettingResult
    {
        /// <summary>
        /// Gets or sets the vicariates of the diocese.
        /// </summary>
        public List<LookupResult> Vicariates { get; set; } = [];

        /// <summary>
        /// Gets or sets the pastors who have no parish yet (the Parish Priest and the Pastors lists of a new parish).
        /// </summary>
        public List<LookupResult> FreePastors { get; set; } = [];

        /// <summary>
        /// Gets or sets the pastors, associate and assistant pastors of the diocese (the associate and assistant lists).
        /// </summary>
        public List<LookupResult> Clergy { get; set; } = [];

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
    /// The result codes of the add, update and delete actions of Diocese.usp_Parish_Manage and Diocese.usp_MissionParish_Manage (an add returns
    /// the new id when positive).
    /// </summary>
    public enum ParishSaveStatus
    {
        /// <summary>A record with the same code exists in the diocese.</summary>
        CodeExists = -99,

        /// <summary>A parish or mission parish with the same e-mail exists.</summary>
        EmailExists = -97,

        /// <summary>An account with the administrator's login e-mail exists.</summary>
        AdminEmailExists = -96,

        /// <summary>The parish or mission parish owns or houses a live institution of the register (dbo.Institution; scripts 708 and 709), so it cannot be deleted.</summary>
        HasInstitutions = -10,

        /// <summary>Live families of the Parish portal belong to the parish or mission parish, so it cannot be deleted.</summary>
        HasFamilies = -9,

        /// <summary>A new administrator account needs a password (no longer answered since script 492: an update never creates the administrator).</summary>
        AdminPasswordRequired = -7,

        /// <summary>The state does not belong to the country.</summary>
        StateNotInCountry = -6,

        /// <summary>The vicariate (parish) or the main parish (mission parish) is not one of the diocese.</summary>
        InvalidParent = -5,

        /// <summary>The parish has mission parishes and cannot be deleted.</summary>
        HasMissionParishes = -4,

        /// <summary>The code is required because the diocese does not generate codes.</summary>
        CodeRequired = -3,

        /// <summary>The parish priest or a priest of the clergy is not valid for the parish, or a person is in two lists.</summary>
        InvalidClergy = -2,

        /// <summary>No such record in the diocese.</summary>
        NotFound = 0,

        /// <summary>The record was updated or deleted.</summary>
        Done = 1
    }

    /// <summary>
    /// The stored logo file name of a parish of the diocese (ActionId 1 of Diocese.usp_ParishLogo_Manage); read by the service only, never sent to the browser.
    /// </summary>
    public class ParishLogoFileResult
    {
        /// <summary>Gets or sets the stored file name under Parishes/Logos, or null when the parish has no logo.</summary>
        public string? LogoFileName { get; set; }
    }

    /// <summary>
    /// The outcome of a set or clear of a parish logo (ActionIds 2 and 3 of Diocese.usp_ParishLogo_Manage).
    /// </summary>
    public class ParishLogoOutcomeResult
    {
        /// <summary>Gets or sets the result: 1 done, 0 the parish is not found in the diocese.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the file the service removes after the change (the replaced or cleared logo), or null.</summary>
        public string? PreviousFileName { get; set; }
    }
}
