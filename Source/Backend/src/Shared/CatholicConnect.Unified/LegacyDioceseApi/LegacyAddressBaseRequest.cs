namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// The name, address and contact values every legacy CatholicConnectSync diocese and parish create or update call carries (owner decisions O16 and O17).
    /// </summary>
    public class LegacyAddressBaseRequest
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the first address line.</summary>
        public string? Address { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state code (a diocese: else the state name; the legacy matches a parish state with its state abbreviations).</summary>
        public string? State { get; set; }

        /// <summary>Gets or sets the postal code.</summary>
        public string? Zip { get; set; }

        /// <summary>Gets or sets the phone number.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the web address.</summary>
        public string? Website { get; set; }
    }
}
