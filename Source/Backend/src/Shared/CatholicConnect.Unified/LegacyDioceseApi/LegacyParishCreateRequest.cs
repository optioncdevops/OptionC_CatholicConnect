namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// Body of the legacy CatholicConnectSync/CreateParish call: a parish created in Catholic Connect in a diocese linked to a legacy diocese (O16).
    /// </summary>
    public class LegacyParishCreateRequest: LegacyAddressBaseRequest
    {
        /// <summary>Gets or sets the legacy diocese id (dbo.LegacyDioceseXref.LegacyDioceseId of the parish's diocese).</summary>
        public int LegacyDioceseId { get; set; }

        /// <summary>Gets or sets the parish code (stored as the legacy internal id).</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the e-mail.</summary>
        public string? Email { get; set; }
    }
}
