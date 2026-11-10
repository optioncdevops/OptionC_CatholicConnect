namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Lookup
{
    /// <summary>
    /// One country of the country list (ParishAcutis.usp_Lookup_Manage ActionId 1).
    /// </summary>
    public class CountryResult
    {
        /// <summary>
        /// Gets or sets the country identifier (dbo.Country.Id).
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the country name.
        /// </summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country code, or null.
        /// </summary>
        public string? CountryCode { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the country has states, so a form must ask for one.
        /// </summary>
        public bool HasStates { get; set; }
    }

    /// <summary>
    /// One state of the state list of a country (ParishAcutis.usp_Lookup_Manage ActionId 2).
    /// </summary>
    public class StateResult
    {
        /// <summary>
        /// Gets or sets the state identifier (dbo.State.Id).
        /// </summary>
        public int StateId { get; set; }

        /// <summary>
        /// Gets or sets the state name.
        /// </summary>
        public string StateName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state code, or null.
        /// </summary>
        public string? StateCode { get; set; }
    }
}
