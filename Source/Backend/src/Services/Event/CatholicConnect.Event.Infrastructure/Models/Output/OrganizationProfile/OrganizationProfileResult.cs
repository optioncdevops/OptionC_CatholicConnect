namespace CatholicConnect.Event.Infrastructure.Models.Output.OrganizationProfile
{
    /// <summary>
    /// The organization profile of a parish (Event.usp_OrganizationProfile_Manage ActionId 1): the saved row, or one pre-filled from dbo.Parish.
    /// </summary>
    public class OrganizationProfileResult
    {
        /// <summary>
        /// Gets or sets the organization name.
        /// </summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first address line, or null.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city, or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state, or null.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code, or null.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country.
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the phone number.
        /// </summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the web address, or null.
        /// </summary>
        public string? WebAddress { get; set; }

        /// <summary>
        /// Gets or sets the Twitter link, or null.
        /// </summary>
        public string? Twitter { get; set; }

        /// <summary>
        /// Gets or sets the Facebook link, or null.
        /// </summary>
        public string? Facebook { get; set; }

        /// <summary>
        /// Gets or sets the industry identifier, or null when none is chosen.
        /// </summary>
        public int? IndustryId { get; set; }

        /// <summary>
        /// Gets or sets the business type identifier, or null when none is chosen.
        /// </summary>
        public int? BusinessTypeId { get; set; }

        /// <summary>
        /// Gets or sets the default currency of the organization: the saved choice, else the currency of its country, else USD.
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the row was pre-filled from the parish because no profile is saved yet.
        /// </summary>
        public bool IsPrefilled { get; set; }
    }

    /// <summary>
    /// One country of the profile form (Event.usp_OrganizationProfile_Manage ActionId 3).
    /// </summary>
    public class OrganizationCountryResult
    {
        /// <summary>
        /// Gets or sets the country identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the country name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the country has states (a state is then required).
        /// </summary>
        public bool HasStates { get; set; }
    }

    /// <summary>
    /// One state of the profile form (Event.usp_OrganizationProfile_Manage ActionId 3).
    /// </summary>
    public class OrganizationStateResult
    {
        /// <summary>
        /// Gets or sets the state identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the state name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The lists of the profile form: the countries and the states of the selected country.
    /// </summary>
    public class OrganizationProfileOptionsResult
    {
        /// <summary>
        /// Gets or sets the countries.
        /// </summary>
        public List<OrganizationCountryResult> Countries { get; set; } = [];

        /// <summary>
        /// Gets or sets the states of the selected country.
        /// </summary>
        public List<OrganizationStateResult> States { get; set; } = [];

        /// <summary>
        /// Gets or sets the active industries.
        /// </summary>
        public List<OrganizationLookupResult> Industries { get; set; } = [];

        /// <summary>
        /// Gets or sets the active business types.
        /// </summary>
        public List<OrganizationLookupResult> BusinessTypes { get; set; } = [];

        /// <summary>
        /// Gets or sets the active currencies.
        /// </summary>
        public List<CurrencyOptionResult> Currencies { get; set; } = [];
    }

    /// <summary>
    /// One industry or business type of the profile form (Event.usp_OrganizationProfile_Manage ActionId 3).
    /// </summary>
    public class OrganizationLookupResult
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of the save action of Event.usp_OrganizationProfile_Manage.
    /// </summary>
    public class OrganizationProfileSaveResult
    {
        /// <summary>
        /// Gets or sets the result: 1 when saved, or an OrganizationProfileSaveStatus.
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the save action of Event.usp_OrganizationProfile_Manage.
    /// </summary>
    public enum OrganizationProfileSaveStatus
    {
        /// <summary>The state does not belong to the country.</summary>
        StateNotInCountry = -2,

        /// <summary>The country has states and none was given.</summary>
        StateRequired = -3,

        /// <summary>The country is not a valid active country.</summary>
        CountryInvalid = -4,

        /// <summary>The industry is not an active industry.</summary>
        IndustryInvalid = -5,

        /// <summary>The business type is not an active business type.</summary>
        BusinessTypeInvalid = -6,

        /// <summary>The currency is not an active currency.</summary>
        CurrencyInvalid = -7,

        /// <summary>A United States zip code is not 5 digits or 5 digits, a hyphen and 4 digits.</summary>
        ZipInvalid = -8,

        /// <summary>The zip code belongs to another state than the one chosen.</summary>
        ZipNotInState = -9,

        /// <summary>The profile was saved.</summary>
        Done = 1
    }
}
