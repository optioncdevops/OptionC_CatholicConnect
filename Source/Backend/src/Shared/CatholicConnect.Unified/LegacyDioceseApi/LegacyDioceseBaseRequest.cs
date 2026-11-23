namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// The diocese values the legacy CatholicConnectSync/CreateDiocese and UpdateDiocese calls share (owner decisions O16 and O17): the name, address and
    /// contact values of LegacyAddressBaseRequest plus the country and fax the legacy dbo.Diocese row keeps.
    /// </summary>
    public class LegacyDioceseBaseRequest: LegacyAddressBaseRequest
    {
        /// <summary>Gets or sets the country name.</summary>
        public string? Country { get; set; }

        /// <summary>Gets or sets the fax number.</summary>
        public string? Fax { get; set; }
    }
}
