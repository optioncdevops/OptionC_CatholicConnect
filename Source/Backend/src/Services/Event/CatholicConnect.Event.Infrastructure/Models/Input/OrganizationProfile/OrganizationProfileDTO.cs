namespace CatholicConnect.Event.Infrastructure.Models.Input.OrganizationProfile
{
    /// <summary>
    /// Query of the organization profile options: the country whose states are listed. Bound from the query string of
    /// OrganizationProfileController.GetOrganizationProfileOptions.
    /// </summary>
    public class OrganizationProfileOptionsQueryDTO
    {
        /// <summary>
        /// Gets or sets the country whose states are returned (0 or less returns none).
        /// </summary>
        public int CountryId { get; set; }
    }

    /// <summary>
    /// Input DTO of the organization profile of the signed-in user's parish. The parish is never part of the request. Bound from the JSON body of
    /// OrganizationProfileController.SaveOrganizationProfile.
    /// </summary>
    public class OrganizationProfileDTO: OrganizationProfileOptionsQueryDTO
    {
        /// <summary>
        /// Gets or sets the organization name (1 to 250 characters).
        /// </summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first address line (at most 100 characters), or null.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line (at most 100 characters), or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city (at most 50 characters), or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state, or null for a country without states.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code (at most 10 characters), or null.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the phone number (digits and mask characters, at most 15).
        /// </summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the web address (at most 255 characters), or null.
        /// </summary>
        public string? WebAddress { get; set; }

        /// <summary>
        /// Gets or sets the Twitter link (at most 255 characters), or null.
        /// </summary>
        public string? Twitter { get; set; }

        /// <summary>
        /// Gets or sets the Facebook link (at most 255 characters), or null.
        /// </summary>
        public string? Facebook { get; set; }

        /// <summary>
        /// Gets or sets the industry (an active row of Event.OrganizationIndustry), or null when none is chosen.
        /// </summary>
        public int? IndustryId { get; set; }

        /// <summary>
        /// Gets or sets the business type (an active row of Event.OrganizationBusinessType), or null when none is chosen.
        /// </summary>
        public int? BusinessTypeId { get; set; }

        /// <summary>
        /// Gets or sets the default currency of the organization (a three-letter code of an active Event.Currency), or null when none is chosen.
        /// </summary>
        public string? CurrencyCode { get; set; }
    }
}
